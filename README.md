<h1 align="center"><img src="assets/sonare.svg" width="100%" alt="SONARE · Headphone control for Windows"></h1>

<p align="center">
  <strong>Control noise cancellation, listening modes and ten-band EQ on your Sony WH-1000XM6.</strong><br>
  Windows x64 · Simplified Chinese UI · Standalone executable
</p>

<p align="center">
  <a href="https://github.com/proteus-24/SONARE/releases/tag/v0.1.1-beta"><strong>Download v0.1.1-beta</strong></a>　·　
  <a href="README.zh-CN.md">简体中文</a>　·　
  <a href="docs/compatibility.md">Device support</a>　·　
  <a href="CHANGELOG.md">Changelog</a>　·　
  <a href="https://github.com/proteus-24/SONARE/issues/new/choose">Report a bug</a>
</p>

![Overview with battery, codec, volume and playback controls](assets/home.png)

## Sound and tuning

| Sound · Ctrl + 2 | Equalizer · Ctrl + 3 |
| :--- | :--- |
| ![Noise control and listening spaces](assets/sound.png) | ![EQ curve and tuning presets](assets/eq.png) |
| Switch noise control and listening mode together for a commute, reading, focus or a film. Adjust ambient sound and voice focus separately. | Start with one of nine tunings and adjust individual bands. Try another preset, then recall your manual curve within the same session. |

Press **Ctrl + 1** to check battery, codec and track information or control playback.

<details>
<summary><strong>Settings · Ctrl + 4</strong>　Speak-to-Chat, multipoint and Windows integration</summary>

![Device controls and Windows preferences](assets/settings.png)

Manage startup, automatic reconnection, low-battery alerts and protocol logging. Powering off the headphones requires confirmation.

</details>

Screenshots use simulated data. The EQ plot shows gain settings, not measured frequency response.

> **Hardware testing** · On one WH-1000XM6, we changed, queried and restored volume, EQ, DSEE, noise control, ambient level, background music rooms and Speak-to-Chat through a protocol harness. Other models remain untested. [See test coverage](docs/compatibility.md)

## First connection

1. Download **SONARE.exe** and **SHA256SUMS.txt** from the [same release](https://github.com/proteus-24/SONARE/releases/tag/v0.1.1-beta). This unsigned, self-contained x64 build requires no separate .NET installation. Compare the output of `Get-FileHash .\SONARE.exe -Algorithm SHA256` with the checksum.
2. Pair your headphones in Windows Bluetooth settings. Exit other headphone control apps, including any previous SONARE tray instance.
3. **Before connecting**, check 设置 → 连接后默认音量. New profiles default to **0**. Upgrades retain saved values, including **54%**. Set it to **0** to leave the current volume unchanged. Review any preferences inherited from SonyPodsWin.
4. Open 概览 and choose 连接. Use the three-dot button to scan and select a device. Closing the window may minimize to the system tray. Choose 退出 SONARE to quit.

If a control stays disabled, open 设置 and select 刷新设备状态 to query the headphones again.

## Build

WinUI 3 · .NET 8 · [Windows CI](https://github.com/proteus-24/SONARE/actions/workflows/windows.yml) · [GPLv3](LICENSE)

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

SONARE is an independent derivative of [SonyPodsWin v0.1.1](https://github.com/ihpwhath/SonyPodsWin/tree/v0.1.1) by ihpwhath, with protocol work derived from [SonyPods](https://github.com/Mercury000/SonyPods) by Mercury000. See [changes](CHANGELOG.md), [third-party notices](THIRD_PARTY_NOTICES.md) and the [GNU GPL v3](LICENSE). Distributed without warranty. Sony and its product names belong to their respective owners. This project is not affiliated with or endorsed by Sony.
