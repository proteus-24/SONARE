<p align="center"><img src="assets/icon.png" width="76" alt="SONARE icon"></p>

# SONARE

A Windows desktop companion for Sony headphones, focused on the WH-1000XM6. Change noise control, listening space and EQ without reaching for your phone.

**[Download the Windows x64 beta](https://github.com/proteus-24/SONARE/releases/tag/v0.1.1-beta)** · [简体中文](README.zh-CN.md) · [Device support](docs/compatibility.md) · [Build](#build)

Native WinUI 3 · .NET 8 · Simplified Chinese interface · GPLv3

![Overview in the dark theme](assets/home.png)

## First connection

1. Download **SONARE.exe** and **SHA256SUMS.txt** from the same release. This unsigned, self-contained x64 build requires no separate .NET installation. Compare the output of `Get-FileHash .\SONARE.exe -Algorithm SHA256` with the checksum.
2. Pair your headphones in Windows Bluetooth settings. Exit other headphone control apps, including any previous SONARE tray instance.
3. **Before connecting**, check 设置 → 连接后默认音量. New profiles default to **0**. Upgrades retain saved values, including **54%**. Set it to **0** to leave the current volume unchanged. Review any preferences inherited from SonyPodsWin.
4. Open 概览 and choose 连接. Use the three-dot button to scan and select a device. Closing the window may minimize to the system tray. Choose 退出 SONARE to quit.

## Four views

| Shortcut | View | What you can do |
| --- | --- | --- |
| Ctrl+1 | 概览 · Overview | Check battery and codec, adjust volume and control playback. |
| Ctrl+2 | 声场 · Sound | Combine ANC or ambient sound with standard, room or cinema modes. Four shortcuts change both settings. |
| Ctrl+3 | 音质 · EQ | Try nine SONARE tunings, inspect the curve and return to a manual adjustment during the session. |
| Ctrl+4 | 设置 · Settings | Manage Speak-to-Chat, multipoint, Windows preferences and diagnostic logs. |

| Sound | Equalizer |
| --- | --- |
| ![Room selection](assets/sound.png) | ![Equalizer](assets/eq.png) |

<details><summary>Settings and Windows integration</summary>

![Settings](assets/settings.png)
</details>

Screenshots use simulated device data. The plots illustrate EQ settings, not measured headphone response. Available commands depend on the device, firmware and current connection. See the [test matrix](docs/compatibility.md) before relying on a feature.

## Build

On Windows x64 with the .NET 8 SDK and NuGet access, run these commands from the repository root. The initial local build used SDK 8.0.428.

```powershell
dotnet run --project tests/ProtocolTests.csproj -c Release
dotnet restore src/SONARE/SONARE.csproj -r win-x64 -p:Platform=x64 --locked-mode
dotnet publish src/SONARE/SONARE.csproj -c Release -r win-x64 -p:Platform=x64 --self-contained true --no-restore -o dist
```

The output is `dist/SONARE.exe`. Keep the executable name intact. The [Windows workflow](.github/workflows/windows.yml) runs the protocol checks and produces a downloadable build with a checksum.

## Privacy and feedback

Preferences and the last device address are stored in `%USERPROFILE%\.sonypodswin.json`. Theme selection is stored in `%LOCALAPPDATA%\SONARE\theme.txt`. Startup is opt-in via the current user's Run key. The overview reads Windows media sessions and may use the NetEase Cloud Music window caption for track information. No analytics service is configured.

Logging is off by default. Export masks the current Bluetooth address and common formatted MAC addresses. **Inspect device names, raw frames and identifiers before sharing.** Never post full diagnostic logs in a public issue. [Report a bug](https://github.com/proteus-24/SONARE/issues/new/choose) · [Security](SECURITY.md)

## Origin and license

SONARE is an independent derivative of [SonyPodsWin v0.1.1](https://github.com/ihpwhath/SonyPodsWin/tree/v0.1.1) by ihpwhath, with protocol work derived from [SonyPods](https://github.com/Mercury000/SonyPods) by Mercury000. Modified on 2026-12-17. See [changes](CHANGELOG.md), [third-party notices](THIRD_PARTY_NOTICES.md) and the [GNU GPL v3](LICENSE). Distributed without warranty. Sony and its product names belong to their respective owners. This project is not affiliated with or endorsed by Sony.
