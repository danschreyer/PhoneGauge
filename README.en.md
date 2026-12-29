<p align="center"><img src="bilder/titel-en.png" alt="PhoneGauge on a phone: FPS, CPU, GPU, RAM and music"></p>

<p align="center"><a href="README.md">Deutsch</a> · <b>English</b></p>

# PhoneGauge

PhoneGauge turns an old Android phone into a display for your Windows PC. The phone sits on a USB cable, wakes up with the PC and goes dark with it. Inside the program it is still called “PC Display”.

**[Download the latest version](https://github.com/danschreyer/PhoneGauge/releases/latest)** · [All versions](https://github.com/danschreyer/PhoneGauge/releases) · [Pictures](GALLERY.md) · [Changelog (German)](CHANGELOG.md)

## What it does

- Live FPS, load, temperatures, fans and power draw, with history
- Control music, follow lyrics and set the volume of each program, up to 200 %
- Move Spotify to another device from the phone, for example to a speaker
- Your own keys for programs, shortcuts and screenshots
- Soundboard and voice changer, also for Discord
- A report after every game, play time and records
- See Windows notifications on the phone, one tap opens the program on the PC
- Control Home Assistant: lamps with a color ring, heating, blinds, switches, scenes and media
- Power usage with history and cost, estimated for the PC or from a meter in Home Assistant
- A home page where you decide what each tile shows
- Your own names for tiles, buttons, programs, sound devices, lamps and almost everything else
- Alarm, timer and a reminder to drink
- Pixel, a small pet that lives in the top bar

![Six views of PhoneGauge](bilder/ansichten-en.png)

**[See all pictures](GALLERY.md)**

## Home Assistant and power

If you have [Home Assistant](https://www.home-assistant.io), you can bring your devices to the phone. Tap a device to switch it, hold it to see everything it can do. Holding a colored lamp opens the color ring right away, also on the home page and on your own buttons. For power, you pick the source and then see when how much was used and what it cost, from the last six hours to all time. You can also put any value from Home Assistant on the home page.

You connect it on the PC with the address of your Home Assistant and an access token. Everything else works without Home Assistant, and the power draw of the PC is estimated.

![Home page with your own values, devices, color ring and power history](bilder/zuhause-en.png)

## Spotify and your own names

“Music and sound” shows where Spotify is playing. Tap it to see your devices, send the music there and change the volume. You need Spotify Premium and your own free Client ID from Spotify. A window on the PC guides you through signing in once. So far this has only been tested with a simulated Spotify.

You can rename things on the phone behind the gear icon, under “Names”. For many things it is enough to hold them. You can always go back to the original name.

<table>
<tr>
<td width="50%"><img src="bilder/en/spotify-alexa.jpg" alt="Spotify plays on another device"><br>Spotify plays on another device</td>
<td width="50%"><img src="bilder/en/namen.jpg" alt="All names in one place"><br>All names in one place</td>
</tr>
</table>

## Looks

There are twelve backgrounds, from northern lights to a city at night, and you can use your own picture too. You set the color, strength and speed. There are also ready-made designs, fonts, corners and tile styles. You find all of it on the phone behind the gear icon.

![Four backgrounds, the selection and the greeting](bilder/aussehen-en.png)

The pictures show sample values.

## Setup

You need Windows 10 or 11 (64 bit), a phone with Android 5 or newer and a USB cable that carries data.

1. Go to the [latest version](https://github.com/danschreyer/PhoneGauge/releases/latest), download the file that ends in `Setup.exe` and start it.
2. Windows says “Windows protected your PC” because the file is not signed with a purchased certificate. Choose “More info”, then “Run anyway”.
3. Pick a language and follow the steps. The setup shows with pictures how to turn on USB debugging on the phone and downloads the drivers from their makers.

You can also use your everyday phone. In that case, leave the box that says the phone is only used for the display unchecked. If you leave the display, the phone stays yours until you plug it in again or restart the PC.

From then on PhoneGauge starts by itself whenever you sign in to Windows. To remove it, use “Installed apps” in Windows or the icon next to the clock.

It was made for a Samsung Galaxy A5 (2017) and has not been tried on other phones yet. If something does not work, please open an [issue](https://github.com/danschreyer/PhoneGauge/issues).

## New versions

From version 3.3 on, the program checks for new versions itself. When there is one, a green button appears at the top of the phone. One tap downloads it, checks its signature and installs it on the PC and the phone. If it does not run, the old version comes back by itself. If you have 3.2 or older, install the new version by hand once.

## Data

Everything stays on the PC (`%LOCALAPPDATA%\A5Monitor`) and the phone. Only lyrics searches at lrclib.net (title, artist, album, length), a ping measurement and the driver downloads use the internet. Shortly after it starts and then every twelve hours, the program asks api.github.com whether there is a new version. It sends only the name “PhoneGauge”, and GitHub sees the IP address, as with any request. A new version is downloaded only when you tap it on the phone. You can turn the check off on the phone behind the gear icon, under “New version”, “Check automatically”. If you connect Home Assistant, the PC talks directly to the address you enter. It fetches the list of devices, the energy dashboard, the history of the chosen power source and the values currently shown on the phone, and it sends what you switch. The access token is stored encrypted on the PC and never reaches the phone. If you sign in to Spotify, the PC asks accounts.spotify.com and api.spotify.com for your devices and what is playing there, and it sends what you control. Album covers come from scdn.co. This key also stays encrypted on the PC.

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
