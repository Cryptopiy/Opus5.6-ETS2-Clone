# Исходники игр / Game sources

Чтобы поиграть, выберите [готовую игру](README.md) в таблице. Для редактирования скачайте **Code → Download ZIP** с ветки **main** и распакуйте в короткий путь. Например, в `C:\Games\Dev`. Сохраните структуру каталогов.

To play, use the [game downloads](README.md). To edit the games, choose **Code → Download ZIP** on **main** and extract to a short path such as `C:\Games\Dev`. Keep the folder structure intact.

| Проект / Project | Код и ресурсы / Code and data | Дополнительно / Extras |
|---|---|---|
| [Low](Low/) | [Electron 35 / Three.js](Low/Source/) | [tools](Low/tools/) |
| [Medium](Medium/) | [Electron 35 / Three.js](Medium/Source/) | [tools](Medium/tools/) · [AssetScripts](Medium/AssetScripts/) |
| [High](High/) | [Godot 4.5.1](High/Source/) | [tools](High/tools/) · [AssetScripts](High/AssetScripts/) |
| [Extra](Extra/) | [Godot 4.5.1](Extra/Source/) | [tools](Extra/tools/) |
| [Max](Max/) | [Node.js 24 / Three.js / C++](Max/Source/) | [tools](Max/tools/) · [art](Max/art/) · [tests](Max/tests/) |
| [Max-Ultracode](Max-Ultracode/) | [Godot 4.8 .NET / C#](Max-Ultracode/Source/) | [Tools](Max-Ultracode/Tools/) · [Resources](Max-Ultracode/Resources/) |

## Как открыть проект

Откройте терминал в **Source** нужной игры. Для версий на JavaScript установите Node.js x64 с npm. Для Godot импортируйте project.godot, дождитесь импорта ресурсов и нажмите F5. Для экспорта укажите отдельную папку и установите шаблоны своей версии движка.

- **Low**. Выполните `npm ci`, затем запустите `./build-claude.ps1` в PowerShell. Откройте `Claude/Northline.exe`.
- **Medium**. Выполните `npm install` и `npm start`. Исходники Electron находятся в SrcClaude.
- **High и Extra**. Обе игры открываются в Godot 4.5.1. Настройки экспорта находятся в export_presets.cfg.
- **Max**. Один раз запустите готовую версию Max v1.0, чтобы получить среду Node.js и ANGLE. В Source выполните `npm ci --ignore-scripts`, затем `./build-claude.ps1` в PowerShell. Откройте `Claude/Nordspur.exe`. Для новой сборки используйте `-Out Claude2`. Скрипт берёт из релиза среду выполнения, а игровой код и графику собирает из Source.
- **Max + Ultracode**. Установите .NET SDK 10 и Godot 4.8 с поддержкой .NET. В Source выполните `dotnet build Kammweg.csproj`, затем откройте проект в Godot .NET. Если SDK движка не найден, добавьте папку GodotSharp/Tools/nupkgs из установленного Godot в локальные источники NuGet. При экспорте сохраните рядом с игрой папку Licenses.

## Opening a project

Use a terminal inside the selected **Source** folder. JavaScript projects require Node.js x64 and npm. In Godot, import project.godot, let the assets import and press F5. Install matching templates and use a separate output directory for exports.

- **Low**. Run `npm ci`, then `./build-claude.ps1` in PowerShell. Launch `Claude/Northline.exe`.
- **Medium**. Run `npm install`, then `npm start`. The Electron application is in SrcClaude.
- **High and Extra**. Use Godot 4.5.1. The export presets are in export_presets.cfg.
- **Max**. Launch the Max v1.0 release once to extract Node.js and ANGLE. In Source, run `npm ci --ignore-scripts`, then `./build-claude.ps1` in PowerShell. Open `Claude/Nordspur.exe`. Use `-Out Claude2` for another build. The script reuses the release runtime and builds the game code and graphics from Source.
- **Max + Ultracode**. Install .NET SDK 10 and Godot 4.8 .NET. Run `dotnet build Kammweg.csproj` in Source, then open the project in Godot .NET. If the engine SDK cannot be found, add GodotSharp/Tools/nupkgs from the Godot installation as a local NuGet package source. Keep Licenses beside your exported game.

### Max · Нативные компоненты / Native components

Для пересборки окна и модуля платформы откройте командную строку разработчика Visual Studio x64 с C++ и Windows SDK. Переменная NODE_HEADERS должна указывать на каталог SDK Node.js 24.20.0 с include/node и x64/node.lib. Для полной сборки без релизного EXE установите Node.js 24.20.0 x64 и Python для node-gyp. Запустите `npm ci` с разрешённой сборкой нативных зависимостей, затем `host-claude.cmd`. В PowerShell выполните `./build-claude.ps1 -FromSource -Out Fresh` и откройте `Fresh/Nordspur.exe`.

To rebuild the native launcher and platform module, use a Visual Studio x64 developer prompt with C++ and Windows SDK installed. Set NODE_HEADERS to the Node.js 24.20.0 SDK folder containing include/node and x64/node.lib. To build without the release executable, install Node.js 24.20.0 x64 and Python for node-gyp. Run `npm ci` with native compilation enabled, then `host-claude.cmd`. In PowerShell, run `./build-claude.ps1 -FromSource -Out Fresh` and launch `Fresh/Nordspur.exe`.

## Материалы / Assets

Вспомогательные скрипты генерации могут требовать Python, Blender, исходные наборы сторонних авторов или дополнительные библиотеки. Готовые ресурсы уже лежат в проектах. Личные настройки, кэш и журналы в комплект не входят. [Лицензия](LICENSE) и условия сторонних авторов сохраняются.

Optional generation tools may need Python, Blender, original third-party datasets or additional libraries. The projects include the prepared assets. Personal settings, caches and logs are excluded. See the [license](LICENSE) and the third-party notices.
