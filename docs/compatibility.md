# Compatibility / 兼容性

| Environment or feature | Evidence |
| --- | --- |
| Windows 11 x64 | Local .NET 8 Release publish. WinUI rendering tested on a 200% DPI desktop. |
| WH-1000XM6 | Primary target. Connection reported during development. Full hardware regression pending. |
| Other Sony headphones | Untested. No general compatibility claim. |
| Protocol | Nine listening-mode checks plus one escaping round trip across all 256 byte values. |
| Audio | Six- and ten-band slider values checked with simulated devices. EQ write-back, codec changes and power commands need hardware testing. |
| Metadata | Windows media sessions or NetEase Cloud Music title. A hidden player or a phone source may provide no title. |
| Limitations | Run one control client at a time. Some sensitivity and timing settings are unavailable. Automatic power-off policy is read-only. |

当前以 WH-1000XM6 为主要适配对象。开发阶段有用户连接反馈，尚未完成真机逐项回归。其他型号未验证。请勿同时运行多个控制客户端。播放器不提供媒体信息时可能无法显示曲名。

## Hardware test checklist

Record model, firmware, Windows build and app version. Check device-reported values after each change and restore the original values.

- Compare battery, codec and volume with the source device.
- Test ANC, ambient levels and voice focus. Check unavailable states during calls.
- Verify standard, all three rooms and cinema transitions, including timeout and retry.
- Compare EQ after reconnect. Check DSEE and multipoint on supported firmware.
- Test manual disconnect, sleep/resume, tray exit and low battery alerts.
