# Сценарии обмена пакетами

Пошаговые wire-сценарии. Коды пакетов — по [PACKETS_REGISTRY.md](PACKETS_REGISTRY.md).

## 1. Подключение, авторизация и кэш ассетов

Успешный путь с валидным токеном; в скобках — путь первого входа.

```mermaid
sequenceDiagram
    participant C as Клиент
    participant S as Сервер

    C->>S: ClientHelloPacket(0) — ClientVersion, OS, OSVersion, HardwareFingerprint, AuthToken
    alt версия ниже минимума
        S->>C: OutdatedClientPacket(0) + DisconnectPacket(5)
    else токен валиден
        S->>C: WorldInitPacket(32): имя/размер мира, группы тайлов,<br/>манифест ассетов (Filename, ETag, SizeBytes), 256 × CellConfigurationPacket, декали
        S->>C: PlayerInfoPacket(14), HealthPacket(10), LevelPacket(12),<br/>BasketPacket(7), CurrencyPacket(8), MovementSpeedPacket(47), ClientConfigPacket(33)
        S->>C: RobotInfoPacket(37) (метаданные робота, ретраи)
        S->>C: AuthTokenPacket(43) — токен сессии на следующий вход
    else токена нет (первый вход)
        S->>C: OpenWindowPacket(2) — окно авторизации
        C->>S: ElementClickPacket(2) — ввод учётных данных / VK-вход
        S->>C: далее как при валидном токене
    end

    Note over C: Синхронизация ассетов: сверка манифеста с дисковым кэшем<br/>(ETag = MD5), недостающие/изменившиеся файлы — в очередь
    C->>S: RuntimeAssetRequestPacket(25) — список (Filename, ETag)
    S->>C: RuntimeAssetPacket(35) — содержимое одного файла на пакет (повторяется)
    Note over C: Проверка MD5 каждого файла; FMOD-банки (.bank) — на диск; PNG — в текстуры.<br/>Файлы, отсутствующие в манифесте, из кэша удаляются.
    C->>S: ClientReadyPacket(30) — «мир показан, всё готово»
    Note over S: До ClientReady робот скрыт и неуязвим; после — вход в мир подтверждён
    S->>C: HBPacket(36)[MapRegionPacket × N] — 5×5 окно чанков 32×32
    S->>C: HBPacket(36)[BuildingPacket, RobotPositionPacket] — постройки и роботы в радиусе
```

Гейт версии: `ClientVersion` из `ClientHello` сравнивается с серверным минимумом;
`OutdatedClientPacket` несёт `NewVersionCode/Name/Description/UpdateURL/CLIArgs`
— клиент показывает причину и открывает `UpdateURL`. `HardwareFingerprint` —
заявление клиента (не аутентификация); `AuthToken` — единственный credential.

Клиенту с самообновлением тот же гейт проходит без кика — см. сценарий
«Обновление клиента» в конце документа.

## 2. Загрузка мира и постоянная синхронизация

```mermaid
sequenceDiagram
    participant C as Клиент
    participant S as Сервер

    Note over C,S: Мир уже инициализирован (WorldInitPacket, см. §1)
    C->>S: ClientReadyPacket(30)
    S->>C: HBPacket[MapRegionPacket(X,Y,W-1,H-1,cells)] — целые регионы 32×32,<br/>окно 5×5 чанков вокруг чанка игрока
    Note over C: Широта/высота на проводе = размер−1 (u1); payload = (W+1)·(H+1) клеток,<br/>индексация row·DX+column. Типы клеток — как хранятся, включая туман-породу.
    S->>C: HBPacket[BuildingPacket(X,Y,Type,Variant,Clan)] — все паки каждого чанка
    S->>C: HBPacket[RobotPositionPacket(BotId,X,Y,Rotation)] — роботы в радиусе

    loop Игровой цикл
        C->>S: ActionClientPacket(24)(X,Y,MovePacket(X,Y)) — шаг
        S->>C: HBPacket[RobotPositionPacket] — подтверждение (по BotId, не по шагу)
        S-->>C: TeleportPacket(1) — коррекция позиции при нарушении
        C->>S: ActionClientPacket(24)(X,Y,BzPacket/BuildCyan/…/GeoPacket/HealPacket)
        S->>C: HBPacket[MapRegionPacket 1×1] — точечное изменение клетки
        S->>C: HBPacket[VisualPacket(4)/AudioPacket(3)] — каналы событий независимы
        S->>C: HBPacket[BuildingPacket / RemoveBuildingPacket(5)] — постройки появились/исчезли
        S->>C: InventoryPacket(17)/CurrencyPacket(8)/BasketPacket(7)/HealthPacket(10)/<br/>SkillProgressPacket(28) — дельты состояния
        S->>C: HBPacket[MapRegionPacket × ≤100] — батч осевших песков/валунов;<br/>переполнение = повторная отправка целого чанка
    end

    alt смена чанка / респаун / телепорт
        S->>C: HBPacket[MapRegionPacket × N] — новое 5×5 окно целиком
        S->>C: HBPacket[BuildingPacket, RobotPositionPacket] — акторы нового окна
    end
```

Правила аудитории (свойство протокола, не клиента): регионы и события идут
всем в окне 5×5 чанков; роботы — в квадрате ~65 клеток; никакой фильтрации
«видимости» в wire-слое нет.

## 3. Сделка между игроками

Отдельного семейства пакетов Trade/Deal в протоколе **нет**: сделка — это
серверное окно (GUI-протокол) + клики + дельты состояния. Все проверки
валидности ресурсов выполняет сервер при исполнении; до подтверждения предметы
не изымаются — разрыв связи в любой момент отменяет сделку без потерь.

```mermaid
sequenceDiagram
    participant A as Клиент А (инициатор)
    participant S as Сервер
    participant B as Клиент Б (цель)

    Note over A,S: Запрос: кулдаун между запросами; цель должна быть онлайн и не в сделке
    A->>S: ElementClickPacket — «предложить сделку» (окно/контекстное меню)
    S->>B: OpenWindowPacket — окно подтверждения сделки
    B->>S: ElementClickPacket — принять (или отказаться)
    S->>A: OpenWindowPacket — окно сделки
    S->>B: OpenWindowPacket — окно сделки

    loop Наполнение сделки
        A->>S: ElementClickPacket — предметы в слоты / SliderPacket-ползунки кристаллов / суммы
        B->>S: ElementClickPacket — то же со своей стороны
        S->>A: OpenWindowPacket — перерисовка: состав обеих сторон, суммы, отсчёт готовности
        S->>B: OpenWindowPacket — та же перерисовка
    end

    A->>S: ElementClickPacket — «Готов»
    B->>S: ElementClickPacket — «Готов»
    Note over S: Обе стороны готовы → отсчёт подтверждения (виден в перерисовках окна);<br/>изменение состава сбрасывает готовность
    S->>A: OpenWindowPacket — финальная перерисовка (отсчёт)
    S->>B: OpenWindowPacket — финальная перерисовка
    Note over S: Исполнение: обмен предметами атомарен и идёт первым;<br/>валюта и кристаллы (с налогом) — после успешного обмена
    S->>A: InventoryPacket — дельты полученных/отданных предметов
    S->>A: CurrencyPacket — Money/Creds
    S->>A: BasketPacket — кристаллы груза
    S->>B: InventoryPacket, CurrencyPacket, BasketPacket — зеркально
    S->>A: OpenWindowPacket — итоговое состояние / закрытие
    S->>B: OpenWindowPacket — итоговое состояние / закрытие

    alt разрыв связи или уход от стола в любой момент
        Note over S: Сделка отменяется целиком: передачи не было — потерь нет
        S->>A: OpenWindowPacket/CloseWindowPacket(3) + сообщение
        S->>B: OpenWindowPacket/CloseWindowPacket(3) + сообщение
    end
```

Инварианты сделки, проверяемые по wire-данным: сервер повторно сверяет
наличие каждого предмета и суммы при исполнении (клик мог устареть);
разница между переданными и полученными кристаллами = налог; валюта меняется
только `CurrencyPacket`-дельтой, предметы — только `InventoryPacket`.

## 4. Серверное окно (открытие → клик → перерисовка)

```mermaid
sequenceDiagram
    participant C as Клиент
    participant S as Сервер

    S->>C: OpenWindowPacket(tag w12, 640×560, Theme, дерево компонентов)
    Note over C: Рендер дерева; кликабельные = элементы с непустым OnClickContext,<br/>нумерация pre-order; входы собираются по именам (Name)
    C->>S: ElementClickPacket(WindowTag=w12, ElementIndex, значения входов)
    Note over S: Проверки: тег совпадает с последней отрисовкой, индекс в границах,<br/>контекст разрешается, значения валидируются; дубль клика до перерисовки игнорируется
    S->>C: OpenWindowPacket(tag w13, ...) — перерисовка (новый тег)
    Note over C: Окно w12 устарело: клик по нему отбрасывается
    C->>S: ElementClickPacket(w13, индекс элемента с ServerWindow.Action="close")
    S->>C: CloseWindowPacket(3)
```

## 5. Keep-alive и разрыв

```mermaid
sequenceDiagram
    participant C as Клиент
    participant S as Сервер
    S->>C: PingPacket(23)(SentAt, PreviousPing)
    C->>S: PongPacket(16)(SentAt)
    Note over C,S: Пауза ответов → сервер разрывает соединение: DisconnectPacket(5, Reason)
    Note over C,S: ReconnectPacket(6) — сигнал возобновить подключение;<br/>механики resume в протоколе нет: клиент входит заново через ClientHello
```

## 6. Обновление клиента

Самообновляющийся клиент узнаёт о релизе из `ClientUpdateInfoPacket(50)` и
переносит файлы по HTTP из каталога релиза (манифест — [PACKETS_REGISTRY.md §8](PACKETS_REGISTRY.md)).

```mermaid
sequenceDiagram
    participant C as Клиент (версия v)
    participant S as Сервер
    participant H as HTTP-каталог релиза

    C->>S: ClientHelloPacket(0) — ClientVersion = v
    alt v ниже минимума, самообновления нет
        S->>C: OutdatedClientPacket(0) + DisconnectPacket(5) — причина и ссылка
    else v ниже минимума, самообновление есть
        S->>C: ClientUpdateInfoPacket(50)(Latest, Min, BaseUrl)
        S->>C: DisconnectPacket(5) — в мир не пускаем
    else v между минимумом и актуальной версией
        S->>C: PingPacket(23), ClientUpdateInfoPacket(50) — вход продолжается
    end
    Note over C: v ниже Min — обновление обязательно; иначе — в фоне, не мешая игре
    C->>H: GET BaseUrl + платформа + manifest.json, manifest.sig
    Note over C: Подпись проверяется до разбора JSON; документ меняется — обновление отменяется
    C->>S: ClientUpdateStatePacket(32)(Latest, Downloading, %)
    C->>H: GET files/<путь> — только отсутствующие или с другим SHA-256
    C->>S: ClientUpdateStatePacket(32)(Latest, Ready)
    Note over C: Применение: замена файлов, перезапуск, вход заново уже с новой версией
    C->>S: ClientUpdateStatePacket(32)(Latest, Applying)
```

Публикация релиза при онлайне: тот же `ClientUpdateInfoPacket` уходит всем,
кому он новее, — дальше цепочка та же. Отчёты `ClientUpdateStatePacket` идут
только по соединению, в котором пришёл `ClientUpdateInfoPacket`.
