# Attribution and notices

SONARE is a modified distribution of the WinUI application from [SonyPodsWin](https://github.com/ihpwhath/SonyPodsWin) by ihpwhath and contributors. Base revision [v0.1.1](https://github.com/ihpwhath/SonyPodsWin/tree/2b5dc5c1ada98dcf4f34bd5b22c1cf21012aa84c). Copyright in the upstream work remains with its authors. The original namespace and settings path remain for compatibility.

The upstream [protocol attribution](https://github.com/ihpwhath/SonyPodsWin/blob/v0.1.1/THIRD_PARTY_NOTICES.md) credits [SonyPods](https://github.com/Mercury000/SonyPods) by Mercury000 for Sony Tandem V2 framing, GATT/SPP routing, command encoding and response parsing. In this distribution see src/SONARE/Protocol and src/SONARE/Services/BleService.cs.

Both upstream projects are credited under GPLv3. SONARE modifications by proteus-24, 2026-12-17, are detailed in [CHANGELOG.md](CHANGELOG.md). This work is distributed under the [GNU General Public License version 3](LICENSE), without warranty.

The self-contained build includes Microsoft runtime components subject to their own notices. See the [pinned dependencies](src/SONARE/packages.lock.json), [.NET runtime notices](https://github.com/dotnet/runtime/blob/v8.0.0/THIRD-PARTY-NOTICES.TXT), and [Windows App SDK](https://github.com/microsoft/WindowsAppSDK). Sony product names are used only to describe interoperability.

## Protocol reference

[PrathameshSujgure/xm6-control](https://github.com/PrathameshSujgure/xm6-control) was consulted for WH-1000XM6 Speak-to-Chat command parameters. Verified by device readback.
