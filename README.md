# BlackScreens

**Virtually switch off any of your screens with a keyboard shortcut.**

BlackScreens is a small, free and open source application for Windows 10 and 11. It covers the screens you choose with a black window, or with your own image. Your other windows do not move, and the screen comes back as soon as you press the shortcut again.

<img src="docs/BlackScreens_MainWindow.png" width="70%" alt="BlackScreens window, with a button and a shortcut for each screen">

## What it is for

- Focus on one screen (a game, a film, your work) without being disturbed by the others
- Hide a screen during a presentation or a video call

## Shortcuts

| Keys | Action |
| --- | --- |
| `Alt`+`1`, `Alt`+`2`, `Alt`+`3`... | Switch this screen off or on |
| `Alt`+`0` | Switch all the screens off, or on again if they are all off |

The digits are those above the letters, not the numeric keypad. You can use `Alt`+`Shift` or `Ctrl`+`Shift` instead of `Alt`, or disable the shortcuts. Each screen also has its own button in the window.

## Features

- Each screen keeps its number, even after sleep or unplugging
- Black windows go back above other "always on top" applications
- Adjustable opacity, from 5% to 100%, to dim the screens instead of hiding them
- An image of your choice for each screen, instead of black
- Click through: use the windows under the black screen
- The mouse cursor disappears after 3 seconds on a black screen
- "Start with Windows" option, off by default
- In English or French, following the language of Windows

## Download

**Version 1.15.1** is being checked by Microsoft and will be available on the Microsoft Store. The link will be added here.

Until then, you can use the older [version 1.14](https://github.com/BlueBird67/BlackScreens/releases/tag/1.14) (August 2023). It does not have all the features described on this page, and Windows may show a warning when you install it.

If you already have version 1.14 or older, uninstall it before installing the Store version. Your options are kept.

## Good to know

- The monitor stays powered on: BlackScreens displays a black picture, it does not cut the power.
- It is not a security lock: anyone at your keyboard can bring the screen back. To protect your session, lock Windows with `Win`+`L`.
- Only the first 9 screens have a shortcut. The others can be switched with their button.

## Help and feedback

[Open an issue](https://github.com/BlueBird67/BlackScreens/issues) for a problem or an idea. For a problem, click "Copy diagnostic" in the application and paste the result in your message.

Feedback is especially welcome if you use 3 screens or more, or screens with different scales: the application has mostly been tested with 2 screens.

## Privacy

No data is collected, and the application does not use the Internet. See [PRIVACY.md](PRIVACY.md).

## Versions

- v1.16 (in preparation)
  - "Only this one": switch off all the other screens, then go back to the previous state
  - Black, a color or an image for each screen. Images are no longer distorted
  - Light or dark theme
  - "Block the mouse" option: it cannot go on a screen switched off ([#8](https://github.com/BlueBird67/BlackScreens/issues/8))
  - Clickable map of the screens, and screens in the menu of the moon icon
- v1.15.1 (24/12/2026)
  - "Set image" link works again
- v1.15 (23/12/2026)
  - Screens keep their number after sleep or unplugging, no more limit of 6 screens ([#7](https://github.com/BlueBird67/BlackScreens/issues/7), [#10](https://github.com/BlueBird67/BlackScreens/issues/10))
  - Black windows stay above other "always on top" applications
  - Exact position with screens using different scales
  - Shortcuts can be changed or disabled ([#5](https://github.com/BlueBird67/BlackScreens/issues/5)), without keyboard hook
  - Options are always saved, image choice works in French
  - "Start with Windows" option
  - "Copy diagnostic" to help solving problems
- v1.14 (27/08/2023)
  - English and French, following the language of Windows
  - Shortcut problem fixed ([#4](https://github.com/BlueBird67/BlackScreens/issues/4))
- v1.13 (31/07/2023)
  - Options file moved to AppData/Roaming
- v1.12 (29/07/2023) and v1.11 (28/07/2023)
  - Bug fixes
- v1.10 (24/07/2023)
  - Option to hide the application from the taskbar on start
- v1.09 (15/01/2021)
  - Works with the Windows scale setting
  - A different image for each of the first 3 screens, instead of black
- v1.08 (01/08/2020)
  - The mouse cursor disappears on black screens after 3 seconds. The delay can be changed in the options file (0: never)
- v1.07 (27/07/2020)
  - Alt+0 to switch all screens
- v1.06 (25/07/2020)
  - Click through option
- v1.05 (21/07/2020)
  - Click on the first screen name to copy the position of the screens

## Build from source

You need Windows and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

    dotnet build BlackScreens.csproj
    dotnet test tests/BlackScreens.Tests

BlackScreens uses [Hardcodet.NotifyIcon.Wpf](https://github.com/hardcodet/wpf-notifyicon) for its icon near the clock.

## License

[GNU GPL v3.0](LICENSE)
