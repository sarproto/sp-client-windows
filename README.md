# TrustTunnel UI

Клиент VPN-протокола **TrustTunnel** с удобным интерфейсом в духе Hiddify, детальной
маршрутизацией в духе V2RayN и полной поддержкой протокола благодаря официальному движку TrustTunnel Client.
Интерфейс намеренно минималистичный: на главном экране только сервер, кнопка подключения и скорость,
а детальные параметры и служебные действия спрятаны в «Дополнительно» и меню.

В этом репозитории собрана Windows-версия (WPF). Платформенно-независимое ядро (`net10.0`) вынесено
в общий репозиторий [ttui-client-shared](https://github.com/trusttunnel-ui/ttui-client-shared) и
подключено git-сабмодулем `shared/`. Перенос на macOS, iOS и Android описан в
[PORTING.md](https://github.com/trusttunnel-ui/ttui-client-shared/blob/main/docs/PORTING.md):
переписывается только UI-голова и платформенные контракты, бизнес-логика, маршрутизация, подписки
и ViewModels переиспользуются без изменений. Репозитории будущих портов:
[ttui-client-macos](https://github.com/trusttunnel-ui/ttui-client-macos),
[ttui-client-android](https://github.com/trusttunnel-ui/ttui-client-android),
[ttui-client-ios](https://github.com/trusttunnel-ui/ttui-client-ios).

![TrustTunnel UI](docs/screenshot-dark.png)

## Что умеет

- **Два режима подключения**
  - **Proxy** — официальный движок поднимает локальный SOCKS5, а встроенный маршрутизатор применяет
    правила к каждому соединению и при необходимости включает системный прокси Windows. Порт
    маршрутизатора одновременно работает как HTTP/HTTPS-прокси и SOCKS5, поэтому системный прокси
    подходит для браузеров и обычных приложений. Не требует прав администратора.
  - **TUN** — системный туннель через виртуальный адаптер Wintun: TCP, UDP и ICMP идут через VPN.
    Требует прав администратора и использует официальный механизм split-tunneling.
- **Полная поддержка TrustTunnel**: TCP/UDP/ICMP, HTTP/2 и HTTP/3 (QUIC), TLS-отпечатки Chrome, Chrome
  Canary, Safari, Firefox, OkHttp, OpenSSL, BoringSSL, anti-DPI, post-quantum TLS, client random
  (`prefix/mask`), client random auth key, custom SNI, pinned-сертификаты, несколько адресов endpoint,
  DNS upstreams (plain/TCP/TLS/HTTPS/QUIC/sdns), подписки HTTPS с Basic Auth.
- **Импорт**: `tt://?` deep-link (версии 1 и 2, включая subscription-only), TOML-конфигурации TrustTunnel
  (client и endpoint), JSON подписки, URL подписки, файл, буфер обмена.
- **Экспорт**: `tt://` deep-link и JSON-набор правил.
- **Маршрутизация как в V2RayN**: упорядоченные правила по домену/поддоменам, ключевому слову, regex,
  IP/CIDR (включая `geoip:ru`, `geoip:cn`, `geoip:private`), порту/диапазону, имени процесса и протоколу
  TCP/UDP. Действия — через VPN, напрямую или заблокировать. Первое совпадение выигрывает; локальная сеть
  обрабатывается отдельно. Есть проверка маршрута, быстрые наборы, импорт/экспорт.
- **Профили и подписки**: группы, заметки, ping, автообновление подписок, шифрование паролей через DPAPI.
- **Удобный интерфейс**: тёмная/светлая/системная тема, большой статус подключения, живой график скорости,
  статистика, журнал с фильтрами, системный трей, автозапуск, уведомления, быстрые действия.
- **Надёжность**: восстановление после сбоя (системный прокси, зависший движок), автопереподключение,
  kill switch, проверка занятости портов, журналирование с ротацией.

## Скриншоты

| Главная | Подключено | Светлая тема |
| --- | --- | --- |
| ![](docs/screenshot-dark.png) | ![](docs/screenshot-connected.png) | ![](docs/screenshot-light.png) |

| Серверы | Маршрутизация | Журнал |
| --- | --- | --- |
| ![](docs/screenshot-servers.png) | ![](docs/screenshot-routing.png) | ![](docs/screenshot-logs.png) |

## Быстрый старт

1. Соберите проект (см. ниже): self-contained сборка появится в `publish\TrustTunnelUI.exe`.
2. Запустите приложение. Движок `trusttunnel_client.exe` и `wintun.dll` лежат в `third_party\trusttunnel`
   и копируются в папку `engine` рядом с приложением; при необходимости его можно скачать заново
   в **Настройки → Движок**.
3. Добавьте сервер:
   - **Из ссылки tt://** — вставьте deep-link, выданный endpoint;
   - **Из файла** — TOML-конфигурация клиента или endpoint;
   - **Подписка по URL** — `https://user:pass@vpn.example.com/subscription`;
   - **Вручную** — hostname, адреса, логин, пароль и параметры TLS.
4. Нажмите **Подключить**. В Proxy-режиме системный прокси включается автоматически; в TUN-режиме
   приложение попросит перезапуск от администратора.
5. Настройте правила на странице **Маршрутизация**. В Proxy-режиме они применяются мгновенно; в TUN —
   компилируются в исключения официального движка (домены, IP/CIDR, порты).

## Режимы

### Proxy (по умолчанию)

```text
Приложение/браузер → системный прокси 127.0.0.1:10808 (HTTP + SOCKS5)
                    → смешанный маршрутизатор TrustTunnel UI (правила)
                    → SOCKS5 официального движка 127.0.0.1:10809
                    → TrustTunnel endpoint (HTTP/2/3, TLS)
```

Плюсы: не нужны права администратора, работают все правила (домены, процессы, блокировки), мгновенное
применение изменений. Порт маршрутизатора принимает и HTTP/HTTPS (CONNECT), и SOCKS5, поэтому системный
прокси Windows работает с браузерами и большинством приложений без дополнительной настройки.
Ограничение: системный прокси используют не все программы; для игр, QUIC и системного UDP нужен TUN.

### TUN

Официальный движок создаёт адаптер Wintun, настраивает маршруты и DNS. Поддерживаются HTTP/2 и HTTP/3,
TCP/UDP/ICMP, kill switch, split-tunneling через exclusions. Правила процессов/regex/блокировки в этом
режиме недоступны — интерфейс предупреждает об этом.

## Маршрутизация

Правила проверяются сверху вниз, первое совпадение определяет действие. Поддерживаются:

| Тип | Пример | Примечание |
| --- | --- | --- |
| Домен и поддомены | `example.com, *.example.net` | `example.com` включает поддомены |
| Ключевое слово | `tiktok` | подстрока в домене |
| Regex | `^ads\..*\.com$` | .NET regex, таймаут 250 мс |
| IP / CIDR | `10.0.0.0/8, geoip:ru` | IPv4/IPv6, встроенные списки RU/CN/private |
| Порт | `443, 8000-8100` | TCP/UDP фильтр отдельно |
| Процесс | `chrome, qbit*` | определяется по владельцу соединения |

Действия: **через VPN**, **напрямую**, **заблокировать**. Есть готовые наборы: «Всё через VPN», «Только
выбранные сайты», «Российские сайты напрямую», «Соцсети через VPN», «Блокировать рекламу», «Блокировать
QUIC», «Локальная сеть», «Торренты напрямую», «Telegram напрямую».

> IP/CIDR-правила в Proxy-режиме срабатывают, когда приложение передаёт прокси IP-адрес. Если приложение
> отправляет домен, используйте доменные правила — локальный DNS-резолв не выполняется, чтобы не допускать
> утечек. В TUN-режиме IP-правила обрабатываются официальным движком на уровне маршрутов.

> В TUN-режиме официальный движок понимает только домены, IP/CIDR и порты. Остальные правила
> пропускаются с предупреждением; для полного набора используйте Proxy-режим.

## Конфигурация и хранение

Все данные находятся в `%LocalAppData%\TrustTunnelUI` (каталог можно переопределить переменной
окружения `TRUSTTUNNELUI_HOME`, а имя single-instance mutex/канала — переменной
`TRUSTTUNNELUI_INSTANCE`, например для автоматизации или изолированного запуска):

- `settings.json` — настройки приложения;
- `profiles.json` — серверы; пароли и URL подписок зашифрованы Windows DPAPI (текущий пользователь);
- `routing.json` — правила;
- `runtime\` — временные TOML-конфигурации движка;
- `logs\` — журналы с ротацией;
- `engine\` — загруженный движок (используется, если встроенный недоступен).

Формат JSON одинаков для всех платформ; на macOS/iOS/Android вместо DPAPI используется Keychain или
Android Keystore (см. `ISecretProtector` в
[PORTING.md](https://github.com/trusttunnel-ui/ttui-client-shared/blob/main/docs/PORTING.md)).

## Сборка

Требования: Windows 10/11 x64, .NET SDK 10 или 11. Общий код подключается git-сабмодулем `shared/`.

```powershell
git clone --recursive https://github.com/trusttunnel-ui/ttui-client-windows.git
cd ttui-client-windows
# если репозиторий уже склонирован без --recursive:
git submodule update --init --recursive

dotnet build TrustTunnelUI.slnx -c Release
dotnet run --project src\TrustTunnel.App -c Release
```

Публикация (self-contained, не требует установленного .NET на целевой машине):

```powershell
powershell -ExecutionPolicy Bypass -File scripts\publish.ps1
```

Или вручную:

```powershell
dotnet publish src\TrustTunnel.App\TrustTunnel.App.csproj -c Release -r win-x64 --self-contained true -o publish
```

В `publish` попадут exe, зависимости .NET, папка `engine` с официальным клиентом и `wintun.dll`.
Если папка `engine` отсутствует, выполните `scripts\fetch-engine.ps1`, чтобы скачать официальный
TrustTunnel Client.

## Тесты

```powershell
dotnet test TrustTunnelUI.slnx
```

Здесь лежат Windows-специфичные тесты: шифрование DPAPI (`SecretProtectorTests`), системный прокси
WinINet (`SystemProxyTests`) и дымовой запуск официального движка из `third_party\trusttunnel`
(`EngineSmokeTests`).

Портируемое ядро, deep-link (обе версии, сертификаты, DNS, TLS-профили), импорт TOML, подписки,
правила маршрутизации, компиляция исключений TUN, смешанный HTTP/SOCKS5-маршрутизатор
(proxy/direct/block, HTTP CONNECT, HTTP GET, UDP), портируемый `ConnectionController` и ViewModels
на полностью in-memory платформах (`TestDoubles.cs` / `TestHarness`), сквозной запуск
`DesktopVpnBackend` с тестовым движком и роутером, а также отсутствие WPF/WinForms/Windows-адаптеров
в портируемых сборках (`ArchitectureTests.cs`) проверяются тестами в репозитории
[ttui-client-shared](https://github.com/trusttunnel-ui/ttui-client-shared)
(`dotnet test TrustTunnel.Shared.slnx`, 75 тестов). Там же в `tests\TrustTunnel.FakeEngine` лежит
небольшой стенд-движок для проверки без реального сервера — он не используется в собранном приложении.

## Архитектура

```text
UI-голова (переписывается под платформу)
  TrustTunnel.App (WPF, net10.0-windows) ── XAML-экраны, темы, трей, WPF-диалоги, composition root
        │
Портируемый слой (обычные библиотеки net10.0)
  TrustTunnel.Presentation ── ViewModels, команды, контракты UI-сервисов, PresentationServices
  TrustTunnel.AppLogic     ── ConnectionController: сессия, прокси, автопереподключение, подписки
  TrustTunnel.Desktop      ── DesktopVpnBackend: движок + локальный роутер (десктопный backend)
  TrustTunnel.Engine       ── поиск/загрузка/запуск официального движка, разбор логов
  TrustTunnel.Routing      ── смешанный HTTP/SOCKS5-сервер, правила, UDP relay, статистика
  TrustTunnel.Core         ── модели, deep-link, TOML, подписки, хранилища и контракты платформы
        │
Платформенные адаптеры
  TrustTunnel.Platform.Windows (net10.0-windows) ── DPAPI, WinINet, UAC, Registry, Wintun, PID процессов
  будущие: Platform.Mac / Platform.iOS / Platform.Android + UI-голова на MAUI/Avalonia/SwiftUI/Compose
```

Проекты портируемого слоя лежат в сабмодуле `shared\src` (репозиторий `ttui-client-shared`).

Ключевая граница — `IVpnBackend`/`IVpnSession`: `ConnectionController` не знает, как именно поднимается
VPN. На десктопе это `DesktopVpnBackend` (официальный движок + роутер), на iOS/Android его заменяет
реализация поверх `NEPacketTunnelProvider`/`VpnService` со встроенной библиотекой TrustTunnel.
Остальные платформенные операции (секреты, системный прокси, права, автозапуск, `tt://`, процессы,
трафик TUN, диалоги, буфер обмена, темы) вынесены в контракты из `TrustTunnel.Core.Platform` и
`TrustTunnel.Presentation.Services`. Подробная карта контрактов, таблица соответствий для macOS/iOS/Android
и пошаговый чек-лист порта — в [docs/PORTING.md](docs/PORTING.md).

Официальный движок — [TrustTunnel Client](https://github.com/TrustTunnel/TrustTunnelClient) (Apache-2.0).
Он обеспечивает транспорт и полную поддержку протокола, а приложение управляет конфигурацией,
маршрутизацией и системной интеграцией.

## Ограничения

- TUN-режим требует прав администратора и свободного адаптера Wintun.
- Правила процессов, regex и блокировки в TUN-режиме не поддерживаются движком (используйте Proxy).
- В Proxy-режиме системный прокси влияет только на программы, использующие WinINet/системные настройки;
  для остальных укажите SOCKS5 `127.0.0.1:10808` вручную.
- HTTP/3 (QUIC) включается в профиле; если сеть блокирует UDP, используйте HTTP/2.
- Приложение неофициальное; протокол и движок принадлежат проекту TrustTunnel.

## Лицензия

Код приложения — MIT. Официальный движок — Apache-2.0, Wintun — собственная лицензия WireGuard.
См. [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
