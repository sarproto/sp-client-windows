<p align="center">
  <img src="https://raw.githubusercontent.com/saturn-vpn/.github/main/assets/banners/saturn-client-windows.svg" alt="Saturn for Windows" width="100%" />
</p>

<p align="center">
  <a href="https://github.com/saturn-vpn/saturn-client-windows/actions/workflows/ci.yml"><img src="https://github.com/saturn-vpn/saturn-client-windows/actions/workflows/ci.yml/badge.svg" alt="CI" /></a>
  <a href="https://github.com/saturn-vpn/saturn-client-windows/releases/latest"><img src="https://img.shields.io/github/v/release/saturn-vpn/saturn-client-windows?color=5B8DEF&label=release" alt="Latest Release" /></a>
  <a href="https://saturn-vpn.github.io/clients/windows"><img src="https://img.shields.io/badge/docs-saturn-vpn.github.io-8B5CF6" alt="Docs" /></a>
  <img src="https://img.shields.io/badge/.NET-10.0-512BD4" alt=".NET 10" />
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-10D99B" alt="MIT License" /></a>
</p>

<p align="center">
  <a href="https://saturn-vpn.github.io/">Website</a> ·
  <a href="https://saturn-vpn.github.io/clients/windows">Docs</a> ·
  <a href="https://github.com/saturn-vpn/saturn-panel">Panel</a> ·
  <a href="https://github.com/saturn-vpn/saturn">Protocol</a> ·
  <a href="https://github.com/saturn-vpn/saturn-client-macos">macOS</a> ·
  <a href="https://github.com/saturn-vpn/saturn-client-android">Android</a> ·
  <a href="https://github.com/saturn-vpn/saturn-client-ios">iOS</a> ·
  <a href="https://github.com/saturn-vpn/saturn-client-shared">Shared Core</a>
</p>

# Saturn for Windows

A modern, minimal open-source VPN client for Windows built with **WPF** and **.NET 10**. Powered by the portable [saturn-client-shared](https://github.com/saturn-vpn/saturn-client-shared) core (`shared/` submodule) and the upstream [TrustTunnel Client](https://github.com/TrustTunnel/TrustTunnelClient) engine (Apache-2.0, v1.3.0).

## Features

- **Two connection modes**
  - **Proxy (`Apps & Web`)** — starts a local SOCKS5 listener on the engine while the built-in mixed HTTP/HTTPS + SOCKS5 router enforces routing rules and configures the Windows WinINet system proxy. No administrator rights required.
  - **TUN (`Whole Device`)** — full-device tunnel via Wintun supporting TCP, UDP, and ICMP with split-tunneling exclusions and optional kill switch.
- **Protocol & anti-DPI support**: HTTP/2 and HTTP/3 (QUIC), TLS fingerprints (`chrome`, `chromecanary`, `safari`, `firefox`, `okhttp`, `openssl`, `boringssl`), post-quantum TLS, custom SNI, pinned certificates, multiple endpoint addresses, custom DNS upstreams, and HTTPS subscriptions with Basic Auth.
- **Deep links & import**: accepts both `saturn://` and `tt://` deep links (v1 and v2, including subscription-only), TOML configs (client and endpoint), subscription JSON, URL, file, and clipboard.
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

Download `saturn-client-windows-win-x64.zip` from [Releases](https://github.com/saturn-vpn/saturn-client-windows/releases/latest) and verify its SHA-256 against `SHA256SUMS.txt`.

1. Extract the entire archive to a writable folder (do not run from inside the zip).
2. Run `Saturn.exe`. Current builds are unsigned, so Windows SmartScreen may show a warning — choose **More info → Run anyway**.
3. Add a server by pasting a `saturn://` or `tt://` link, importing a TOML file, or adding a subscription URL.
4. Click the orb to connect. **TUN** mode requests UAC elevation and uses the bundled Wintun driver.

## Build and test

Requirements: Windows 10/11 x64 and .NET 10 SDK.

```powershell
git clone --recursive https://github.com/saturn-vpn/saturn-client-windows.git
cd saturn-client-windows
# if cloned without --recursive:
git submodule update --init --recursive

dotnet build Saturn.slnx -c Release
dotnet test Saturn.slnx -c Release --no-build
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

The portable core, deep links, routing compiler, mixed HTTP/SOCKS5 router, UDP relay, and ViewModels are covered by 100 unit tests in [saturn-client-shared](https://github.com/saturn-vpn/saturn-client-shared).

## Architecture

- `src/Saturn.App` (`net10.0-windows`) — WPF UI, XAML views, themes, tray service, dialogs, composition root.
- `src/Saturn.Platform.Windows` (`net10.0-windows`) — DPAPI, WinINet system proxy, UAC elevation, Registry autostart/protocol handlers (`saturn://` & `tt://`), Wintun integration, IPv4/IPv6 process resolver.
- `shared/` (`saturn-client-shared`, `net10.0`) — `Saturn.Core`, `Saturn.Engine`, `Saturn.Routing`, `Saturn.Desktop`, `Saturn.AppLogic`, `Saturn.Presentation`.

Full documentation is available at [https://saturn-vpn.github.io/clients/windows](https://saturn-vpn.github.io/clients/windows).

## Configuration storage

Data is stored under `%LocalAppData%\Saturn` (override with `SATURN_HOME`; isolate single-instance mutex/pipe with `SATURN_INSTANCE`):

- `settings.json` — application preferences;
- `profiles.json` — server profiles (secrets encrypted with Windows DPAPI);
- `routing.json` — ordered routing rules;
- `runtime\` — generated engine TOML configs;
- `logs\` — rotating logs;
- `engine\` — downloaded TrustTunnel Client binary.

## Attribution & License

Application source code is licensed under the **MIT License** ([LICENSE](LICENSE)). The bundled **TrustTunnel Client** engine (v1.3.0, AdGuard Software Limited / TrustTunnel) is licensed under **Apache-2.0**, and **Wintun** uses its WireGuard license. See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
