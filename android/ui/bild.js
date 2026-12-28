/* ========== Hintergründe ==========
   Jeder malt nur aus der Zeit t heraus und merkt sich nichts. Darum taugt dieselbe Funktion auch für die kleine Vorschau.
   x Zeichenfläche, W und H ihre Größe, t Sekunden, c drei Farben als 'r,g,b', a die Stärke. */
var BG={
 lava:['Lavalampe',128,function(x,W,H,t,c,a){LB.forEach(function(b,i){var q=6.2832,px=(b[0]+b[3]*Math.sin(t*q/b[5]+b[7]))*W,py=(b[1]+b[4]*Math.sin(t*q/b[6]+b[7]*2))*H,r=b[2]*W*(1+.1*Math.sin(t*q/31+i)),k=c[b[8]],z=a*(i<2?.42:.22),g=x.createRadialGradient(px,py,0,px,py,r);
  g.addColorStop(0,'rgba('+k+','+z+')');g.addColorStop(.35,'rgba('+k+','+z*.68+')');g.addColorStop(.7,'rgba('+k+','+z*.2+')');g.addColorStop(1,'rgba('+k+',0)');x.fillStyle=g;x.fillRect(0,0,W,H)})}],
 stern:['Sternenhimmel',640,function(x,W,H,t,c,a){bFade(x,W,H,c[0],0,a*.22);for(var i=0;i<130;i++){var d=.25+bR(i,3)*.75,px=(bR(i,1)+t*.0016*d)%1*W,py=bR(i,2)*H,s=d*W/420;x.fillStyle='rgba('+(i%4?'255,255,255':c[i%3])+','+Math.min(1,a*(.25+.6*d+.12*Math.sin(t*.5*d+i)))+')';x.beginPath();x.arc(px,py,s,0,7);x.fill()}}],
 nord:['Polarlicht',128,function(x,W,H,t,c,a){for(var n=0;n<3;n++)for(var j=0;j<4;j++){var b=H*(.42+.13*n+.035*j),h=H*(.5-.07*j),i,g=x.createLinearGradient(0,b-h,0,b+H*.08);g.addColorStop(0,'rgba('+c[(n+1)%3]+',0)');g.addColorStop(.75,'rgba('+c[n]+','+a*.13+')');g.addColorStop(1,'rgba('+c[n]+',0)');x.fillStyle=g;x.beginPath();
   function w(i){return Math.sin(i/W*(5+n)+t*.09*(n+1)+n*2)*H*.1+Math.sin(i/W*11-t*.06+n)*H*.05}
   for(i=0;i<=W;i+=4)x.lineTo(i,b-h+w(i));for(i=W;i>=0;i-=4)x.lineTo(i,b+H*.08+w(i));x.fill()}}],
 welle:['Wellen',320,function(x,W,H,t,c,a){for(var n=0;n<4;n++){x.fillStyle='rgba('+c[n%3]+','+a*(.13+.03*n)+')';x.beginPath();x.moveTo(0,H);for(var i=0;i<=W;i+=6)x.lineTo(i,H*(.42+.15*n)+Math.sin(i/W*(4.5+n*1.3)+t*(.16+.05*n)*(n%2?-1:1)+n*1.7)*H*.07);x.lineTo(W,H);x.fill()}}],
 schnee:['Schnee',640,function(x,W,H,t,c,a){bFade(x,W,H,c[0],1,a*.25);for(var i=0;i<80;i++){var d=.3+bR(i,3)*.7,py=(bR(i,2)+t*.028*d)%1.06-.03,px=bR(i,1)+Math.sin(t*.3*d+i)*.014;x.fillStyle='rgba(255,255,255,'+Math.min(1,a*(.2+.5*d))+')';x.beginPath();x.arc(px*W,py*H,W/230*d,0,7);x.fill()}}],
 regen:['Regen',640,function(x,W,H,t,c,a){bFade(x,W,H,c[0],1,a*.22);x.lineCap='round';for(var i=0;i<70;i++){var d=.35+bR(i,3)*.65,py=(bR(i,2)+t*.42*d)%1.2-.1,px=(bR(i,1)-py*.05)*W,l=H*.09*d;x.strokeStyle='rgba('+(i%3?'205,225,245':c[i%2])+','+a*.42*d+')';x.lineWidth=W/480*d;x.beginPath();x.moveTo(px,py*H);x.lineTo(px-l*.09,py*H+l);x.stroke()}}],
 blase:['Seifenblasen',640,function(x,W,H,t,c,a){bFade(x,W,H,c[1],0,a*.2);for(var i=0;i<24;i++){var d=.3+bR(i,3)*.7,py=1.12-(bR(i,2)+t*.013*(1.4-d))%1.24,px=bR(i,1)+Math.sin(t*.16+i*2)*.02,r=W*.034*d,X=px*W,Y=py*H,g=x.createRadialGradient(X-r*.3,Y-r*.35,r*.1,X,Y,r);g.addColorStop(0,'rgba(255,255,255,'+a*.22+')');g.addColorStop(.75,'rgba('+c[i%3]+','+a*.12+')');g.addColorStop(1,'rgba('+c[i%3]+','+a*.5+')');x.fillStyle=g;x.beginPath();x.arc(X,Y,r,0,7);x.fill()}}],
 netz:['Sternbilder',640,function(x,W,H,t,c,a){var p=[],i,j;for(i=0;i<34;i++)p.push([(.5+.56*Math.sin(t*.011*(1+bR(i,3))+bR(i,1)*6.283))*W,(.5+.56*Math.sin(t*.013*(1+bR(i,4))+bR(i,2)*6.283))*H]);
  x.lineWidth=W/640;for(i=0;i<p.length;i++)for(j=i+1;j<p.length;j++){var X=p[i][0]-p[j][0],Y=p[i][1]-p[j][1],d=Math.sqrt(X*X+Y*Y)/W;if(d>.17)continue;x.strokeStyle='rgba('+c[i%3]+','+a*.6*(1-d/.17)+')';x.beginPath();x.moveTo(p[i][0],p[i][1]);x.lineTo(p[j][0],p[j][1]);x.stroke()}
  p.forEach(function(q,i){x.fillStyle='rgba('+c[i%3]+','+Math.min(1,a*.85)+')';x.beginPath();x.arc(q[0],q[1],W/300,0,7);x.fill()})}],
 funke:['Glühwürmchen',640,function(x,W,H,t,c,a){bFade(x,W,H,c[1],1,a*.16);for(var i=0;i<30;i++){var px=(.5+.5*Math.sin(t*.03*(.6+bR(i,3))+bR(i,1)*6.283)*(.9+.1*Math.sin(t*.11+i)))*W,py=(.55+.45*Math.sin(t*.037*(.6+bR(i,4))+bR(i,2)*6.283))*H,z=a*(.55+.3*Math.sin(t*.35+i*2.1)),r=W/70;[[r,.1],[r*.55,.2],[r*.18,.95]].forEach(function(l){x.fillStyle='rgba('+(i%2?c[1]:'255,214,120')+','+Math.min(1,z*l[1])+')';x.beginPath();x.arc(px,py,l[0],0,7);x.fill()})}}],
 gitter:['Retro-Gitter',640,function(x,W,H,t,c,a){var h=H*.56,i,r=H*.3,g=x.createLinearGradient(0,h-r,0,h);bFade(x,W,h,c[2],1,a*.3);g.addColorStop(0,'rgba('+c[1]+','+a*.75+')');g.addColorStop(1,'rgba('+c[2]+','+a*.75+')');x.fillStyle=g;for(i=0;i<9;i++){var y0=h-r+i*r/9,y1=y0+r/9*(1-i*.075);x.save();x.beginPath();x.rect(0,y0,W,y1-y0);x.clip();x.beginPath();x.arc(W/2,h,r,Math.PI,0);x.fill();x.restore()}
  x.strokeStyle='rgba('+c[0]+','+a*.5+')';x.lineWidth=W/500;x.beginPath();for(i=-16;i<=16;i++){x.moveTo(W/2+i*W*.045,h);x.lineTo(W/2+i*W*.3,H)}for(i=0;i<12;i++){var q=(i+t*.12%1)/12,y=h+(H-h)*q*q*q;x.moveTo(0,y);x.lineTo(W,y)}x.moveTo(0,h);x.lineTo(W,h);x.stroke()}],
 stadt:['Stadt bei Nacht',640,function(x,W,H,t,c,a){bFade(x,W,H,c[0],1,a*.3);x.fillStyle='rgba(255,250,225,'+Math.min(1,a*.35)+')';x.beginPath();x.arc(W*.8,H*.2,H*.05,0,7);x.fill();for(var i=0;i<40;i++){x.fillStyle='rgba(255,255,255,'+a*.4*bR(i,8)+')';x.fillRect(bR(i,6)*W,bR(i,7)*H*.45,W/500,W/500)}
  for(var l=0;l<2;l++){var X=-W*.02,n=0,u=W/160;while(X<W){var s=l*50+n++,b=W*(.045+.05*bR(s,1)),h=H*(l?.2+.32*bR(s,2):.38+.34*bR(s,2)),k=c[l*2],q=k.split(',').map(function(v){return Math.round(v*(l?.1:.2)*Math.min(1.2,a+.3))});x.fillStyle='rgb('+q+')';x.fillRect(X,H-h,b-1,h);
    // Jedes Fenster geht für sich an und aus, im Schnitt alle paar Minuten.
    if(l)for(var f=0;f<Math.floor((b-u*2)/(u*2.2));f++)for(var e=0;e<Math.floor(h/(u*3));e++){var w=s*97+f*13+e;if(bR(w,Math.floor(t/150+bR(w,5))+9)>.62){x.fillStyle='rgba('+(bR(w,4)>.25?'255,214,140':c[1])+','+Math.min(1,a*.6)+')';x.fillRect(X+u+f*u*2.2,H-h+u*1.4+e*u*3,u*1.1,u*1.5)}}X+=b}}}],
 lauf:['Farbverlauf',128,function(x,W,H,t,c,a){var w=t*.012,X=Math.cos(w)*W*.6,Y=Math.sin(w)*H*.6,g=x.createLinearGradient(W/2-X,H/2-Y,W/2+X,H/2+Y);g.addColorStop(0,'rgba('+c[0]+','+a*.4+')');g.addColorStop(.5,'rgba('+c[2]+','+a*.22+')');g.addColorStop(1,'rgba('+c[1]+','+a*.4+')');x.fillStyle=g;x.fillRect(0,0,W,H)}],
 bild:['Eigenes Bild',960,function(x,W,H,t,c,a){if(!BIMG)return;var s=Math.max(W/BIMG.width,H/BIMG.height),w=BIMG.width*s,h=BIMG.height*s;x.globalAlpha=Math.min(1,a*.6);x.drawImage(BIMG,(W-w)/2,(H-h)/2,w,h);x.globalAlpha=1}],
 aus:['Keiner',128,function(){}]};
// Zufall, der bei gleichen Zahlen immer gleich ausfällt
function bR(i,k){var v=Math.sin(i*12.9898+k*78.233)*43758.5453;return v-Math.floor(v)}
function bFade(x,W,H,c,down,a){var g=x.createLinearGradient(0,down?0:H,0,down?H:0);g.addColorStop(0,'rgba('+c+','+a+')');g.addColorStop(1,'rgba('+c+','+a*.12+')');x.fillStyle=g;x.fillRect(0,0,W,H)}
var BIMG=null;
function bgNow(){return BG[CFG.look.bg]?CFG.look.bg:'lava'}
function bgPower(){return[.55,1,1.7][CFG.look.bgs-1]||1}
/* Die Farben: von selbst (Album oder Temperatur), aus dem Design oder eine feste. */
function bgCols(){var k=bgNow(),b=CFG.look.bgc,T=CFG.tile;if(k==='aus')return null;
 if(b==='tile')return[T.cpu.c,T.gpu.c,T.ram.c];if(b.charAt(0)==='#')return[b,bgMix(b,'#ffffff',.25),bgMix(b,'#101020',.35)];
 if(CFG.look.art&&artCols)return[artCols[0],artCols[1],bgMix(artCols[0],artCols[1],.5)];if(CFG.look.heat&&heatNow!==null)return[heatCol(heatNow),heatCol(heatNow+6),heatCol(heatNow-6)];
 return k==='lava'?null:[T.cpu.c,T.gpu.c,T.ram.c]}
function bgMix(a,b,f){a=lavaRgb(a);b=lavaRgb(b);return hex(a.map(function(v,i){return v+(b[i]-v)*f}))}
function bgCls(){var l=CFG.look,k=bgNow();return(l.font?' f-'+l.font:'')+(l.eck?' e-'+l.eck:'')+(l.kart?' k-'+l.kart:'')+(/lava|lauf|nord|aus/.test(k)?'':' tief')}
function bgPaint(c,k,cols,t,a){var x=c.getContext('2d');x.clearRect(0,0,c.width,c.height);BG[k][2](x,c.width,c.height,t,cols,a)}

/* ---------- Auswahl ---------- */
function bgset(){popup('Hintergrund',function(){var l=CFG.look,k=bgNow();setTimeout(bgThumbs,0);return '<div class="bgs">'+Object.keys(BG).map(function(b){return '<div class="bgt'+(b===k?' on':'')+'" data-tap="bgto:'+b+'"><canvas data-bg="'+b+'" width="256" height="144"></canvas>'+BG[b][0]+'</div>'}).join('')+'</div>'+
 (k==='bild'?set('Bild',opt('Am PC aussuchen','bgpic')):k==='aus'?'':set('Farbe',opt('Von selbst','set:look.bgc=auto','',l.bgc==='auto')+opt('Wie die Kacheln','set:look.bgc=tile','',l.bgc==='tile')+COLORS.map(function(c){return '<div class="sw'+(l.bgc===c?' on':'')+'" style="background:'+c+'" data-tap="set:look.bgc='+c+'"></div>'}).join('')))+
 (k==='aus'?'':set('Stärke',pick('look.bgs',[[1,'Zart'],[2,'Normal'],[3,'Kräftig']],l.bgs)))+(/bild|aus/.test(k)?'':set('Tempo',pick('look.bgv',[[1,'Ruhig'],[2,'Normal'],[3,'Schneller']],l.bgv))+set('Bewegt sich',onoff('look.move',l.move)))+
 '<div class="hint">„Von selbst“ nimmt die Farben vom Albumbild. Läuft keine Musik, richten sie sich nach der Temperatur.'+(CFG.eco?' Bei „Handy schonen“ steht der Hintergrund still.':'')+'</div>'})}
function bgThumbs(){var c=bgCols()||[CFG.tile.cpu.c,CFG.tile.gpu.c,CFG.tile.ram.c];c=c.map(function(v){return lavaRgb(v).join()});[].forEach.call($('pbox').querySelectorAll('canvas[data-bg]'),function(e){bgPaint(e,e.getAttribute('data-bg'),c,40,1)})}
function bgpic(){send('bgpick');toast('Am PC ist ein Fenster offen. Such dir dort ein Bild aus.')}
function gotPic(v){if(!v||!v.b){if(v&&v.pick)return;BIMG=null;lavaT=30;return}var i=new Image();i.onload=function(){BIMG=i;if(v.pick)CFG.look.bg='bild';save();dress();if(pop)pop()};i.src='data:image/jpeg;base64,'+v.b}
under(DO,{bgset:bgset,bgpic:bgpic,bgto:function(k){if(k==='bild'&&!BIMG){bgpic();return}put('look.bg='+k)}});

/* ---------- Uhr vom Ruhebild ---------- */
function clockHtml(s){if(CFG.look.uhr!=='zeiger')return hhmm(s);var p=s.split(':'),m=+p[1],h=(+p[0]%12+m/60)*30,i,o='';for(i=0;i<12;i++)o+='<line x1="50" y1="'+(i%3?7:5)+'" x2="50" y2="'+(i%3?10:13)+'" transform="rotate('+i*30+' 50 50)" stroke="#fff" stroke-opacity="'+(i%3?.45:.9)+'" stroke-width="'+(i%3?.8:1.6)+'" stroke-linecap="round"/>';
 return '<svg viewBox="0 0 100 100" class="zu"><circle cx="50" cy="50" r="48" fill="rgba(0,0,0,.25)" stroke="#fff" stroke-opacity=".35"/>'+o+'<line x1="50" y1="54" x2="50" y2="26" stroke="#fff" stroke-width="3.4" stroke-linecap="round" transform="rotate('+h+' 50 50)"/><line x1="50" y1="55" x2="50" y2="13" stroke="#fff" stroke-width="2" stroke-linecap="round" transform="rotate('+m*6+' 50 50)"/><circle cx="50" cy="50" r="3" fill="'+accent()+'"/></svg>'}

/* ========== Neue Version ==========
   Der PC schaut auf GitHub nach. Ein Tipp auf die Taste genügt, den Rest macht er allein. */
var UP=null,upAt=0;
P.down='M11 3h2v9.200l3.300-3.300 1.400 1.400L12 16l-5.700-5.700 1.400-1.400L11 12.200zM5 18h14v2.500H5z';
function upChip(){var e=$('uchip'),on=UP&&UP.st==='new';e.style.display=on?'flex':'none';if(on)txt(e,svg('down')+'Version '+esc(UP.v)+' holen')}
function upgo(){if(!UP||UP.st!=='new')return;closepop();send('update');UP.st='load';UP.p=0;upChip();upShow()}
function upShow(){if(full==='ring')return;if(full!=='up')showFull('up','<div class="hs" style="font-size:4.4rem;color:var(--ink)">Version '+esc(UP.v)+'</div><div class="ubar"><b id="ubar"></b></div><div class="hs" id="utx"></div>','');$('ubar').style.width=(UP.st==='go'?100:UP.p||0)+'%';
 txt($('utx'),UP.st==='go'?'Wird eingerichtet. Die Anzeige geht kurz weg und kommt von selbst wieder.':'Wird geladen, '+(UP.p||0)+' %')}
function upWait(){return UP&&UP.st==='go'&&Date.now()-upAt<150000}
function gotUp(v){var was=UP&&UP.st;UP=v;if(v.st==='load')upShow();else if(v.st==='go'){upAt=Date.now();if(window.A5&&A5.hold)A5.hold(150000);upShow();setTimeout(function(){if(offline&&full==='up'){hideFull();dark()}},151000)}
 else{if(full==='up')hideFull();if(v.st==='err')toast(v.t);else if(v.st==='ok')toast('Version '+v.now+' ist eingerichtet.');else if(v.ask)toast(v.st==='new'?'Version '+v.v+' ist da.':'Du hast schon die neueste Version.')}
 upChip();if(pop&&was!==v.st)pop()}
function upset(){popup('Neue Version',function(){var n=UP&&UP.st==='new';return set('Auf dem PC',esc(last&&last.ver||''))+set('Auf GitHub',n?opt('Version '+esc(UP.v)+' einrichten','upgo','',true):opt('Jetzt nachschauen','upask'))+set('Von selbst nachschauen',opt('An','upauto:1','',!UP||!!UP.auto)+opt('Aus','upauto:0','',!!UP&&!UP.auto))+'<div class="hint">Gibt es etwas Neues, steht oben in der Leiste eine Taste. Ein Tipp darauf lädt die neue Version und richtet sie am PC und am Handy ein. Das dauert etwa eine Minute, deine Einstellungen bleiben.</div>'})}
under(DO,{upset:upset,upgo:upgo,upask:function(){toast('Ich schaue nach …');send('updask')},upauto:function(v){if(!UP)UP={st:'none'};UP.auto=+v;send('updauto '+v);pop()}});
var line3=window.onLine;window.onLine=function(k,v){if(k==='J')gotPic(v);else if(k==='V')gotUp(v);else line3(k,v)};
