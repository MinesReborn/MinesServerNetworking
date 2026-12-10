# MinesServerNetworking

Протокол клиент↔сервер 2D-MMO. Единственный источник истины: репозиторий
подключается сабмодулем и в сервер, и в клиент — копий кода протокола быть
не должно. Апстрим: <https://github.com/MinesReborn/MinesServerNetworking>.

Правки идут здесь → PR в апстрим → мерж → **два отдельных bump'а указателя
сабмодуля** (сервер, клиент) на один и тот же коммит. Править файлы сабмодуля
на месте запрещено.

## Документация

| Документ | Содержимое |
|---|---|
| [AI_CONTEXT.md](AI_CONTEXT.md) | правила работы с протоколом для ИИ |
| [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) | кадрирование, код-таблицы, кодеки, сжатие, транспорт, тесты |
| [docs/PACKETS_REGISTRY.md](docs/PACKETS_REGISTRY.md) | полный реестр пакетов: коды, направления, поля, условия вызова |
| [docs/SERVER_UI_PROTOCOL.md](docs/SERVER_UI_PROTOCOL.md) | протокол серверных окон: компоненты, стили, входы, клики |
| [docs/FLOWS_AND_SEQUENCES.md](docs/FLOWS_AND_SEQUENCES.md) | Mermaid-сценарии обмена |

## Сборка

```
dotnet build          # MinesServer_Networking.slnx (SDK ≥ 9.0.200)
dotnet test           # тесты кодирования, таблиц кодов, ошибок кадров, сжатия и TCP
```

Все проекты — C# 12 (`Directory.Build.props`); общие сборки нацелены на
API-профили `netstandard2.1;net9.0`, серверный транспорт — `net9.0`.
Схема решения — `.slnx` намеренно: классический `.sln` рядом ломает
`dotnet build` без аргументов (`MSB1011`).

## Структура

```
MinesServer.Data/                     перечисления и структуры домена
MinesServer.Utils/                    MemoryReader / MemoryWriter, Span-расширения
MinesServer.Networking/               пакеты, код-провайдеры, кодеки, лимиты
MinesServer.Networking.Connection/    PacketBuffer, IConnection, контракт ошибок
MinesServer.Networking.Connection.Server/  серверный транспорт (net9.0)
MinesServer.Networking.Tests/         round-trip, снапшоты кодов, golden-векторы, негативные тесты
MinesServer_Networking/               консольный smoke-стенд
```

Каталоги артефактов заканчиваются на `~`: Unity не импортирует такие папки.
