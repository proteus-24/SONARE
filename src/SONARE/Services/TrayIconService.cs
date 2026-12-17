// SONARE modifications, 2026-12-17. Based on SonyPodsWin v0.1.1. GPL-3.0.
using System;
using System.Runtime.InteropServices;
using Microsoft.UI.Dispatching;
using SonyPodsWin.Protocol;

namespace SonyPodsWin.Services;

/// <summary>
/// 基于原生 Win32 Shell_NotifyIconW 的系统托盘服务（零额外 NuGet 依赖，完全兼容非打包单文件 WinUI 3）。
/// 逐项对齐 parity-checklist.md §4.1 与低电量托盘提醒：
/// - 托盘与窗口使用 SONARE 可执行文件内嵌的多尺寸图标。
/// - 托盘右键菜单 5 项 + 2 条分隔线，文案与顺序一字不差
/// - 单击弹电量弹窗、双击打开主窗口、支持动态更新 tooltip 与系统低电量 Warning 通知
/// </summary>
public sealed class TrayIconService : IDisposable
{
    private const uint WmApp = 0x8000;
    private const uint WmTrayCallback = WmApp + 1;
    private const uint WmCommand = 0x0111;
    private const uint WmLButtonUp = 0x0202;
    private const uint WmLButtonDblClk = 0x0203;
    private const uint WmRButtonUp = 0x0205;
    private const uint WmContextMenu = 0x007B;
    private const uint NinBalloonUserClick = 0x0405;

    private const uint NimAdd = 0x00000000;
    private const uint NimModify = 0x00000001;
    private const uint NimDelete = 0x00000002;

    private const uint NifMessage = 0x00000001;
    private const uint NifIcon = 0x00000002;
    private const uint NifTip = 0x00000004;
    private const uint NifInfo = 0x00000010;
    private const uint NiifInfo = 0x00000001;
    private const uint NiifWarning = 0x00000002;
    private const uint NiifUser = 0x00000004;

    private const uint MfString = 0x00000000;
    private const uint MfSeparator = 0x00000800;
    private const uint TpmRightButton = 0x0002;
    private const uint TpmReturnCmd = 0x0100;

    private const uint CmdOpenMain = 1001;
    private const uint CmdModeAnc = 1002;
    private const uint CmdModeAsm = 1003;
    private const uint CmdModeOff = 1004;
    private const uint CmdExit = 1005;

    private static readonly IntPtr HwndMessage = new(-3);

    private readonly DispatcherQueue _dispatcher;
    private readonly WndProcDelegate _wndProcDelegate;
    private readonly string _windowClassName;
    private readonly IntPtr _hWnd;
    private readonly IntPtr _hIcon;
    private readonly IntPtr _largeIcon;
    private readonly uint _taskbarCreatedMsg;

    private string _currentTip = "SONARE";
    private bool _iconAdded;
    private bool _disposed;

    public bool IsVisible => _iconAdded && !_disposed;

    /// <summary>应用程序图标句柄，可供主窗口通过 WM_SETICON 复用。</summary>
    public IntPtr IconHandle => _largeIcon != IntPtr.Zero ? _largeIcon : _hIcon;

    public event EventHandler? TrayLeftClicked;
    public event EventHandler? TrayLeftDoubleClicked;
    public event EventHandler? OpenMainRequested;
    public event EventHandler<NoiseControlMode>? QuickNcModeSelected;
    public event EventHandler? ExitRequested;

    public TrayIconService(DispatcherQueue dispatcher)
    {
        _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
        _wndProcDelegate = WndProc;
        _windowClassName = $"SONARETrayHost_{Guid.NewGuid():N}";
        _taskbarCreatedMsg = RegisterWindowMessageW("TaskbarCreated");

        var wc = new WNDCLASSEXW
        {
            cbSize = (uint)Marshal.SizeOf<WNDCLASSEXW>(),
            lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_wndProcDelegate),
            hInstance = GetModuleHandleW(null),
            lpszClassName = _windowClassName,
        };

        RegisterClassExW(ref wc);
        _hWnd = CreateWindowExW(
            0,
            _windowClassName,
            "SONARETrayHost",
            0,
            0,
            0,
            0,
            0,
            HwndMessage,
            IntPtr.Zero,
            wc.hInstance,
            IntPtr.Zero);

        ExtractIconExW(Environment.ProcessPath!, 0, out _largeIcon, out _hIcon, 1);
        AddTrayIcon();
    }

    public void UpdateTooltip(string tooltip)
    {
        if (_disposed || !_iconAdded)
        {
            return;
        }

        _currentTip = "SONARE · " + tooltip;
        NOTIFYICONDATAW data = CreateBaseData();
        data.uFlags = NifTip;
        data.szTip = Truncate(_currentTip, 127);
        Shell_NotifyIconW(NimModify, ref data);
    }

    /// <summary>
    /// 通过 Windows 系统原生通知中心弹出设备连接/状态通知。
    /// </summary>
    public void ShowInfoNotification(string title, string message, uint timeoutMs = 5000)
    {
        if (_disposed || !_iconAdded)
        {
            return;
        }

        NOTIFYICONDATAW data = CreateBaseData();
        data.uFlags = NifInfo;
        data.szInfoTitle = Truncate(title, 63);
        data.szInfo = Truncate(message, 255);
        data.dwInfoFlags = NiifInfo;
        data.uTimeoutOrVersion = timeoutMs;
        Shell_NotifyIconW(NimModify, ref data);
    }

    /// <summary>
    /// 通过系统托盘气泡/通知中心弹出低电量 Warning 提醒（等价于 Python tray.showMessage）。
    /// </summary>
    public void ShowWarningNotification(string title, string message, uint timeoutMs = 5000)
    {
        if (_disposed || !_iconAdded)
        {
            return;
        }

        NOTIFYICONDATAW data = CreateBaseData();
        data.uFlags = NifInfo;
        data.szInfoTitle = Truncate(title, 63);
        data.szInfo = Truncate(message, 255);
        data.dwInfoFlags = NiifWarning;
        data.uTimeoutOrVersion = timeoutMs;
        Shell_NotifyIconW(NimModify, ref data);
    }

    private void AddTrayIcon()
    {
        if (_hWnd == IntPtr.Zero)
        {
            return;
        }

        NOTIFYICONDATAW data = CreateBaseData();
        data.uFlags = NifMessage | NifIcon | NifTip;
        data.uCallbackMessage = WmTrayCallback;
        data.hIcon = _hIcon;
        data.szTip = Truncate(_currentTip, 127);
        _iconAdded = Shell_NotifyIconW(NimAdd, ref data);
    }

    private NOTIFYICONDATAW CreateBaseData() => new()
    {
        cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATAW>(),
        hWnd = _hWnd,
        uID = 1,
    };

    private IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        if (msg == WmTrayCallback)
        {
            uint mouseMsg = (uint)(lParam.ToInt64() & 0xFFFF);
            if (mouseMsg == WmLButtonUp || mouseMsg == NinBalloonUserClick)
            {
                _dispatcher.TryEnqueue(() => TrayLeftClicked?.Invoke(this, EventArgs.Empty));
            }
            else if (mouseMsg == WmLButtonDblClk)
            {
                _dispatcher.TryEnqueue(() => TrayLeftDoubleClicked?.Invoke(this, EventArgs.Empty));
            }
            else if (mouseMsg == WmRButtonUp || mouseMsg == WmContextMenu)
            {
                ShowContextMenu();
            }

            return IntPtr.Zero;
        }

        if (_taskbarCreatedMsg != 0 && msg == _taskbarCreatedMsg)
        {
            AddTrayIcon();
            return IntPtr.Zero;
        }

        if (msg == WmCommand)
        {
            uint cmdId = (uint)(wParam.ToInt64() & 0xFFFF);
            DispatchMenuCommand(cmdId);
            return IntPtr.Zero;
        }

        return DefWindowProcW(hWnd, msg, wParam, lParam);
    }

    private void ShowContextMenu()
    {
        IntPtr hMenu = CreatePopupMenu();
        if (hMenu == IntPtr.Zero)
        {
            return;
        }

        try
        {
            // 严格按 parity-checklist.md §4.1 顺序与文案构建 5 项 + 2 分隔线
            AppendMenuW(hMenu, MfString, CmdOpenMain, "打开 SONARE");
            AppendMenuW(hMenu, MfSeparator, 0, null);
            AppendMenuW(hMenu, MfString, CmdModeAnc, "切换：降噪模式");
            AppendMenuW(hMenu, MfString, CmdModeAsm, "切换：环境声模式");
            AppendMenuW(hMenu, MfString, CmdModeOff, "切换：关闭降噪");
            AppendMenuW(hMenu, MfSeparator, 0, null);
            AppendMenuW(hMenu, MfString, CmdExit, "退出 SONARE");

            GetCursorPos(out POINT pt);
            SetForegroundWindow(_hWnd);
            uint selected = TrackPopupMenu(hMenu, TpmRightButton | TpmReturnCmd, pt.X, pt.Y, 0, _hWnd, IntPtr.Zero);
            if (selected != 0)
            {
                DispatchMenuCommand(selected);
            }
        }
        finally
        {
            DestroyMenu(hMenu);
        }
    }

    private void DispatchMenuCommand(uint cmdId)
    {
        switch (cmdId)
        {
            case CmdOpenMain:
                _dispatcher.TryEnqueue(() => OpenMainRequested?.Invoke(this, EventArgs.Empty));
                break;
            case CmdModeAnc:
                _dispatcher.TryEnqueue(() => QuickNcModeSelected?.Invoke(this, NoiseControlMode.NoiseCancelling));
                break;
            case CmdModeAsm:
                _dispatcher.TryEnqueue(() => QuickNcModeSelected?.Invoke(this, NoiseControlMode.AmbientSound));
                break;
            case CmdModeOff:
                _dispatcher.TryEnqueue(() => QuickNcModeSelected?.Invoke(this, NoiseControlMode.Off));
                break;
            case CmdExit:
                _dispatcher.TryEnqueue(() => ExitRequested?.Invoke(this, EventArgs.Empty));
                break;
        }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint ExtractIconExW(string file, int index, out IntPtr large, out IntPtr small, uint count);

    private static string Truncate(string s, int maxLen) =>
        s.Length <= maxLen ? s : s[..maxLen];

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_iconAdded)
        {
            NOTIFYICONDATAW data = CreateBaseData();
            Shell_NotifyIconW(NimDelete, ref data);
            _iconAdded = false;
        }

        if (_hWnd != IntPtr.Zero)
        {
            DestroyWindow(_hWnd);
        }

        if (_largeIcon != IntPtr.Zero) DestroyIcon(_largeIcon);
        if (_hIcon != IntPtr.Zero)
        {
            DestroyIcon(_hIcon);
        }

        UnregisterClassW(_windowClassName, GetModuleHandleW(null));
    }

    // ── Win32 Interop ─────────────────────────────────────────────────────────

    private delegate IntPtr WndProcDelegate(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X; public int Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left; public int Top; public int Right; public int Bottom; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WNDCLASSEXW
    {
        public uint cbSize;
        public uint style;
        public IntPtr lpfnWndProc;
        public int cbClsExtra;
        public int cbWndExtra;
        public IntPtr hInstance;
        public IntPtr hIcon;
        public IntPtr hCursor;
        public IntPtr hbrBackground;
        public string? lpszMenuName;
        public string lpszClassName;
        public IntPtr hIconSm;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NOTIFYICONDATAW
    {
        public uint cbSize;
        public IntPtr hWnd;
        public uint uID;
        public uint uFlags;
        public uint uCallbackMessage;
        public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szTip;
        public uint dwState;
        public uint dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string szInfo;
        public uint uTimeoutOrVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string szInfoTitle;
        public uint dwInfoFlags;
        public Guid guidItem;
        public IntPtr hBalloonIcon;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool Shell_NotifyIconW(uint dwMessage, ref NOTIFYICONDATAW lpData);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern ushort RegisterClassExW(ref WNDCLASSEXW lpwcx);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterClassW(string lpClassName, IntPtr hInstance);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr CreateWindowExW(
        uint dwExStyle, string lpClassName, string lpWindowName, uint dwStyle,
        int x, int y, int nWidth, int nHeight,
        IntPtr hWndParent, IntPtr hMenu, IntPtr hInstance, IntPtr lpParam);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyWindow(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr DefWindowProcW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern uint RegisterWindowMessageW(string lpString);

    [DllImport("user32.dll")]
    private static extern IntPtr CreatePopupMenu();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AppendMenuW(IntPtr hMenu, uint uFlags, uint uIDNewItem, string? lpNewItem);

    [DllImport("user32.dll")]
    private static extern uint TrackPopupMenu(IntPtr hMenu, uint uFlags, int x, int y, int nReserved, IntPtr hWnd, IntPtr prcRect);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyMenu(IntPtr hMenu);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out POINT lpPoint);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandleW(string? lpModuleName);
}
