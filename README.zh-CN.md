<h1 align="center"><img src="assets/sonare.svg" width="100%" alt="SONARE · Windows 耳机控制工具"></h1>

<p align="center">
  <strong>在 Windows 上调节 Sony WH-1000XM6 的降噪、聆听模式和十段均衡器。</strong><br>
  Windows x64 · 简体中文界面 · 单文件免安装
</p>

<p align="center">
  <a href="https://github.com/proteus-24/SONARE/releases/tag/v0.1.1-beta"><strong>下载 v0.1.1-beta</strong></a>　·　
  <a href="README.md">English</a>　·　
  <a href="docs/compatibility.md">兼容性</a>　·　
  <a href="CHANGELOG.md">更新记录</a>　·　
  <a href="https://github.com/proteus-24/SONARE/issues/new/choose">问题反馈</a>
</p>

![概览中的电量、编码、音量和播放控制](assets/home.png)

## 从通勤到听歌

| 声场　·　Ctrl + 2 | 音质　·　Ctrl + 3 |
| :--- | :--- |
| ![降噪与聆听空间](assets/sound.png) | ![均衡器与调音预设](assets/eq.png) |
| 用「专注」「通勤」「阅读」「观影」同时切换降噪和聆听模式。也可以单独调节环境声和关注语音。 | 从九组预设开始，逐段微调 EQ。试听其他预设后，仍可在本次会话内恢复手调曲线。 |

按 **Ctrl + 1** 返回概览，查看电量、蓝牙编码和当前曲目，或直接控制播放。

<details>
<summary><strong>设置　·　Ctrl + 4</strong>　智能免摘、多点连接与 Windows 联动</summary>

![智能控制和 Windows 偏好](assets/settings.png)

可设置开机启动、自动重连、低电量提醒和协议日志。关闭耳机电源需要二次确认。

</details>

截图使用模拟数据。EQ 曲线展示调音参数，不代表实测频响。

> **真机验证**　已在一台 WH-1000XM6 上通过协议工具修改、回读并恢复音量、EQ、DSEE、降噪与环境声、背景音乐房间和智能免摘。其他型号尚未验证。[查看测试范围](docs/compatibility.md)

## 初次使用

1. 从 [GitHub Releases](https://github.com/proteus-24/SONARE/releases/tag/v0.1.1-beta) 下载 `SONARE.exe` 和 `SHA256SUMS.txt`。程序为未签名的独立单文件，无需单独安装 .NET。运行 `Get-FileHash .\SONARE.exe -Algorithm SHA256` 核对摘要。
2. 在 Windows 中配对耳机。先从托盘退出旧版或其他耳机控制程序，避免多个客户端争用连接。
3. **连接前请检查「设置 → 连接后默认音量」**。新配置默认值为 **0**。升级保留已有设置，包括旧版的 **54%**。设为 **0** 即可保持耳机原音量。如果使用过 SonyPodsWin，请同时检查继承的偏好设置。
4. 在「概览」点击「连接」，或点省略号扫描和选择设备。关闭窗口可能仅隐藏到托盘，完全退出请在托盘菜单选择「退出 SONARE」。

如果控件一直无法操作，请打开「设置」，点击「刷新设备状态」重新读取耳机参数。

## 本地数据与反馈

配置和上次设备地址保存在 `%USERPROFILE%\.sonypodswin.json`，主题保存在 `%LOCALAPPDATA%\SONARE\theme.txt`。启用开机启动后会写入当前用户的 Run 注册表项。首页通过 Windows 媒体会话获取歌曲，必要时读取网易云音乐窗口标题。

协议日志默认关闭。导出时会遮盖当前设备地址和常见格式的 MAC 地址，原始帧及设备名仍可能包含个人信息。请勿将完整日志直接提交到公开 Issue。

[构建方法](README.md#build) · [Windows CI](https://github.com/proteus-24/SONARE/actions/workflows/windows.yml) · [安全报告](SECURITY.md)

## 致谢

本项目基于 ihpwhath 的 [SonyPodsWin v0.1.1](https://github.com/ihpwhath/SonyPodsWin/tree/v0.1.1) 修改，蓝牙协议工作源自 Mercury000 的 [SonyPods](https://github.com/Mercury000/SonyPods)。按 [GPLv3](LICENSE) 发布，不提供担保。详见[第三方声明](THIRD_PARTY_NOTICES.md)。本项目独立维护，与 Sony 官方无隶属或授权关系。
