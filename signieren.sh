#!/bin/bash
# Hängt die Unterschrift an eine fertige EXE. Ohne sie nimmt kein Programm die Datei als neue Version an. Aufruf: signieren.sh <exe>
set -euo pipefail
K="$(dirname "$0")/pc/update.keystore"
[ "$(tail -c 8 "$1" | tr -d '\0')" != PGSIGN01 ] || { echo "schon unterschrieben"; exit 0; }
S=$(mktemp); openssl dgst -sha256 -sign "$K" -out "$S" "$1"; N=$(stat -c %s "$S")
{ cat "$S"; printf "\\x$(printf %02x $((N&255)))\\x$(printf %02x $((N>>8)))PGSIGN01"; } >> "$1"; rm "$S"
