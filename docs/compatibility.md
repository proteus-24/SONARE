# Compatibility / 兼容性

| Environment or feature | Evidence |
| --- | --- |
| Windows 11 x64 | Local .NET 8 Release publish. WinUI rendering tested on a 200% DPI desktop. |
| WH-1000XM6 | One unit tested through the protocol transport. See below. |
| Other Sony headphones | Untested. No general compatibility claim. |
| Protocol | 29 checks including XM6 response fixtures, command encoding and byte escaping. |
| Audio | Six- and ten-band slider values checked with simulated devices. Ten-band EQ also tested on hardware. |
| Metadata | Windows media sessions or NetEase Cloud Music title. A hidden player or a phone source may provide no title. |
| Limitations | Run one control client at a time. Some sensitivity and timing settings are unavailable. Automatic power-off policy is read-only. |

当前以 WH-1000XM6 为主要适配对象。已通过协议层工具验证一台耳机，未逐项验证界面操作。其他型号未验证。请勿同时运行多个控制客户端。播放器不提供媒体信息时可能无法显示曲名。

## 0.1.1-beta · WH-1000XM6

- Changed, queried and restored / 写入、回读并恢复原值 — volume, one custom EQ band (all ten compared), DSEE, ANC and ambient level, living room ↔ café, Speak-to-Chat. Tested with a protocol harness, not end-to-end UI automation.
- Read only / 仅读取 — battery, AAC codec, connection quality preference, multipoint setting, device records, power-off policy. Device records alone do not establish active connections.
- Pending / 待验证 — physical sleep and reconnect, call interruption, cinema switching, quality and multipoint writes, shutdown, other models.

## Hardware test checklist

Record model, firmware, Windows build and app version. Check device-reported values after each change and restore the original values.

- Compare battery, codec and volume with the source device.
- Test ANC, ambient levels and voice focus. Check unavailable states during calls.
- Verify standard, all three rooms and cinema transitions, including timeout and retry.
- Compare EQ after reconnect. Check DSEE and multipoint on supported firmware.
- Test manual disconnect, sleep/resume, tray exit and low battery alerts.
