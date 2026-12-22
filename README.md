# TrustTunnel UI

A client for the **TrustTunnel** VPN protocol with a convenient Hiddify-style interface, detailed
V2RayN-style routing and full protocol support powered by the official TrustTunnel Client engine.
The interface is intentionally minimal: the main screen shows only the server, the connect button and
the current speed, while detailed parameters and service actions live under "Advanced" and the menu.

This repository contains the Windows version (WPF). The platform-independent core (`net10.0`) lives in
the shared repository [ttui-client-shared](https://github.com/trusttunnel-ui/ttui-client-shared) and is
connected as the `shared/` git submodule. Porting to macOS, iOS and Android is described in
[PORTING.md](https://github.com/trusttunnel-ui/ttui-client-shared/blob/main/docs/PORTING.md): only the
UI head and the platform contracts are rewritten; business logic, routing, subscriptions and ViewModels
are reused unchanged. Repositories of the upcoming ports:
[ttui-client-macos](https://github.com/trusttunnel-ui/ttui-client-macos),
[ttui-client-android](https://github.com/trusttunnel-ui/ttui-client-android),
[ttui-client-ios](https://github.com/trusttunnel-ui/ttui-client-ios).

![TrustTunnel UI](docs/screenshot-dark.png)

## Features

- **Two connection modes**
  - **Proxy** — the official engine starts a local SOCKS5 listener, while the built-in router applies
    routing rules to every connection and enables the Windows system proxy when needed. The router port
    speaks both HTTP/HTTPS proxy and SOCKS5, so the system proxy works for browsers and regular apps.
    No administrator rights required.
  - **TUN** — a system tunnel through the Wintun virtual adapter: TCP, UDP and ICMP go through the VPN.
    Requires administrator rights and uses the official split-tunneling mechanism.
- **Full TrustTunnel support**: TCP/UDP/ICMP, HTTP/2 and HTTP/3 (QUIC), TLS fingerprints Chrome, Chrome
  Canary, Safari, Firefox, OkHttp, OpenSSL, BoringSSL, anti-DPI, post-quantum TLS, client random
  (`prefix/mask`), client random auth key, custom SNI, pinned certificates, multiple endpoint addresses,
  DNS upstreams (plain/TCP/TLS/HTTPS/QUIC/sdns), HTTPS subscriptions with Basic Auth.
- **Import**: `tt://?` deep link (versions 1 and 2, including subscription-only), TrustTunnel TOML
  configurations (client and endpoint), subscription JSON, subscription URL, file, clipboard.
- **Export**: `tt://` deep link and rules JSON.
- **V2RayN-style routing**: ordered rules by domain/subdomains, keyword, regex, IP/CIDR (including
  `geoip:ru`, `geoip:cn`, `geoip:private`), port/range, process name and TCP/UDP protocol. Actions are
  VPN, direct or block. First match wins; the local network is handled separately. Includes route
  checking, quick presets and import/export.
- **Profiles and subscriptions**: groups, notes, ping, subscription auto-update, password encryption
  via DPAPI.
- **Convenient UI**: dark/light/system theme, large connection status, live speed chart, statistics,
  filterable log, system tray, autostart, notifications, quick actions.
- **Reliability**: crash recovery (system proxy, hung engine), auto-reconnect, kill switch, port
  availability checks, rotating logs.

## Screenshots

| Home | Connected | Light theme |
| --- | --- | --- |
| ![](docs/screenshot-dark.png) | ![](docs/screenshot-connected.png) | ![](docs/screenshot-light.png) |

| Servers | Routing | Logs |
| --- | --- | --- |
| ![](docs/screenshot-servers.png) | ![](docs/screenshot-routing.png) | ![](docs/screenshot-logs.png) |

## Quick start

1. Build the project (see below): the self-contained build will appear in `publish\TrustTunnelUI.exe`.
2. Run the app. The `trusttunnel_client.exe` engine and `wintun.dll` live in `third_party\trusttunnel`
   and are copied to the `engine` folder next to the application; the engine can also be downloaded
   again in **Settings → Engine**.
3. Add a server:
   - **From a tt:// link** — paste the deep link issued by the endpoint;
   - **From a file** — a client or endpoint TOML configuration;
   - **Subscription URL** — `https://user:pass@vpn.example.com/subscription`;
   - **Manually** — hostname, addresses, username, password and TLS parameters.
4. Click **Connect**. In Proxy mode the system proxy is enabled automatically; in TUN mode the app asks
   to restart with administrator rights.
5. Configure rules on the **Routing** page. In Proxy mode they apply instantly; in TUN mode they are
   compiled into the official engine exclusions (domains, IP/CIDR, ports).

## Modes

### Proxy (default)

```text
App/browser → system proxy 127.0.0.1:10808 (HTTP + SOCKS5)
            → TrustTunnel UI mixed router (rules)
            → official engine SOCKS5 127.0.0.1:10809
            → TrustTunnel endpoint (HTTP/2/3, TLS)
```

Pros: no administrator rights needed, all rules work (domains, processes, blocking), changes apply
instantly. The router port accepts both HTTP/HTTPS (CONNECT) and SOCKS5, so the Windows system proxy
works with browsers and most applications without extra configuration.
Limitation: not every program uses the system proxy; games, QUIC and system UDP need TUN.

### TUN

The official engine creates a Wintun adapter and configures routes and DNS. HTTP/2 and HTTP/3,
TCP/UDP/ICMP, kill switch and split-tunneling via exclusions are supported. Process/regex/block rules
are not available in this mode — the UI warns about it.

## Routing

Rules are checked top to bottom; the first match decides the action. Supported:

| Type | Example | Notes |
| --- | --- | --- |
| Domain and subdomains | `example.com, *.example.net` | `example.com` includes subdomains |
| Keyword | `tiktok` | substring in the domain |
| Regex | `^ads\..*\.com$` | .NET regex, 250 ms timeout |
| IP / CIDR | `10.0.0.0/8, geoip:ru` | IPv4/IPv6, built-in RU/CN/private lists |
| Port | `443, 8000-8100` | TCP/UDP filter separately |
| Process | `chrome, qbit*` | resolved from the connection owner |

Actions: **VPN**, **direct**, **block**. Ready-made presets: "Everything via VPN", "Selected sites
only", "Russian sites direct", "Social networks via VPN", "Block ads", "Block QUIC", "Local network",
"Torrents direct", "Telegram direct".

> IP/CIDR rules in Proxy mode trigger when the application sends an IP address to the proxy. If the
> application sends a domain, use domain rules — local DNS resolution is not performed to avoid leaks.
> In TUN mode IP rules are handled by the official engine at the routing level.

> In TUN mode the official engine understands only domains, IP/CIDR and ports. Other rules are skipped
> with a warning; use Proxy mode for the full rule set.

## Configuration and storage

All data lives in `%LocalAppData%\TrustTunnelUI` (the directory can be overridden with the
`TRUSTTUNNELUI_HOME` environment variable, and the single-instance mutex/pipe name with
`TRUSTTUNNELUI_INSTANCE`, for example for automation or isolated runs):

- `settings.json` — application settings;
- `profiles.json` — servers; passwords and subscription URLs are encrypted with Windows DPAPI (current user);
- `routing.json` — rules;
- `runtime\` — temporary engine TOML configurations;
- `logs\` — rotating logs;
- `engine\` — downloaded engine (used when the bundled one is unavailable).

The JSON format is the same on every platform; macOS/iOS/Android use Keychain or Android Keystore
instead of DPAPI (see `ISecretProtector` in
[PORTING.md](https://github.com/trusttunnel-ui/ttui-client-shared/blob/main/docs/PORTING.md)).

## Build

Requirements: Windows 10/11 x64, .NET SDK 10 or 11. The shared code is connected as the `shared/` git submodule.

```powershell
git clone --recursive https://github.com/trusttunnel-ui/ttui-client-windows.git
cd ttui-client-windows
# if the repository was cloned without --recursive:
git submodule update --init --recursive

dotnet build TrustTunnelUI.slnx -c Release
dotnet run --project src\TrustTunnel.App -c Release
```

Publishing (self-contained, no .NET installation required on the target machine):

```powershell
powershell -ExecutionPolicy Bypass -File scripts\publish.ps1
```

Or manually:

```powershell
dotnet publish src\TrustTunnel.App\TrustTunnel.App.csproj -c Release -r win-x64 --self-contained true -o publish
```

`publish` will contain the exe, the .NET runtime dependencies and the `engine` folder with the official
client and `wintun.dll`. If the `engine` folder is missing, run `scripts\fetch-engine.ps1` to download
the official TrustTunnel Client.

## Tests

```powershell
dotnet test TrustTunnelUI.slnx
```

This repository contains the Windows-specific tests: DPAPI encryption (`SecretProtectorTests`), the
WinINet system proxy (`SystemProxyTests`) and a smoke start of the official engine from
`third_party\trusttunnel` (`EngineSmokeTests`).

The portable core, deep links (both versions, certificates, DNS, TLS profiles), TOML import,
subscriptions, routing rules, TUN exclusion compilation, the mixed HTTP/SOCKS5 router
(proxy/direct/block, HTTP CONNECT, HTTP GET, UDP), the portable `ConnectionController` and ViewModels
on fully in-memory platforms (`TestDoubles.cs` / `TestHarness`), the end-to-end `DesktopVpnBackend`
start with the fake engine and router, and the absence of WPF/WinForms/Windows adapters in the portable
assemblies (`ArchitectureTests.cs`) are covered by the tests in
[ttui-client-shared](https://github.com/trusttunnel-ui/ttui-client-shared)
(`dotnet test TrustTunnel.Shared.slnx`, 75 tests). Its `tests\TrustTunnel.FakeEngine` is a small fake
engine for testing without a real server — it is not used in the shipped application.

## Architecture

```text
UI head (rewritten per platform)
  TrustTunnel.App (WPF, net10.0-windows) ── XAML screens, themes, tray, WPF dialogs, composition root
        │
Portable layer (plain net10.0 libraries)
  TrustTunnel.Presentation ── ViewModels, commands, UI service contracts, PresentationServices
  TrustTunnel.AppLogic     ── ConnectionController: session, proxy, auto-reconnect, subscriptions
  TrustTunnel.Desktop      ── DesktopVpnBackend: engine + local router (desktop backend)
  TrustTunnel.Engine       ── official engine discovery/download/launch, log parsing
  TrustTunnel.Routing      ── mixed HTTP/SOCKS5 server, rules, UDP relay, statistics
  TrustTunnel.Core         ── models, deep links, TOML, subscriptions, stores and platform contracts
        │
Platform adapters
  TrustTunnel.Platform.Windows (net10.0-windows) ── DPAPI, WinINet, UAC, Registry, Wintun, process PID lookup
  upcoming: Platform.Mac / Platform.iOS / Platform.Android + UI head on MAUI/Avalonia/SwiftUI/Compose
```

The portable layer projects live in the `shared\src` submodule (the `ttui-client-shared` repository).

The key boundary is `IVpnBackend`/`IVpnSession`: `ConnectionController` does not know how the VPN is
brought up. On desktop it is `DesktopVpnBackend` (official engine + router); on iOS/Android it is
replaced by an implementation on top of `NEPacketTunnelProvider`/`VpnService` with the embedded
TrustTunnel library. All other platform operations (secrets, system proxy, privileges, autostart,
`tt://`, processes, TUN traffic, dialogs, clipboard, themes) are isolated behind contracts from
`TrustTunnel.Core.Platform` and `TrustTunnel.Presentation.Services`. The detailed contract map, the
macOS/iOS/Android mapping table and the step-by-step porting checklist are in
[PORTING.md](https://github.com/trusttunnel-ui/ttui-client-shared/blob/main/docs/PORTING.md).

The official engine is [TrustTunnel Client](https://github.com/TrustTunnel/TrustTunnelClient) (Apache-2.0).
It provides the transport and full protocol support, while the application manages configuration,
routing and system integration.

## Limitations

- TUN mode requires administrator rights and a free Wintun adapter.
- Process, regex and block rules are not supported by the engine in TUN mode (use Proxy).
- In Proxy mode the system proxy only affects programs that use WinINet/system settings; for others,
  set SOCKS5 `127.0.0.1:10808` manually.
- HTTP/3 (QUIC) is enabled per profile; if the network blocks UDP, use HTTP/2.
- This application is unofficial; the protocol and engine belong to the TrustTunnel project.

## Installation

The release zip is a self-contained portable bundle (no .NET installation required):

1. Extract the whole archive to a writable folder (do not run the exe from inside the zip).
2. Run `TrustTunnelUI.exe`. The build is currently unsigned, so SmartScreen may show
   «Windows protected your PC» — choose **More info → Run anyway**.
3. TUN mode asks for administrator rights and needs the bundled Wintun driver.

## License

The application code is MIT. The official engine is Apache-2.0, Wintun uses its own WireGuard license.
See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
