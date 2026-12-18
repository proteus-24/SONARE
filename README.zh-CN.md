# SONARE

面向 Sony 耳机的 Windows 桌面控制工具，主要适配 WH-1000XM6。界面使用简体中文，基于 WinUI 3 和 .NET 8。

**[下载 Windows x64 测试版](https://github.com/proteus-24/SONARE/releases/tag/v0.1.1-beta)** · [English](README.md) · [兼容性与验证范围](docs/compatibility.md)

![概览](assets/home.png)

## 初次使用

1. 从同一版本下载 `SONARE.exe` 和 `SHA256SUMS.txt`。程序为未签名的独立单文件，无需单独安装 .NET。运行 `Get-FileHash .\SONARE.exe -Algorithm SHA256` 核对摘要。
2. 在 Windows 中配对耳机。先从托盘退出旧版或其他耳机控制程序，避免多个客户端争用连接。
3. **连接前请检查「设置 → 连接后默认音量」**。新配置默认值为 **0**。升级保留已有设置，包括旧版的 **54%**。设为 **0** 即可保持耳机原音量。如果使用过 SonyPodsWin，请同时检查继承的偏好设置。
4. 在「概览」点击「连接」，或点省略号扫描和选择设备。关闭窗口可能仅隐藏到托盘，完全退出请在托盘菜单选择「退出 SONARE」。

## 四个页面

- **Ctrl+1 概览**　电量、编码、音量、播放控制和歌曲信息。
- **Ctrl+2 声场**　降噪、环境声、关注语音、标准、背景音乐和电影模式。专注、通勤、阅读、观影四种场景可同时切换两组设置。
- **Ctrl+3 音质**　九组调音预设、手动 EQ、DSEE 与连接质量。可在本次会话内恢复手调曲线。
- **Ctrl+4 设置**　智能免摘、多点连接、开机启动、低电量提醒、日志导出和耳机关机确认。

| 声场 | 音质 |
| --- | --- |
| ![声场](assets/sound.png) | ![音质](assets/eq.png) |

![设置](assets/settings.png)

截图使用模拟设备数据。EQ 曲线展示调音参数，不代表耳机实测频响。可用功能取决于耳机型号、固件和连接状态。

## 本地数据与反馈

配置和上次设备地址保存在 `%USERPROFILE%\.sonypodswin.json`，主题保存在 `%LOCALAPPDATA%\SONARE\theme.txt`。启用开机启动后会写入当前用户的 Run 注册表项。首页通过 Windows 媒体会话获取歌曲，必要时读取网易云音乐窗口标题。

协议日志默认关闭。导出时会遮盖当前设备地址和常见格式的 MAC 地址，原始帧及设备名仍可能包含个人信息。请勿将完整日志直接提交到公开 Issue。

[构建方法](README.md#build) · [问题反馈](https://github.com/proteus-24/SONARE/issues/new/choose) · [版本记录](CHANGELOG.md)

## 致谢

本项目基于 ihpwhath 的 [SonyPodsWin v0.1.1](https://github.com/ihpwhath/SonyPodsWin/tree/v0.1.1) 修改，蓝牙协议工作源自 Mercury000 的 [SonyPods](https://github.com/Mercury000/SonyPods)。2026-12-17 修改。按 [GPLv3](LICENSE) 发布，不提供担保。详见[第三方声明](THIRD_PARTY_NOTICES.md)。本项目独立维护，与 Sony 官方无隶属或授权关系。
