# Brauberg SC-880 — инженерный калькулятор для Windows, Linux и macOS

<p>
  <img src="assets/icon-256.png" width="88" alt="Иконка Brauberg SC-880">
</p>

**Неофициальная реплика инженерного калькулятора Brauberg SC-880** с живым
интерфейсом, историей вычислений и всеми режимами оригинала. Windows-версия
написана на WinForms/WPF, Linux и macOS — нативный порт на .NET 8 и Avalonia
(без Wine), с теми же вычислениями, оформлением и объёмным 3D-корпусом.

[![Скачать](https://img.shields.io/badge/Скачать-releases-2ea44f?style=for-the-badge)](https://github.com/mirip666/brauberg-sc880/releases/latest)
![Windows](https://img.shields.io/badge/Windows-7%2F8%2F10%2F11-0078D6)
![Linux](https://img.shields.io/badge/Linux-x86__64-FCC624)
![macOS](https://img.shields.io/badge/macOS-11%2B%20arm64%2Fx64-000000)
![License](https://img.shields.io/badge/license-MIT-green)
![Tests](https://img.shields.io/badge/tests-47%2F47-brightgreen)
[![build](https://github.com/mirip666/brauberg-sc880/actions/workflows/build.yml/badge.svg)](https://github.com/mirip666/brauberg-sc880/actions/workflows/build.yml)
[![linux](https://github.com/mirip666/brauberg-sc880/actions/workflows/linux.yml/badge.svg)](https://github.com/mirip666/brauberg-sc880/actions/workflows/linux.yml)
[![macos](https://github.com/mirip666/brauberg-sc880/actions/workflows/macos.yml/badge.svg)](https://github.com/mirip666/brauberg-sc880/actions/workflows/macos.yml)

<p align="center">
  <a href="docs/screenshot.png"><img src="docs/screenshot.png" width="190" alt="Плоский вид в Windows"></a>
  <a href="docs/screenshot-3d.png"><img src="docs/screenshot-3d.png" width="250" alt="3D-вид в Windows"></a>
  <a href="docs/screenshot-3d-linux.png"><img src="docs/screenshot-3d-linux.png" width="250" alt="3D-вид в Linux"></a>
</p>
<p align="center">
  <a href="docs/screenshot-linux.png"><img src="docs/screenshot-linux.png" width="190" alt="Плоский вид в Linux"></a>
  <a href="docs/screenshot-macos.png"><img src="docs/screenshot-macos.png" width="195" alt="Плоский вид в macOS"></a>
  <a href="docs/screenshot-3d-macos.png"><img src="docs/screenshot-3d-macos.png" width="250" alt="3D-вид в macOS"></a>
</p>
<p align="center"><em>Плоский интерфейс и 3D-вид в Windows, Linux и macOS</em></p>

> Проект не связан с Brauberg. Название и логотип используются только для описания
> реплики устройства; права на товарные знаки принадлежат их владельцам.

## Скачать

### Windows

Готовый файл: **[BraubergSC880.exe](https://github.com/mirip666/brauberg-sc880/releases/latest)**.
Установка не требуется: это один portable-exe. Нужен только .NET Framework 4.x,
который уже входит в Windows 10 и 11. 3D-вид открывается кнопкой **3D** в шапке
или клавишей `F4`.

### Linux

Нативная версия для x86_64, без Wine и без установленного .NET. Плоский и
3D-интерфейс работают на обычных драйверах, без OpenGL-ускорения. Выберите
формат под свою систему:

| Система | Файл | Установка |
| --- | --- | --- |
| Debian, Ubuntu, Mint | `brauberg-sc880_1.3.0_amd64.deb` | `sudo apt install ./brauberg-sc880_1.3.0_amd64.deb` |
| Fedora, RHEL, openSUSE | `brauberg-sc880-1.3.0-1.x86_64.rpm` | `sudo dnf install ./brauberg-sc880-1.3.0-1.x86_64.rpm` |
| Arch, Manjaro, EndeavourOS | `brauberg-sc880-1.3.0-1-x86_64.pkg.tar.zst` | `sudo pacman -U ./brauberg-sc880-1.3.0-1-x86_64.pkg.tar.zst` |
| Любой дистрибутив | `brauberg-sc880-1.3.0-x86_64.AppImage` | `chmod +x`, затем запустить |
| Любой дистрибутив | `brauberg-sc880-1.3.0-linux-x64.tar.gz` | распаковать и запустить `./brauberg-sc880` |

После установки приложение появляется в меню как **BRAUBERG SC-880**.
Пакеты также лежат в артефактах сборки `linux` на GitHub Actions.

### macOS

Нативная версия для macOS 11+ (Big Sur и новее), отдельно для Apple Silicon и
Intel, без Wine и без установленного .NET. Плоский и 3D-интерфейс работают
так же, как в Linux-версии.

| Процессор | Файл | Установка |
| --- | --- | --- |
| Apple Silicon (M1–M4) | `brauberg-sc880-1.3.0-macos-arm64.dmg` | открыть DMG и перетащить **Brauberg SC-880** в **Applications** |
| Intel | `brauberg-sc880-1.3.0-macos-x64.dmg` | то же |
| Любой | `brauberg-sc880-1.3.0-macos-arm64.tar.gz` или `...-x64.tar.gz` | распаковать и запустить `.app` |

Приложение подписано ad-hoc, но не нотаризовано Apple. Если macOS пишет, что
приложение повреждено или не может быть открыто, выполните:

```bash
xattr -dr com.apple.quarantine "/Applications/Brauberg SC-880.app"
```

Либо откройте приложение через правый клик → **Открыть**. Это стандартное
ограничение Gatekeeper для бесплатных сборок без Developer ID.

Подробная инструкция по установке, запуску, проверке SHA-256 и удалению:
**[docs/macos.md](docs/macos.md)**.

## Что умеет калькулятор

### Вычисления

- Базовые операции, степени, корни, проценты, факториал.
- Тригонометрия, обратные и гиперболические функции.
- Логарифмы, экспонента, инженерный формат `ENG`.
- Дроби и переключение `S⇔D`, градусы-минуты-секунды, `DRG▶`.
- Комплексные числа: арифметика, модуль, аргумент, сопряжение,
  полярная форма `r∠θ`.
- Перестановки, сочетания, НОД, случайные числа, физические константы.
- Численное решение уравнений, интеграл, производная, сумма `Σ`.

### Режимы

- **COMP** — обычные вычисления.
- **CMPLX** — комплексные числа.
- **STAT** — статистика одной и двух переменных, линейная регрессия, медиана.
- **BASE-N** — двоичная, восьмеричная, десятичная и шестнадцатеричная системы.
- **EQN** — линейные, квадратные и кубические уравнения.
- **MATRIX** — матрицы A/B/C: определитель, обратная, сложение, умножение.
- **VECTOR** — векторы: скалярное и векторное произведение, угол, длина.
- **TABLE** — таблицы значений.
- **VERIF** — проверка выражений и сравнений.

### 3D-вид (Windows, Linux и macOS)

- Настоящая 3D-модель корпуса с клавиатурой и D-pad во всех версиях.
- Свободное вращение мышью со всех сторон, масштабирование колесом.
- ЖК-экран обновляется в реальном времени.
- Клавиши, D-pad и кнопки **2D**, **Сброс**, **×** на корпусе кликабельны.
- Windows: WPF `Viewport3D`; Linux и macOS: собственный программный рендерер
  Avalonia, поэтому 3D работает и без аппаратного OpenGL.
- Открытие: кнопка **3D** в шапке или `F4`. Возврат: **2D**, `F4` или `Esc`.
- Запуск сразу в 3D: `BraubergSC880 --3d` (в Windows также `/3d` или `-3d`).
- Справка `F1` и диалоги открываются поверх 3D-окна, после закрытия управление
  возвращается к корпусу.

<p align="center">
  <a href="docs/screenshot-3d-back.png"><img src="docs/screenshot-3d-back.png" width="340" alt="Обратная сторона 3D-корпуса"></a>
</p>
<p align="center"><em>Обратная сторона корпуса в Windows-версии: батарейный отсек и шильдик</em></p>

> Начиная с версии 1.2.0 3D-вид доступен и в Linux-порте, а с 1.3.0 — в macOS:
> корпус, вращение, масштабирование и кликабельные клавиши. Рендеринг
> программный, поэтому 3D не зависит от OpenGL и работает на любых драйверах.

### Интерфейс и удобство

- Русскоязычный интерфейс и встроенная справка.
- История вычислений с навигацией стрелками.
- Память `M`, `M+`, `M−`.
- Копирование результата в буфер обмена по `Ctrl+C` (в macOS — `Cmd+C`).
- Аккуратная отрисовка корпуса, клавиш и ЖК-экрана.
- Windows: один exe без установщика. Linux: пакеты для основных дистрибутивов.
  macOS: `.dmg` для Apple Silicon и Intel.

## Горячие клавиши

| Клавиши | Действие |
| --- | --- |
| `0–9`, `+ − * / ^ ( ) .` | Ввод выражения |
| `Enter` или `=` | Вычислить |
| `Backspace` | Удалить символ |
| `Esc` | Очистить |
| `←` / `→` | Перемещение курсора |
| `↑` / `↓` | История вычислений |
| `Ctrl+C` / `Cmd+C` | Копировать результат |
| `F1` | Справка |
| `F2` | Выбор режима |
| `F3` | Настройки |
| `F4` | Переключение 2D / 3D |
| `p` | Число π |
| `i` | Мнимая единица |
| `a–f`, `x`, `y`, `m` | Переменные и ячейки памяти |

## Технологии

- Windows: C# 5, WinForms, GDI+, WPF `Viewport3D`, .NET Framework 4.x.
- Linux: .NET 8, Avalonia 11, Skia, самодостаточная публикация `linux-x64`.
- macOS: .NET 8, Avalonia 11, Skia, `.app`-бандл для `osx-arm64` и `osx-x64`.
- 3D в Linux и macOS: собственный программный растеризатор с текстурами и
  z-буфером.
- Общее вычислительное ядро (`src/`) используется всеми версиями.
- GitHub Actions: Windows-сборка и 47 тестов, Linux-пакеты (deb, rpm, Arch,
  AppImage, tar.gz), macOS DMG и tar.gz для двух архитектур.

## Сборка

### Windows

Из корня репозитория:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

Готовый файл появится здесь: `dist\BraubergSC880.exe`.

### Linux

Нужен .NET SDK 8:

```bash
dotnet run --project cross/Sc880.Tests/Sc880.Tests.csproj -c Release
dotnet publish cross/Sc880.Desktop/Sc880.Desktop.csproj \
  -c Release -r linux-x64 --self-contained true -o cross/publish/linux-x64
```

Пакеты собираются скриптами (нужны `dpkg-deb`, `rpmbuild` и `curl`):

```bash
export VERSION=1.3.0
export PUBLISH=cross/publish/linux-x64
export OUT=dist/linux

./cross/packaging/linux/build-tar.sh
./cross/packaging/linux/build-deb.sh
./cross/packaging/linux/build-rpm.sh
./cross/packaging/linux/build-appimage.sh
```

Arch-пакет: `cross/packaging/arch/PKGBUILD` (собирается через `makepkg` после
публикации tar.gz в релизе).

### macOS

Нужны macOS 11+ и .NET SDK 8. Для Apple Silicon:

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
создают `.app`-бандл, подписывают его ad-hoc и собирают DMG. Для подписи
Developer ID задайте `CODESIGN_IDENTITY`.

## Тесты

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build-tests.ps1
```

Ожидаемый результат: `TOTAL: 47 passed, 0 failed`. Те же тесты запускаются
на Linux и macOS через `dotnet run --project cross/Sc880.Tests`.

## Структура проекта

```text
brauberg-sc880/
├─ src/                    общее ядро + WinForms/WPF-версия
├─ tests/                  вычислительные тесты (Windows)
├─ cross/                  нативный Linux/macOS-порт на Avalonia
│  ├─ Sc880.Core/          ядро без UI (ссылается на src/)
│  ├─ Sc880.Desktop/       интерфейс Avalonia
│  ├─ Sc880.Tests/         тесты на .NET 8
│  └─ packaging/           deb, rpm, Arch, AppImage, tar.gz, macOS DMG
├─ assets/                 иконка и манифест
├─ tools/                  генератор иконки
├─ docs/                   скриншоты
├─ build.ps1               сборка Windows-exe
├─ build-tests.ps1         сборка и запуск тестов
└─ .github/workflows/      CI: Windows, Linux и macOS
```

## Участие в проекте

Проект открыт для улучшений: сообщения об ошибках, идеи, исправления и новые
функции приветствуются.

1. Сделайте fork репозитория.
2. Создайте ветку с понятным названием, например `fix/3d-rotation`.
3. Внесите изменения и запустите тесты.
4. Откройте pull request с кратким описанием изменений.

Если нашли ошибку, создайте
[issue](https://github.com/mirip666/brauberg-sc880/issues) и приложите шаги
воспроизведения, версию системы и скриншот, если он помогает.

## Лицензия

Код распространяется по лицензии **MIT**. Можно использовать, изменять,
распространять и встраивать в свои проекты; достаточно сохранить текст лицензии.
Подробности — в файле [LICENSE](LICENSE).
