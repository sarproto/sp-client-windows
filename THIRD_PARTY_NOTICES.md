# Third-party notices

## TrustTunnel Client

- Project: https://github.com/TrustTunnel/TrustTunnelClient
- License: Apache License 2.0
- Copyright: AdGuard Software Limited / TrustTunnel
- Files: `third_party/saturn/saturn_client.exe`, embedded copy in `engine/`
- License text: `third_party/saturn/LICENSE.txt`

The upstream TrustTunnel Client (v1.3.0) is used as the transport engine (TCP/UDP/ICMP tunneling,
HTTP/2 and HTTP/3, TLS fingerprinting, split tunnelling, kill switch, DNS handling). Saturn for
Windows supervises the engine and generates its configuration; it does not modify or redistribute
the engine under a different license.

## Wintun

- Project: https://www.wintun.net/
- License: see `third_party/saturn/WINTUN_LICENSE.txt` (WireGuard project license with exception)
- Files: `third_party/saturn/wintun.dll`, embedded copy in `engine/`

Wintun is loaded by TrustTunnel Client for TUN mode.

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

Saturn for Windows (`saturn-client-windows`) source code is provided under the MIT License (see `LICENSE`).
