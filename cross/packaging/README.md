# Linux and macOS packages

Скрипты собирают пакеты из готовой self-contained публикации:

```bash
dotnet publish cross/Sc880.Desktop/Sc880.Desktop.csproj \
  -c Release -r linux-x64 --self-contained true -o cross/publish/linux-x64

export VERSION=1.3.0
export PUBLISH=cross/publish/linux-x64
export OUT=dist/linux
```

| Скрипт | Результат | Требования |
| --- | --- | --- |
| `linux/build-tar.sh` | `brauberg-sc880-$VERSION-linux-x64.tar.gz` | `tar` |
| `linux/build-deb.sh` | `brauberg-sc880_${VERSION}_amd64.deb` | `dpkg-deb` |
| `linux/build-rpm.sh` | `brauberg-sc880-$VERSION-1.x86_64.rpm` | `rpmbuild` |
| `linux/build-appimage.sh` | `brauberg-sc880-$VERSION-x86_64.AppImage` | `curl`, интернет для appimagetool |

Arch-пакет собирается из опубликованного tar.gz:

```bash
cp cross/packaging/arch/PKGBUILD ~/build/brauberg-sc880/
cp dist/linux/brauberg-sc880-1.3.0-linux-x64.tar.gz ~/build/brauberg-sc880/
cd ~/build/brauberg-sc880 && makepkg -f
```

Все пакеты ставят приложение в `/usr/lib/brauberg-sc880`, создают ссылку
`/usr/bin/brauberg-sc880`, пункт меню и иконку. CI-воркфлоу
`.github/workflows/linux.yml` собирает их автоматически и прикладывает
к артефактам сборки.

## macOS

Для macOS собираются отдельные сборки под Apple Silicon (`arm64`) и Intel
(`x64`). Нужен macOS 11 или новее:

```bash
dotnet publish cross/Sc880.Desktop/Sc880.Desktop.csproj \
  -c Release -r osx-arm64 --self-contained true -o cross/publish/osx-arm64

VERSION=1.3.0 ARCH=arm64 \
  PUBLISH=cross/publish/osx-arm64 OUT=dist/macos \
  bash cross/packaging/macos/build-app.sh

VERSION=1.3.0 ARCH=arm64 OUT=dist/macos \
  bash cross/packaging/macos/build-dmg.sh
```

| Скрипт | Результат | Требования |
| --- | --- | --- |
| `macos/build-app.sh` | `Brauberg SC-880.app` и `brauberg-sc880-$VERSION-macos-$ARCH.tar.gz` | macOS, `codesign` (ad-hoc подпись) |
| `macos/build-dmg.sh` | `brauberg-sc880-$VERSION-macos-$ARCH.dmg` | macOS, `hdiutil` |

`build-app.sh` подписывает бандл ad-hoc. Для настоящей подписи задайте
`CODESIGN_IDENTITY="Developer ID Application: ..."`. Нотаризация требует
учётной записи Apple Developer. Без неё при первом запуске скачанного
приложения macOS может показать предупреждение Gatekeeper — см. README
проекта.

CI-воркфлоу `.github/workflows/macos.yml` собирает обе архитектуры на
`macos-15-intel` (arm64-раннеры GitHub часто недоступны из-за лимитов),
проверяет архитектуру через `lipo` и запускает smoke-тест x64-сборки.
