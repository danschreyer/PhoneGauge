# PC-Anzeige für das Galaxy A5 (2017)

`PC-Anzeige-Einrichten.exe` am PC doppelklicken und den Schritten folgen. Mehr braucht es nicht.

## Aufbau
- `android/`: App (`build.sh` baut die APK). Zeigt `assets/index.html` und holt die Werte über das USB-Kabel (adb reverse, Port 47800).
- `pc/`: Windows-Programm in C# (.NET 10). `dotnet publish -c Release` baut die eine EXE. Sie ist Einrichtung und Dauerprogramm zugleich. Vorher müssen `PawnIO_setup.exe`, `PresentMon.exe` (2.6.1, x64) und `A5Monitor.apk` in `pc/payload/` liegen.
- `test/`: `unit` prüft die Logik, `shot.py` macht Bilder der Anzeige.
- `android/signing.keystore`: Schlüssel der App. Ohne ihn lassen sich spätere Versionen nicht über die alte installieren.

## Am PC
Installiert nach `C:\Program Files\A5Monitor`, startet über die Windows-Aufgabe `A5Monitor` bei der Anmeldung.
Protokoll und Schlüssel liegen in `%LOCALAPPDATA%\A5Monitor`.

## Tagebuch und Extras
`pc/Diary.cs` sammelt Tage, Spielzeiten und Rekorde in `tagebuch.json`, `pc/Extras.cs` misst Netz und Ping und beendet Programme auf Wunsch vom Handy. Die Handy-Seite entsteht aus den Teilen in `android/ui`. `test/shot.py` und `test/neu.py` bedienen sie in Chrome, `packen.sh` legt eine fertige Version ab.

## Musik, Soundboard und Tasten
`pc/Sound.cs` misst Balken und Pegel (nur solange das Handy danach fragt), schaltet Geräte um und spielt das Soundboard aus `Dokumente\PC-Anzeige Geräusche`. Damit Freunde mithören, lädt es auf Wunsch den Treiber VB-CABLE (Donationware, https://vb-audio.com/Cable/) beim Hersteller, prüft die Unterschrift und öffnet dessen Einrichtung. `pc/Lyrics.cs` holt Songtexte von lrclib.net, `pc/Deck.cs` und `pc/KeyNames.cs` starten Programme und drücken Tastenkürzel. Am Handy steckt das alles in `android/ui/musik.js`, geprüft mit `test/musik.py`.

## Nachrichten, Lampen, Akkus
`pc/Toasts.cs` reicht Windows-Benachrichtigungen ans Handy weiter, ihr Inhalt steht nie im Protokoll. `pc/Home.cs` steuert Lampen über die REST-Schnittstelle von Home Assistant; Adresse und Schlüssel gibt man im Fenster aus `pc/LampForm.cs` ein, der Schlüssel liegt mit dem Windows-Konto verschlüsselt in `homeassistant.json`. `pc/Battery.cs` liest den Akkustand von Bluetooth-Geräten. Am Handy: `android/ui/mehr.js`, geprüft mit `test/mehr.py`.

## Lautstärke bis 200 %
Windows erlaubt pro Programm höchstens 100 %. `pc/Mixer.cs` stellt für mehr das Gerät lauter und alle anderen Programme im selben Maß leiser. Der Stand liegt in `lautstaerke.json`, Beenden und Entfernen stellen alles zurück.

## Fremde Teile
LibreHardwareMonitorLib (MPL 2.0), PawnIO, PresentMon (MIT), NAudio (MIT), Android Platform Tools (Download von Google).
