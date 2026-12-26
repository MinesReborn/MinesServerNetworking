# Реестр пакетов

Полный реестр wire-формата. Коды позиционные (порядок `Register<T>()`),
направления: **C→S** — клиент→сервер (код в кадре `uint8`), **S→C** —
сервер→клиент (код `uint16`). Всего 118 типов: 33 + 15 + 51 + 6 + 13.

**Обозначения:** `u1/u2/u4/i4/i8/f4` — целые/float фиксированной ширины;
`bool` — 1 байт; `u1-ASCII`/`u2-ASCII` — ASCII-строка с префиксом длины 1/2 байта;
`u1-UTF16`/`u2-UTF16` — UTF-16LE-строка с префиксом 1/2 байта (2 байта/символ);
`tail` — остаток кадра до конца; `blit N` — `[StructLayout(Sequential, Pack=1)]`-структура
на N байт (`UnsafeWrite`/`UnsafeRead`); «пустой» — `Size => 0`, payload отсутствует.
Порядок полей в колонке «Поля» = порядок провода.

---

## 1. Корневые клиентские пакеты (C→S, таблица `RootClientPacketCodeProvider`, 33)

Каждый кадр C→S: `u4 Timestamp` (младшие 32 бита тиков; не request ID) + `u1 код` + payload.

| Код | Пакет | Поля | Условие вызова |
|---:|---|---|---|
| 0 | ClientHelloPacket | `i4 ClientVersion; u1-ASCII OS; i4 OSVersion; u1-ASCII HardwareFingerprint; u2-ASCII AuthToken` | первый пакет после соединения; версия для гейта актуальности, токен — восстановление сессии (пустой при первом входе) |
| 1 | QueryChatHistoryPacket | `i8 StartFrom; tail-ASCII Tag` | запрос истории чата `Tag` от отметки `StartFrom` |
| 2 | ElementClickPacket | `u1-ASCII WindowTag; i4 ElementIndex; tail: повтор StringPairPacket (u1-ASCII Key; u2-UTF16 Value)` | клик по элементу серверного окна: тег окна, pre-order индекс кликабельного, значения именованных входов; также «виртуальные» клики HUD (`daily_bonus`, `donate`) и клики окна авторизации |
| 3 | SendChatMessagePacket | `u1-ASCII Tag; tail-UTF16 Message` | сообщение в канал по тегу |
| 4 | SendLocalChatMessagePacket | `tail-UTF16 Message` | сообщение локального чата вокруг робота |
| 5 | ChangeChatColorPacket | `i4 ARGB Color` | смена цвета сообщений/ника в чате |
| 6 | DeleteProgramClickPacket | пустой | программатор: удалить выбранную программу |
| 7 | PauseProgramPacket | пустой | программатор: пауза выбранной программы |
| 8 | ProgramStepInPacket | пустой | программатор: шаг внутрь |
| 9 | ProgramStepOutPacket | пустой | программатор: шаг наружу |
| 10 | ProgramStepOverPacket | пустой | программатор: шаг через |
| 11 | QueryProgramMemoryPacket | `u2 ArrayStart; u2 ArrayStop; tail: повтор u1-UTF16 Variables` | запрос дампа памяти программы: срез массива + список переменных |
| 12 | RenameProgramClickPacket | пустой | программатор: переименовать выбранную программу |
| 13 | SaveProgramPacket | `i4 ProgramId; bool SaveAndRun; u2-prefixed i4[] Breakpoints; tail: повтор (u1 ProgAction; u1-UTF16 Label; u1-UTF16 Value)` | сохранить (и опционально запустить) программу; `ProgramId` — индекс в списке программ робота, отдельного идентификатора в протоколе нет |
| 14 | StartProgramPacket | пустой | программатор: старт выбранной программы |
| 15 | StopProgramPacket | пустой | программатор: стоп выбранной программы |
| 16 | PongPacket | blit 8: `i8 SentAt` | ответ на `PingPacket` (keep-alive) |
| 17 | OpenClanClickPacket | пустой | открыть окно клана |
| 18 | OpenHelpClickPacket | пустой | открыть справку |
| 19 | OpenProgramListClickPacket | пустой | открыть список программ |
| 20 | OpenSettingsClickPacket | пустой | открыть настройки |
| 21 | DeselectItemPacket | пустой | снять выбор предмета |
| 22 | SelectItemPacket | blit 1: `u1 ItemType` | выбрать предмет (размещение/использование) |
| 23 | UseItemPacket | пустой | использовать выбранный предмет |
| 24 | ActionClientPacket | обёртка: `u2 X; u2 Y; u1 action code; action payload` | любое игровое действие; координаты клетки — из обёртки, подпакеты — см. §2 |
| 25 | RuntimeAssetRequestPacket | `tail: повтор RuntimeAssetEntryPacket (u1-ASCII Filename; u1-ASCII ETag)` | запрос недостающих/изменившихся файлов манифеста ассетов мира (до 32 файлов на запрос) |
| 26 | DropBoxClickPacket | пустой | подобрать ящик (Box) |
| 27 | OpenBuildingsClickPacket | пустой | открыть список зданий |
| 28 | OpenChatListPacket | пустой | открыть список чатов |
| 29 | ChatMessageClickPacket | `u1-ASCII Tag; i8 MessageId` | действие по сообщению чата (ответ/контекст) |
| 30 | ClientReadyPacket | пустой | «мир показан: ассеты, позиция, террейн, UI готовы»; до него робот скрыт/неуязвим на сервере |
| 31 | ReservedRootClientPacket31 | пустой | заглушка: слот закреплён за `OpenUpClickPacket`, который влетает на её место отдельной правкой (код остаётся за ним). Никто не отправляет; полученный кадр игнорируется |
| 32 | ClientUpdateStatePacket | `u2 Version; u1 ClientUpdatePhase; u1 ProgressPercent (0–100); u1 ClientUpdateFailure` | отчёт о ходе самообновления до `Version`; `ProgressPercent` имеет смысл только для `Downloading`. Шлётся только серверу, который в этом соединении прислал `ClientUpdateInfoPacket` (иначе старый сервер отвергнет неизвестный код); при смене стадии и не чаще раза в 2 с |

## 2. Action-подпакеты (внутри кода 24, таблица `ActionClientPacketCodeProvider`, 15)

Координаты приходят из обёртки `ActionClientPacket(X, Y, payload)`; у пустых
подпакетов `Size = 0`.

| Код | Пакет | Поля | Условие вызова |
|---:|---|---|---|
| 0 | BuildCyanPacket | пустой | построить голубой блок (клавиша V: военный/вар-блок) |
| 1 | BuildGrayPacket | пустой | построить серый блок (G: дорога) |
| 2 | BuildGreenPacket | пустой | построить зелёный блок (O: опора/квад) |
| 3 | BuildWhitePacket | пустой | построить белый блок (R) |
| 4 | BzPacket | пустой | копание/удар по клетке («бз») |
| 5 | GeoPacket | пустой | геологоразведка клетки |
| 6 | HealPacket | пустой | лечение |
| 7 | SuicidePacket | пустой | самоубийство (возврат на респаун) |
| 8 | ToggleAutoDigPacket | пустой | переключить автокопание |
| 9 | UnmappedKeyPacket | blit 4: `u1 Code; bool Control; bool Alt; bool Shift` | нажатие клавиши без клиентского действия (диагностика/серверные горячие клавиши) |
| 10 | ClickCellPacket | blit 4: `u2 X; u2 Y` | клик по клетке мира |
| 11 | MovePacket | blit 4: `u2 X; u2 Y` | шаг: **абсолютные координаты цели** (намерение передаётся результатом; сервер обязан проверять смежность/проходимость/кулдаун) |
| 12 | RotatePacket | blit 1: `u1 Direction` (Down/Left/Up/Right) | поворот на месте |
| 13 | ToggleFriendlyFirePacket | пустой | переключить дружественный огонь клана |
| 14 | ResetAuthPacket | пустой | сброс сохранённой аутентификации (забыть токен) |

## 3. Корневые серверные пакеты (S→C, таблица `RootServerPacketCodeProvider`, 51)

| Код | Пакет | Поля | Условие вызова |
|---:|---|---|---|
| 0 | OutdatedClientPacket | `u2 NewVersionCode; u1-UTF16 Name; u2-UTF16 Description; u2-ASCII UpdateURL; tail-ASCII CLIArgs` | версия клиента ниже серверного минимума; клиент показывает причину и открывает `UpdateURL`, затем разрыв |
| 1 | TeleportPacket | blit 4: `u2 X; u2 Y` | принудительное перемещение робота (телепорт/коррекция позиции) |
| 2 | OpenWindowPacket | `u1-ASCII WindowTag; u2 Width; u2 Height; u1 Theme (WindowTheme: SciFi/Kern); u1 component code; component payload` | открытие/перерисовка серверного окна; на каждую отрисовку — новый `WindowTag` (устаревшие клики отбрасываются); см. [SERVER_UI_PROTOCOL.md](SERVER_UI_PROTOCOL.md) |
| 3 | CloseWindowPacket | пустой | закрыть текущее окно |
| 4 | LzmaPacket | `i4 uncompressedSize; LZMA-поток [u2 inner code][inner payload]` | сжатая обёртка крупного серверного пакета |
| 5 | DisconnectPacket | `tail-UTF16 Reason` | сервер разрывает соединение с причиной |
| 6 | ReconnectPacket | `tail-UTF16 Reason` | сигнал resume; механизма возобновления сессии в протоколе нет |
| 7 | BasketPacket | `u4 Capacity; tail i8[] Contents` | груз: ёмкость + содержимое (кристаллы по цветам) |
| 8 | CurrencyPacket | blit 16: `i8 Money; i8 Creds` | балансы валют |
| 9 | GeologyPacket | `i4 Current; i4 Max; u1 CellType; tail-UTF16 Text` | результат геологии клетки |
| 10 | HealthPacket | blit 8: `i4 Current; i4 Max` | здоровье |
| 11 | HideClanPacket | пустой | выйти из клана / скрыть клановую принадлежность |
| 12 | LevelPacket | blit 8: `i8 Level` | уровень игрока |
| 13 | OnlinePacket | blit 8: `u4 Players; u4 Programmator` | счётчики онлайна |
| 14 | PlayerInfoPacket | `u4 PlayerId; u4 BotId; tail-UTF16 Nickname` | метаданные игрока (привязка BotId ↔ PlayerId ↔ ник) |
| 15 | ShowClanPacket | blit 2: `u2 ClanId` | вступление в клан / отображение клана |
| 16 | DeselectItemPacket | пустой | сбросить выбор предмета на клиенте |
| 17 | InventoryPacket | `tail: повтор (u1 ItemType; i8 delta)` | инвентарь: дельты по типам предметов; снимок авторитетен, если записей ≥ числа известных типов (полный enum `ItemType`) — клиент пересобирает инвентарь только из присутствующих типов, отсутствующие выпадают |
| 18 | SelectItemPacket | `u1 ItemType; u1-UTF16 Name; u2-UTF16 Description; u1 Distance; u1 AnchorX; u1 AnchorY; u1 RadiusHalfCells` | данные выбранного предмета: имя, описание и точные данные превью. Все поля безусловны. Distance — целевая клетка (`игрок + направление × Distance`): у ставящихся предметов это якорная клетка футпринта, у предметов без футпринта (бомбы) — клетка применения; у расходников 0. AnchorX/AnchorY — якорь сетки внутри футпринта (без сетки — нули). RadiusHalfCells — радиус зоны в полуклетках (зона — круг RadiusHalfCells/2 с центром в целевой клетке; граница перебора выводится из радиуса), 0 = боевого применения нет. Клиент строит превью из канваса арта и якоря (legacy-габариты DX×DY, флаг Rotating, битмаска клеток и отдельная дистанция центра эффекта с провода убраны) |
| 19 | MissionArrowPacket | blit 4: `u2 X; u2 Y` | стрелка задания на карте |
| 20 | MissionProgressPacket | blit 16: `i8 Current; i8 Max` | прогресс задания |
| 21 | AutoMineStatePacket | blit 1: `bool Enabled` | состояние автокопания |
| 22 | OpenURLPacket | `tail-ASCII URL` | открыть ссылку в браузере (после клиентского подтверждения) |
| 23 | PingPacket | blit 12: `i8 SentAt; i4 PreviousPing` | keep-alive; клиент отвечает `PongPacket` |
| 24 | MaxDepthPacket | blit 2: `u2 Depth` | максимальная безопасная глубина |
| 25 | AddStatusLinePacket | `u1 BlinkRate; i4 ARGB Color; u1-ASCII Tag; tail: повтор u1-UTF16 Text` | строка статуса (диагностическая линия HUD) |
| 26 | ClearStatusLinePacket | `tail-ASCII Tag` | убрать строку статуса по тегу |
| 27 | ClearStatusPacket | пустой | убрать все строки статуса |
| 28 | SkillProgressPacket | blit 17: `i1 SkillType; i8 Current; i8 Max` | прогресс навыка (SkillType знаковый) |
| 29 | MissionInitPacket | `u2-ASCII ImageURI; u2 Width; u2 Height; u1-UTF16 Title; tail-UTF16 Description` | инициализация задания |
| 30 | LocalChatMessagePacket | `u4 BotId; u2 FallbackX; u2 FallbackY; tail-UTF16 Text` | локальный чат: привязка к роботу (или фолбэк-координатам) |
| 31 | ModalWindowPacket | `u1-UTF16 Title; u2-UTF16 Description; u1-UTF16 ButtonText; tail-ASCII IconURI` | модальное окно (диалог) вне оконного стека |
| 32 | WorldInitPacket | `u1-ASCII CodeName; u1-UTF16 DisplayName; u2 Width; u2 Height; u1 + tile groups (u1-prefixed byte[]); u2 + N × AssetsDefinitionPacket; u2 + N × CellConfigurationPacket (blit 15); u2 + N × CellDecalEntry` | инициализация мира: имена, размеры, группы тайлов, **манифест ассетов**, конфиги клеток, декали |
| 33 | ClientConfigPacket | `u1 + N × StringPairPacket (клавиши); tail: повтор u1-ASCII UnrenderedTextures` | серверная конфигурация клиента: привязки клавиш, текстуры без рендера |
| 34 | BreakpointHitPacket | `tail i4[] CallStack` | отладчик программатора: останов по точке |
| 35 | RuntimeAssetPacket | `u1-ASCII Filename; u1-ASCII ETag; i4-prefixed byte[] Contents` | ответ на `RuntimeAssetRequestPacket`: содержимое одного файла (ETag = MD5) |
| 36 | HBPacket | `u2 count; per event: u1 event code + payload` | RT-кадр-хаб: пачка событий мира (см. §4) |
| 37 | RobotInfoPacket | `u2 BotId; i4 PlayerId; u1 ClanId; u1-ASCII Skin; u1-ASCII Tail; u1-UTF16 Name` | метаданные робота (внешность, ник, клан) |
| 38 | LZ4Packet | `i4 uncompressedSize; LZ4-поток [u2 inner code][inner payload]` | сжатая обёртка (быстрее, чем LZMA) |
| 39 | UpdateProgramPacket | `i4 ProgramId; u1-UTF16 DisplayName; u2-prefixed i4[] Breakpoints; tail: повтор (u1 ProgAction; u1-UTF16 Label; u1-UTF16 Value)` | содержимое программы (открытие/обновление в программаторе) |
| 40 | ProgramMemoryPacket | `u1-prefixed i4[] RequestedVariables; tail i4[] RequestedArraySlice` | ответ на `QueryProgramMemoryPacket` |
| 41 | ProgramStatePacket | blit 2: `u1 ProgramState (Stopped/Running/Paused/Failed); bool IsMovementAllowed` | состояние программы робота |
| 42 | OpenProgrammatorPacket | пустой | открыть программатор |
| 43 | AuthTokenPacket | `tail-ASCII Token` (без префикса длины — ровно остаток кадра) | выдача/подтверждение токена сессии (клиент сохраняет для следующего входа) |
| 44 | ChatMutePacket | `i8 Timestamp; i8 EndsAt; u1-UTF16 Reason; i4 ModeratorId; u1-UTF16 ModeratorName` | игрок замучен в чате |
| 45 | ChatMessageListPacket | `u1-ASCII Tag; u1 count + N × ChatMessagePacket` | список сообщений канала (история/новые) |
| 46 | ChatListPacket | `tail: повтор (u1-ASCII Tag; u1-UTF16 Name; ChatMessagePacket last)` | список чатов с последним сообщением |
| 47 | MovementSpeedPacket | `tail: повтор (u1 CellType; u2 cooldown)` | кулдаун шага по типу клетки (дорога быстрее) |
| 48 | LoadingTipPacket | `u1-UTF16 Tip` (пустой = совета нет) | совет на экране загрузки/входа |
| 49 | FriendlyFireStatePacket | blit 1: `bool Enabled` | состояние дружественного огня |
| 50 | ClientUpdateInfoPacket | `u2 LatestVersion; u2 MinVersion; u2-ASCII BaseUrl` | релиз клиента новее работающего: после `ClientHelloPacket`, если версия клиента ниже актуальной, и всем онлайн в момент публикации. Отправляется только клиентам с самообновлением — старый клиент отвергнет неизвестный код. Клиент ниже `MinVersion` обновляется обязательно, между ним и `LatestVersion` — в фоне, не мешая игре. `BaseUrl` — каталог релиза с завершающим «/»: клиент добавляет идентификатор платформы и имя манифеста (§8); пусто — релиз не раздаётся, клиент только сообщает об обновлении. Ниже минимума пакет предшествует `DisconnectPacket` |

### Вложенные структуры (не зарегистрированы в код-таблицах)

| Тип | Поля | Где используется |
|---|---|---|
| `StringPairPacket` | `u1-ASCII Key; u2-UTF16 Value` | контексты кликов, параметры эффектов, attached-свойства |
| `ChatMessagePacket` | `i8 Id; i8 Timestamp; i4 PlayerId; u1 ClanId; i4 NicknameColor ARGB; u1-UTF16 PlayerName; i4 MessageColor ARGB; u1-UTF16 Message` | элементы `ChatMessageListPacket`/`ChatListPacket` |
| `AssetsDefinitionPacket` | `u1-ASCII Filename; u1-ASCII ETag; u4 SizeBytes` | манифест ассетов в `WorldInitPacket` |
| `CellConfigurationPacket` | blit 15: `u1 Properties (Passable1/Breakable2/DropsShadow4/ReceivesShadow8/Blending16/Glowing32); u1 RenderLayer; u1 OutlineKind; u1 ReliefGroup; u1 AnimationType; u1 AnimationPalette; f4 FrameAnimationSpeed; i4 MapColor; u1 TextureAnchorKind` | конфиг клетки; `MapColor` — серверная заглушка, реальная палитра карты живёт у клиента; 256 записей на мир |
| `CellDecalEntry` | `u1-ASCII TextureName; u2 count + byte[] cells` | декали по клеткам в `WorldInitPacket` |
| `RuntimeAssetEntryPacket` | `u1-ASCII Filename; u1-ASCII ETag` | элементы `RuntimeAssetRequestPacket` |

## 4. RT-события (внутри `HBPacket`, код 36, таблица `HBPacketCodeProvider`, 6)

`HBPacket` несёт пачку: `u2 count`, затем повтор `(u1 event code; payload)`.

| Код | Событие | Поля | Условие вызова |
|---:|---|---|---|
| 0 | MapRegionPacket | `u2 X; u2 Y; u1 WidthMinusOne; u1 HeightMinusOne; затем (W+1)·(H+1) × u1 CellType` | область карты: `Width`/`Height` на проводе = размер−1 (u1 не вмещает 256); клиент индексирует payload как `row·DX + column`, длина payload ровно DX·DY. Целые регионы при входе/смене чанка/респауне/телепорте + точечные апдейты клеток (1×1) |
| 1 | BuildingPacket | blit 8: `u2 X; u2 Y; u2 BuildingType; u1 Variant; u1 LinkedClan` | постройка на клетке (здание/пак) |
| 2 | RobotPositionPacket | blit 7: `u2 BotId; u2 X; u2 Y; u1 Rotation` | позиция робота: на каждый шаг + периодический бродкаст; служит подтверждением движения (по `BotId`, не по шагу) |
| 3 | AudioPacket | `u1 AudioEventType; u2 TargetBotId; u2 X; u2 Y; u1 + N × StringPairPacket` | звуковое событие (канал независим от визуального); параметры — расширение (например `bombType`) |
| 4 | VisualPacket | `u1 VisualEffect; u2 TargetBotId; u2 X; u2 Y; u1 + N × StringPairPacket` | визуальное событие; `TargetBotId` привязывает эффект к роботу |
| 5 | RemoveBuildingPacket | blit 4: `u2 X; u2 Y` | удаление постройки |

## 5. Компоненты серверных окон (таблица `GUIComponentPacketCodeProvider`, 13)

Спецификация дерева, стилей, входов и кликов — [SERVER_UI_PROTOCOL.md](SERVER_UI_PROTOCOL.md).

| Код | Компонент | Роль |
|---:|---|---|
| 0 | TextPacket | текст (rich-теги в строке) |
| 1 | ImagePacket | картинка по URI (размер u1×u1) |
| 2 | ScrollViewerPacket | контейнер прокрутки |
| 3 | DockPanelPacket | потоковый контейнер (колонка/ряд) |
| 4 | GridPacket | сетка (веса колонок/строк `byte[]`) |
| 5 | IntDropdownPacket | выпадающий список (int) |
| 6 | StringDropdownPacket | выпадающий список (строки) |
| 7 | SelectablePacket | чекбокс |
| 8 | TextBoxPacket | текстовое поле (regex, пароль) |
| 9 | SliderPacket | ползунок (float, шаг, ручка-Image) |
| 10 | PanelPacket | плашка-фон |
| 11 | LinePacket | линия (Horizontal/Diagonal/Vertical/ReverseDiagonal) |
| 12 | CanvasPacket | абсолютное позиционирование детей |

## 6. Перечисления домена (`MinesServer.Data`)

| Перечисление | Ширина | Состав |
|---|---|---|
| `VisualEffect` | u1, 20 значений | Bz, Death, BombTick, Boom, Dizz, EMI, TpIn, TpOut, NoHp, NoHpSmall, Smoke, Volcano, C190, Crystal, Pull, Push, Heal, Hurt, GunShot, PlaceDeny |
| `AudioEventType` | u1, 18 значений | Bz, Death, BombTick, Boom, Destroy, Dizz, EMI, Geology, Geopack, TpIn, TpOut, Volcano, C190, Heal, Hurt, GunShot, Music, Alarm |
| `ItemType` | u1 | 64 именованных `0–50` + `200–212` (`Jobs=200…`); `None=255` — sentinel; свободные слоты `51–199`, `213–254`. Бомбы — PlasmBomb/ProtonBomb/RazBomb; пак-здания — Teleport, Resp, Up, Market, Gun, Gate, Storage, Crafter, … |

Значения перечислений — часть провода: не переупорядочивать и не
переиспользовать. Для `ItemType` это критично вдвойне: сервер хранит
инвентарь, ордера, казну и награды миссий байтами этих значений, поэтому
сдвиг или переиспользование слота молча меняет смысл сохранённых записей
(подробнее — §7 `DB_SCHEMA.md` сервера). Защита от сдвига — тест
`ItemType_ValuesMatchMasterData` (`MinesServer.Tests/Networking/`
сервера; своей копии в репе протокола нет).
| `CellType` | u1 | ~100 значений с пропусками: `0` Unloaded (тёмнота), `2` WorldEdge, `29` BuildingRoad, `32` Empty, пески/камни/породы/кристаллы 50–122 (`GRock=122`) |
| `SkillType` | i1 (знаковое) | ~60 навыков + `Unknown=-1` |
| `Direction` | u1 | Down, Left, Up, Right |
| `WindowTheme` | u1 | SciFi (по умолчанию), Kern |
| `ProgramState` | u1 | Stopped, Running, Paused, Failed |
| `ProgAction` | u1 | ~190 опкодов ВМ программатора (движение/копание/условия/математика переменных/Goto/Call/Return, использование предметов UseBoom/UseRaz/UseGeopack/…) |
| `BuildingType` | u2 | ASCII-коды символов: `None=' '`, `Teleport='T'`, `Resp='R'`, `Gun='G'`, `Market='M'`, … |
| `CellAnimationType` | u1 | None … Prismatic, Legacy*, CrustLife |
| `LineDirection` | u1 | Horizontal, Diagonal, Vertical, ReverseDiagonal |
| `ClientUpdatePhase` | u1 | Idle, Downloading, Ready, Applying, Failed |
| `ClientUpdateFailure` | u1 | None, ManifestUnavailable, ManifestRejected, FileCorrupted, NotWritable, ApplyFailed, RelaunchFailed |

## 7. Пустые пакеты

35 типов с `Size => 0`: 5 серверных корневых, 11 клиентских action-подпакетов
(координаты в обёртке) и 19 клиентских корневых (включая заглушку кода 31). Нулевая длина payload — часть
wire-контракта: размер задаётся явно как 0 и не зависит от физического размера
структуры в рантайме. Пустой payload сам по себе не означает no-op: семантику
определяет обработчик (например, `Delete`/`Rename` программатора адресуют
**выбранную** программу; до выбора клиент не даёт с ней работать).

## 8. Манифест релиза клиента

Самообновление переносит файлы по HTTP, а не по игровому соединению; формат
описан здесь, потому что его пишут и читают три независимые стороны: инструмент
упаковки, сервер при импорте релиза и клиент. Реализация одна —
`MinesServer.Data.ClientReleaseManifestCodec`.

Каталог релиза на сервере (`ClientUpdateInfoPacket.BaseUrl` + идентификатор
платформы, например `win-x64`):

| Файл | Содержимое |
|---|---|
| `manifest.json` | UTF-8 JSON манифеста |
| `manifest.sig` | подпись: RSA SHA-256 (PKCS#1 v1.5) поверх **точных байтов** `manifest.json` |
| `files/<путь>` | файл сборки; путь — из манифеста, разделители «/» |

`manifest.json` (имена свойств — часть формата):

```json
{
  "format": 1,
  "version": 9,
  "platform": "win-x64",
  "build": "9.0.0",
  "notes": "Что нового",
  "totalSize": 1,
  "files": [
    { "path": "Kern.exe", "size": 1, "sha256": "<64 hex, нижний регистр>" }
  ]
}
```

- `format` — единственный существующий формат; другое значение отвергается.
- `version` — номер версии релиза, `1..65535`; сравнивается с `ClientVersion`
  из `ClientHelloPacket`. `platform` — `[a-z][a-z0-9]*(-[a-z0-9]+)*`, до 32
  символов. `build` — до 64 символов, `notes` — до 16384.
- `files` — от 1 до 4096 записей с уникальными (без учёта регистра)
  относительными путями до 200 символов. Путь не может быть абсолютным,
  содержать «..», потоки NTFS (`:`), устройства Windows (`CON`, `COM1`…) и
  символы `<>\"|?*`. `totalSize` обязан равняться сумме `size`.
- Подпись отделена, канонической формы нет: получатель **сначала** проверяет
  подпись над сырыми байтами документа и только потом разбирает JSON.
  Публичный ключ — `RSAParameters` (`Modulus`, `Exponent`, base64) в JSON;
  клиент хранит его в коде, сервер — в конфигурации.
