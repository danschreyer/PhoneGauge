# PC-Anzeige / PC Display

*English below.*

Ein altes Android-Handy hängt per USB am Windows-PC und zeigt live FPS, Auslastung, Temperaturen, Lüfter und Musik. Dazu gibt es Tasten für Lautstärke, Programme, Soundboard und Lampen. Es geht mit dem PC an und wieder aus.

## Einrichten
`PC-Anzeige-3.0-Setup.exe` starten, Sprache wählen und den Schritten folgen. Das Programm lädt die Treiber beim Hersteller und zeigt mit Bildern, wie man das USB-Debugging am Handy einschaltet. Gebraucht werden Windows 10 oder 11 (64 Bit), ein Handy ab Android 5 und ein Datenkabel.

Die Datei ist nicht mit einem gekauften Zertifikat unterschrieben. Windows zeigt deshalb beim ersten Start „Der Computer wurde durch Windows geschützt“. Über „Weitere Informationen“ und „Trotzdem ausführen“ geht es weiter.

Entfernen: in Windows unter „Installierte Apps“ oder über das Symbol neben der Uhr.

## Daten
Alles bleibt auf dem PC (`%LOCALAPPDATA%\A5Monitor`) und dem Handy. Ins Internet geht nur die Suche nach Songtexten bei lrclib.net (Titel, Interpret, Album, Länge), eine Ping-Messung und auf Wunsch der Download der Treiber.

## Setup
Run `PC-Anzeige-3.0-Setup.exe`, pick a language and follow the steps. The program downloads the drivers from their makers and shows with pictures how to turn on USB debugging. You need Windows 10 or 11 (64 bit), a phone with Android 5 or newer and a USB data cable.

The file is not signed with a purchased certificate, so Windows shows “Windows protected your PC” on first start. Choose “More info” and “Run anyway”. To remove it, use “Installed apps” in Windows or the icon next to the clock.

All data stays on the PC and the phone. Only lyrics searches at lrclib.net (title, artist, album, length), a ping measurement and driver downloads use the internet.

## Bauen / Build
- `android/build.sh` baut die App (braucht node mit acorn, aapt, JDK). `android/signing.keystore` ist der Schlüssel der App. Er gehört nie in ein öffentliches Paket, und ohne ihn lassen sich neue Versionen nicht über alte installieren.
- `pc/`: C#, .NET 10. `A5Monitor.apk` und `PresentMon.exe` (2.6.1, x64) nach `pc/payload/` legen, dann `dotnet publish -c Release`.
- Sprachen: `android/ui/sprachen/xx.json` und `pc/texte/xx.json`, Schlüssel ist der deutsche Text. `join.sh` und `pc/texte/pruefen.py` melden, was fehlt.
- `test/`: `unit` prüft die Logik, die Python-Dateien bedienen die Handy-Seite in Chrome. `packen.sh` legt eine fertige Version ab.

Fremde Teile und ihre Lizenzen: `LIZENZEN.txt`
