<p align="center">
  <img src="https://raw.githubusercontent.com/sartun-vpn/.github/main/assets/banners/st-client-windows.svg" alt="SarTun for Windows" width="100%" />
</p>

<p align="center">
  <a href="https://github.com/sartun-vpn/st-client-windows/actions/workflows/ci.yml"><img src="https://github.com/sartun-vpn/st-client-windows/actions/workflows/ci.yml/badge.svg" alt="CI" /></a>
  <a href="https://github.com/sartun-vpn/st-client-windows/releases/latest"><img src="https://img.shields.io/github/v/release/sartun-vpn/st-client-windows?color=5B8DEF&label=release" alt="Latest Release" /></a>
  <a href="https://sartun-vpn.github.io/clients/windows"><img src="https://img.shields.io/badge/docs-sartun-vpn.github.io-8B5CF6" alt="Docs" /></a>
  <img src="https://img.shields.io/badge/.NET-10.0-512BD4" alt=".NET 10" />
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-10D99B" alt="MIT License" /></a>
</p>

<p align="center">
  <a href="https://sartun-vpn.github.io/">Website</a> ·
  <a href="https://sartun-vpn.github.io/clients/windows">Docs</a> ·
  <a href="https://github.com/sartun-vpn/st-panel">Panel</a> ·
  <a href="https://github.com/sartun-vpn/sartun">Protocol</a> ·
  <a href="https://github.com/sartun-vpn/st-client-macos">macOS</a> ·
  <a href="https://github.com/sartun-vpn/st-client-android">Android</a> ·
  <a href="https://github.com/sartun-vpn/st-client-ios">iOS</a> ·
  <a href="https://github.com/sartun-vpn/st-client-shared">Shared Core</a>
</p>

# SarTun for Windows

A modern, minimal open-source VPN client for Windows built with **WPF** and **.NET 10**. Powered by the portable [st-client-shared](https://github.com/sartun-vpn/st-client-shared) core (`shared/` submodule) and the upstream [TrustTunnel Client](https://github.com/TrustTunnel/TrustTunnelClient) engine (Apache-2.0, v1.3.0).

## Features

- **Two connection modes**
  - **Proxy (`Apps & Web`)** — starts a local SOCKS5 listener on the engine while the built-in mixed HTTP/HTTPS + SOCKS5 router enforces routing rules and configures the Windows WinINet system proxy. No administrator rights required.
  - **TUN (`Whole Device`)** — full-device tunnel via Wintun supporting TCP, UDP, and ICMP with split-tunneling exclusions and optional kill switch.
- **Protocol & anti-DPI support**: HTTP/2 and HTTP/3 (QUIC), TLS fingerprints (`chrome`, `chromecanary`, `safari`, `firefox`, `okhttp`, `openssl`, `boringssl`), post-quantum TLS, custom SNI, pinned certificates, multiple endpoint addresses, custom DNS upstreams, and HTTPS subscriptions with Basic Auth.
- **Deep links & import**: accepts both `sar://` and `tt://` deep links (v1 and v2, including subscription-only), TOML configs (client and endpoint), subscription JSON, URL, file, and clipboard.
- **V2RayN-style routing**: ordered rules by domain/subdomain, keyword, regex, IP/CIDR (`geoip:ru`, `geoip:cn`, `geoip:private`), port/range, process name, and TCP/UDP protocol — actions: **VPN**, **direct**, **block**.
- **Security & reliability**: DPAPI secret encryption (`CRYPTPROTECT_UI_FORBIDDEN`), ACL-restricted single-instance named pipe, crash recovery, auto-reconnect, auto-connect server selector, kill switch, rotating logs, system tray with cancel/disconnect support, and dark/light/system themes.

## Screenshots

| Home | Connected | Light theme |
| --- | --- | --- |
| ![](docs/screenshot-dark.png) | ![](docs/screenshot-connected.png) | ![](docs/screenshot-light.png) |

| Servers | Routing | Logs |
| --- | --- | --- |
| ![](docs/screenshot-servers.png) | ![](docs/screenshot-routing.png) | ![](docs/screenshot-logs.png) |

## Installation

Download `st-client-windows-win-x64.zip` from [Releases](https://github.com/sartun-vpn/st-client-windows/releases/latest) and verify its SHA-256 against `SHA256SUMS.txt`.

1. Extract the entire archive to a writable folder (do not run from inside the zip).
2. Run `StUI.exe`. Current builds are unsigned, so Windows SmartScreen may show a warning — choose **More info → Run anyway**.
3. Add a server by pasting a `sar://` or `tt://` link, importing a TOML file, or adding a subscription URL.
4. Click the orb to connect. **TUN** mode requests UAC elevation and uses the bundled Wintun driver.

## Build and test

Requirements: Windows 10/11 x64 and .NET 10 SDK.

```powershell
git clone --recursive https://github.com/sartun-vpn/st-client-windows.git
cd st-client-windows
# if cloned without --recursive:
git submodule update --init --recursive

dotnet build StUI.slnx -c Release
dotnet test StUI.slnx -c Release --no-build
python shared/scripts/check-ui-contract.py --repo .
```

Publish a self-contained `win-x64` bundle:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\publish.ps1
```

To fetch the pinned TrustTunnel Client v1.3.0 engine with SHA-256 verification:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\fetch-engine.ps1
```

The portable core, deep links, routing compiler, mixed HTTP/SOCKS5 router, UDP relay, and ViewModels are covered by 100 unit tests in [st-client-shared](https://github.com/sartun-vpn/st-client-shared).

## Architecture

- `src/St.App` (`net10.0-windows`) — WPF UI, XAML views, themes, tray service, dialogs, composition root.
- `src/St.Platform.Windows` (`net10.0-windows`) — DPAPI, WinINet system proxy, UAC elevation, Registry autostart/protocol handlers (`sar://` & `tt://`), Wintun integration, IPv4/IPv6 process resolver.
- `shared/` (`st-client-shared`, `net10.0`) — `St.Core`, `St.Engine`, `St.Routing`, `St.Desktop`, `St.AppLogic`, `St.Presentation`.

Full documentation is available at [https://sartun-vpn.github.io/clients/windows](https://sartun-vpn.github.io/clients/windows).

## Configuration storage

Data is stored under `%LocalAppData%\StUI` (override with `STUI_HOME`; isolate single-instance mutex/pipe with `STUI_INSTANCE`):

- `settings.json` — application preferences;
- `profiles.json` — server profiles (secrets encrypted with Windows DPAPI);
- `routing.json` — ordered routing rules;
- `runtime\` — generated engine TOML configs;
- `logs\` — rotating logs;
- `engine\` — downloaded TrustTunnel Client binary.

## Attribution & License

Application source code is licensed under the **MIT License** ([LICENSE](LICENSE)). The bundled **TrustTunnel Client** engine (v1.3.0, AdGuard Software Limited / TrustTunnel) is licensed under **Apache-2.0**, and **Wintun** uses its WireGuard license. See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
