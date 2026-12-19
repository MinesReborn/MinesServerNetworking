# Архитектура протокола

## 1. Кадрирование

Один кадр:

```
┌──────────────┬──────────────────────────────────────────────┐
│ int32 length │ payload                                       │
│              │  client→server: uint32 timestamp, uint8 code, │
│              │                data                           │
│              │  server→client: uint16 code, data             │
└──────────────┴──────────────────────────────────────────────┘
```

- `length` — **полный размер кадра вместе с 4-байтовым префиксом**.
- Все числа little-endian.
- Лимиты (`ProtocolLimits`): `MaxFrameLength` = 4 МиБ (включая префикс),
  `MaxDecompressedLength` = `MaxFrameLength`; начальная ёмкость буфера — 8192.
- Проверка длины живёт в `PacketBuffer.TryTake`, а не в `Put`: `Put` только
  складывает данные в собственный буфер, кадр проверяется при попытке
  выделения. Кадр короче 4 байт или длиннее лимита → `PacketDecodeException`
  (с дампом `FrameHead`/`FrameHeadHex`). `TryTake` аллоцирует `byte[length]`
  на кадр и компактирует буфер (усечение при росте свободного места ×4).

## 2. Код-таблицы (позиционные коды)

Wire-код пакета — **позиция вызова `Register<T>()`** в статическом конструкторе
код-провайдера; нигде не записан явно. Перестановка/вставка посередине молча
перенумеровывает протокол. Новый пакет — только **в конец** таблицы.

| Провайдер | Файл | Кодов | Адресует |
|---|---|---:|---|
| `RootClientPacketCodeProvider` | `Client/RootClientPacketCodeProvider.cs` | 31 | корневые клиентские пакеты |
| `ActionClientPacketCodeProvider` | `Client/Packets/ActionClientPacketCodeProvider.cs` | 15 | игровые действия внутри `ActionClientPacket` |
| `RootServerPacketCodeProvider` | `Server/RootServerPacketCodeProvider.cs` | 51 | корневые серверные пакеты |
| `HBPacketCodeProvider` | `Server/Packets/World/HBPacketCodeProvider.cs` | 6 | RT-события внутри `HBPacket` |
| `GUIComponentPacketCodeProvider` | `Server/Packets/GUI/GUIComponentPacketCodeProvider.cs` | 13 | компоненты серверных окон |

Полный реестр с полями — [PACKETS_REGISTRY.md](PACKETS_REGISTRY.md).

- `IsValid`: код `0` валиден (первый зарегистрированный), `>= MaxIdentity` — нет.
- Клиент и сервер обязаны использовать одну таблицу; снапшоты всех пяти таблиц
  пинятся тестами (`MinesServer.Networking.Tests/CodeTables/*.cs` — каждый код
  + round-trip через кадр). Копия тестов живёт в репозитории сервера намеренно.

## 3. Конверты и контейнеры

| Тип | Провод | Особенности |
|---|---|---|
| `ClientPacket` | `i4 length; u4 Timestamp; u1 root code; root payload` | декодер проверяет `Size == length` (или `>=` для `IUnreliableLengthPacket`), иначе `PacketDecodeException` |
| `ServerPacket` | `i4 length; u2 root code; root payload` | то же правило длины |
| `ActionClientPacket` (код 24) | `u2 X; u2 Y; u1 action code; action payload` | координаты идут из обёртки — все пустые action-подпакеты не несут их |
| `HBPacket` (код 36) | `u2 count; per event: u1 event code + payload` | суммирующий RT-кадр; реализует `IUnreliableLengthPacket` |
| `LZ4Packet` (38), `LzmaPacket` (4) | `i4 uncompressedSize; сжатый поток = [u2 inner code][inner payload]` | только server→client; см. §5 |

`ClientPacket.Timestamp` — `(uint)DateTimeOffset.UtcNow.Ticks`: усечение
100-нс тиков, циклически переполняется ≈ каждые 429,5 с. Это не request ID:
дедупликации и причинной связи запрос↔ответ нет; подтверждение движения —
любой `RobotPositionPacket` с совпадающим `BotId`.

## 4. Кодеки (`MinesServer.Utils`)

`MemoryReader`/`MemoryWriter` — ref-структуры без проверок границ. Соглашения
пакетов:

| Правило | Методы |
|---|---|
| ASCII с префиксом `uint8`/`uint16`/хвост | `WriteU1PrefixedASCII`, `WriteU2PrefixedASCII`, `WriteASCII` (1 байт/символ, `bchar`) |
| UTF-16 с префиксом `uint8`/`uint16`/хвост | `WriteU1PrefixedUtf16`, `WriteU2PrefixedUtf16`, `WriteUtf16` (2 байта/символ) |
| Массивы с префиксом `u1`/`u2`/`i4`/хвост | `WriteU1PrefixedArray`, `WriteU2PrefixedArray`, `WritePrefixedArray`, `ReadRemainingAsArray<T>` |
| Blit-структуры | `[StructLayout(Sequential, Pack=1)]` + `UnsafeWrite`/`UnsafeRead` (`PacketExtensions`) |
| Вложенные пакеты | `input.Reader()`, `writer.Write(packet)` (`PacketExtensions`) |

Соглашения неоднородны: часть полей — вызовами writer, часть — blit; точная
раскладка каждого пакета — в [PACKETS_REGISTRY.md](PACKETS_REGISTRY.md). Схемы
и генератора нет.

## 5. Сжатие

`LzmaPacket` (4) и `LZ4Packet` (38) — обёртки над произвольным
`IRootServerPacket`, работают только server→client.

- Формат обёртки: `[int32 uncompressedSize][сжатые данные]`, где
  `uncompressedSize` — размер **фактически закодированного** префикса,
  то есть `2 + Payload.Size`. Длина арендованного буфера в заголовок не пишется.
- Ограничение `MaxDecompressedLength` проверяется **до** аллокации:
  LZ4 — декодер сначала валидирует объявленный размер, и только затем
  `MaximumOutputSize(declared)` (который **домножает** `n + n/255 + 16`);
  LZMA — размер читается напрямую как `int32` мимо `Read4()` и идёт в
  `outSize` `LzmaStream`.
- Механизмы в двух обёртках разные, смешивать нельзя; тесты пинят
  «заголовок == фактический размер входа» и отказ oversized/negative/truncated
  заголовков до аллокации.

## 6. `IUnreliableLengthPacket`

Обычно декодер обязан восстановить `Size` ровно (`== length`) — защита от
дописанных в хвост байт. Пакеты, не восстанавливающие размер из payload
(`LzmaPacket`, `LZ4Packet`, `HBPacket`), реализуют `IUnreliableLengthPacket`:
для них проверка становится `Size >= length`. Новый контейнер с той же
особенностью **обязан** реализовать интерфейс, иначе будет отвергнут на обеих
сторонах.

## 7. Ошибки декодирования и транспорт

`Decode` бросает `PacketDecodeException`. Транспорт обязан ловить и
**продолжать цикл**: кадр к моменту исключения уже потреблён буфером, выход
отбросил бы все кадры, лежащие в буфере.

- `IConnection` (`MinesServer.Networking.Connection`): события
  `OnReceived/OnConnected/OnDisconnected/OnDisconnecting/OnConnecting`,
  `event Action<Exception> OnError`, `int DecodeErrorCount`.
- Серверный транспорт — `MinesServer.Networking.Connection.Server/TcpConnection.cs`
  (net9.0, поверх NetCoreServer `TcpSession`): обёртка `Decode` в try/catch,
  `DecodeErrorCount++`, `OnError`, продолжение цикла.
- Клиентский транспорт — `ManagedTcpConnection` в репозитории клиента
  (`Assets/Scripts/Networking/Connection/Transport/TCP/ManagedTcpConnection.cs`):
  блокирующий TCP-ридер на фоновом потоке, буфер 64 КиБ, тот же контракт
  ошибок, события маршаллятся на главный поток.
- Повреждённый **префикс длины** невосстановим — исключение уходит из приёмного
  пути (ресинхронизации нет). Решение «дисконнект или терпеть» принимает хост;
  политики клиента и сервера разные.
- Обе стороны обязаны проверять лимит кадра и на отправке: кадр >4 МиБ
  клиентский буфер отвергнет → самоподрыв раздачи.

## 8. Сборка и структура

| Проект | Целевой API-профиль | Кто собирает |
|---|---|---|
| `MinesServer.Data` | `netstandard2.1;net9.0` | клиент и сервер |
| `MinesServer.Utils` | `netstandard2.1;net9.0` | клиент и сервер |
| `MinesServer.Networking` | `netstandard2.1;net9.0` | клиент и сервер |
| `MinesServer.Networking.Connection` | `netstandard2.1;net9.0` | клиент и сервер |
| `MinesServer.Networking.Connection.Server` | `net9.0` | сервер |
| `MinesServer.Networking.Tests` | `net9.0` | CI/локально |

Версия C# закреплена (12) в `Directory.Build.props`; пути вывода — там же.
Каталоги артефактов заканчиваются на `~` — Unity не импортирует такие папки.
Unity подключает пакеты через asmdef и клиентский `Assets/csc.rsp`.

```
MinesServer.Data/                     перечисления и структуры домена
MinesServer.Utils/                    MemoryReader / MemoryWriter, Span-расширения
MinesServer.Networking/               пакеты, код-провайдеры, кодеки, лимиты
MinesServer.Networking.Connection/    PacketBuffer, IConnection, контракт ошибок
MinesServer.Networking.Connection.Server/  серверный транспорт (net9.0)
MinesServer.Networking.Tests/         round-trip, снапшоты кодов, golden-векторы, негативные тесты
MinesServer_Networking/               консольный smoke-стенд
```

## 9. Тесты как контракт

- **Снапшоты кодов** — `Tests/CodeTables/`: точные значения `GetPacketCode<T>()`
  для каждого пакета всех пяти таблиц + round-trip через кадр.
- **Golden-векторы провода** — `WireFormatGoldenTests.cs` (байтовые эталоны
  клиентского action-кадра и серверного кадра), `Server/GUI/WireOrderGoldenTests.cs`
  (порядок полей GUI-компонентов).
- **Кадры и транспорт** — `FrameHeadTests` (неизвестный код несёт кадр в
  исключении), `MalformedPacketTests` (усечение, несовпадение длины), 
  `PacketBufferTests` (разрезание кадров, ресинхронизация, отказ >лимита),
  `ServerTcpConnectionTests` (реальный сокет: `DecodeErrorCount`, события).
- **Сжатие** — round-trip, «заголовок == фактический размер», отказ
  oversized/отрицательного/усечённого заголовка до аллокации.
- Round-trip-тесты покрывают каждый пакет (`Tests/Client/…`, `Tests/Server/…`).

## 10. Чего в протоколе нет (границы, не недоделки)

- **Шифрования** — ни TLS, ни симметричного шифра, ни HMAC/подписей;
  `AuthToken` и `HardwareFingerprint` едут открытым текстом.
- **Reconnect-механики** — только сигнал `ReconnectPacket`; возобновления сессии нет.
- **Request ID / sequence / revision** — ни в одном действии; `Timestamp` им не является.
- **Rate limiting и античита** — ответственность сервера.
- **Схемы/генератора** — описание только в `docs/`.

Модель угроз кадрирования: без TLS поток открыт для MITM; завышенный
`length`/`uncompressedSize` отклоняется до аллокации. Обе компрессионные
обёртки декодируются на клиенте (server→client), удалённый игрок на них не
влияет; эксплуатанты — MITM, скомпрометированный сервер или баг компрессора.
