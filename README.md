# Pip & Hop — Unity

Порт нативной Android-версии 1.7 (Java, Canvas) на Unity для выпуска в Google Play и App Store из одного проекта.

## Как открыть

1. Установите **Unity 6 (6000.0 LTS или новее)** через Unity Hub с модулями *Android Build Support* (вместе с OpenJDK и SDK/NDK) и *iOS Build Support*.
2. Откройте корень репозитория как проект. Если Hub предложит другую версию редактора 6000.x, соглашайтесь.
3. При первом открытии скрипт `PipHopSetup` сам создаст пустую сцену `Assets/Scenes/Main.unity` и выставит настройки игрока (идентификаторы, портрет, IL2CPP, значок). Повторить можно через меню **PipHop > Setup > Apply Project Settings**.
4. В окне Game выберите портретное разрешение (например 1080×1920) и нажмите Play.
5. После первого открытия закоммитьте появившиеся файлы `*.meta`, `Assets/Scenes/`, `ProjectSettings/` и `Packages/packages-lock.json`. Их создаёт только сам редактор.

Сцен и префабов, собранных вручную, в проекте нет. Игра строит камеру, интерфейс и всё остальное из кода при запуске (`Assets/Scripts/Game/Boot.cs`), поэтому её одинаково легко собрать в редакторе и из командной строки.

## Что перенесено

- Игровая логика 1:1: физика 120 Гц, генератор трасс, 13 миров и золотой сад, смена мира каждые 29 ворот, столкновения по общей геометрии препятствий.
- Погода и частицы, движение крон, облегчённый режим и уменьшение движения.
- Магазин: 42 предмета в пяти категориях, пять комплектов со скидкой 20 %, платные наборы, пакеты листьев, «Без рекламы».
- Кошелёк `wallet-v1.json` в том же формате и с атомарной записью. На Android файл лежит в той же папке, что и у нативной версии, поэтому обновление поверх 1.7 сохраняет прогресс и покупки.
- 12 языков, звуки, вибрация, экран настроек.
- Реклама (rewarded и interstitial по правилу «5 попыток и 120 секунд») и покупки через заменяемые сервисы.

## Режим QA и настоящие SDK

Файл `Assets/Resources/Config/piphop-config.json`:

| Поле | Значение |
|---|---|
| `qaMode` | `true` — покупки и реклама имитируются диалогами, сеть не используется. Для магазинов нужно `false`. |
| `testAds` | `true` — тестовые блоки Google вместо боевых. |
| `privacyUrl` | Адрес политики конфиденциальности (https). |
| `admob.*` | Идентификаторы рекламных блоков для Android и iOS. |

Адаптеры настоящих SDK лежат в `Assets/Scripts/Services/` и выключены, пока пакеты не установлены:

- **Unity IAP**: установите пакет In-App Purchasing, затем **PipHop > Release > Enable Unity IAP**.
- **AdMob и UMP**: импортируйте Google Mobile Ads Unity Plugin, затем **PipHop > Release > Enable AdMob**.

## Сборка

Меню **PipHop > Build**: QA APK, Release Bundle (.aab), проект Xcode. Релизная сборка сначала проверяет готовность и выводит список того, чего не хватает. То же из командной строки:

```
Unity -batchmode -quit -projectPath . -buildTarget Android -executeMethod PipHop.EditorTools.PipHopBuild.AndroidReleaseBundle
Unity -batchmode -quit -projectPath . -buildTarget iOS -executeMethod PipHop.EditorTools.PipHopBuild.IosRelease
```

Подпись Android берётся из переменных окружения `PIPHOP_KEYSTORE`, `PIPHOP_KEYSTORE_PASS`, `PIPHOP_KEY_ALIAS`, `PIPHOP_KEY_PASS` либо из Player > Publishing Settings. Ключи и пароли в репозиторий не кладутся.

Полный порядок выпуска описан в [docs/RELEASE_CHECKLIST_RU.md](docs/RELEASE_CHECKLIST_RU.md).

## Структура

| Путь | Что там |
|---|---|
| `Assets/Scripts/Core` | Логика без зависимостей от Unity: движок, геометрия, погода, каталог, кошелёк, переводы. |
| `Assets/Scripts/Game` | Отрисовка и экраны на uGUI, собранные кодом. |
| `Assets/Scripts/Services` | Реклама и покупки: имитация, заглушки и адаптеры AdMob / Unity IAP. |
| `Assets/Editor` | Импорт графики, настройки проекта, сборка. |
| `Assets/Resources` | Графика, звук, переводы, конфигурация. |
| `Tests/CoreTests` | Тесты ядра на .NET, сверка с данными нативной версии. |
| `tools/` | Генераторы: отрисовка процедурной графики в PNG и выгрузка эталонных трасс из Java. |

## Что проверено, а что нет

- `Tests/CoreTests` компилирует `Assets/Scripts/Core` обычным .NET и сверяет трассы, смену миров, погоду и покадровую симуляцию с данными, выгруженными из Java-движка 1.7. Запуск: `dotnet run --project Tests/CoreTests`, он же выполняется в GitHub Actions.
- Код в `Assets/Scripts/Game`, `Services` и `Editor` написан без запуска редактора Unity. **Первое открытие в Unity может показать ошибки компиляции и расхождения в вёрстке, их нужно будет поправить.**
- Адаптеры AdMob и Unity IAP не запускались ни разу. Их нужно проверить на тестовых покупках и тестовой рекламе до выпуска.
