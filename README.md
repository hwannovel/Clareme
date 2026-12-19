<p align="center"><img src="assets/clareme.png" width="96" alt="Clareme"></p>

<h1 align="center">Clareme</h1>

<p align="center"><b>English</b> · <a href="README.ko.md">한국어</a></p>

<p align="center">A lightweight, ad-free Android window for Windows · official Android Emulator + scrcpy</p>

---

Clareme runs Google's **official Android Emulator** headless and shows its screen in a **borderless window** on Windows.
It is made for keeping a single app open on the side, as lightly as a web page.

- **No ads, no launcher, no background services** — nothing is left running after you quit
- **Official Google system images only** — no rooting, no modified system files
- **Borderless window** — opacity, free resizing, always on top
- **Choose your own RAM and CPU** — right from the settings window

> Clareme is an independent project and is not affiliated with Google or Genymobile (scrcpy).

## Controls

| Action | How |
|---|---|
| Move window | Drag the status bar (clock row), or Ctrl+Alt+drag |
| Resize | Drag the left, right or bottom edge (Android adapts to the window shape) |
| Opacity | Ctrl+Alt+Up/Down, Ctrl+Alt+mouse wheel, or the tray menu |
| Always on top | Ctrl+Alt+T |
| Bigger / smaller | Ctrl+Alt+= / - |
| Quick quit | Ctrl+Shift+Q (window disappears at once; Android shuts down cleanly in the background) |
| Quit | Ctrl+Alt+Q, or the tray menu |
| Shortcut help | Ctrl+Alt+H |
| Android Back / Home | Right click / middle click, or ◁ ○ □ at the bottom of the screen |

## Requirements

- Windows 10/11, 64-bit
- CPU virtualization enabled (Intel VT-x / AMD SVM in BIOS)
- Windows feature **Windows Hypervisor Platform** enabled (the setup script checks this)
- Java 17 or later (to run the Android SDK tools) — `winget install Microsoft.OpenJDK.21`
- About 8–10 GB of disk space; 8 GB of RAM or more recommended

## Install

```powershell
git clone https://github.com/hwannovel/Clareme.git
cd Clareme
powershell -ExecutionPolicy Bypass -File setup.ps1
```

What the setup script does:

1. Checks that this PC can run the emulator
2. Downloads the Android SDK command-line tools from Google's servers and verifies the checksum
3. **Android SDK license** — you read it and accept by typing `y`
4. Installs the emulator and the Google Play system image (Android 14) — about 2 GB
5. Creates the virtual device `Clareme` (2 GB RAM, 2 CPU cores, cold boot every time)
6. Downloads the official scrcpy release and verifies its SHA-256
7. Builds `bin\Clareme.exe` and creates a desktop shortcut

Options, for example: `setup.ps1 -RamMB 4096 -Cores 4 -Api 34 -AvdName Clareme -Lang en`

No Google files and no scrcpy binaries are included in this repository. Everything is downloaded from its official source during setup.

## After the first launch

1. Sign in to the Play Store with a Google account
2. To change Android's language: Settings → System → Languages
3. Right-click the tray icon → **Settings** to adjust RAM, CPU, opacity, window title and more

## Settings

Right-click the tray icon → **Settings**

| Item | Description |
|---|---|
| RAM / CPU cores | Virtual device specs. Applied on the next launch |
| 3-button navigation | Show ◁ ○ □ buttons |
| Fit resolution | Change Android's resolution to match the window shape, so there are no black bars |
| Opacity / max FPS / always on top | How the window is displayed |
| Window title / icon | Name and icon shown in the taskbar |

The interface follows your Windows display language (Korean or English). To force one, add `language=ko` or `language=en` to the settings file.

Settings file: `%APPDATA%\Clareme\settings.ini`

## Good to know

- **Some apps do not run on emulators.** Some banking, game and paid-content apps block emulators by policy. Clareme does not bypass such restrictions — please follow each app's terms of service.
- ARM-only apps run through a translation layer and may be slow the first time they start.
- Quick Boot snapshots are not used. Nothing has to be saved on exit, so shutting down is fast and reliable. Starting usually takes 20–50 seconds.
- The executable is not code-signed, so Windows SmartScreen may warn on first launch. If you built it yourself, click **More info → Run anyway**.

## Build it yourself

```powershell
powershell -ExecutionPolicy Bypass -File scripts\build.ps1
```

It uses the `csc.exe` that ships with .NET Framework 4, so Visual Studio is not needed.
The icon can be redrawn with `scripts\make-icon.ps1`.

## Uninstall

1. Quit Clareme
2. Delete the repository folder
3. Delete `%APPDATA%\Clareme`
4. Delete the virtual device: `%USERPROFILE%\.android\avd\Clareme.avd` and `Clareme.ini`
5. To remove the Android SDK as well, delete `%LOCALAPPDATA%\Android\Sdk` (make sure no other Android tools use it)

## License

Clareme is released under the [MIT License](LICENSE). See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) for external components.
