# Wire Type Painter

Версия **0.6.3**. Grasshopper 1 (Rhino 8) и Grasshopper 2 (Rhino 9): цвет штатных проводов по типу данных и текстовые теги. История версий — `CHANGELOG.md`.

Форма провода — стили [WiresRenderer](https://github.com/Ted-Jin-Lab/WiresRenderer) (по умолчанию Electric). Item / list / tree, Faint и Hidden остаются как в Grasshopper. Цвет и теги задаёт плагин.

## Управление

На самой ноде:

- **On** — включить окраску. Выключенный флажок и выключенная нода оставляют штатные провода
- **Reset** — форма, толщина, прозрачность и теги по умолчанию
- **Tags** — подписи типа на проводе
- **Wire** — стиль и толщина
- **Shape** — ползунки выбранного стиля
- **Opacity** — непрозрачность цвета типа
- **Tag** — размер подписи

Необязательный вход **P** — палитра по порядку типов.

## Сборка

```powershell
dotnet build WireTypePainter.csproj -c Release
```

Номер задаётся один раз в `WireTypePainter.csproj` (`Version`). Сборка Grasshopper 1 пишет `bin\WireTypePainter.gha` и `bin\WireTypePainter-0.6.3.gha`. Сборка Grasshopper 2 — `GH2\WireTypePainter.GH2.csproj`, файлы `bin\WireTypePainter.rhp` и `bin\WireTypePainter-0.6.2.rhp`.
