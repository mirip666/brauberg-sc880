# Установка Brauberg SC-880 на macOS

Нативная версия для macOS 11 Big Sur и новее. Приложение самодостаточное:
устанавливать .NET, Mono, Wine или Rosetta не нужно.

## Какой файл скачать

| Процессор | Файл |
| --- | --- |
| Apple Silicon: M1, M2, M3, M4 | `brauberg-sc880-1.3.0-macos-arm64.dmg` |
| Intel: Core i5, i7, i9, Xeon | `brauberg-sc880-1.3.0-macos-x64.dmg` |

Определить процессор можно так:

- меню Apple  → **Об этом Mac**: строка **Chip** (Apple Silicon) или
  **Processor** (Intel);
- в Терминале: `uname -m` → `arm64` или `x86_64`.

На Apple Silicon можно запустить x64-сборку через Rosetta 2, но arm64-версия
работает быстрее и не требует Rosetta. На Intel arm64-сборка не запустится.

## Установка из DMG

1. Скачайте DMG из [релиза](https://github.com/mirip666/brauberg-sc880/releases/latest).
2. Откройте DMG двойным щелчком.
3. Перетащите **Brauberg SC-880** в папку **Applications**.
4. Извлеките образ (кнопка с треугольником рядом с диском в Finder).
5. Запустите приложение из **Applications** или Launchpad.

## Первый запуск и Gatekeeper

Приложение подписано ad-hoc, но не нотаризовано Apple: для нотаризации нужен
платный Apple Developer ID. Поэтому при первом запуске скачанного приложения
macOS может показать предупреждение:

- «Brauberg SC-880 не может быть открыто, поскольку разработчик не может быть
  проверен»;
- «Brauberg SC-880 повреждено и не может быть открыто»;
- «Apple не может проверить, что приложение не содержит вредоносного кода».

Это стандартное ограничение Gatekeeper, а не ошибка сборки. Открыть приложение
можно одним из способов.

### Способ 1: через настройки (macOS 15 Sequoia и новее)

1. Попробуйте открыть приложение — появится предупреждение.
2. Откройте **Системные настройки** → **Конфиденциальность и безопасность**.
3. Прокрутите вниз до раздела **Безопасность**.
4. Нажмите **Открыть всё равно** рядом с сообщением о Brauberg SC-880.
5. Подтвердите открытие.

### Способ 2: правый клик (macOS 11–14)

1. В Finder нажмите на приложение правой кнопкой (или Control-клик).
2. Выберите **Открыть**.
3. В диалоге ещё раз нажмите **Открыть**.

### Способ 3: снять карантин в Терминале

Универсальный способ для всех версий macOS:

```bash
xattr -dr com.apple.quarantine "/Applications/Brauberg SC-880.app"
open "/Applications/Brauberg SC-880.app"
```

Если macOS пишет, что приложение «повреждено», дополнительно сбросьте все
расширенные атрибуты:

```bash
xattr -cr "/Applications/Brauberg SC-880.app"
```

Не отключайте Gatekeeper глобально (`spctl --master-disable`) — для одного
приложения это не нужно и снижает безопасность системы.

## Портативная версия tar.gz

Если не хотите устанавливать приложение в **Applications**:

```bash
tar -xzf brauberg-sc880-1.3.0-macos-arm64.tar.gz
open "Brauberg SC-880.app"
```

Распаковывайте архив в папку, доступную для записи. Не переносите один файл
`BraubergSC880` из бандла: приложению нужны соседние библиотеки и папка
`Resources`. Карантин снимается той же командой `xattr`, только укажите путь
к распакованному `.app`.

## Запуск сразу в 3D

```bash
open -n "/Applications/Brauberg SC-880.app" --args --3d
```

В самом приложении 3D включается кнопкой **3D** в шапке или клавишей `F4`,
возврат в 2D — кнопкой **2D**, `F4` или `Esc`.

## Проверка контрольной суммы

Скачайте `SHA256SUMS-1.3.0.txt` со страницы релиза и сравните:

```bash
shasum -a 256 ~/Downloads/brauberg-sc880-1.3.0-macos-arm64.dmg
```

Хеш должен совпасть со строкой для этого файла. Для Intel-сборки замените
`arm64` на `x64`.

## Удаление

1. Завершите приложение (`Cmd+Q`).
2. Перетащите **Brauberg SC-880** из **Applications** в **Корзину**.
3. При необходимости удалите настройки:

```bash
rm -f ~/Library/Preferences/io.github.mirip666.brauberg-sc880.plist
rm -rf ~/Library/"Saved Application State"/io.github.mirip666.brauberg-sc880.savedState
```

Приложение не устанавливает фоновые службы, демоны и расширения системы.

## Если приложение не запускается

1. Проверьте архитектуру скачанного файла:

   ```bash
   lipo -archs "/Applications/Brauberg SC-880.app/Contents/MacOS/BraubergSC880"
   ```

   Для Apple Silicon должно быть `arm64`, для Intel — `x86_64`.

2. Снимите карантин (см. выше) и попробуйте снова.

3. Запустите бинарник из Терминала, чтобы увидеть сообщение об ошибке:

   ```bash
   "/Applications/Brauberg SC-880.app/Contents/MacOS/BraubergSC880"
   ```

4. Проверьте целостность подписи:

   ```bash
   codesign --verify --deep --strict "/Applications/Brauberg SC-880.app"
   ```

5. Если файл повреждён при скачивании, скачайте DMG заново и сверьте SHA-256.

## Сборка из исходников

Нужны macOS 11+ и .NET SDK 8:

```bash
dotnet publish cross/Sc880.Desktop/Sc880.Desktop.csproj \
  -c Release -r osx-arm64 --self-contained true -o cross/publish/osx-arm64

VERSION=1.3.0 ARCH=arm64 \
  PUBLISH=cross/publish/osx-arm64 OUT=dist/macos \
  bash cross/packaging/macos/build-app.sh

VERSION=1.3.0 ARCH=arm64 OUT=dist/macos \
  bash cross/packaging/macos/build-dmg.sh
```

Для Intel замените `osx-arm64` на `osx-x64`, а `arm64` на `x64`. Скрипты
подписывают бандл ad-hoc; для подписи Developer ID задайте
`CODESIGN_IDENTITY="Developer ID Application: ..."`.
