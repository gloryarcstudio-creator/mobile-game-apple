# Pip & Hop: чек-лист выпуска в Google Play и App Store

Версия Unity-порта: **1.8.0**, Android `versionCode` **18000** (у нативной 1.7 был 17001). Значения лежат в `Assets/Editor/PipHopSetup.cs`.

## 0. Что нужно от владельца

| Нужно | Для чего |
|---|---|
| Компьютер с Unity 6 и модулями Android и iOS | Открыть проект и собрать |
| Mac с актуальным Xcode | Сборка и отправка iOS |
| Аккаунт Google Play Console и доступ к приложению `com.protekgames.piphop` | Загрузка AAB, товары |
| Upload keystore Google Play с паролями | Подпись AAB. Если игра уже опубликована, нужен тот же ключ загрузки |
| Аккаунт Apple Developer, Team ID | Подпись и App Store Connect |
| Bundle ID для iOS | Сейчас в проекте `com.protekgames.piphop`. Если в App Store игра уже есть под другим ID, его надо вписать в `PipHopSetup.cs` |
| AdMob: App ID и блоки rewarded и interstitial отдельно для Android и iOS | Реклама |
| Адрес политики конфиденциальности (https) | Обязателен в обоих магазинах и в игре |
| Номера уже выпущенных версий в обоих магазинах | Новая версия должна быть выше |

## 1. Первое открытие в Unity

- [ ] Открыть проект в Unity 6, дождаться импорта.
- [ ] Исправить ошибки компиляции, если они есть (код писался без редактора).
- [ ] Запустить в окне Game с портретным разрешением, пройти: меню, попытку, паузу, результат, магазин, настройки. Язык берётся из системы: проверить хотя бы русский, английский и один с длинными строками (немецкий).
- [ ] Сверить вид с Android 1.7 на паре экранов: узкий телефон, высокий телефон, планшет.
- [ ] Закоммитить `*.meta`, `Assets/Scenes/`, `ProjectSettings/`, `Packages/packages-lock.json`.

## 2. QA-сборка на устройствах

- [ ] **PipHop > Build > Android QA APK**, установить на телефон.
- [ ] **PipHop > Build > iOS Xcode Project (QA)**, собрать из Xcode на iPhone.
- [ ] Проверить звук, вибрацию, вырез экрана и безопасные области, сворачивание и возврат, отсутствие поворота в альбомную ориентацию.
- [ ] Проверить имитацию покупок и рекламы: успех, отмена, ожидание, награда.
- [ ] Android: установить релизную сборку поверх нативной 1.7 с той же подписью и убедиться, что листья, рекорд и покупки на месте.

## 3. Покупки

Шесть товаров, идентификаторы совпадают с нативной версией. Тексты на 12 языках лежат в `docs/store/purchase_catalog.json`.

| Product ID | Тип | Ориентир USD |
|---|---|---:|
| `applehop.noads` | Постоянный (non-consumable) | 4.99 |
| `applehop.winter` | Постоянный | 4.99 |
| `applehop.stars` | Постоянный | 4.99 |
| `applehop.leaves100` | Расходуемый (consumable) | 1.49 |
| `applehop.leaves550` | Расходуемый | 5.99 |
| `applehop.leaves1400` | Расходуемый | 11.99 |

- [ ] Google Play Console: товары существуют и активны (Monetize > Products > In-app products).
- [ ] App Store Connect: создать те же шесть In-App Purchases, заполнить локализации и снимок экрана для проверки, подписать Paid Apps Agreement, заполнить налоговые и банковские данные.
- [ ] Unity: установить пакет **In-App Purchasing**, привязать проект к Unity Cloud (Project Settings > Services), затем **PipHop > Release > Enable Unity IAP**.
- [ ] Проверить покупку, отмену, отложенный платёж и «Восстановить покупки» на тестовых аккаунтах (лицензионные тестировщики Google, Sandbox Apple).
- [ ] Убедиться, что повторная доставка расходуемого пакета не начисляет листья дважды.

## 4. Реклама

Баннеров нет. Interstitial показывается только между попытками, после пяти завершённых попыток и 120 секунд с прошлого ролика. Rewarded запускает игрок.

- [ ] AdMob: приложения для Android и iOS, по одному блоку rewarded и interstitial на каждую платформу.
- [ ] Импортировать Google Mobile Ads Unity Plugin, вписать App ID в Assets > Google Mobile Ads > Settings.
- [ ] **PipHop > Release > Enable AdMob**.
- [ ] Вписать блоки в `piphop-config.json`, сначала проверить с `"testAds": true`.
- [ ] AdMob > Privacy & messaging: настроить форму согласия (UMP) для ЕЭЗ и Великобритании, для iOS добавить сообщение ATT.
- [ ] iOS: в настройках плагина заполнить текст `NSUserTrackingUsageDescription` и убедиться, что добавлены SKAdNetwork ID.
- [ ] Проверить, что при незагруженной рекламе игра остаётся доступной.

## 5. Конфигурация релиза

- [ ] `piphop-config.json`: `"qaMode": false`, `"testAds": false`, `privacyUrl`, боевые блоки AdMob.
- [ ] Проверить версию и `versionCode` / build number в `PipHopSetup.cs`.
- [ ] **PipHop > Release > Check Release Readiness** не показывает замечаний.

## 6. Google Play

- [ ] Задать `PIPHOP_KEYSTORE`, `PIPHOP_KEYSTORE_PASS`, `PIPHOP_KEY_ALIAS`, `PIPHOP_KEY_PASS` или заполнить Player > Publishing Settings.
- [ ] **PipHop > Build > Android Release Bundle**. Файл появится в `Builds/Android/`.
- [ ] Загрузить AAB во внутреннее тестирование, проверить покупки и рекламу из установленной через Play сборки.
- [ ] Обновить в консоли: Data safety (рекламный идентификатор, покупки, данные SDK AdMob), «Содержит рекламу», возрастной рейтинг, целевую аудиторию, политику конфиденциальности.
- [ ] Проверить требование к целевому API: Unity должна собирать под актуальный уровень, который требует Google Play.
- [ ] Поэтапный выпуск в production.

## 7. App Store

- [ ] Задать `PIPHOP_APPLE_TEAM_ID` или Team ID в Player > iOS.
- [ ] **PipHop > Build > iOS Xcode Project (Release)**, открыть `Builds/iOS/Xcode` в Xcode.
- [ ] В Xcode проверить подпись и возможность In-App Purchase, затем Product > Archive и отправить в App Store Connect.
- [ ] TestFlight: проверить покупки в Sandbox, восстановление, рекламу, запрос ATT.
- [ ] App Store Connect: снимки экрана для iPhone, описание, App Privacy (данные AdMob, идентификатор устройства, покупки), возрастной рейтинг, политика конфиденциальности, экспортное соответствие по шифрованию.
- [ ] В заметках для проверки указать, где находится «Восстановить покупки».
- [ ] Отправить на проверку.

## 8. Чего в проекте нет

- Серверной проверки чеков и облачного сохранения. Кошелёк локальный: удаление приложения стирает листья и купленные за листья предметы. Постоянные покупки возвращаются через восстановление.
- Переноса кошелька между Android и iOS.
- Версии для iPad: в настройках выбран только iPhone.
