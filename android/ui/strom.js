/* ========== Strom: Quelle, Verlauf, Kosten ========== */
// Eine Quelle ist entweder der PC (geschätzt) oder ein Zähler und ein Leistungsmesser aus Home Assistant. PD merkt sich die Antworten je Zeitraum.
var PS2=null,PD={},PW={r:'d',o:0,m:'wh',i:null};
var MON=['Januar','Februar','März','April','Mai','Juni','Juli','August','September','Oktober','November','Dezember'],WTAG=['So','Mo','Di','Mi','Do','Fr','Sa'];
function powHa(){return !!(CFG.pow.e||CFG.pow.p)}
function powId(){return 'h:'+(CFG.pow.e||CFG.pow.p)}
function powName(){return powHa()?CFG.names[powId()]||CFG.pow.n||'Home Assistant':'PC, geschätzt'}
function powKey(r,o){return powHa()?(CFG.pow.e||'-')+' '+(CFG.pow.p||'-')+' '+(CFG.pow.pr||'-')+' '+r+' '+o:'pc - - '+(r==='h'?'d':r)+' '+o}
function powGet(r,o,old){var q=powKey(r,o),e=PD[q];if(!e||!e.t||Date.now()-e.t>(o&&!(e.v&&e.v.err)?600000:old||60000)){PD[q]={v:e&&e.v,t:Date.now()};send('pow '+q)}return PD[q].v||null}
function powGot(v){if(!v)return;PD[v.q]={v:v,t:Date.now()};var k=Object.keys(PD);if(k.length>40)k.sort(function(a,b){return PD[a].t-PD[b].t}).slice(0,20).forEach(function(q){delete PD[q]});if(sheet&&sheet.k==='strom')stromDraw();else if(last&&!sheet)render(last)}
// Watt gerade: vom Leistungsmesser, sonst aus dem Zähler der letzten Minuten
function powNow(d){if(!powHa())return d.x?d.x.w:null;if(CFG.pow.p&&HV[CFG.pow.p]){var t=HV[CFG.pow.p],n=haNum(t);return n===null?null:t.u==='kW'?n*1000:t.u==='MW'?n*1e6:t.u==='mW'?n/1000:n}var e=PD[powKey('d',0)];return e&&e.v&&has(e.v.now)?e.v.now:null}
function powToday(){if(!powHa())return last&&last.x?{wh:last.x.day.wh,c:null}:null;var v=powGet('d',0,120000);return v&&has(v.wh)?v:null}
function cents(v){return v.cur&&CUR[v.cur.toLowerCase()]?v.cur.toLowerCase():CFG.cur}
function cash(n,k){var c=CUR[k||CFG.cur]||CUR.eur,s=num(n,2);return c[2]?c[0]+s:s+' '+c[0]}
function costOf(q,v){return has(q.c)?q.c:has(q.wh)?q.wh/1000*CFG.price/100:null}
function kwh(w){return num(w/1000,Math.abs(w)>=100000?0:Math.abs(w)>=10000?1:Math.abs(w)<100&&w?3:2)}
function watt(w){return Math.abs(w)>=1000?num(w/1000,2)+' kW':num(w,Math.abs(w)<10&&w%1?1:0)+' W'}
function moneyNow(){var t=powToday();return t?'<b>'+(has(t.c)?cash(t.c,cents(t)):cash(t.wh/1000*CFG.price/100))+'</b> <span class="sub">'+kwh(t.wh)+' kWh</span>':'–'}
function sdate(t){return t.getDate()+'.'+(t.getMonth()+1)+'.'}
function clk(t){return hhmm(pad2(t.getHours())+':'+pad2(t.getMinutes()))}
function slotName(r,a,b){var t=new Date(a),e=new Date(b);return r==='h'||r==='d'?clk(t)+' bis '+clk(e):r==='y'?MON[t.getMonth()]:r==='a'?String(t.getFullYear()):WTAG[t.getDay()]+', '+sdate(t)}
function slotTick(r,a,i,n){var t=new Date(a);return r==='h'?i%12===0?clk(t):'':r==='d'?i%3===0?String(t.getHours()):'':r==='w'?WTAG[t.getDay()]:r==='m'?(i+1)%5===0||i===0?String(i+1):'':r==='y'?MON[i].slice(0,3):String(t.getFullYear())}
function rangeName(r,o,v){var n=new Date(),t;if(r==='d'){t=new Date(n.getFullYear(),n.getMonth(),n.getDate()-o);return o===0?'Heute':o===1?'Gestern':WTAG[t.getDay()]+', '+sdate(t)}if(r==='m'){t=new Date(n.getFullYear(),n.getMonth()-o,1);return MON[t.getMonth()]+' '+t.getFullYear()}if(r==='y')return String(n.getFullYear()-o);if(r==='a')return 'Alle Jahre';
 if(r==='w'){t=new Date(n.getFullYear(),n.getMonth(),n.getDate()-(n.getDay()+6)%7-7*o);var e=new Date(t.getTime()+6.5*864e5);return o===0?'Diese Woche':o===1?'Letzte Woche':sdate(t)+' bis '+sdate(e)}
 t=new Date(n.getFullYear(),n.getMonth(),n.getDate(),n.getHours()+1-6*o-6);return(o?WTAG[t.getDay()]+', ':'')+clk(t)+' bis '+clk(new Date(t.getTime()+216e5))}
var PR=[['h','6 Std'],['d','Tag'],['w','Woche'],['m','Monat'],['y','Jahr'],['a','Insgesamt']];
function strom(at){closepop();if(note)noteOff();open({k:'strom',re:function(){strom()},html:function(){return headBar('Strom','','<div class="opt src" data-tap="powset"><svg viewBox="0 0 24 24"><path d="'+P.bolt+'"/></svg><span id="sts"></span></div><div class="ib" data-tap="powlive">'+svg('eye')+'</div><div class="ib" data-tap="powset">'+svg('tune')+'</div>')+
 '<div class="chips" id="stc"></div><div class="body"><div class="card zoom"><div class="rng" id="str"></div><div class="pgo"><div class="ib" data-tap="powgo:1">'+svg('back')+'</div><div id="stn"></div><div class="ib flip" data-tap="powgo:-1" id="stf">'+svg('back')+'</div></div><canvas id="stb"></canvas></div><div class="card side"><h2 id="stl1"></h2><div class="scroll" id="stl"></div></div></div>'},
 ready:function(){stromDraw()},draw:function(){stromDraw()}},at)}
function stromDraw(){if(!$('stb'))return;if(PW.r==='h'&&!powHa())PW.r='d';var v=powGet(PW.r,PW.o),t=powToday(),sel=v&&PW.i!==null&&v.s[PW.i]||null,k=v?cents(v):CFG.cur,now=last?powNow(last):null,s=sel||v,sum=s&&has(s.wh)?s.wh:null,co=s?costOf(s,v):null,top=sel?sel.m:v&&v.top;
 txt($('sts'),esc(powName()));txt($('str'),PR.map(function(r){return r[0]==='h'&&!powHa()?'':'<div data-tap="powr:'+r[0]+'" class="'+(PW.r===r[0]?'on':'')+'">'+r[1]+'</div>'}).join(''));
 var nm=rangeName(PW.r,PW.o);txt($('stn'),nm);$('stf').style.visibility=PW.o?'':'hidden';$('stf').previousSibling.previousSibling.style.visibility=PW.r==='a'?'hidden':'';
 var wh=sel?slotName(PW.r,sel.t,v.s[PW.i+1]?v.s[PW.i+1].t:v.b):nm;
 txt($('stc'),[['','Gerade',has(now)?watt(now):'–'],['wh','Verbrauch, '+wh,has(sum)?kwh(sum)+' kWh':'–'],['c','Kosten, '+wh,has(co)?cash(co,k):'–'],['w',has(top)&&v.topAt&&!sel?'Höchstens, '+(PW.r==='d'||PW.r==='h'?clk(new Date(v.topAt)):WTAG[new Date(v.topAt).getDay()]+', '+sdate(new Date(v.topAt))+(PW.r==='w'||PW.r==='m'?' '+clk(new Date(v.topAt)):'')):'Höchstens',has(top)?watt(top):sel&&has(sel.w)?watt(sel.w):'–']].map(function(c){return '<div class="chip'+(c[0]&&PW.m===c[0]?' on':'')+'" data-tap="'+(c[0]?'powm:'+c[0]:'powlive')+'"'+(PW.m===c[0]?' style="border-color:'+ORNG+'"':'')+'><span>'+c[1]+'</span><b>'+c[2].replace(/ (\S+)$/,'<small> $1</small>')+'</b></div>'}).join(''));
 txt($('stl1'),PW.m==='c'?'Wann wie viel, Kosten':PW.m==='w'?'Wann wie viel, Leistung':'Wann wie viel');
 if(!v||v.err){txt($('stl'),'<div class="hint">'+(v?esc(v.err):'Wird geholt …')+'</div>'+(v&&powHa()?opt('Andere Quelle','powset'):''));fit($('stb'));return}
 var rows=v.s.map(function(q,i){return{q:q,i:i}}).filter(function(x){return has(x.q.wh)}).reverse();
 txt($('stl'),rows.map(function(x){var q=x.q,c=costOf(q,v);return '<div class="row pk'+(PW.i===x.i?' on':'')+'" data-tap="powi:'+x.i+'"><span class="n">'+slotName(PW.r,q.t,v.s[x.i+1]?v.s[x.i+1].t:v.b)+'</span><span class="v">'+(PW.m==='w'?'<b>'+(has(q.w)?watt(q.w):'–')+'</b>'+(has(q.m)?'<small>bis '+watt(q.m)+'</small>':''):PW.m==='c'?'<b>'+cash(c,k)+'</b><small>'+kwh(q.wh)+' kWh</small>':'<b>'+kwh(q.wh)+'</b> kWh<small>'+cash(c,k)+'</small>')+'</span></div>'}).join('')||'<div class="hint">'+(powHa()?'Aus dieser Zeit hat Home Assistant keine Werte.':PW.r==='d'?'Für diesen Tag gibt es keine Stundenwerte. Der PC schreibt sie seit Version 3.4 mit.':'Aus dieser Zeit gibt es noch keine Werte.')+'</div>');
 stromBars($('stb'),v,k)}
function stromBars(c,v,k){var x=fit(c);if(!x)return;var u=rem(),n=v.s.length,L=6.4*u,R=1.4*u,top=1.6*u,H=x.h-3.2*u,w=(x.w-L-R)/n,m=0,f=function(q){return PW.m==='wh'?has(q.wh)?q.wh/1000:null:PW.m==='c'?costOf(q,v):q.w};
 v.s.forEach(function(q){m=Math.max(m,f(q)||0,PW.m==='w'&&q.m||0)});m=nice(Math.max(m,PW.m==='w'?10:.01));var d=PW.m==='w'?m<=4?1:0:m<=.04?3:m<=.4?2:m<=4?2:m<=40?1:0;
 x.font=1.6*u+'px Roboto,sans-serif';x.textBaseline='middle';for(var g=0;g<=4;g++){var y=H-(H-top)*g/4;x.strokeStyle=GRID;x.lineWidth=1;x.beginPath();x.moveTo(L,y);x.lineTo(x.w-R,y);x.stroke();x.fillStyle='#8f8f96';x.textAlign='right';x.fillText(num(m*g/4,d),L-.9*u,y)}
 function bar(l,bw,h,col){if(h<=0)return;var r=Math.min(.6*u,h,bw/2);x.fillStyle=col;x.beginPath();x.moveTo(l,H);x.lineTo(l,H-h+r);x.arcTo(l,H-h,l+r,H-h,r);x.lineTo(l+bw-r,H-h);x.arcTo(l+bw,H-h,l+bw,H-h+r,r);x.lineTo(l+bw,H);x.fill()}
 x.textAlign='center';v.s.forEach(function(q,i){var bw=Math.min(w*(n>40?.86:.74),7*u),l=L+i*w+(w-bw)/2,z=f(q),on=PW.i===null||PW.i===i;if(PW.m==='w'&&has(q.m))bar(l,bw,(H-top)*q.m/m,rgba(ORNG,on?.3:.14));if(has(z))bar(l,bw,(H-top)*z/m,on?ORNG:rgba(ORNG,.42));var s=slotTick(PW.r,q.t,i,n);if(s){x.fillStyle='#a9a9ae';x.fillText(s,Math.min(x.w-2*u,l+bw/2),H+1.7*u)}});
 c._n=n;c._L=L;c._w=w}
function powAt(at){var c=$('stb'),v=powGet(PW.r,PW.o);if(!c||!at||!c._w||!v)return;var i=Math.floor((at[0]-c.getBoundingClientRect().left-c._L)/c._w);powi(i>=0&&i<c._n&&has(v.s[i]&&v.s[i].wh)?i:null)}
function powi(i){PW.i=i===null||PW.i===+i?null:+i;stromDraw()}

/* ---------- Quelle und Preis ---------- */
var GRP={netz:'Vom Netz',haus:'Ganzes Haus',solar:'Solar und Einspeisung',geraet:'Einzelne Geräte',andere:'Weitere Zähler'};
function powset(){if(!PS2||Date.now()-PS2.t>30000)send('powsrc');popup('Stromquelle und Preis',function(){var v=PS2&&PS2.v,h=set('Quelle',opt('PC, geschätzt','powsrc:-1','',!powHa()));
 if(!v)h+='<div class="hint">Home Assistant wird gefragt …</div>';else if(!v.set)h+=set('Home Assistant',opt('Am PC verbinden','lampsetup'))+'<div class="hint">Mit Home Assistant kannst du hier jeden Stromzähler und jede Steckdose mit Messung auswählen.</div>';else if(v.err)h+='<div class="hint">'+esc(v.err)+'</div>';
 else{Object.keys(GRP).forEach(function(g){var l=v.l.map(function(s,i){return{s:s,i:i}}).filter(function(x){return x.s.g===g});if(l.length)h+=set(GRP[g],l.map(function(x){return opt(esc(nm('h:'+(x.s.e||x.s.p),x.s.n))+(x.s.e?'':' <small>nur Watt</small>'),'powsrc:'+x.i,'',powHa()&&(CFG.pow.e||'')===(x.s.e||'')&&(CFG.pow.p||'')===(x.s.p||''))}).join(''))});if(!v.l.length)h+='<div class="hint">Home Assistant kennt noch keinen Stromzähler.</div>'}
 if(powHa()&&v&&v.set&&(v.dash||v.pr.length))h+=set('Preis nehmen',opt('Fest eingestellt','powpr:','',!CFG.pow.pr)+(v.dash?opt('Vom Energie-Dashboard','powpr:*','',CFG.pow.pr==='*'):'')+v.pr.map(function(p){return opt(esc(p.n)+' <small>'+esc(p.v)+'</small>','powpr:'+p.k,'',CFG.pow.pr===p.k)}).join(''));
 return h+(powHa()?nrow(powId()):'')+(powHa()&&CFG.pow.pr?'':priceRows())+'<div class="hint">'+(powHa()?'Wechselt der Preis im Lauf vom Tag, rechnet der PC jede Stunde mit ihrem eigenen Preis.':'Der PC zählt Prozessor und Grafikkarte und schätzt rund 30 W für den Rest. Der Monitor ist nicht dabei.')+'</div>'})}
function powsrc(i){var s=+i<0?null:PS2.v.l[+i],o=CFG.pow;o.e=s&&s.e||'';o.p=s&&s.p||'';o.n=s?s.n:'';o.g=s?s.g:'';if(!s)o.pr='';else if(!o.pr&&PS2.v.dash)o.pr='*';if(M.pw.h)M.pw.h=null;PW.i=null;if(!powHa()&&PW.r==='h')PW.r='d';changed();haWatch();if(sheet&&sheet.k==='strom')stromDraw()}
/* Kachel für die Startseite */
function stromHtml(i,a){return '<div class="card tile" id="t'+i+'"'+a+'><h2>'+tname('strom')+'<small id="tsn"></small></h2><div class="big num"><span id="tv'+i+'"></span></div><canvas id="tc'+i+'"></canvas><div class="foot stf"><span id="ts'+i+'"></span></div></div>'}
function stromTile(i,d){var t=powToday();glide('t'+i,powNow(d),function(x){txt($('tv'+i),x===null?'–':watt(x).replace(/ (\S+)$/,'<small>$1</small>'))});txt($('tsn'),powHa()?esc(powName()):'');chart($('tc'+i),{ids:['pw'],cols:[tint(CFG.tile.strom.c)],span:600,pad:0,fill:1});txt($('ts'+i),t?'<b>'+kwh(t.wh)+' kWh</b> heute, '+(has(t.c)?cash(t.c,cents(t)):cash(t.wh/1000*CFG.price/100)):'')}
SIDE.pow.build=function(){return '<h2>Heute</h2><div class="rows">'+kvr('Verbrauch','v0')+kvr('Kosten','v1')+kvr('Höchstens','v2')+'</div><div class="acts" style="margin-top:1rem">'+opt('Verlauf und Quelle','strom','',true)+'</div><div class="hint">Quelle: '+esc(powName())+'</div>'};
SIDE.pow.draw=function(d){var t=powToday(),v=powGet('d',0,120000);txt($('v0'),t?'<b>'+kwh(t.wh)+'</b> kWh':'–');txt($('v1'),t?'<b>'+(has(t.c)?cash(t.c,cents(t)):cash(t.wh/1000*CFG.price/100))+'</b>':'–');txt($('v2'),v&&has(v.top)?'<b>'+watt(v.top)+'</b>':'–')};
under(DO,{strom:function(a,at){strom(at)},powset:powset,powsrc:powsrc,powpr:function(k){CFG.pow.pr=k;changed();if(sheet&&sheet.k==='strom')stromDraw()},powlive:function(a,at){detail('pw',at)},powr:function(r){PW.r=r;PW.o=0;PW.i=null;stromDraw()},powgo:function(n){PW.o=Math.max(0,Math.min(400,PW.o+ +n));PW.i=null;stromDraw()},powm:function(m){PW.m=m;stromDraw()},powi:powi});
var line4=window.onLine;window.onLine=function(k,v){if(k==='E')haGot(v);else if(k==='W')haLive(v);else if(k==='C')powGot(v);else if(k==='F'){PS2={v:v,t:Date.now()};if(pop&&!drag)pop()}else line4(k,v)};
