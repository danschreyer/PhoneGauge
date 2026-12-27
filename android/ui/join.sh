#!/bin/bash
# Setzt die Handy-Seite aus ihren Teilen zusammen.
cd "$(dirname "$0")"
{ printf '<!DOCTYPE html>\n<html lang="de"><head><meta charset="utf-8">\n<meta name="viewport" content="width=device-width,initial-scale=1,user-scalable=no">\n<title>PC-Anzeige</title>\n<style>\n'; cat style.css extra.css; printf '</style></head><body>\n'; cat body.html; printf '<script>\n(function(){\n'; cat app.js extra.js musik.js mehr.js start.js; printf '})();\n</script></body></html>\n'; } > ../assets/index.html
