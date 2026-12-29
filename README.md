<p align="center"><img src="bilder/titel-de.png" alt="PhoneGauge auf einem Handy: FPS, CPU, GPU, RAM und Musik"></p>

<p align="center"><b>Deutsch</b> · <a href="README.en.md">English</a></p>

# PhoneGauge

PhoneGauge macht aus einem alten Android-Handy eine Anzeige für deinen Windows-PC. Das Handy hängt am USB-Kabel, geht mit dem PC an und mit ihm wieder aus. Im Programm selbst heißt es noch „PC-Anzeige“.

**[Neueste Version herunterladen](https://github.com/danschreyer/PhoneGauge/releases/latest)** · [Alle Versionen](https://github.com/danschreyer/PhoneGauge/releases) · [Fotos](GALERIE.md) · [Was ist neu?](CHANGELOG.md)

## Was es kann

- FPS, Auslastung, Temperaturen, Lüfter und Stromverbrauch live, mit Verlauf
- Musik steuern, Songtexte mitlesen und jedes Programm einzeln bis 200 % lauter machen
- Spotify vom Handy aus auf ein anderes Gerät holen, zum Beispiel auf einen Lautsprecher
- Eigene Tasten für Programme, Tastenkürzel und Bildschirmfotos
- Soundboard und Stimmverzerrer, auch für Discord
- Bericht nach jedem Spiel, Spielzeit und Rekorde
- Windows-Benachrichtigungen am Handy sehen, ein Tipp öffnet das Programm dazu am PC
- Home Assistant bedienen: Lampen mit Farbring, Heizung, Rollos, Schalter, Szenen und Medien
- Stromverbrauch mit Verlauf und Kosten, vom PC geschätzt oder von einem Zähler aus Home Assistant
- Eine Startseite, bei der du jede Kachel selbst bestimmst
- Eigene Namen für Kacheln, Tasten, Programme, Tongeräte, Lampen und fast alles andere
- Wecker, Timer und Erinnerung ans Trinken
- Pixel, ein kleines Haustier, das oben in der Leiste wohnt

![Sechs Ansichten von PhoneGauge](bilder/ansichten-de.png)

**[Alle Fotos ansehen](GALERIE.md)**

## Home Assistant und Strom

Wenn du [Home Assistant](https://www.home-assistant.io) hast, holst du deine Geräte aufs Handy. Tippen schaltet ein Gerät um, Halten zeigt alles, was es kann. Bei einer bunten Lampe geht so gleich der Farbring auf, auch auf der Startseite und auf deinen eigenen Tasten. Beim Strom suchst du die Quelle aus und siehst dann von den letzten sechs Stunden bis insgesamt, wann wie viel verbraucht wurde und was es gekostet hat. Jeden Wert aus Home Assistant kannst du auch auf die Startseite legen.

Verbunden wird am PC, mit der Adresse von Home Assistant und einem Zugangsschlüssel. Ohne Home Assistant geht alles andere genauso, und der Strom vom PC wird geschätzt.

![Startseite mit eigenen Werten, Geräte, Farbring und Stromverlauf](bilder/zuhause-de.png)

## Spotify und eigene Namen

Unter „Musik und Ton“ steht, wo Spotify gerade spielt. Ein Tipp darauf zeigt deine Geräte, und du kannst die Musik dorthin schicken und dort lauter oder leiser machen. Dafür brauchst du Spotify Premium und eine eigene kostenlose Client ID von Spotify. Ein Fenster am PC führt dich einmal durch die Anmeldung. Ausprobiert ist das bisher nur mit einem nachgebauten Spotify.

Umbenennen geht am Handy unter dem Zahnrad bei „Namen“. Bei vielen Dingen reicht es auch, wenn du sie hältst. Den alten Namen bekommst du jederzeit zurück.

<table>
<tr>
<td width="50%"><img src="bilder/de/spotify-alexa.jpg" alt="Spotify spielt auf einem anderen Gerät"><br>Spotify spielt auf einem anderen Gerät</td>
<td width="50%"><img src="bilder/de/namen.jpg" alt="Alle Namen an einer Stelle"><br>Alle Namen an einer Stelle</td>
</tr>
</table>

## Aussehen

Es gibt zwölf Hintergründe, vom Polarlicht bis zur Stadt bei Nacht, und du kannst auch ein eigenes Bild nehmen. Farbe, Stärke und Tempo stellst du selbst ein. Dazu kommen fertige Designs, Schriften, Ecken und Kachelarten. Das alles findest du am Handy unter dem Zahnrad.

![Vier Hintergründe, die Auswahl und die Begrüßung](bilder/aussehen-de.png)

Die Bilder zeigen Beispielwerte.

## Einrichten

Du brauchst Windows 10 oder 11 (64 Bit), ein Handy ab Android 5 und ein USB-Kabel, das auch Daten überträgt.

1. Bei der [neuesten Version](https://github.com/danschreyer/PhoneGauge/releases/latest) die Datei herunterladen, die auf `Setup.exe` endet, und starten.
2. Windows meldet „Der Computer wurde durch Windows geschützt“, weil die Datei nicht mit einem gekauften Zertifikat unterschrieben ist. Auf „Weitere Informationen“ und dann auf „Trotzdem ausführen“ klicken.
3. Sprache wählen und den Schritten folgen. Das Setup zeigt mit Bildern, wie man am Handy das USB-Debugging einschaltet, und lädt die nötigen Treiber bei den Herstellern.

Das Handy darf auch dein normales sein. Lass dann in der Einrichtung den Haken bei „Das Handy ist nur noch für die Anzeige da“ weg. Wer die Anzeige verlässt, hat bis zum nächsten Anstecken oder PC-Start seine Ruhe.

Danach startet PhoneGauge bei jeder Anmeldung in Windows von selbst. Entfernen geht in Windows unter „Installierte Apps“ oder über das Symbol neben der Uhr.

Entwickelt wurde es für ein Samsung Galaxy A5 (2017). Auf anderen Handys ist es noch nicht ausprobiert. Wenn etwas nicht klappt, schreib es bitte unter [Issues](https://github.com/danschreyer/PhoneGauge/issues).

## Neue Versionen

Ab Version 3.3 schaut das Programm selbst nach, ob es etwas Neues gibt. Dann steht oben am Handy eine grüne Taste. Ein Tipp darauf lädt die neue Version, prüft ihre Unterschrift und richtet sie am PC und am Handy ein. Läuft sie nicht, kommt die alte von selbst zurück. Wer 3.2 oder älter hat, richtet die neue Version noch einmal von Hand ein.

## Daten

Alles bleibt auf dem PC (`%LOCALAPPDATA%\A5Monitor`) und dem Handy. Ins Internet gehen nur die Suche nach Songtexten bei lrclib.net (Titel, Interpret, Album, Länge), eine Ping-Messung und der Download der Treiber. Kurz nach dem Start und dann alle zwölf Stunden fragt das Programm bei api.github.com, ob es eine neue Version gibt. Mitgeschickt wird dabei nur der Name „PhoneGauge“, und GitHub sieht wie bei jedem Aufruf die IP-Adresse. Geladen wird eine neue Version erst, wenn du am Handy darauf tippst. Abschalten kann man das am Handy unter dem Zahnrad bei „Neue Version“, „Von selbst nachschauen“. Wer Home Assistant verbindet: Der PC spricht direkt mit der Adresse, die du einträgst. Er holt die Liste der Geräte, das Energie-Dashboard, den Verlauf der gewählten Stromquelle und die Werte, die gerade am Handy zu sehen sind, und schickt, was du schaltest. Der Zugangsschlüssel liegt verschlüsselt am PC und kommt nie aufs Handy. Wer sich bei Spotify anmeldet: Der PC fragt bei accounts.spotify.com und api.spotify.com nach deinen Geräten und nach dem, was dort läuft, und schickt, was du steuerst. Albumbilder kommen von scdn.co. Auch dieser Schlüssel bleibt verschlüsselt am PC.

## Mit KI gemacht

Programmcode, Texte und Symbole sind mit Hilfe von KI entstanden (Claude von Anthropic). Idee, Auswahl und Tests am eigenen Gerät stammen von [danschreyer](https://github.com/danschreyer).

## Selbst bauen

- `android/build.sh` baut die App. Gebraucht werden node mit acorn, aapt und ein JDK. Der Schlüssel, mit dem die fertige App unterschrieben ist, liegt nicht hier. Das Skript erzeugt beim ersten Mal einen eigenen, eine so gebaute App lässt sich deshalb nicht über die fertige installieren.
- `pc/` ist das Windows-Programm in C# mit .NET 10. Vorher `A5Monitor.apk` und `PresentMon.exe` (2.6.1, x64) nach `pc/payload/` legen, dann `dotnet publish -c Release`.
- `signieren.sh` hängt die Unterschrift an die fertige EXE, ohne die das Programm kein Update annimmt. Der Schlüssel dazu ist nicht öffentlich. Wer selbst baut, trägt in `pc/Updater.cs` einen eigenen ein.
- Sprachen liegen in `android/ui/sprachen/` und `pc/texte/`. Der Schlüssel ist immer der deutsche Text.
- `test/unit` prüft die Logik, die Python-Dateien in `test/` bedienen die Handy-Seite in Chrome.

## Lizenz

Der Code steht unter der [MIT-Lizenz](LICENSE). Teile von anderen und ihre Lizenzen stehen in [LIZENZEN.txt](LIZENZEN.txt). PhoneGauge gehört zu keiner der genannten Firmen. Die Nutzung ist auf eigenes Risiko.
