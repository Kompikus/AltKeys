# AltKeys

AltKeys is a single-file keyboard remapper for Windows 10 and 11. It lets you use Alt for common editing shortcuts while keeping the original Ctrl shortcuts available.

## Download for Windows

- [Download the installer](https://github.com/Kompikus/AltKeys/raw/refs/heads/main/dist/AltKeys-Setup.exe) to install AltKeys for your Windows account and add a Start menu shortcut. The option to start AltKeys at sign-in is checked by default. You can uncheck it during setup or change it later in settings.
- [Download the portable executable](https://github.com/Kompikus/AltKeys/raw/refs/heads/main/dist/AltKeys.exe) to run AltKeys directly from a folder of your choice.

## How it was built

AltKeys is a **100% vibe-coded** application. AI generated all of its code from natural-language instructions.

The application is written in **C#** on .NET Framework. It uses **Windows Forms** for the settings interface and the **Windows API** to intercept keystrokes and send replacement shortcuts. The build script is written in **PowerShell**.

## Default shortcuts

| Press | AltKeys sends | Action |
| --- | --- | --- |
| Alt+C | Ctrl+C | Copy |
| Alt+V | Ctrl+V | Paste |
| Alt+X | Ctrl+X | Cut |
| Alt+A | Ctrl+A | Select all |
| Alt+Z | Ctrl+Z | Undo |

AltKeys recognizes the physical key positions on a QWERTY keyboard. For example, Alt+C still copies when the Russian layout is active and the same key types «с». Caps Lock does not affect matching. Holding Shift also works with the default shortcuts. An explicit rule for a shifted combination takes precedence.

## Settings

Run `AltKeys.exe` to open the settings window. The interface is in Russian. Use the checkbox beside each rule to turn it on or off. To start AltKeys in the tray when you sign in, check **Запускать при входе в Windows**.

![Settings window with all five default shortcuts enabled and the start-at-sign-in option unchecked](docs/screenshots/settings.png)

Click **Добавить** (Add) to create a rule. Under **При нажатии**, choose the key and modifiers you want to press. Under **Выполнить**, choose the combination AltKeys should send. Click **Сохранить** (Save) to apply the rule immediately.

![New rule dialog configured to send Ctrl+F when Alt+F is pressed](docs/screenshots/rule-editor.png)

Closing the settings window leaves AltKeys running. Click its tray icon to reopen settings, or right-click and choose **Выход** (Exit) to stop remapping.

## Build from source

From the repository root, run the following command in PowerShell on Windows.

```powershell
.\build.ps1
```

The script uses the Windows .NET Framework compiler and writes the executable to `..\outputs\AltKeys\AltKeys.exe`, relative to the repository root. You can move the executable to a permanent folder before enabling startup. Rules are stored per user in `%LOCALAPPDATA%\AltKeys\rules.xml`.

To rebuild the installer, copy the newly built executable to `dist\AltKeys.exe`, then compile `installer\AltKeys.iss` with Inno Setup 6. The installer is written to `dist\AltKeys-Setup.exe`.

## Original prompt

```text
Замена нажатий клавиш

Нужно написать приложение для Windows для замены поведения клавиш.

Так например

например при нажатии клавишь

Alt-C - должна производиться тоже действие что и при нажатии клавиши Ctrl-C

Alt-V - должна производиться тоже действие что и при нажатии клавиши Ctrl-V

Alt-X - должна производиться тоже действие что и при нажатии клавиши Ctrl-X

Alt-A - должна производиться тоже действие что и при нажатии клавиши Ctrl-A

Alt-Z - должна производиться тоже действие что и при нажатии клавиши Ctrl-Z

Раскладка и регистр не должны влиять на работу.

Должен быть небольшой интерфейс настроек, в котором можно

- Включить/выключить автозапуск приложения при загрузке компьютера
- Включить/выключить замену той или иной клавиши
- Возможность добавить свои варианты переназначения клавиш.

Приложение должно быть в виде одного .exe файла и иметь совместимость с Windows 10 и 11
```
