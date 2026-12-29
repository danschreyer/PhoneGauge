// Sammelt die deutschen Texte der Handy-Seite und setzt eine andere Sprache ein. Aufruf: node text.js <sprache> (liest sprachen/<sprache>.json) oder node text.js liste
var fs=require('fs'),a=require(process.env.ACORN||'acorn'),P=__dirname+'/';
var F=['app','extra','musik','mehr','haus','strom','namen','stimme','pixel','wasser','tasta','kino','bild','start'],KURZ=/^(So|Mo|Di|Mi|Do|Fr|Sa| T )$/;
// Kleingeschriebene Wörter erkennt die Regel unten nicht sicher, manche sind auch Kürzel im Programm. Diese hier sind Texte.
var KLEIN=[" holen", " einrichten", "letzte ", " U/min", "steht gerade", " GB frei", " GB eingebaut", " GB insgesamt", "alle 2", "alle 3", "PC an", " heute.", " zeigen", " GB frei.", "keins angeschlossen", "alle aus", "Am PC verbinden", "Am PC einrichten", "Am PC anmelden", "nicht erreichbar", "spielt mit", "plaudert mit", "arbeitet mit", "Na, trocken?", "angehalten", "keins", "Am PC", "An", "steht", "Zu", " % offen", " gestartet", "spielt hier", "eigentlich ", " heute, "];
function text(w){return KURZ.test(w)||KLEIN.indexOf(w)>=0||/[A-Za-zÄÖÜäöüß]{2,}/.test(w)&&(/[ÄÖÜäöüß„]/.test(w)||/(^|[^A-Za-z])[A-ZÄÖÜ][a-zäöüß]{2,}/.test(w)||/ [a-z]{2,} /.test(w)||/^ ?(von|leer|aus|an|nie|oder|und|je|bis|vor) ?$/.test(w))}
// Tags bleiben unberührt, übersetzt wird nur, was dazwischen steht. Ein Stück kann mitten in einem Tag anfangen.
function teile(s){var r=[],m=/^[^<>]*>/.exec(s);if(m&&/["=]|^>/.test(m[0])){r.push([0,m[0]]);s=s.slice(m[0].length)}else if(/^<[^>]*$/.test(s))return[[0,s]];
 s.split(/(<[^>]*>|<[^>]*$|&nbsp;)/).forEach(function(x){if(x)r.push([/^<|^&nbsp;/.test(x)?0:1,x])});return r}
function lauf(src,f){var out='',at=0;for(var t of a.tokenizer(src,{ecmaVersion:2020}))if(t.type.label==='string'){var n=teile(t.value).map(function(p){return p[0]&&text(p[1])?f(p[1]):p[1]}).join('');if(n!==t.value){out+=src.slice(at,t.start)+JSON.stringify(n);at=t.end}}return out+src.slice(at)}
var l=process.argv[2];
if(l==='liste'){var s={};F.forEach(function(f){lauf(fs.readFileSync(P+f+'.js','utf8'),function(x){s[x]=1;return x})});fs.writeFileSync(process.argv[3],Object.keys(s).join('\n'))}
else{var D=l==='de'?null:JSON.parse(fs.readFileSync(P+'sprachen/'+l+'.json','utf8')),fehlt={},js=F.map(function(f){return lauf(fs.readFileSync(P+f+'.js','utf8'),function(x){if(!D)return x;if(!(x in D)){fehlt[x]=1;return x}return D[x]})}).join('');
 if(Object.keys(fehlt).length){console.error('Ohne Übersetzung ('+l+'):\n'+Object.keys(fehlt).map(function(x){return JSON.stringify(x)}).join('\n'));process.exit(1)}
 process.stdout.write("var LANG='"+l+"';\n"+js)}
