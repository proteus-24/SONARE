# Changes

## 0.1.1-beta · 2026-12-18

- Correct XM6 Speak-to-Chat commands and ignore unrelated replies. Query device records and filter power policy replies.
- Gate controls on device responses. Query again after writes, retry reads only and expose manual refresh in Settings.
- Restore saved reconnect preference, check transport after resume and leave volume unchanged on new profiles.
- Add XM6 protocol fixtures and document [hardware coverage](docs/compatibility.md).

## 0.1.0-beta · 2026-12-17

Initial SONARE release based on SonyPodsWin v0.1.1. Changes by proteus-24 include the four-view WinUI shell, bilingual documentation, monochrome themes, vector scenes, quick sound combinations, nine custom tunings, media title fallback, theme persistence and address masking for exported logs. The Bluetooth implementation retains the upstream protocol. Legacy pages, donation assets and unrelated Python code have been omitted.

The interface is Simplified Chinese. The Windows executable is unsigned. Hardware coverage is tracked in [compatibility](docs/compatibility.md).
