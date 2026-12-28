#!/bin/bash
# Setzt die Handy-Seite aus ihren Teilen zusammen, je Sprache eine Datei. Braucht node und acorn (npm i acorn, Pfad in ACORN).
# Neue Sprache: sprachen/xx.json anlegen (Schlüssel ist der deutsche Text), unten eintragen, in MainActivity und pc/Lang.cs ergänzen.
set -euo pipefail
cd "$(dirname "$0")"
for L in de en; do
  JS=$(mktemp); node text.js $L > "$JS"
  N=index.html; T=PC-Anzeige; [ $L = de ] || { N=index.$L.html; T="PC Display"; }
  { printf '<!DOCTYPE html>\n<html lang="%s"><head><meta charset="utf-8">\n<meta name="viewport" content="width=device-width,initial-scale=1,user-scalable=no">\n<title>%s</title>\n<style>\n' $L "$T"; cat style.css extra.css pixel.css wasser.css tasta.css kino.css bild.css haus.css; printf '</style></head><body>\n'; cat body.html; printf '<script>\n(function(){\n'; cat "$JS"; printf '})();\n</script></body></html>\n'; } > ../assets/$N; rm "$JS"
done
