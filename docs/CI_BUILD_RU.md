# Сборка через GitHub Actions

Workflow `.github/workflows/unity-build.yml` открывает проект в Unity 6 на серверах GitHub, компилирует все скрипты и собирает QA APK для Android. Готовый файл появляется в разделе **Artifacts** на странице запуска (вкладка **Actions**).

Пока секреты не добавлены, сборка пропускается и ничего не ломает.

## Что нужно сделать один раз

Unity не запускается без лицензии даже на сервере. Бесплатной лицензии Unity Personal достаточно.

1. Установить Unity Hub на любой компьютер, войти в свой аккаунт Unity и активировать лицензию Personal (Hub > Preferences > Licenses > Add). Сам редактор Unity для этого ставить не обязательно.
2. Найти файл лицензии `Unity_lic.ulf`:
   - Windows: `C:\ProgramData\Unity\Unity_lic.ulf`
   - macOS: `/Library/Application Support/Unity/Unity_lic.ulf`
   - Linux: `~/.local/share/unity3d/Unity/Unity_lic.ulf`
3. В репозитории открыть **Settings > Secrets and variables > Actions > New repository secret** и добавить три секрета:
   - `UNITY_LICENSE`: всё содержимое файла `Unity_lic.ulf`
   - `UNITY_EMAIL`: почта аккаунта Unity
   - `UNITY_PASSWORD`: пароль аккаунта Unity
4. Запустить сборку: **Actions > Unity build > Run workflow**, либо она стартует сама при следующем изменении в pull request.

Секреты видит только GitHub Actions. Их нельзя класть в файлы репозитория и не нужно присылать в чат.

## Публичный или приватный репозиторий

Открывать репозиторий не обязательно. В приватном репозитории у бесплатного аккаунта есть 2000 минут Actions в месяц, сборка Android занимает примерно 15–40 минут. В публичном минуты не ограничены, но исходный код и вся история видны всем.

## Что эта сборка не делает

- Релизный `.aab` для Google Play: нужен ключ подписи (секреты `PIPHOP_KEYSTORE*`), добавим отдельным шагом.
- iOS: нужен macOS-раннер, сертификат и профиль Apple. На macOS-раннерах в приватном репозитории минуты расходуются в 10 раз быстрее.
