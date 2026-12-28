/* ========== Designs, Farben, Hintergrund ========== */
var THEMES={schwarz:['Schwarz','#2a2a2e',{fps:WHITE,cpu:BLUE,gpu:GREEN,ram:VIOL,vram:ORNG}],mitternacht:['Mitternachtsblau','#24375e',{fps:'#d9e6ff',cpu:'#4aa3ff',gpu:'#2ec4b6',ram:'#9d8cff',vram:'#ffb454'}],
 neon:['Neon','#3a1b57',{fps:'#ffe14d',cpu:'#00d5ff',gpu:'#39ff9c',ram:'#ff3df2',vram:'#ff8a3d'}],retro:['Retro-Orange','#4a331d',{fps:'#ffe9cf',cpu:'#ff9d2e',gpu:'#ffd166',ram:'#e8603c',vram:'#c9a26b'}]};
var HEAT=[[35,[51,140,237]],[52,[0,190,170]],[66,[251,179,21]],[77,[240,130,50]],[88,[230,60,60]]],heatNow=null,artCols=null;
function hex(a){return '#'+a.map(function(v){return('0'+Math.round(v).toString(16)).slice(-2)}).join('')}
function heatCol(t){for(var i=1;i<HEAT.length;i++)if(t<=HEAT[i][0]||i===HEAT.length-1){var a=HEAT[i-1],b=HEAT[i],f=Math.max(0,Math.min(1,(t-a[0])/(b[0]-a[0])));return hex(a[1].map(function(v,j){return v+(b[1][j]-v)*f}))}}
// Alles auf der Startseite wandert mit der wärmsten Stelle im PC durch die Farben.
function tint(c){return CFG.look.heat&&heatNow!==null?heatCol(heatNow):c}
function warmest(d){var a=[d.cpu&&d.cpu.temp,d.gpu&&d.gpu.temp].filter(has);return a.length?Math.max.apply(null,a):null}
function heat(d){var t=warmest(d);if(t===null){heatNow=null;return}var o=heatNow;if(o===null)heatNow=t;else if(Math.abs(t-o)>1)heatNow=o+(t-o)*.2;if(o===null||Math.abs(heatNow-glowAt)>2)glow()}
var glowAt=-99,glowCss='';
function glow(){var c=null;glowAt=heatNow===null?-99:heatNow;if(CFG.look.art&&artCols)c=artCols;else if(CFG.look.heat&&heatNow!==null)c=[heatCol(heatNow),heatCol(heatNow+6)];
 document.body.className=CFG.look.theme+(c||fheat?' lit':'');var k=c?c.join():'';if(k!==glowCss){glowCss=k;lavaTo(c)}}
/* Der Hintergrund: weiche Farbblasen, die langsam auf- und absteigen wie in einer Lavalampe. Das Bild ist nur 128 Punkte breit und wird groß gezogen, das braucht kaum Leistung. */
var LB=[[.1,1,.62,.07,.16,47,71,0,0],[.93,.02,.56,.07,.18,53,61,2,1],[.33,.62,.34,.1,.4,67,43,4,1],[.7,.5,.32,.12,.42,59,37,1,0],[.52,.98,.3,.16,.34,73,51,3,1]],lavaC=null,lavaZ=null,lavaA=0,lavaT=0;
function lavaRgb(h){return rgba(h,1).match(/[\d.]+/g).slice(0,3).map(Number)}
function lavaTo(c){lavaZ=c?[lavaRgb(c[0]),lavaRgb(c[1])]:null;if(!lavaC)lavaC=lavaZ;lavaT=30}
function moves(){return CFG.look.move&&!CFG.eco}
// Handy schonen: Ruhige Teile stehen still, der Rest zeichnet seltener. Alles bleibt sichtbar und bedienbar.
function ecoSet(){document.documentElement.className=CFG.eco?'eco':''}
function lavaDraw(){if(offline||full||sheet||!lavaT&&(!moves()||!lavaZ))return;
 // Neue Farben blenden in rund zwei Sekunden über.
 if(lavaT){lavaT--;var f=lavaT?.14:1;lavaA+=((lavaZ?1:0)-lavaA)*f;if(lavaZ)lavaC=lavaC.map(function(p,i){return p.map(function(v,j){return v+(lavaZ[i][j]-v)*f})});if(!lavaT&&!lavaZ)lavaC=null}
 var c=$('glow'),x=c.getContext('2d'),W=c.width,H=c.height,t=moves()?Date.now()/1000:0;x.clearRect(0,0,W,H);if(!lavaC)return;
 LB.forEach(function(b,i){var q=6.2832,px=(b[0]+b[3]*Math.sin(t*q/b[5]+b[7]))*W,py=(b[1]+b[4]*Math.sin(t*q/b[6]+b[7]*2))*H,r=b[2]*W*(1+.1*Math.sin(t*q/31+i)),k=lavaC[b[8]].map(Math.round).join(),a=lavaA*(i<2?.42:.22),g=x.createRadialGradient(px,py,0,px,py,r);
  g.addColorStop(0,'rgba('+k+','+a+')');g.addColorStop(.35,'rgba('+k+','+a*.68+')');g.addColorStop(.7,'rgba('+k+','+a*.2+')');g.addColorStop(1,'rgba('+k+',0)');x.fillStyle=g;x.fillRect(0,0,W,H)})}
setInterval(lavaDraw,85);
// Zwei kräftige Farben aus dem Albumbild holen: je eine aus der linken und der rechten Hälfte.
function artGlow(b){if(!b){artCols=null;glow();return}var im=new Image();im.onload=function(){var c=document.createElement('canvas');c.width=c.height=16;var x=c.getContext('2d');x.drawImage(im,0,0,16,16);var p=x.getImageData(0,0,16,16).data,r=[0,1].map(function(h){var s=[0,0,0],w=0;
  for(var i=0;i<256;i++){if((i%16<8)!==(h===0))continue;var q=[p[4*i],p[4*i+1],p[4*i+2]],mx=Math.max.apply(null,q),mn=Math.min.apply(null,q),k=(mx-mn)*(mx-mn)/255+1;w+=k;for(var j=0;j<3;j++)s[j]+=q[j]*k}
  s=s.map(function(v){return v/w});var m=Math.max(s[0],s[1],s[2],1);return hex(s.map(function(v){return Math.min(255,v*Math.max(1,150/m))}))});artCols=r;glow()};im.src='data:image/jpeg;base64,'+b}
function dress(){ecoSet();GRID=(THEMES[CFG.look.theme]||THEMES.schwarz)[1];glowCss='-';glow();lavaT=30}
function theme(k){var t=THEMES[k];CFG.look.theme=k;for(var i in t[2])CFG.tile[i].c=t[2][i];dress();changed()}

/* ---------- Feuer am unteren Rand, hinter Kacheln und Tasten, zwölfmal in der Sekunde ---------- */
var ftimer=0,fheat=0;
function fireWant(){var t=last&&last.gpu&&last.gpu.temp;return !offline&&!CFG.eco&&CFG.look.fire&&has(t)&&page===0&&!sheet&&!full&&t>=CFG.look.fire?Math.min(1,.35+(t-CFG.look.fire)/30):0}
// Drei Lagen spitzer Zungen übereinander: hinten rot und hoch, vorne gelb und klein.
var FL=[[1,.085,1.5,'200,30,10',.5],[.72,.12,2.3,'255,110,15',.45],[.42,.17,3.1,'255,205,70',.5]];
function fire(){var was=!!fheat;fheat=fireWant();if(was!==!!fheat)glow();$('fire').style.opacity=fheat?1:0;if(!fheat||ftimer)return;var c=$('fire'),x=c.getContext('2d'),W=c.width=240,H=c.height=48,t=0,out=0,h=.2;
 (function run(){if(fheat)out=0;else if(++out>20){ftimer=0;x.clearRect(0,0,W,H);return}ftimer=setTimeout(run,83);t+=.083;h+=((fheat||.2)-h)*.06;x.clearRect(0,0,W,H);
  FL.forEach(function(l,n){var top=H*h*l[0],g=x.createLinearGradient(0,H-top,0,H);g.addColorStop(0,'rgba('+l[3]+',0)');g.addColorStop(.45,'rgba('+l[3]+','+l[4]*.55+')');g.addColorStop(1,'rgba('+l[3]+','+l[4]+')');x.fillStyle=g;x.beginPath();x.moveTo(0,H);
   for(var i=0;i<=W;i+=2){var w=Math.sin(i*.031+t*1.1+n)*1.1+Math.sin(i*.013-t*.7+2*n),k=Math.pow(1-Math.abs(Math.sin(i*l[1]*.6+w+t*.35*l[2]*(n%2?-1:1))),1.3);x.lineTo(i,H-top*(.3+.7*k*(.65+.35*Math.sin(i*.05+t*l[2]*2.2+n*3))))}
   x.lineTo(W,H);x.fill()})})()}

/* ---------- Haustier, der Rest steht in pixel.js ---------- */
var STAGE=[[0,'ist noch ganz klein'],[2,'hat einen Schal'],[10,'hat eine Kappe'],[25,'hat eine Sonnenbrille'],[60,'hat eine Krone']];
function petHours(){return HIST?HIST.play||0:0}
function petStage(){var h=petHours(),i=0;while(i<STAGE.length-1&&h>=STAGE[i+1][0])i++;return i}

/* ========== Töne ========== */
var AC=null,acT=0;
function audio(){if(!AC){var C=window.AudioContext||window.webkitAudioContext;if(!C)return null;AC=new C()}if(AC.state==='suspended')AC.resume();clearTimeout(acT);acT=setTimeout(function(){if(AC&&!ringT)AC.suspend()},1500);return AC}
function beep(f,t,len,g,type){var a=audio();if(!a)return;var o=a.createOscillator(),v=a.createGain(),s=a.currentTime+t;o.type=type||'sine';o.frequency.value=f;v.gain.setValueAtTime(0,s);v.gain.linearRampToValueAtTime(g,s+.004);v.gain.exponentialRampToValueAtTime(.0008,s+len);o.connect(v);v.connect(a.destination);o.start(s);o.stop(s+len+.02)}
function click(){if(CFG.snd.click){beep(2100,0,.022,.09,'triangle');beep(900,.004,.03,.05)}}

/* ========== Hinweise oben ========== */
var NQ=[],note=null,seenAt={};
// Jeder Hinweis kommt frühestens nach mins Minuten wieder.
function notice(id,text,btns,mins,bad){var now=Date.now();if(offline||seenAt[id]&&now-seenAt[id]<mins*60000)return false;seenAt[id]=now;NQ.push({id:id,t:text,b:btns||[],bad:bad});if(bad&&window.A5&&A5.warn)A5.warn();else buzz();showNote();return true}
function showNote(){if(note||!NQ.length||full)return;note=NQ.shift();var e=$('note');e.className=note.bad?'bad':'';e.innerHTML='<p>'+(note.h||esc(note.t))+'</p>'+note.b.map(function(b){return '<div data-tap="'+b[1]+'">'+b[0]+'</div>'}).join('')+'<div data-tap="noteoff">OK</div>';e.offsetWidth;e.className+=' in';clearTimeout(e._t);e._t=setTimeout(noteOff,note.m?9000:note.b.length||note.bad?60000:12000)}
function noteOff(){if(!note)return;note=null;var e=$('note');clearTimeout(e._t);e.className=e.className.replace(' in','');setTimeout(showNote,400)}

/* ========== Ganzer Bildschirm: Start, Abschied, Ruhebild, Wecker ========== */
var full=null,touched=Date.now(),fullT=0;
function showFull(k,h,cls){full=k;var e=$('full');clearTimeout(fullT);e.innerHTML=h;e.style.display='flex';e.offsetWidth;e.className='in '+(cls||'')}
function hideFull(){if(!full)return;full=null;var e=$('full');e.className='';fullT=setTimeout(function(){if(!full){e.style.display='none';e.innerHTML=''}},720);showNote()}
function accent(){return artCols&&CFG.look.art?artCols[0]:tint(CFG.tile.cpu.c)}
function daytime(){var h=new Date().getHours();return h<5?'Gute Nacht':h<11?'Guten Morgen':h<18?'Hallo':'Guten Abend'}
var offAt=0;
function saver(d){if(full==='saver'){if(d.x&&d.x.idle<3||d.fps)hideFull();else{txt($('sck'),hhmm(d.clock));txt($('scd'),saverLine(d))}return}
 var s=CFG.look.saver*60;if(!s||full||pop||d.fps||!d.x||d.x.idle<s||Date.now()-touched<s*1000||sheet&&/watch|timer/.test(sheet.k))return;var c=artCols&&CFG.look.art?artCols:[tint(CFG.tile.cpu.c),CFG.tile.ram.c];
 showFull('saver',c.map(function(x){return '<div class="bl" style="background:radial-gradient(circle,'+rgba(x,.55)+',transparent 65%)"></div>'}).join('')+'<div class="ck" id="sck">'+hhmm(d.clock)+'</div><div class="cd" id="scd">'+saverLine(d)+'</div>')}
function saverLine(d){return d.date+(d.media&&d.media.playing?' &nbsp; '+esc(d.media.title):'')}
function wakeSaver(){if(full!=='saver')return false;hideFull();return true}

/* ========== Wecker, Timer, Stoppuhr ========== */
var ringT=0,ringLen=0,ringEnd=0,ringWhat='',SW={on:0,acc:0,laps:[]};
function pad2(n){return('0'+n).slice(-2)}
function at(a){return pad2(a.h)+':'+pad2(a.m)}
var DAYS=[[0,'einmal'],[1,'jeden Tag'],[2,'Mo bis Fr'],[3,'Sa und So']];
function nextOf(a,from){for(var i=0;i<8;i++){var t=new Date(from);t.setDate(t.getDate()+i);t.setHours(a.h,a.m,0,0);var w=t.getDay();if(t.getTime()<=from||a.d===2&&(w===0||w===6)||a.d===3&&w>0&&w<6)continue;return t.getTime()}return 0}
var dueAt=0,dueWhat='';
function reAlarm(){dueAt=0;dueWhat='';var now=Date.now();CFG.alarms.forEach(function(a){if(!a.on)return;var t=nextOf(a,now);if(t&&(!dueAt||t<dueAt)){dueAt=t;dueWhat='a'}});if(CFG.timer&&(!dueAt||CFG.timer<dueAt)){dueAt=Math.max(now+500,CFG.timer);dueWhat='t'}if(window.A5&&A5.alarm)A5.alarm(String(dueAt))}
function ring(){if(full==='ring')return;var now=Date.now(),t=dueWhat==='t'||CFG.timer&&CFG.timer<=now+1500;ringEnd=now;
 if(t)CFG.timer=0;else{var d=new Date(now+1500);CFG.alarms.forEach(function(a){if(a.on&&a.d===0&&a.h===d.getHours()&&a.m===d.getMinutes())a.on=0})}
 ringWhat=t?'Der Timer ist fertig':'Aufstehen'+(CFG.look.name?', '+CFG.look.name:'');save();setTimeout(reAlarm,2500);if(window.A5&&A5.loud)A5.loud(70);
 if(pop)closepop();showFull('ring','<div class="ck">'+pad2(new Date().getHours())+':'+pad2(new Date().getMinutes())+'</div><div class="hs">'+esc(ringWhat)+'</div><div class="bt"><div data-tap="ringoff">Aus</div><div data-tap="snooze">Noch 5 Minuten</div></div>');
 ringLen=0;clearInterval(ringT);ringT=setInterval(tone,1600);tone()}
function tone(){if(++ringLen>375){ringOff();return}var g=Math.min(.5,.08+ringLen*.02);[0,.18,.36].forEach(function(t,i){beep([880,1175,1568][i],t,.35,g)});if(window.A5&&A5.warn&&ringLen%2)A5.warn()}
function ringOff(){clearInterval(ringT);ringT=0;ringEnd=Date.now();if(full==='ring')hideFull();if(window.A5&&A5.alarmOff)A5.alarmOff()}
// Das Handy meldet den Wecker selbst, auch wenn der PC aus ist. Gerade ausgeschaltet heißt: nicht noch einmal klingeln.
window.onAlarm=function(){if(full==='ring')return;if(Date.now()-ringEnd<20000){if(window.A5&&A5.alarmOff)A5.alarmOff();return}ring()};
function timerSet(ms){CFG.timer=ms?Date.now()+ms:0;save();reAlarm();chip();if(sheet&&sheet.k==='timer')sheet.draw(last)}
function left(){return Math.max(0,Math.ceil((CFG.timer-Date.now())/1000))}
function hms(s){var h=Math.floor(s/3600);return h?h+':'+pad2(Math.floor(s%3600/60))+':'+pad2(s%60):mmss(s)}
function chip(){var e=$('tchip'),s=CFG.timer?hms(left()):SW.on?hms(Math.floor((SW.acc+Date.now()-SW.on)/1000)):'';e.style.display=s?'block':'none';e.setAttribute('data-tap',CFG.timer?'timer':'watch');txt(e,s)}
function timer(){open({k:'timer',html:function(){return headBar('Timer','')+'<div class="mid2"><div class="huge" id="tmv"></div><div class="acts" id="tma"></div></div>'},draw:function(){txt($('tmv'),CFG.timer?hms(left()):'0:00');txt($('tma'),CFG.timer?opt('Stopp','timerset:0')+opt('1 Minute mehr','timermore'):[1,3,5,10,15,20,30,45,60].map(function(m){return opt(m+' Min','timerset:'+m)}).join(''))}})}
function watch(){open({k:'watch',html:function(){return headBar('Stoppuhr','')+'<div class="body"><div class="mid2"><div class="huge" id="swv"></div><div class="acts" id="swa"></div></div><div class="card" id="swl" style="flex:0 0 26rem"></div></div>'},draw:function(){swDraw();txt($('swa'),opt(SW.on?'Stopp':'Start','swgo','',true)+(SW.on?opt('Runde','swlap'):SW.acc?opt('Auf null','swzero'):''));$('swl').style.display=SW.laps.length?'':'none';txt($('swl'),'<h2>Runden</h2><div class="rows">'+SW.laps.slice(-7).map(function(t,i){var n=Math.max(0,SW.laps.length-7)+i;return '<div class="row"><span class="n">'+(n+1)+'</span><span class="v"><b>'+swText(t-(n?SW.laps[n-1]:0))+'</b></span></div>'}).reverse().join('')+'</div>')}})}
function swNow(){return SW.acc+(SW.on?Date.now()-SW.on:0)}
function swText(ms){return hms(Math.floor(ms/1000))+','+Math.floor(ms%1000/100)}
function swDraw(){var s=swText(swNow()),i=s.indexOf(',');txt($('swv'),s.slice(0,i)+'<small>'+s.slice(i)+'</small>')}
setInterval(function(){if(sheet&&sheet.k==='watch'&&SW.on)swDraw()},100);
setInterval(function(){if(CFG.timer||SW.on||$('tchip').style.display==='block')chip();if(sheet&&sheet.k==='timer')sheet.draw(last);if(dueAt&&Date.now()>=dueAt)ring()},500);
function alarmset(){popup('Wecker',function(){return(CFG.alarms.map(function(a,i){return '<div class="set"><div class="l" style="width:16rem;font-size:3.4rem;color:var(--ink)">'+at(a)+'</div><div class="o">'+opt('− Std','al:'+i+':h:-1')+opt('+ Std','al:'+i+':h:1')+opt('− 5 Min','al:'+i+':m:-5')+opt('+ 1 Min','al:'+i+':m:1')+opt('+ 5 Min','al:'+i+':m:5')+DAYS.map(function(d){return opt(d[1],'al:'+i+':d:'+d[0],'',a.d===d[0])}).join('')+opt(a.on?'An':'Aus','al:'+i+':on:0','',!!a.on)+opt('Löschen','al:'+i+':x:0')+'</div></div>'}).join('')||'<div class="hint">Noch kein Wecker gestellt.</div>')+set('',CFG.alarms.length<5?opt('Neuer Wecker','alnew'):'')+'<div class="hint">Der Wecker klingelt am Handy, auch wenn der PC aus ist.</div>'})}

/* ========== Würfel, Münze, Glücksrad, Vorlesen ========== */
var PIPS=[[],[4],[0,8],[0,4,8],[0,2,6,8],[0,2,4,6,8],[0,2,3,5,6,8]],diceN=1;
function die(n){return '<svg class="roll" viewBox="0 0 100 100"><rect x="4" y="4" width="92" height="92" rx="20" fill="#f1f1f2"/>'+PIPS[n].map(function(p){return '<circle cx="'+(25+25*(p%3))+'" cy="'+(25+25*Math.floor(p/3))+'" r="9" fill="#111"/>'}).join('')+'</svg>'}
function rnd(n){return Math.floor(Math.random()*n)}
function luck(k){open({k:'luck',re:function(){luck(k)},html:function(){return headBar(k==='dice'?'Würfel':'Münzwurf','')+'<div class="mid2" id="lk"></div>'},ready:function(){k==='dice'?dice():coin()},draw:function(){}})}
function dice(){var a=[],s=0;for(var i=0;i<diceN;i++){a.push(1+rnd(6));s+=a[i]}buzz();$('lk').innerHTML='<div class="dice" data-tap="dice">'+a.map(die).join('')+'</div><div class="acts"><div style="font-size:3.6rem;width:100%;text-align:center;margin-bottom:1rem">'+(diceN>1?'Zusammen '+s:'&nbsp;')+'</div>'+opt('Noch einmal','dice','',true)+[1,2,3,4].map(function(n){return opt(n===1?'1 Würfel':n+' Würfel','dicen:'+n)}).join('')+'</div>'}
function coin(){buzz();$('lk').innerHTML='<div class="coin flip" data-tap="coin">'+(rnd(2)?'Kopf':'Zahl')+'</div><div class="acts" style="margin-top:3rem">'+opt('Noch einmal','coin','',true)+'</div>'}
function wheelGames(){var s={},l=[];(HIST?Object.keys(HIST.names).map(function(k){return HIST.names[k]}):[]).concat(CFG.wheel).forEach(function(n){if(!s['-'+n]){s['-'+n]=1;l.push(n)}});return l}
function wheelOn(){return wheelGames().filter(function(n){return !CFG.off['-'+n]})}
var WA=0,wrun=0;
function wheel(){open({k:'wheel',html:function(){return headBar('Glücksrad','Was spielst du als Nächstes?','<div class="ib" data-tap="wheelset">'+svg('tune')+'</div>')+'<div class="body"><div class="mid2" style="flex:0 0 48rem"><div id="wbox"><canvas id="wheel" data-tap="spin"></canvas></div></div><div class="mid2"><div id="wres" style="font-size:4.4rem;font-weight:500;text-align:center"></div><div class="acts">'+opt('Drehen','spin','',true)+opt('Spiele ändern','wheelset')+'</div></div></div>'},ready:wheelDraw,draw:function(){if(!wheelOn().length)txt($('wres'),'Trag zuerst ein paar Spiele ein')}})}
function wheelDraw(){var g=wheelOn(),x=$('wheel')&&fit($('wheel'));if(!x)return;var n=g.length||1,r=x.w/2,cs=[BLUE,GREEN,VIOL,ORNG,PINK,'#c9a227','#5b8def','#3aa66f'];x.translate(r,r);x.rotate(WA);for(var i=0;i<n;i++){var a=i*2*Math.PI/n,b=(i+1)*2*Math.PI/n;x.beginPath();x.moveTo(0,0);x.arc(0,0,r-2,a,b);x.closePath();x.fillStyle=g.length?cs[i%8===0&&i===n-1&&n>1?1:i%8]:'#29292e';x.fill();x.strokeStyle='#000';x.lineWidth=2;x.stroke();
  if(!g.length)continue;x.save();x.rotate((a+b)/2);x.fillStyle='#fff';x.textAlign='right';x.textBaseline='middle';x.font='500 '+Math.min(r*.11,r*3/n)+'px Roboto,sans-serif';var t=g[i];while(t.length>3&&x.measureText(t).width>r*.68)t=t.slice(0,-2)+'…';x.fillText(t,r*.92,0);x.restore()}x.beginPath();x.arc(0,0,r*.1,0,7);x.fillStyle='#f1f1f2';x.fill()}
function spinWheel(){var g=wheelOn();if(wrun||!g.length){if(!g.length)wheelset();return}wrun=1;txt($('wres'),'&nbsp;');var w=rnd(g.length),seg=2*Math.PI/g.length,goal=-Math.PI/2-(w+.15+.7*Math.random())*seg,from=WA%(2*Math.PI),to=goal-2*Math.PI*Math.ceil((goal-from)/(2*Math.PI))+2*Math.PI*6,t0=0,tick=-1;
 requestAnimationFrame(function f(now){if(!sheet||sheet.k!=='wheel'){wrun=0;return}t0=t0||now;var p=Math.min(1,(now-t0)/4600);WA=from+(to-from)*(1-Math.pow(1-p,3.4));wheelDraw();var k=Math.floor(WA/seg);if(k!==tick){tick=k;if(CFG.snd.click)beep(1300,0,.02,.06,'triangle')}if(p<1)requestAnimationFrame(f);else{wrun=0;buzz();txt($('wres'),esc(g[w]))}})}
function wheelset(){popup('Spiele am Glücksrad',function(){return '<div class="set"><div class="o">'+wheelGames().map(function(n){return opt(esc(n),'wheelt:'+esc(n),'',!CFG.off['-'+n])}).join('')+'</div></div>'+set('',opt('Spiel dazuschreiben','ask:wheel'))+'<div class="hint">Spiele, die du am PC gespielt hast, kommen von selbst dazu. Tippen nimmt ein Spiel vom Rad oder setzt es wieder drauf.</div>'})}
function speak(){var d=last;if(!d||offline)return;var t=warmest(d),x=d.x,s=t===null?'Deinem PC geht es gut. ':t<60?'Deinem PC geht es gut, er ist schön kühl. ':t<78?'Deinem PC geht es gut, er arbeitet gerade. ':'Deinem PC ist ziemlich heiß. ';
 if(d.cpu)s+='Der Prozessor ist zu '+num(d.cpu.load)+' Prozent ausgelastet'+(has(d.cpu.temp)?' und hat '+num(d.cpu.temp)+' Grad. ':'. ');if(d.gpu)s+='Die Grafikkarte ist zu '+num(d.gpu.load)+' Prozent ausgelastet'+(has(d.gpu.temp)?' und hat '+num(d.gpu.temp)+' Grad. ':'. ');if(d.ram)s+='Vom Arbeitsspeicher sind '+num(100*d.ram.used/d.ram.total)+' Prozent belegt. ';if(d.fps)s+=d.fps.game+' läuft mit '+num(d.fps.v)+' Bildern pro Sekunde. ';if(x&&x.day.act>600)s+='Du sitzt heute seit '+hm(x.day.act).replace('Std','Stunden').replace('Min','Minuten')+' am PC.';
 if(window.A5&&A5.loud)A5.loud(45);if(window.A5&&A5.speak)A5.speak(s);toast('Hör zu …')}
window.onNoVoice=function(){toast('Am Handy fehlt die deutsche Stimme. Du findest sie in den Android-Einstellungen unter Sprachausgabe.')};

/* ========== Tagebuch vom PC ========== */
var HIST=null,histAt=0;
function hm(s){s=Math.round(s/60);var h=Math.floor(s/60);return h?h+' Std '+s%60+' Min':s+' Min'}
function bytes(b){return b>=1e9?'<b>'+num(b/1e9,1)+'</b> GB':'<b>'+num(b/1e6)+'</b> MB'}
/* Währungen: Zeichen, kleine Einheit, steht das Zeichen vorne? */
var CUR={eur:['€','Cent',LANG==='en'],usd:['$','Cent',1],gbp:['£','Pence',1],chf:['CHF','Rappen',0]};
function price(n){var c=CUR[CFG.cur]||CUR.eur;return c[2]?c[0]+n:n+' '+c[0]}
function money(wh){return '<b>'+price(num(wh/1000*CFG.price/100,2))+'</b> <span class="sub">'+num(wh/1000,1)+' kWh</span>'}
function dayKey(back){var t=HIST?new Date(HIST.today+'T12:00:00'):new Date();t.setDate(t.getDate()-back);return t.getFullYear()+'-'+pad2(t.getMonth()+1)+'-'+pad2(t.getDate())}
function dayOf(back){return HIST&&HIST.days[dayKey(back)]||null}
function sumDays(n,k){var s=0;for(var i=0;i<n;i++){var d=dayOf(i);if(d)s+=d[k]}return s}
function playOf(d){var s=0;if(d)for(var k in d.g)s+=d.g[k];return s}
function shortDate(k){var p=k.split('-');return +p[2]+'.'+ +p[1]+'.'}
// all: auch die Zeit der anderen Programme. Der PC zählt sie erst seit Version 3.2, davor fehlt p.
function games(n,all){var s={},A=HIST.apps||{};function add(o){for(var k in o)s[k]=(s[k]||0)+o[k]}for(var i=0;i<n;i++){var d=dayOf(i);if(d){add(d.g);if(all)add(d.p)}}return Object.keys(s).map(function(k){return{k:k,n:HIST.names[k]||A[k]||k,s:s[k]}}).sort(function(a,b){return b.s-a.s})}
var SERIES={act:['Zeit am PC','Std',1,function(d){return d.act/3600}],play:['Spielzeit','Std',1,function(d){return playOf(d)/3600}],wh:['Strom','kWh',2,function(d){return d.wh/1000}],dn:['Geladen','GB',1,function(d){return d.dn/1e9}],gt:['GPU am heißesten','°C',0,function(d){return peak(d,6)},6],ct:['CPU am heißesten','°C',0,function(d){return peak(d,5)},5]},WK={s:'act',n:7,i:null};
function peak(d,i){var m=0;for(var k in d.h)m=Math.max(m,d.h[k][i]);return m}
function weekVals(){var o=SERIES[WK.s],a=[],i;if(WK.n===1){var d=dayOf(0);for(i=0;i<24;i++){var h=d&&d.h[i];a.push({l:i+' Uhr',v:h?h[o[4]]:0,t:i%3===0?String(i):''})}return a}
 for(i=WK.n-1;i>=0;i--){var y=dayOf(i),k=dayKey(i),w=['So','Mo','Di','Mi','Do','Fr','Sa'][new Date(k+'T12:00:00').getDay()];a.push({l:w+', '+shortDate(k),v:y?o[3](y):0,t:WK.n===7?w:i%5===0?shortDate(k):''})}return a}
function bars(c,a,color,sel,unit,dec){var x=fit(c);if(!x)return;var u=rem(),H=x.h-3*u,top=3.4*u,m=0,w=x.w/a.length;a.forEach(function(q){m=Math.max(m,q.v)});m=nice(Math.max(m,dec?.5:10));x.font=1.6*u+'px Roboto,sans-serif';x.textAlign='center';x.textBaseline='middle';
 for(var g=0;g<=2;g++){x.strokeStyle=GRID;x.lineWidth=1;var y=H-(H-top)*g/2;x.beginPath();x.moveTo(0,y);x.lineTo(x.w,y);x.stroke()}
 a.forEach(function(q,i){var h=(H-top)*q.v/m,bw=Math.min(w*.72,7*u),l=i*w+(w-bw)/2;if(h>0){x.fillStyle=sel===null||sel===i?color:rgba(color,.4);x.beginPath();var r=Math.min(.7*u,h,bw/2);x.moveTo(l,H);x.lineTo(l,H-h+r);x.arcTo(l,H-h,l+r,H-h,r);x.lineTo(l+bw-r,H-h);x.arcTo(l+bw,H-h,l+bw,H-h+r,r);x.lineTo(l+bw,H);x.fill()}
  x.fillStyle='#a9a9ae';if(q.t)x.fillText(q.t,Math.max(2.4*u,Math.min(x.w-2.4*u,i*w+w/2)),H+1.7*u);if(unit&&(sel===i||sel===null&&a.length<=7&&q.v>0)){x.fillStyle='#f1f1f2';x.fillText(num(q.v,dec),i*w+w/2,H-h-1.6*u)}})}
function weeks(s){if(s)WK.s=s;WK.i=null;if(HIST===null||Date.now()-histAt>60000)send('hist');
 open({k:'weeks',html:function(){return headBar('Verlauf über Wochen','')+'<div class="chips">'+Object.keys(SERIES).map(function(k){return '<div class="chip" id="wc-'+k+'" data-tap="week:'+k+'"><span>'+SERIES[k][0]+'</span><b></b></div>'}).join('')+'</div><div class="body"><div class="card zoom"><div class="stats" id="wst"></div><div class="rng" id="wr"></div><canvas id="wk" data-tap="weekat"></canvas></div></div>'},
  draw:function(){var o=SERIES[WK.s];if(WK.n===1&&!o[4])WK.n=7;txt($('wr'),[[7,'7 Tage'],[31,'31 Tage'],[1,'Heute nach Stunden']].map(function(r){return r[0]===1&&!o[4]?'':'<div data-tap="weekn:'+r[0]+'" class="'+(WK.n===r[0]?'on':'')+'">'+r[1]+'</div>'}).join(''));
   Object.keys(SERIES).forEach(function(k){var q=SERIES[k],y=dayOf(0);$('wc-'+k).className='chip'+(k===WK.s?' on':'');$('wc-'+k).style.borderColor=k===WK.s?accent():'transparent';txt($('wc-'+k).lastChild,y?num(q[3](y),q[2])+'<small> '+q[1]+'</small>':'–')});
   var a=weekVals(),s=0,n=0,m=0;a.forEach(function(q){if(q.v>0){s+=q.v;n++;m=Math.max(m,q.v)}});var i=WK.i;txt($('wst'),!HIST?'Wird geholt …':i!==null&&a[i]?'<span>'+a[i].l+': <b>'+num(a[i].v,o[2])+'</b> '+o[1]+'</span>':n?'<span>'+(o[4]?'Höchstens':'Zusammen')+' <b>'+num(o[4]?m:s,o[2])+'</b> '+o[1]+'</span>'+(o[4]?'':'<span>im Schnitt <b>'+num(s/n,o[2])+'</b> je Tag</span>'):'Noch nichts gesammelt');bars($('wk'),a,accent(),i,1,o[2])}})}

/* ========== Spiele ========== */
function brake(d,short){if(!d.fps)return '';var g=recent('gl'),c=recent('cl'),k=d.cpu&&d.cpu.cores?Math.max.apply(null,d.cpu.cores):0,near=d.hz&&Math.abs(d.fps.v-d.hz)<=d.hz*.03;
 return g>=93?'Grafikkarte bremst':near?short?'am Monitor-Takt':'der Takt vom Monitor':c>=85||k>=93&&g<85?'Prozessor bremst':short?'':'nichts, alles hat Luft'}
function recent(id){var s=0,n=0;for(var i=0;i<5;i++){var v=val(M[id],hsec-i);if(v===v){s+=v;n++}}return n?s/n:0}
var gspan=7;
function gRow(q){return '<div class="row">'+ic(q.k,q.n)+'<span class="n">'+esc(q.n)+'</span><span class="v"><b>'+hm(q.s)+'</b></span></div>'}
function gAll(){if(!HIST||Date.now()-histAt>60000)send('hist');popup('Zeit je Programm',function(){var g=HIST?games(gspan,true):[];return set('Zeitraum',opt('Woche','gspan:7','',gspan===7)+opt('Monat','gspan:30','',gspan===30)+opt('Verlauf ansehen','gweeks'))+'<div class="rows" id="gall">'+(g.map(gRow).join('')||'<div class="row sub">Noch nichts gesammelt</div>')+'</div><div class="hint">Gezählt wird das Programm, das gerade vorne ist, solange du am PC bist. Spiele zählen immer, wenn sie laufen. Andere Programme zählt der PC erst seit Version 3.2 mit.</div>'})}
function repHtml(r){return '<div class="duo"><div>Gespielt<b>'+hm(r.mins*60)+'</b></div><div>FPS im Schnitt<b>'+num(r.avg)+'</b></div><div>Langsamste 1 %<b>'+num(r.low)+' FPS</b></div><div>Ruckler<b>'+r.stut+'</b></div><div>Grafikkarte höchstens<b>'+(has(r.gt)?num(r.gt)+' °C':'–')+'</b></div><div>Prozessor höchstens<b>'+(has(r.ct)?num(r.ct)+' °C':'–')+'</b></div></div>'}
function report(r){open({k:'rep',re:function(){report(r)},html:function(){return headBar('Bericht: '+esc(r.n),'')+'<div class="mid2" style="align-items:stretch;padding:0 6rem"><div class="card" style="flex:none;padding:2.4rem 4rem;font-size:2.2rem">'+repHtml(r)+'</div></div>'},draw:function(){}})}

/* ========== Hintere Seiten ========== */
P.alarm='M12 6a7 7 0 1 0 0 14 7 7 0 0 0 0-14zm1 3v4.200l3 1.800-.8 1.300L11.500 14V9zM7.900 3.400 6.600 1.900 2 5.700l1.300 1.500zM22 5.700l-4.600-3.800-1.300 1.500 4.600 3.800z';P.hour='M6 2v6l4 4-4 4v6h12v-6l-4-4 4-4V2zm10 14.500V20H8v-3.500l4-4z';P.stop='M9 1h6v2H9zm2 13h2V8h-2zm8-6.600 1.400-1.400-1.400-1.400-1.500 1.400A9 9 0 1 0 19 7.400zM12 20a7 7 0 1 1 0-14 7 7 0 0 1 0 14z';P.say='M3 9v6h4l5 5V4L7 9zm11-1v8a4.500 4.500 0 0 0 0-8zm0-5v2a7 7 0 0 1 0 14v2a9 9 0 0 0 0-18z';
P.dice='M5 3h14a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2zm2.500 3a1.500 1.500 0 1 0 0 3 1.500 1.500 0 0 0 0-3zm9 9a1.500 1.500 0 1 0 0 3 1.500 1.500 0 0 0 0-3zM12 10.500a1.500 1.500 0 1 0 0 3 1.500 1.500 0 0 0 0-3z';P.coin='M12 2a10 10 0 1 0 0 20 10 10 0 0 0 0-20zm0 3a7 7 0 1 1 0 14 7 7 0 0 1 0-14zm-1 3v8h2V8z';P.wheel='M12 2a10 10 0 1 0 0 20 10 10 0 0 0 0-20zm1 2.100A8 8 0 0 1 19.900 11H13zM11 4.100V11H4.100A8 8 0 0 1 11 4.100zM4.100 13H11v6.900A8 8 0 0 1 4.100 13zM13 19.900V13h6.900a8 8 0 0 1-6.900 6.900z';P.drop='M12 2C9 6.500 5.500 10.500 5.500 14.500a6.500 6.500 0 0 0 13 0C18.500 10.500 15 6.500 12 2z';
P.home='M4 11 12 4l8 7v9h-6v-6h-4v6H4z';P.keys='M4 4h7v7H4zm9 0h7v7h-7zM4 13h7v7H4zm9 0h7v7h-7z';P.pages='M3 5h13v14H3zm15 1h3v12h-3z';P.paint='M12 3a9 9 0 0 0 0 18c1.200 0 1.900-.8 1.900-1.800 0-1.300-1.100-1.500-1.100-2.600 0-.9.700-1.500 1.600-1.500H17a4 4 0 0 0 4-4C21 6.500 17 3 12 3zM7 13a1.500 1.500 0 1 1 0-3 1.500 1.500 0 0 1 0 3zm3-5a1.500 1.500 0 1 1 0-3 1.500 1.500 0 0 1 0 3zm5 0a1.500 1.500 0 1 1 0-3 1.500 1.500 0 0 1 0 3z';P.star='M12 2l3 7 7 .600-5.300 4.700L18.300 22 12 18l-6.300 4 1.600-7.700L2 9.600 9 9z';P.bell='M12 22a2 2 0 0 0 2-2h-4a2 2 0 0 0 2 2zm6-6v-5c0-3.100-1.600-5.600-4.500-6.300V4a1.500 1.500 0 0 0-3 0v.7C7.600 5.400 6 7.900 6 11v5l-2 2v1h16v-1z';P.sun='M12 7a5 5 0 1 0 0 10 5 5 0 0 0 0-10zM11 1h2v4h-2zm0 18h2v4h-2zM1 11h4v2H1zm18 0h4v2h-4z';P.bolt='M13 2 5 14h6l-1 8 8-12h-6z';P.globe='M12 2a10 10 0 1 0 0 20 10 10 0 0 0 0-20zm6.900 6h-2.900a15 15 0 0 0-1.400-3.500A8 8 0 0 1 18.900 8zM12 4c.8 1.200 1.500 2.500 1.900 4h-3.800c.4-1.500 1.100-2.800 1.900-4zM4.300 14a8 8 0 0 1 0-4h3.300a16 16 0 0 0 0 4zm.8 2H8c.3 1.300.8 2.400 1.400 3.500A8 8 0 0 1 5.100 16zM8 8H5.100a8 8 0 0 1 4.300-3.500C8.800 5.600 8.300 6.700 8 8zm4 12c-.8-1.200-1.500-2.500-1.900-4h3.800c-.4 1.500-1.100 2.800-1.900 4zm2.300-6H9.700a15 15 0 0 1 0-4h4.600a15 15 0 0 1 0 4zm.3 5.500c.6-1.100 1.100-2.200 1.400-3.500h2.900a8 8 0 0 1-4.300 3.500zm1.800-5.500a16 16 0 0 0 0-4h3.300a8 8 0 0 1 0 4z';P.paw='M12 11c-3 0-6 3.500-6 6.500 0 2 1.500 2.500 3 2.500 1.200 0 2-.5 3-.5s1.800.5 3 .5c1.500 0 3-.5 3-2.500 0-3-3-6.500-6-6.500zM5 8a2 2.500 0 1 0 0 5 2 2.500 0 0 0 0-5zm14 0a2 2.500 0 1 0 0 5 2 2.500 0 0 0 0-5zM9 3a2 2.700 0 1 0 0 5.400A2 2.700 0 0 0 9 3zm6 0a2 2.700 0 1 0 0 5.400A2 2.700 0 0 0 15 3z';P.save='M5 3h11l5 5v11a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2zm2 2v5h8V5zm5 8a3 3 0 1 0 0 6 3 3 0 0 0 0-6z';P.undo='M12 5V1L6 7l6 6V9a5 5 0 1 1-5 5H5a7 7 0 1 0 7-9z';
function btn(i,t,tap,hold,sub){return '<div class="btn" data-tap="'+tap+'" data-hold="'+(hold||tap)+'">'+svg(i)+t+(sub!==undefined?'<small id="'+sub+'"></small>':'')+'</div>'}
function extraPages(){deckDraw(true);
 $('p5').innerHTML=rowOf('r0',statc('d0','nd','Download')+statc('d1','nu','Upload')+statc('d2','np','Ping')+statc('d3','pw','Strom'))+rowOf('',card('d4',HNAMES.d4,'','weeks:act','<h2>Heute</h2><div class="rows" id="today"></div>')+card('d5',HNAMES.d5,'','weeks:act','<h2>Zeit am PC<small>letzte 7 Tage, in Stunden</small></h2><canvas class="ch" id="wk7"></canvas>'));
 $('p6').innerHTML=rowOf('',card('e0',HNAMES.e0,'','game','<h2 id="ghead"></h2><div id="gbody"></div>')+(CFG.hide.e1&&CFG.hide.e2?'':'<div style="flex:1;display:flex;flex-direction:column;min-width:0">'+card('e1',HNAMES.e1,'','gshow','<div class="tabs seg"><div data-tap="gall:1" id="ga1">Alles</div><div data-tap="gall:0" id="ga0">Nur Spiele</div></div><div class="tabs"><div data-tap="gspan:7" id="gs7">Woche</div><div data-tap="gspan:30" id="gs30">Monat</div></div><div class="rows" id="glist" style="margin-top:3.7rem"></div>')+card('e2',HNAMES.e2,'','nothing','<h2>Rekorde</h2><div class="rows" id="grec"></div>')+'</div>'));
 $('p7').innerHTML='<div class="grid">'+btn('alarm','Wecker','alarmset','','b-al')+btn('hour','Timer','timer','','b-ti')+btn('stop','Stoppuhr','watch','','b-sw')+btn('drop','Trinken','drink','drinkset','b-dr')+btn('say','Vorlesen','speak','soundset','b-sp')+btn('dice','Würfel','luck:dice','','b-di')+btn('coin','Münzwurf','luck:coin','','b-co')+btn('wheel','Glücksrad','wheel','wheelset','b-wh')+btn('mail','Nachrichten','msgs','msgset')+btn('lamp','Lampen','lamps','lampset')+btn('accu','Akkus','accus')+'</div>';
 $('p8').innerHTML='<div class="grid">'+btn('app','Startseite','homeset')+btn('keys','Tasten','keysset')+btn('pad','Tastenseite','deckset')+btn('note','Musik','musicset')+btn('phones','Tongeräte','devs')+btn('mail','Nachrichten','msgset')+btn('lamp','Lampen','lampset')+btn('accu','Akkus','accus')+btn('pages','Seiten und Felder','pageset')+btn('paint','Design','lookset')+btn('star','Effekte','fxset')+btn('bell','Warnungen','warnset')+btn('drop','Erinnerungen','drinkset')+btn('sun','Helligkeit','lightset')+btn('say','Töne','soundset')+btn('paw','Haustier','petset')+btn('globe','Sprache und Region','langset')+btn('save','Sichern','backset')+'</div>'}
function extraDraw(d){var x=d.x;
 if(page===5){[['d0','nd'],['d1','nu'],['d2','np'],['d3','pw']].forEach(function(q){st(q[0],q[1],d)});if(x)txt($('today'),kv('Am PC','<b>'+hm(x.day.act)+'</b>')+kv('PC an','<b>'+hm(x.day.on)+'</b>')+kv('Geladen',bytes(x.day.dn))+kv('Gesendet',bytes(x.day.up))+kv('Strom heute',money(x.day.wh)));
  if($('wk7')&&HIST){var a=[];for(var i=6;i>=0;i--){var y=dayOf(i);a.push({v:y?y.act/3600:0,t:['So','Mo','Di','Mi','Do','Fr','Sa'][new Date(dayKey(i)+'T12:00:00').getDay()]})}bars($('wk7'),a,CFG.tile.cpu.c,null,1,1)}}
 else if(page===6){var r=x&&x.rep;if($('gbody')){if(d.fps){txt($('ghead'),esc(d.fps.game)+'<small>läuft gerade</small>');txt($('gbody'),'<div class="duo"><div>FPS<b>'+num(d.fps.v)+'</b></div><div>Schnitt, 1 Minute<b>'+num(d.fps.avg)+'</b></div><div>Langsamste 1 %<b>'+num(d.fps.low)+' FPS</b></div><div>Ruckler, 1 Minute<b>'+d.fps.stut+'</b></div><div style="width:100%">Was bremst<b>'+brake(d)+'</b></div></div>')}
   else{txt($('ghead'),r?'Zuletzt gespielt<small>'+esc(r.n)+'</small>':'Spiele');txt($('gbody'),r?repHtml(r):'<div class="hint">Sobald du mindestens zwei Minuten spielst, steht hier danach ein Bericht.</div>')}}
  if($('glist')){$('gs7').className=gspan===7?'on':'';$('gs30').className=gspan===30?'on':'';$('ga1').className=CFG.gall?'on':'';$('ga0').className=CFG.gall?'':'on';var g=HIST?games(gspan,CFG.gall):[];txt($('glist'),g.slice(0,4).map(gRow).join('')||'<div class="row sub">'+(CFG.gall?'Noch nichts gesammelt':'Noch kein Spiel gezählt')+'</div>')}
  if($('grec')&&HIST){var R=HIST.rec,o=function(k,n,f){return R[k]?kv(n,'<b>'+f(R[k].v)+'</b> '+esc((R[k].t||'')+' '+shortDate(R[k].d))):''};txt($('grec'),(o('fps','Meiste FPS im Schnitt',function(v){return num(v)})+o('long','Am längsten gespielt',function(v){return hm(v*60)})+o('gt','Heißeste Grafikkarte',function(v){return num(v)+' °C'})+o('ct','Heißester Prozessor',function(v){return num(v)+' °C'}))||'<div class="row sub">Noch keine Rekorde</div>')}}
 else if(page===7){var na=CFG.alarms.filter(function(a){return a.on}).map(function(a){return{t:nextOf(a,Date.now()),a:a}}).sort(function(a,b){return a.t-b.t})[0];txt($('b-al'),na?at(na.a)+(na.a.d?', '+DAYS[na.a.d][1]:''):'aus');txt($('b-ti'),CFG.timer?hms(left()):'');txt($('b-sw'),swNow()?hms(Math.floor(swNow()/1000)):'');txt($('b-dr'),drinks()+(drinks()===1?' Glas heute':' Gläser heute'));txt($('b-wh'),HIST?wheelOn().length+' Spiele':'')}}
function kv(n,v){return '<div class="row" style="min-height:3.6rem;padding:.3rem 0"><span class="n">'+n+'</span><span class="v">'+v+'</span></div>'}

/* ---------- Trinken ---------- */
var drinkAt=Date.now();
function today(){var t=new Date();return t.getFullYear()+'-'+t.getMonth()+'-'+t.getDate()}
function drinks(){return CFG.drink.day===today()?CFG.drink.n:0}
function drink(){var n=drinks()+1;CFG.drink.n=n;CFG.drink.day=today();drinkAt=Date.now();save();toast(n===1?'Prost, das erste Glas heute.':'Prost, Glas Nummer '+n+' heute.');if(last&&page===7&&!sheet)extraDraw(last)}

/* ========== Einstellungen auf der letzten Seite ========== */
function onoff(p,v){return pick(p,[[1,'An'],[0,'Aus']],v?1:0)}
function homeset(){popup('Startseite',function(){return set('Kacheln',CFG.tiles.map(function(t,i){return opt((i+1)+': '+TILES[t],'tileset:'+i)}).join(''))+set('Musikbereich',yes('song',CFG.song))+set('Leiste oben',opt('Anpassen','barset'))+set('Zurück zur Startseite',pick('home',[[30,'nach 30 Sekunden'],[90,'nach 1½ Minuten'],[300,'nach 5 Minuten'],[0,'nie']],CFG.home))})}
function keysset(){popup('Tasten',function(){return set('Belegung',CFG.keys.map(function(k,i){return opt((i+1)+': '+ACT[k][0],'keyset:'+i)}).join(''))+volRows()})}
function pageset(){popup('Seiten und Felder',function(){var hid=Object.keys(CFG.hide).filter(function(k){return HNAMES[k]&&CFG.hide[k]});return set('Seiten zeigen',[['p9','Tastenseite'],['p1','Verlauf'],['p2','CPU'],['p3','GPU'],['p4','System'],['p5','Internet und Strom'],['p6','Spiele'],['p7','Werkzeuge']].map(function(p){return opt(p[1],'toggle:'+p[0],'',!CFG.hide[p[0]])}).join(''))+(hid.length?set('Ausgeblendete Felder',hid.map(function(k){return opt(HNAMES[k]+' zeigen','show:'+k)}).join('')):'')+'<div class="hint">Ein einzelnes Feld blendest du aus, indem du den Finger draufhältst.</div>'})}
function lookset(){popup('Design',function(){return set('Fertige Designs',Object.keys(THEMES).map(function(k){return opt(THEMES[k][0],'theme:'+k,'',CFG.look.theme===k)}).join(''))+set('Farbe nach Temperatur',onoff('look.heat',CFG.look.heat))+set('Farben vom Albumbild',onoff('look.art',CFG.look.art))+['fps','cpu','gpu','ram'].map(function(t){return set(TILES[t],colors(t))}).join('')+'<div class="hint">Solange die Farbe der Temperatur folgt, zeigen die Kacheln der Startseite diese Farbe statt der eigenen.</div>'})}
function fxset(){popup('Effekte',function(){var me=last&&last.x&&last.x.me;return set('Handy schonen',onoff('eco',CFG.eco))+'<div class="hint" id="meh">Mit „An“ gibt es viel weniger Bewegung und kein Feuer. Das ist gut für alte Handys und den Akku.'+(me?' Am PC braucht die Anzeige gerade '+num(me.cpu,1)+' % vom Prozessor'+(me.mb?' und '+me.mb+' MB Speicher':'')+'.':'')+'</div>'+set('Hintergrund bewegt sich',onoff('look.move',CFG.look.move))+set('Begrüßung beim Start',onoff('look.start',CFG.look.start)+opt('Ansehen','demo:start'))+set('Verabschiedung',onoff('look.bye',CFG.look.bye)+opt('Ansehen','demo:bye'))+set('Dein Name',opt(esc(CFG.look.name||'kein Name')+' ändern','ask:look.name'))+set('Ruhebild',pick('look.saver',[[0,'nie'],[5,'nach 5 Min'],[10,'nach 10 Min'],[20,'nach 20 Min']],CFG.look.saver))+set('Feuer ab',pick('look.fire',[[0,'nie'],[50,'50 °C'],[60,'60 °C'],[70,'70 °C'],[80,'80 °C']],CFG.look.fire))+'<div class="hint">Das Ruhebild kommt, wenn du weder PC noch Handy anfasst und kein Spiel läuft.</div>'})}
function warnset(){popup('Warnungen',function(){return set('Zu heiß',onoff('warn.temp',CFG.warn.temp)+opt('Grenze CPU: '+CFG.tile.cpu.warn+' °C','groupset:cpu')+opt('Grenze GPU: '+CFG.tile.gpu.warn+' °C','groupset:gpu'))+set('Festplatte fast voll',onoff('warn.disk',CFG.warn.disk))+set('Programm hängt',onoff('warn.hung',CFG.warn.hung))+set('Freche Sprüche',pick('tabs.n',[[0,'nie'],[20,'ab 20 Tabs'],[30,'ab 30 Tabs'],[50,'ab 50 Tabs']],CFG.tabs.n))+'<div class="hint">Die Tabs sind geschätzt. Der Browser verrät sie nicht, ich zähle seine Prozesse.</div>'})}
function drinkset(){popup('Erinnerungen',function(){return set('Ans Trinken erinnern',pick('drink.every',[[0,'nie'],[30,'alle 30 Min'],[45,'alle 45 Min'],[60,'jede Stunde'],[90,'alle 90 Min'],[120,'alle 2 Std']],CFG.drink.every))+set('Heute',opt(drinks()+(drinks()===1?' Glas':' Gläser')+', eins dazu','drink')+opt('Erinnerung ansehen','wshow'))+set('Mit Geräusch',onoff('drink.snd',CFG.drink.snd))+set('Wecker',opt('Öffnen','alarmset'))+'<div class="hint">Die Erinnerung kommt nur, solange du am PC sitzt.</div>'})}
function lightset(){popup('Helligkeit',function(){return '<div class="set"><div class="l">Fest eingestellt</div><div class="o">'+slider('bright')+'</div></div>'+set('Oder von selbst',opt('Nach dem Licht im Zimmer','broom','',CFG.bright===-2)+opt('Wie am Handy eingestellt','bauto','',!CFG.bright))+'<div class="hint">Für das Licht im Zimmer nimmt das Handy den kleinen Sensor oben neben der Kamera. Den darf nichts verdecken.</div>'})}
function soundset(){popup('Töne',function(){return set('Leises Klicken',pick('snd.click',[[1,'An'],[0,'Aus']],CFG.snd.click)+opt('Anhören','clicktest'))+set('Vorlesen',opt('Ausprobieren','speak'))+'<div class="hint">Wie laut das Klicken ist, stellst du mit den Tasten an der Seite vom Handy ein.</div>'})}
function priceRows(){return set('Eine kWh Strom kostet',opt('−','set:price='+Math.max(5,CFG.price-1))+'<span style="width:12rem;text-align:center;margin-right:.8rem;font-size:2.6rem">'+CFG.price+' '+(CUR[CFG.cur]||CUR.eur)[1]+'</span>'+opt('+','set:price='+Math.min(99,CFG.price+1))+opt('+ 5','set:price='+Math.min(99,CFG.price+5)))+set('Währung',pick('cur',[['eur','€'],['usd','$'],['gbp','£'],['chf','CHF']],CFG.cur))}
function priceset(){popup('Strompreis',function(){return priceRows()+'<div class="hint">Den Preis findest du auf deiner Stromrechnung. Der Verbrauch ist geschätzt, der Monitor zählt nicht mit.</div>'})}
function langset(){popup('Sprache und Region',function(){return set('Sprache',opt('Deutsch','lang:de','',LANG==='de')+opt('English','lang:en','',LANG==='en'))+set('Uhrzeit',pick('h12',[[0,'18:30'],[1,'6:30 PM']],CFG.h12))+priceRows()+'<div class="hint">Die Sprache gilt am Handy und am PC. Die Anzeige startet dafür kurz neu.</div>'})}
function backset(){popup('Sichern',function(){return set('Am PC',opt('Jetzt sichern','backup')+opt('Wiederherstellen','restore'))+set('Alles auf Anfang',opt(wipe?'Wirklich zurücksetzen':'Zurücksetzen','reset','',false,wipe?' red':''))+'<div class="hint">Gesichert wird alles, was du am Handy eingestellt hast. PC-Anzeige '+esc(last&&last.ver||'')+'.</div>'})}
function ask(p){var a=p.split('.'),wh=p==='wheel',dk=p==='deck';kbOpen(wh?'Spiel dazuschreiben':dk?'Name der Taste':p==='pet.name'?'Name vom Haustier':'Dein Name',wh?'':dk?chosen.l[chosen.i].n:CFG[a[0]][a[1]],24,function(v){
 if(dk){chosen.l[chosen.i].n=v;deckSave();deckedit(chosen.i);return}if(wh){if(v&&CFG.wheel.indexOf(v)<0)CFG.wheel.push(v);save();wheelDraw();wheelset();return}CFG[a[0]][a[1]]=v||(p==='pet.name'?'Pixel':'');changed()})}
function prog(k){var t=null;['top','topm'].forEach(function(l){(last&&last[l]||[]).forEach(function(q){if(q.k===k)t=q})});if(!t&&last&&last.x)last.x.hung.forEach(function(q){if(q.k===k)t=q});if(!t)return;popup(esc(t.n),function(){return(has(t.cpu)?set('Braucht gerade',num(t.cpu,1)+' % Prozessor und '+num(t.mem,1)+' GB Speicher'):'')+set('Beenden',opt('Normal schließen','end:close '+k)+opt('Sofort beenden','end:kill '+k,'',false,' red'))+'<div class="hint">Sofort beenden hilft, wenn ein Programm hängt. Was du dort nicht gespeichert hast, ist dann weg.</div>'})}

/* ---------- Was die neuen Knöpfe auslösen ---------- */
under(DO,{timer:timer,watch:watch,alarmset:alarmset,drink:drink,drinkset:drinkset,speak:speak,soundset:soundset,luck:luck,dice:dice,coin:coin,dicen:function(n){diceN=+n;dice()},wheel:wheel,wheelset:wheelset,spin:spinWheel,weeks:weeks,homeset:homeset,keysset:keysset,pageset:pageset,lookset:lookset,fxset:fxset,warnset:warnset,lightset:lightset,priceset:priceset,backset:backset,langset:langset,prog:prog,ask:ask,theme:theme,noteoff:noteOff,ringoff:ringOff,
 week:function(s){WK.s=s;WK.i=null;sheet.draw(last)},weekn:function(n){WK.n=+n;WK.i=null;sheet.draw(last)},weekat:function(a,p){var r=$('wk').getBoundingClientRect(),n=weekVals().length,i=Math.floor((p[0]-r.left)/r.width*n);WK.i=WK.i===i?null:i;sheet.draw(last)},
 gspan:function(n){gspan=+n;if(pop)pop();extraDraw(last)},gall:function(n){CFG.gall=+n;save();extraDraw(last)},gshow:function(){if(CFG.gall)gAll();else weeks('play')},gweeks:function(){closepop();weeks('act')},game:function(a,p){if(last.fps)detail('fps',p);else if(last.x&&last.x.rep)report(last.x.rep)},end:function(c){send(c);closepop();noteOff()},
 timerset:function(m){timerSet(m*60000)},timermore:function(){CFG.timer+=60000;save();reAlarm();sheet.draw(last)},swgo:function(){if(SW.on){SW.acc=swNow();SW.on=0}else SW.on=Date.now();chip();sheet.draw(last)},swlap:function(){SW.laps.push(swNow());sheet.draw(last)},swzero:function(){SW={on:0,acc:0,laps:[]};chip();sheet.draw(last)},
 snooze:function(){ringOff();CFG.timer=Date.now()+300000;save();reAlarm()},alnew:function(){CFG.alarms.push({h:7,m:0,d:0,on:1});save();reAlarm();pop()},
 al:function(s){var q=s.split(':'),a=CFG.alarms[+q[0]],v=+q[2];if(!a)return;if(q[1]==='h')a.h=(a.h+v+24)%24;else if(q[1]==='m')a.m=(a.m+v+60)%60;else if(q[1]==='d')a.d=v;else if(q[1]==='on')a.on=a.on?0:1;else CFG.alarms.splice(+q[0],1);save();reAlarm();pop();if(page===7&&last)extraDraw(last)},
 lang:function(l){if(l!==LANG)send('lang '+l);closepop()},broom:function(){CFG.bright=-2;if(window.A5&&A5.bright)A5.bright(-2);save();pop()},clicktest:function(){if(window.A5&&A5.loud)A5.loud(40);beep(2100,0,.022,.09,'triangle')},demo:function(k){closepop();setTimeout(function(){if(k==='start'){var o=CFG.look.start;offAt=0;CFG.look.start=1;hello();CFG.look.start=o}else{var b=CFG.look.bye;CFG.look.bye=1;bye('demo');CFG.look.bye=b}},250)},
 wheelt:function(n){var k='-'+n;if(CFG.off[k])delete CFG.off[k];else CFG.off[k]=1;save();pop();wheelDraw()},
 backup:function(){send('backup '+btoa(unescape(encodeURIComponent(JSON.stringify(CFG)))))},restore:function(){send('restore')}});
window.onLine=function(k,v){if(k==='H'){HIST=v;histAt=Date.now();if(pop&&$('gall'))pop();if(last){if(sheet&&sheet.k==='weeks')sheet.draw(last);else if(!sheet&&page>4)extraDraw(last);if(sheet&&sheet.k==='wheel')wheelDraw()}}
 else if(k==='T')toast(v);else if(k==='Z'){var n=v&&String(v.name||'').slice(0,24);if(n&&n!==CFG.named){CFG.look.name=CFG.named=n;save()}if(v&&v.ecot&&v.ecot!==CFG.ecot){CFG.ecot=v.ecot;CFG.eco=v.eco?1:0;dress();changed()}}else if(k==='B'){if(CFG.look.bye&&full!=='ring')bye('B')}else if(k==='R'&&v&&v.v===2){CFG=under(defaults(),v);if(window.A5&&A5.bright)A5.bright(CFG.bright||-1);reAlarm();dress();closepop();changed();toast('Deine Einstellungen sind wieder da.')}};

/* ---------- Jede Sekunde: Warnungen, Erinnerungen, Stimmung ---------- */
var SPR=['So viele Tabs. Liest du die alle gleichzeitig?','Ich bin ein PC und kein Bücherregal. Mach mal ein paar Tabs zu.','Irgendwo da drin ist ein Tab von letzter Woche. Der vermisst dich.','Noch ein Tab und ich fange an zu schnaufen.','Mein Arbeitsspeicher schickt liebe Grüße. Er kann nicht mehr.','Tabs sind keine Sammelkarten.','Ich hab nachgezählt. Es sind zu viele.'],hotN={cpu:0,gpu:0};
function extra(d){heat(d);pet(d);fire();saver(d);var x=d.x,now=Date.now();if(!x)return;
 if(!HIST&&now-histAt>5000||now-histAt>600000){histAt=now;send('hist')}
 [['cpu','Der Prozessor'],['gpu','Die Grafikkarte']].forEach(function(q){var t=d[q[0]]&&d[q[0]].temp,w=CFG.tile[q[0]].warn;hotN[q[0]]=has(t)&&t>=w?hotN[q[0]]+1:0;if(CFG.warn.temp&&hotN[q[0]]>=5)notice('hot'+q[0],q[1]+' hat '+num(t)+' °C. Schau, ob die Lüfter frei sind.',[['Ansehen','met:'+(q[0]==='cpu'?'ct':'gt')]],10,true)});
 if(CFG.warn.disk)(d.disks||[]).forEach(function(k){if(k.free<k.total*.1&&k.free<40)notice('disk'+k.n,k.n+' ist fast voll. Es sind nur noch '+num(k.free)+' GB frei.',[['Ansehen','grp:disk']],1440,false)});
 if(CFG.warn.hung)x.hung.forEach(function(h){var c='hung'+h.k;seenAt[c+'n']=(seenAt[c+'n']||0)+1;if(seenAt[c+'n']>=6)notice(c,h.n+' reagiert nicht mehr.',[['Sofort beenden','end:kill '+h.k]],5,false)});Object.keys(seenAt).forEach(function(k){if(/^hung.*n$/.test(k)&&!x.hung.some(function(h){return 'hung'+h.k+'n'===k}))delete seenAt[k]});
 if(CFG.tabs.n&&x.tabs>=CFG.tabs.n&&!d.fps)notice('tabs',SPR[rnd(SPR.length)],[],45,false);
 if(x.idle>600&&full!=='water')drinkAt=now;if(CFG.drink.every&&now-drinkAt>CFG.drink.every*60000){drinkAt=now;water()}
 if(x.rep&&x.rep.id!==CFG.seen&&!d.fps&&!full){CFG.seen=x.rep.id;save();histAt=0;if(!sheet&&!pop)report(x.rep)}}

under(window._t,{X:function(){return{full:full,note:note,heat:heatNow,hist:HIST,due:dueAt,sw:SW,q:NQ.length}},ring:ring,touch:function(ms){touched-=ms}});
