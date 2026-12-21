# Third-party notices

## TrustTunnel Client

- Project: https://github.com/TrustTunnel/TrustTunnelClient
- License: Apache License 2.0
- Copyright: TrustTunnel / AdGuard
- Files: `third_party/trusttunnel/trusttunnel_client.exe`, embedded copy in `engine/`
- License text: `third_party/trusttunnel/LICENSE.txt`

The official client is used as the TrustTunnel protocol engine (transport, TCP/UDP/ICMP tunneling,
HTTP/2 and HTTP/3, TLS fingerprinting, split tunnelling, kill switch, DNS handling). TrustTunnel UI
supervises the engine and generates its configuration; it does not modify or redistribute the engine
under a different license.

## Wintun

- Project: https://www.wintun.net/
- License: see `third_party/trusttunnel/WINTUN_LICENSE.txt` (WireGuard project license with exception)
- Files: `third_party/trusttunnel/wintun.dll`, embedded copy in `engine/`

Wintun is loaded by the official TrustTunnel client for TUN mode.

## Tomlyn

- Project: https://github.com/xoofx/Tomlyn
- License: BSD-2-Clause
- Used for parsing TOML configurations.

## .NET / WPF

- Project: https://dotnet.microsoft.com/
- License: MIT
- Runtime and UI framework.

## Test dependencies

- xUnit, Microsoft.NET.Test.Sdk — Apache-2.0 / MIT, used only for tests.

## Application code

TrustTunnel UI source code is provided under the MIT License (see `LICENSE`).
