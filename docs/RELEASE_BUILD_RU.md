# Pip & Hop: сборка для подачи в Google Play

Сборку делает GitHub Actions. Паролей и ключей в репозитории нет: репозиторий открытый, всё секретное лежит в секретах репозитория (Settings → Secrets and variables → Actions).

## Что уже сделано в проекте

| Что | Где |
|---|---|
| Покупки: Unity IAP 5 (Google Play Billing 7+, StoreKit 2) | `Assets/Scripts/Services/UnityIapStore.cs` |
| Реклама: AdMob, rewarded и interstitial, окно согласия UMP, адаптер Unity Ads для bidding | `Assets/Scripts/Services/AdMobAds.cs` |
| Id приложения | `com.protekgames.piphop` (Android и iOS), `Assets/Editor/PipHopSetup.cs` |
| Версия | 1.8.0, код сборки 18001 (можно задать другой при запуске сборки) |
| Политика конфиденциальности | `https://protekgames.com/privacy/#pip-hop` в `piphop-config.json` |
| Диагностика | Настройки → строка с версией: состояние согласия, рекламы и магазина, текст копируется в буфер |

## Три вида сборки

| Сборка | Для чего | Где взять |
|---|---|---|
| QA APK | Проверка игры без магазина: покупки и реклама имитируются | артефакт `PipHop-QA-apk` в любом запуске «Unity build» |
| Candidate APK | Конфигурация магазина с отладочной подписью: настоящее окно согласия, тестовая реклама Google. Покупки в ней не пройдут: Google Play продаёт только сборке, установленной из Play | артефакт `PipHop-candidate-apk` там же |
| Release AAB | Файл для Google Play, подписан ключом загрузки | артефакт `PipHop-release-aab` в запуске «Release Android» |

## Что нужно от владельца

### 1. Ключ загрузки (один раз)

Если Pip & Hop уже загружалась в Google Play, нужен **тот же** ключ загрузки, новый не подойдёт. Если игра новая, создайте ключ (PowerShell, `keytool` лежит в папке Unity `Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin`):

```
keytool -genkeypair -v -keystore piphop-upload.keystore -alias piphop -keyalg RSA -keysize 2048 -validity 10000
```

Файл и пароли сохраните в менеджере паролей и сделайте резервную копию. Затем переведите файл в текст:

```
[Convert]::ToBase64String([IO.File]::ReadAllBytes("piphop-upload.keystore")) | Set-Clipboard
```

и добавьте четыре секрета репозитория:

| Секрет | Значение |
|---|---|
| `ANDROID_KEYSTORE_BASE64` | текст из буфера |
| `ANDROID_KEYSTORE_PASS` | пароль хранилища |
| `ANDROID_KEY_ALIAS` | `piphop` |
| `ANDROID_KEY_PASS` | пароль ключа |

`UNITY_EMAIL` и `UNITY_PASSWORD` уже добавлены.

### 2. AdMob

Создать два приложения (Android и iOS), в каждом по одному блоку rewarded и interstitial. Шесть идентификаторов вписать в `Assets/Resources/Config/piphop-config.json` (они не секретные, после выхода лежат внутри игры) и поставить `"testAds": false`:

```
"admob": {
  "androidAppId": "ca-app-pub-…~…",
  "iosAppId": "ca-app-pub-…~…",
  "androidRewarded": "ca-app-pub-…/…",
  "androidInterstitial": "ca-app-pub-…/…",
  "iosRewarded": "ca-app-pub-…/…",
  "iosInterstitial": "ca-app-pub-…/…"
}
```

Там же, в AdMob: добавить приложение в опубликованное сообщение согласия (Конфиденциальность и сообщения → Европейские нормы), иначе в Европе не будет ни окна согласия, ни рекламы. Unity Ads добавить в группы медиации как Bidding со своим Game ID.

### 3. Google Play Console

- Создать приложение с id `com.protekgames.piphop`, внутреннее тестирование.
- Завести шесть товаров с id из `docs/RELEASE_CHECKLIST_RU.md`, раздел 3 (тексты в `docs/store/purchase_catalog.json`).
- Заполнить анкеты: Data safety, реклама, Advertising ID, аудитория, рейтинг.

### 4. Сайт

Раздел `#pip-hop` в политике конфиденциальности и страница игры. `app-ads.txt` менять не нужно.

## Как собрать AAB

Когда секреты и идентификаторы на месте, отправьте ветку с именем `release/<версия>`, например:

```
git push origin HEAD:release/1.8.0
```

Запустится «Release Android». Сборка откажется идти и напишет, чего не хватает, если остался `"testAds": true`, нет боевых идентификаторов или нет ключа. Готовый файл лежит в артефакте `PipHop-release-aab`. В Google Play сборка сама ничего не загружает.

Ветка `release/internal-<версия>` собирает AAB для внутреннего тестирования: подпись настоящая, а реклама всегда тестовая, что бы ни стояло в конфигурации. Его ставят на свои телефоны из Internal testing, чтобы завести товары и проверить покупки: нажатия на свою боевую рекламу могут привести к блокировке AdMob. В открытый доступ его выпускать нельзя. Candidate APK тоже всегда показывает тестовую рекламу.

При каждой новой загрузке код сборки должен расти. Он задаётся в `PipHopSetup.cs` (`AndroidVersionCode`) или полем `version_code` при ручном запуске.

## Перед закупкой трафика

Поставить сборку из Internal testing на чистое устройство в Европе. Должны совпасть: окно согласия при первом запуске и ролик за награду через полминуты. Состояние видно в Настройках по нажатию на строку с версией.

## Чего в этой сборке ещё нет

- Firebase, Tenjin и GameAnalytics не подключены: нужны проект Firebase (`google-services.json`) и ключ Tenjin для Pip & Hop.
- iOS: проект Xcode собирается из Unity на Mac (**PipHop > Build > iOS Xcode Project**), в GitHub Actions его нет.
- Проверка чеков покупок на устройстве не включена.
