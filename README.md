# Euro Truck Simulator 2 · Claude Opus 5.6

**[Исходники и сборка / Source and build instructions](SOURCES.md)**

**Шесть самостоятельных игр о дальнобойщиках для Windows x64**<br>
**Six standalone trucking games for Windows x64**

[Как запустить](#start-ru) · [How to play](#start-en) · [Cryptopiy · YouTube](https://www.youtube.com/@cryptopiy_) · [Все файлы / All downloads](https://github.com/Cryptopiy/Opus5.6-ETS2-Clone/releases/tag/v1.0)

Нажмите на имя **EXE** в таблице. Для версии из финала ролика выберите **Max + Ultracode → Kammweg**.<br>
Click an **EXE** in the table. For the game featured at the end of the video, choose **Max + Ultracode → Kammweg**.

| Режим / Effort | Игра / Game | Скачать / Download | Размер / Size | Автопилот / Autopilot |
|---|---|---|---:|:---:|
| [Low](Low/) | Northline | **[↓ Low-Northline-Win64.exe](https://github.com/Cryptopiy/Opus5.6-ETS2-Clone/releases/download/v1.0/Low-Northline-Win64.exe)** | 151 MB | **P** |
| [Medium](Medium/) | Nordline | **[↓ Medium-Nordline-Win64.exe](https://github.com/Cryptopiy/Opus5.6-ETS2-Clone/releases/download/v1.0/Medium-Nordline-Win64.exe)** | 224 MB | **P** |
| [High](High/) | North Relay | **[↓ High-NorthRelay-Win64.exe](https://github.com/Cryptopiy/Opus5.6-ETS2-Clone/releases/download/v1.0/High-NorthRelay-Win64.exe)** | 413 MB | **P** |
| [Extra](Extra/) | Nordspur | **[↓ Extra-Nordspur-Win64.exe](https://github.com/Cryptopiy/Opus5.6-ETS2-Clone/releases/download/v1.0/Extra-Nordspur-Win64.exe)** | 444 MB | **P** |
| [Max](Max/) | Nordspur | **[↓ Max-Nordspur-Win64.exe](https://github.com/Cryptopiy/Opus5.6-ETS2-Clone/releases/download/v1.0/Max-Nordspur-Win64.exe)** | 206 MB | **Tab** |
| [Max + Ultracode](Max-Ultracode/) | Kammweg | **[↓ Max-Ultracode-Kammweg-Win64.exe](https://github.com/Cryptopiy/Opus5.6-ETS2-Clone/releases/download/v1.0/Max-Ultracode-Kammweg-Win64.exe)** | 1153 MB | **O** |

<a id="start-ru"></a>

## Как запустить игру с нуля

1. Откройте эту страницу на ПК с 64-разрядной Windows. Нажмите на один EXE в таблице и дождитесь окончания скачивания.
2. Откройте «Загрузки» и дважды щёлкните по скачанному файлу. Он распакует игру и откроет окно. Движок уже внутри. Игра работает без сети.
3. Подождите до полутора минут при первом старте. В Kammweg выберите **«В путь»**, в других играх нажмите **Enter**, если открыто меню.
4. Удерживайте **W** для разгона. **A** и **D** поворачивают, **S** тормозит. Для автопилота используйте клавишу из последнего столбца. Название режима ведёт в папку с подробным управлением.
5. Чтобы вернуться к игре, откройте тот же EXE. Игровые файлы лежат в `%LOCALAPPDATA%\Cryptopiy\ETS2` в отдельной папке каждого режима.

**Если скачали ZIP через Code.** Внутри лежат исходники, инструкции и ссылки на готовые игры. Откройте папку режима и файл **Download.url**. Также можно воспользоваться таблицей выше. Названия двух игр Nordspur совпадают, но версии Extra и Max различаются движком и игровой реализацией.

Если игра не открывается, проверьте свободное место и драйвер видеокарты. High и Extra требуют Vulkan. Сборки без цифровой подписи. Используйте файлы из [официального релиза](https://github.com/Cryptopiy/Opus5.6-ETS2-Clone/releases/tag/v1.0) и сверяйте [SHA-256](SHA256SUMS.txt). Отключать защиту Windows не требуется.

<a id="start-en"></a>

## How to play for the first time

1. Open this page on a 64-bit Windows PC. Click one EXE in the table and let the download finish.
2. Open **Downloads** and double-click the file. It extracts the game and launches it. The engine is included. You can play offline.
3. Allow up to 90 seconds for the first start. In Kammweg select **В путь** (Drive). In the other games press **Enter** if a menu appears.
4. Hold **W** to accelerate. Steer with **A** and **D**, brake with **S**. Use the last column for autopilot. Click an effort name for the English controls and translations of the Russian menus.
5. Run the same EXE to play again. Game files are kept in a separate folder per effort under `%LOCALAPPDATA%\Cryptopiy\ETS2`.

**If you used Code → Download ZIP**, open the effort folder and double-click **Download.url** to get that game's EXE. The repository ZIP includes editable projects, instructions and links to the builds. Extra and Max share the name Nordspur but use different engines and gameplay implementations.

If a game does not open, check free disk space and update your graphics driver. High and Extra require Vulkan support. The builds are unsigned. Use the [official release](https://github.com/Cryptopiy/Opus5.6-ETS2-Clone/releases/tag/v1.0) and compare [SHA-256 checksums](SHA256SUMS.txt). Keep Windows security enabled.

## Кадры из игр / Screenshots

| Low | Medium | High |
|---|---|---|
| [![Northline](Low/screenshot.jpg)](Low/) | [![Nordline](Medium/screenshot.jpg)](Medium/) | [![North Relay](High/screenshot.jpg)](High/) |
| **Extra** | **Max** | **Max + Ultracode** |
| [![Nordspur Godot](Extra/screenshot.jpg)](Extra/) | [![Nordspur Three.js](Max/screenshot.jpg)](Max/) | [![Kammweg](Max-Ultracode/screenshot.jpg)](Max-Ultracode/) |

## Об эксперименте / About the project

Основы игр созданы с GPT 6.3 Astra. В таблице указаны режимы Claude Opus 5.6 на этапе доработки. Это независимые проекты по мотивам жанра. Покупать или устанавливать Euro Truck Simulator 2 не нужно.

The initial games were built with GPT 6.3 Astra. The table shows the Claude Opus 5.6 effort levels used to finish them. These are independent games inspired by the genre. Euro Truck Simulator 2 is not required.

## Лицензия / License

Игры и оригинальные материалы автора можно использовать в любых целях, в том числе коммерческих. При публикации, показе или распространении укажите автора и ссылку на его канал. Сторонние материалы сохраняют свои условия. В каждой папке есть CREDITS.md.

You may use the author's games and original materials for any purpose, including commercial projects. When sharing, publishing or publicly showing them, credit the author and link to his channel. Third-party terms are listed in each game's CREDITS.md.

**Cryptopiy • https://www.youtube.com/@cryptopiy_**<br>
[Полный текст лицензии / Full license](LICENSE)
