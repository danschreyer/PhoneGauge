<p align="center"><img src="bilder/titel-en.png" alt="PhoneGauge on a phone: FPS, CPU, GPU, RAM and music"></p>

<p align="center"><a href="README.md">Deutsch</a> · <b>English</b></p>

# PhoneGauge

PhoneGauge turns an old Android phone into a display for your Windows PC. The phone sits on a USB cable, wakes up with the PC and goes dark with it. Inside the program it is still called “PC Display”.

**[Download the latest version](https://github.com/danschreyer/PhoneGauge/releases/latest)** · [All versions](https://github.com/danschreyer/PhoneGauge/releases) · [Changelog (German)](CHANGELOG.md)

## What it does

- Live FPS, load, temperatures, fans and power draw, with history
- Control music, follow lyrics and set the volume of each program, up to 200 %
- Your own keys for programs, shortcuts and screenshots
- Soundboard and voice changer, also for Discord
- A report after every game, play time and records
- Alarm, timer, Windows notifications and lamps through Home Assistant
- Twelve backgrounds or your own picture, plus colors, fonts and tiles to choose from
- Install new versions with one tap on the phone
- Pixel, a small pet that lives in the top bar

![Six views of PhoneGauge](bilder/ansichten-en.png)

The pictures show sample values.

## Setup

You need Windows 10 or 11 (64 bit), a phone with Android 5 or newer and a USB cable that carries data.

1. Go to the [latest version](https://github.com/danschreyer/PhoneGauge/releases/latest), download the file that ends in `Setup.exe` and start it.
2. Windows says “Windows protected your PC” because the file is not signed with a purchased certificate. Choose “More info”, then “Run anyway”.
3. Pick a language and follow the steps. The setup shows with pictures how to turn on USB debugging on the phone and downloads the drivers from their makers.

You can also use your everyday phone. In that case, leave the box that says the phone is only used for the display unchecked. If you leave the display, the phone stays yours until you plug it in again or restart the PC.

From then on PhoneGauge starts by itself whenever you sign in to Windows. To remove it, use “Installed apps” in Windows or the icon next to the clock.

It was made for a Samsung Galaxy A5 (2017) and has not been tried on other phones yet. If something does not work, please open an [issue](https://github.com/danschreyer/PhoneGauge/issues).

## Data

Everything stays on the PC (`%LOCALAPPDATA%\A5Monitor`) and the phone. Only lyrics searches at lrclib.net (title, artist, album, length), a ping measurement and the driver downloads use the internet. Shortly after it starts and then every twelve hours, the program asks api.github.com whether there is a new version. It sends only the name “PhoneGauge”, and GitHub sees the IP address, as with any request. A new version is downloaded only when you tap it on the phone. You can turn the check off on the phone behind the gear icon, under “New version”, “Check automatically”. If you connect lamps, it also talks to your own Home Assistant.

## Made with AI

Code, texts and icons were created with the help of AI (Claude by Anthropic). The idea, the choices and the tests on a real device are by [danschreyer](https://github.com/danschreyer).

## Building it yourself

- `android/build.sh` builds the app. It needs node with acorn, aapt and a JDK. The key that signs the released app is not in this repository. The script creates its own on first use, so an app built this way cannot be installed over the released one.
- `pc/` is the Windows program in C# with .NET 10. Put `A5Monitor.apk` and `PresentMon.exe` (2.6.1, x64) into `pc/payload/`, then run `dotnet publish -c Release`.
- `signieren.sh` adds the signature to the finished EXE. The program accepts no update without it. The key is not public. If you build it yourself, put your own into `pc/Updater.cs`.
- Languages are in `android/ui/sprachen/` and `pc/texte/`. The key is always the German text.
- `test/unit` checks the logic, the Python files in `test/` drive the phone page in Chrome.

## License

The code is under the [MIT license](LICENSE). Third-party parts and their licenses are listed in [LIZENZEN.txt](LIZENZEN.txt). PhoneGauge is not affiliated with any of the companies mentioned. Use it at your own risk.
