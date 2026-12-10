# Протокол серверных окон

Серверные окна — авторитетный UI: сервер строит дерево компонентов, клиент
рендерит его и возвращает клики. Клиент не содержит собственной логики окон:
состав, стили и значения по умолчанию приходят в пакетах.

## 1. Жизненный цикл окна

| Пакет | Роль |
|---|---|
| `OpenWindowPacket(WindowTag, Width, Height, Theme, root-компонент)` | открытие или **перерисовка** окна: `WindowTag` — `w{seq}`, монотонная последовательность; каждая отрисовка несёт новый тег, клик по предыдущей отрисовке устарел |
| `CloseWindowPacket` (пустой) | закрыть текущее окно |
| `ModalWindowPacket(Title, Description, ButtonText, IconURI)` | модальный диалог вне оконного стека |

- `WindowTheme`: `SciFi` (по умолчанию) или `Kern` — выбор скина на клиенте
  (`PacketWindowV2`/`PacketWindowKern` USS).
- Открытие нового окна закрывает все предыдущие (окна взаимоисключающие);
  позиция скролла запоминается по тегу.
- Скрытый элемент 4×4 у рамки с attached-свойством `ServerWindow.Action="close"`
  обрабатывает клик крестика/ESC через тот же конвейер кликов.
- Виртуальные теги (`daily_bonus`, `donate`): HUD шлёт `ElementClickPacket` с
  этим тегом **без** открытого окна — сервер разруливает по реестру тегов.

## 2. Общий заголовок компонента

Каждый компонент начинается с:

1. `bool Style.HasValue` + при `true` — `GUIStylePacket`;
2. `u1-ASCII OnClickContext` (пусто = некликабельный);
3. `u1 AttachedProperties count + N × StringPairPacket`.

`GUIStylePacket` (применяется клиентом инлайн, перекрывая его stylesheet):

| Поле | Тип |
|---|---|
| Background | `i4 ARGB` |
| Border | `i4 ARGB` |
| BorderWidth | `u1` |
| Margin | blit 4: `u1 Top, Left, Bottom, Right` |
| Padding | blit 4: `u1 Top, Left, Bottom, Right` |

Инлайн-стиль перекрывает stylesheet клиента: если раскладка зависит от
`Margin`/`Padding`, сервер задаёт их явно.

## 3. Attached-свойства (ключи — строки в `StringPairPacket`)

| Ключ | Значение | Действие на клиенте |
|---|---|---|
| `Canvas.X` / `Canvas.Y` / `Canvas.Width` / `Canvas.Height` | числа | абсолютное позиционирование/размер ребёнка (элемент получает `position:absolute`, класс `abs`) |
| `Element.Width` / `Element.Height` | числа | размер без позиционирования |
| `DockPanel.Dock` | `Left`/`Top`/`Right`/`Bottom` | докинг в `DockPanelPacket` |
| `Grid.Row` / `Grid.Column` / `Grid.RowSpan` / `Grid.ColumnSpan` | числа | позиция в `GridPacket` |
| `ServerWindow.Action` | `"close"` | элемент = кнопка закрытия окна |
| `Button.Shape` | `"notched"` (`ButtonShapeValues.Notched`) | клиент рисует силуэт кнопки с срезанным верхне-правым углом; заливка/рамка — из `Style`; hover/active перекрывают заливку |
| `Text.Font` | `Display` (Exo 2), `Mono` (JetBrains Mono) | гарнитура; без свойства — базовый шрифт. `<font>` rich-тегом не передаётся — парсер его не поддерживает |

Расширение — через новые пары в attached-массиве, без изменения wire-формата.

## 4. Компоненты

Листовые (после заголовка — только свои поля):

| Компонент | Поля |
|---|---|
| `TextPacket` | `u2-UTF16 Text` (rich-теги в строке); текст с непустым `OnClickContext` = кликабельный (кнопка протокола) |
| `ImagePacket` | `u2-ASCII URI; u1 Width; u1 Height` (URI от корня ассетов клиента: `Visual/Items/…`, `Visual/UI/…`; пропорции не искажаются — `flex-shrink: 0`) |
| `PanelPacket` | только заголовок (плашка-фон) |
| `LinePacket` | `u1 LineDirection` (Horizontal/Diagonal/Vertical/ReverseDiagonal) |

Входы (после заголовка: `u1-ASCII Name; bool IsEnabled`; имя — ключ значения в клике):

| Компонент | Поля |
|---|---|
| `TextBoxPacket` | `u2-UTF16 DefaultValue; u1-UTF16 Regex; u2-UTF16 Placeholder; bool IsPassword` |
| `SliderPacket` | `f4 DefaultValue; f4 MinValue; f4 MaxValue; f4 Step; ImagePacket Knob` (сервер шлёт размеры ручки явно) |
| `SelectablePacket` | `bool DefaultValue; ImagePacket Checked; ImagePacket Unchecked` |
| `IntDropdownPacket` | `i4 DefaultValue; u1-prefixed i4[] Values` |
| `StringDropdownPacket` | `u1-UTF16 DefaultValue; u1 count + u1-UTF16 values` |

Контейнеры (после заголовка: `u2 Children count; N × (u1 component code; payload)`):

| Компонент | Поля |
|---|---|
| `ScrollViewerPacket` | `u1-ASCII Name; u1 HorizontalScrollBar; u1 VerticalScrollBar` (Auto/Visible/Hidden) |
| `DockPanelPacket` | только дети: без dock — колонка, с `DockPanel.Dock` — ряд |
| `GridPacket` | `u1-prefixed byte[] Columns; u1-prefixed byte[] Rows` — **веса** (0 = auto) |
| `CanvasPacket` | дети позиционируются через `Canvas.*` |

## 5. Клики: возврат событий на сервер

Кликабельное множество — элементы с непустым `OnClickContext`. Клиент
нумерует их **pre-order** обходом дерева и шлёт:

```
ElementClickPacket(WindowTag, ElementIndex, [StringPairPacket…])
```

- `WindowTag` должен совпадать с последней отрисовкой — устаревший клик сервер
  отбрасывает; повторный клик по тому же элементу до перерисовки не исполняет
  действие дважды (анти-даблклик).
- `ElementIndex` — pre-order индекс; сервер обязан проверять границы.
- `OnClickContext` — путь `…/…` с сегментами `.`, `..` и индексами детей:
  адресует контейнер, чьи именованные входы уходят в клик. Клиент стартует
  с самого кликнутого элемента; неразрешимый контекст — клик не отправляется.
- Значения входов приходят **строками**: `TextBox`/`StringDropdown` — строка,
  `IntDropdown` — число строкой, `Slider` — float в инвариантной культуре,
  `Selectable` — `"True"`/`"False"`. Сервер валидирует: лишний/дублирующий
  ключ = отказ, отсутствующий = `DefaultValue`, каждый вход — своим
  валидатором (regex, диапазон слайдера, членство в списке dropdown).
- После каждого клика сервер **перерисовывает окно** (новый
  `OpenWindowPacket` с новым тегом) — в том числе после исключения в
  обработчике: клик = «мутация + перерисовка» одной операцией.

## 6. Rich-текст

Поддерживаются: `<align>`, `<size=Npx>`, `<color=#RRGGBB>`, `<b>`, `<u>`.
**Не поддерживаются**: `<font>` (гарнитура — только `Text.Font`),
`<font-weight>` (заменять `<b>`), `<line-height>`, `<cspace>`, `<nobr>` —
их не отправлять.

## 7. Живые значения: шаблоны-биндинги

Клиент пересчитывает тексты сам, без перерисовки (SmartFormat + NCalc):

- Источники — входы с непустым `Name`; цели — каждый `Label`, чей исходный
  текст содержит `{…}`.
- `{имя}` — текущее значение входа; `{:calc(ФОРМАТ):ВЫРАЖЕНИЕ}` — NCalc-выражение
  (арифметика, сравнения, `if/in/min/max/abs/round/floor/ceil/pow/sqrt/…`),
  `ФОРМАТ` — .NET-формат результата (`0`, `0.00`, `N0`).
- Культура выражений — инвариантная (`.` — разделитель дроби); `/` над двумя
  целыми — целочисленное деление; строковые значения конвертируются в числа.
- Ошибка вычисления → шаблон выводится как есть.
- Константы (цены, лимиты) сервер вшивает в строку при сборке окна; шаблоны —
  только для значений, живущих при движении входа. Имена входов уникальны в окне
  и совпадают с `{шаблонами}` и адресацией `OnClickContext`.

## 8. Дисциплина расширения

- Новое per-component-данные — сначала `StringPairPacket`-параметры и
  attached-свойства; новые поля протокола — только при доказанной
  невозможности выразить существующими средствами и по согласованию.
- Новое окно — композиция существующих компонентов; новый тип входа обязан
  поддержать обе стороны (клиентский сборщик значений + серверный валидатор).
- Стили текстов/цветов — через `GUIStylePacket` и rich-теги; серверные
  константы палитры — часть скинов клиента (Kern: кость `#d8d5ee`, сигнал
  `#ff5a1f`, на сигнале `#160602` и т.д.), протоколу безразличны.
