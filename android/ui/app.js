var $=function(i){return document.getElementById(i)};
// Eine Einheit rem: 1 % der Breite, auf sehr breiten Bildschirmen weniger, damit alles in die Höhe passt (siehe style.css)
function rem(){return Math.min(window.innerWidth/100,window.innerHeight/54)}
function has(v){return v!==null&&v!==undefined&&v===v}
function esc(s){return String(s).replace(/[&<>"]/g,function(c){return{'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;'}[c]})}
function num(v,d){return has(v)?v.toFixed(d||0).replace('.',LANG==='en'?'.':','):'–'}
function hhmm(c){if(!CFG.h12)return c;var h=+c.slice(0,2);return (h%12||12)+c.slice(2,5)+(h<12?' AM':' PM')}
function txt(e,h){if(e&&e._h!==h){e._h=h;e.innerHTML=h}}
function dur(s){var d=Math.floor(s/86400),h=Math.floor(s%86400/3600),m=Math.floor(s%3600/60);return d?d+' T '+h+' Std':h?h+' Std '+m+' Min':m+' Min'}
function mmss(s){s=Math.max(0,Math.floor(s));return Math.floor(s/60)+':'+('0'+s%60).slice(-2)}
function send(c){if(window.A5&&A5.send)A5.send(c)}
function buzz(){if(window.A5&&A5.buzz)A5.buzz()}

/* ---------- Einstellungen, liegen am Handy ---------- */
var BLUE='#338ced',GREEN='#00a888',VIOL='#9887ef',ORNG='#e8833a',PINK='#e0609f',WHITE='#ededee',COLORS=[BLUE,GREEN,VIOL,ORNG,PINK,WHITE];
function defaults(){return{v:2,tiles:['fps','cpu','gpu','ram'],
 tile:{fps:{c:WHITE,every:2,span:20,sub2:''},cpu:{c:BLUE,style:'ring',sub:'ct',warn:85,pos:'',sub2:''},gpu:{c:GREEN,style:'ring',sub:'gt',warn:83,pos:'',sub2:''},ram:{c:VIOL,style:'ring',sub:'ru',pos:'',sub2:''},vram:{c:ORNG,style:'ring',sub:'gv',pos:'',sub2:''},clock:{c:WHITE,sub2:''},strom:{c:ORNG},v0:{c:BLUE,m:[],n:'',style:'ring'},v1:{c:GREEN,m:[],n:'',style:'ring'},v2:{c:VIOL,m:[],n:'',style:'ring'},v3:{c:ORNG,m:[],n:'',style:'ring'}},ha:{n:{},u:{},fav:[]},pow:{e:'',p:'',n:'',g:'',pr:''},
 keys:['prev','play','next','mute','voldown','volup'],step:2,bar:{date:1,up:1,phone:1,x:[]},hide:{},names:{},bright:0,home:90,song:1,
 look:{theme:'schwarz',bg:'lava',bgc:'auto',bgs:2,bgv:2,font:'',eck:'',kart:'',uhr:'',art:1,move:1,heat:1,fire:60,saver:10,name:'',start:1,bye:1},snd:{click:1},warn:{temp:1,disk:1,hung:1},drink:{every:60,later:0,n:0,day:'',snd:1},pet:{on:1,name:'Pixel',talk:1,love:0,fed:0},vo:{last:1},tabs:{n:30},price:30,cur:LANG==='en'?'usd':'eur',h12:0,named:'',viz:1,autopause:1,nt:{on:1,game:1,text:1,snd:0,off:{}},lamp:{plugs:0,hide:{}},bat:{bar:1,warn:15},deck:{size:8,sets:{},names:{}},alarms:[],timer:0,wheel:[],gall:0,eco:0,ecot:0,off:{},seen:''}}
var CFG=defaults();
// Gespeichertes über die Vorgaben legen, damit neue Einstellungen nach einem Update nicht fehlen.
function plain(x){return x&&typeof x==='object'&&!(x instanceof Array)}
function under(a,b){for(var k in b){if(k==='__proto__')continue;if(plain(b[k])&&plain(a[k]))under(a[k],b[k]);else a[k]=b[k]}return a}
(function(){var s='';try{s=window.A5&&A5.load?A5.load():localStorage.getItem('cfg');var c=s&&JSON.parse(s);if(c&&c.v===2)under(CFG,c)}catch(e){}})();
function save(){var s=JSON.stringify(CFG);try{if(window.A5&&A5.save)A5.save(s);else localStorage.setItem('cfg',s)}catch(e){}}

/* ---------- Weiche Bewegung: Werte laufen über eine gedämpfte Feder ---------- */
var S={},raf=0,then=0,last=null,offline=true;
// Beim Schonen springen die Werte, statt weich zu laufen. Dann zeichnet das Handy einmal je Sekunde statt sechzigmal.
function glide(id,v,draw){var o=S[id];if(!has(v)){delete S[id];draw(null);return}
 if(!o||CFG.eco){S[id]={x:v,v:0,to:v,draw:draw};draw(v);return}
 o.to=v;o.draw=draw;if(!raf){then=0;raf=requestAnimationFrame(tick)}}
function tick(now){var dt=then?Math.min(.05,(now-then)/1000):.016,busy=false,w=4,k;then=now;
 for(k in S){var o=S[k],d=o.to-o.x;if(d===0&&o.v===0)continue;
  if(Math.abs(d)<.02&&Math.abs(o.v)<.05){o.x=o.to;o.v=0}else{o.v+=(w*w*d-2*w*o.v)*dt;o.x+=o.v*dt;busy=true}
  o.draw(o.x)}
 raf=busy?requestAnimationFrame(tick):0}
function gnum(id,v,d,u){glide(id,v,function(x){txt($(id),x===null?'–':num(x,d)+(u?'<small> '+u+'</small>':''))})}
// Zahl aus rollenden Ziffern: Nur die Stellen bewegen sich, die sich wirklich ändern.
function odo(e,v){if(!e)return;var s=has(v)?String(Math.round(v)):'',n=4,i;
 if(!e._o){e._o=1;var h='';for(i=0;i<n;i++)h+='<span class="z"><b><i>0</i><i>1</i><i>2</i><i>3</i><i>4</i><i>5</i><i>6</i><i>7</i><i>8</i><i>9</i></b></span>';e.className='odo';e.innerHTML=h}
 for(i=0;i<n;i++){var c=s.charAt(s.length-n+i),sp=e.children[i];sp.className=s.length-n+i>=0?'':'z';if(s.length-n+i>=0)sp.firstChild.style.transform='translateY(-'+c+'em)'}}

/* ---------- Messwerte: jeder hat Namen, Einheit, Farbe und zwei Stunden Verlauf ---------- */
var M={},G={},T0=Date.now(),N=7200,hsec=-1;
function met(id,g,n,u,dec,get,lo,hi){M[id]={id:id,g:g,n:n,u:u,d:dec,get:get,lo:lo,hi:hi,h:null};G[g].m.push(id)}
function grp(id,n){G[id]={n:n,m:[]}}
grp('fps','Bilder pro Sekunde');grp('cpu','Prozessor');grp('gpu','Grafikkarte');grp('ram','Arbeitsspeicher');grp('fans','Lüfter');grp('disk','Festplatten');grp('phone','Handy');grp('sys','Programme');grp('net','Internet');grp('pow','Strom');
function sub(o,k){return function(d){return d[o]?d[o][k]:null}}
met('fps','fps','FPS','FPS',0,function(d){return d.shown?rate(d.shown.v.slice(-4),d.shown.g):null});
// Außerhalb eines Spiels heißt 0, dass das Bild steht. Dann gibt es keine FPS, null steht für Stillstand.
function rate(a,g){var b=g?a:a.filter(function(v){return v>0});return b.length?avg(b):null}
met('cl','cpu','Auslastung','%',0,sub('cpu','load'),0,100);met('ct','cpu','Temperatur','°C',0,sub('cpu','temp'),20,100);
met('cc','cpu','Takt','GHz',1,function(d){return d.cpu&&has(d.cpu.clock)?d.cpu.clock/1000:null});met('cp','cpu','Verbrauch','W',0,sub('cpu','power'));
met('gl','gpu','Auslastung','%',0,sub('gpu','load'),0,100);met('gt','gpu','Temperatur','°C',0,sub('gpu','temp'),20,100);met('gh','gpu','Heißeste Stelle','°C',0,sub('gpu','hot'),20,110);
met('gc','gpu','Takt','MHz',0,sub('gpu','clock'));met('gp','gpu','Verbrauch','W',0,sub('gpu','power'));met('gv','gpu','Speicher','GB',1,sub('gpu','vu'));
met('ru','ram','Belegt','GB',1,sub('ram','used'));met('rl','ram','Anteil','%',0,function(d){return d.ram?100*d.ram.used/d.ram.total:null},0,100);met('rt','ram','Temperatur','°C',0,sub('ram','temp'),20,90);
var PH=null;met('pb','phone','Akku','%',0,function(){return PH&&PH.p},0,100);met('pt','phone','Temperatur','°C',0,function(){return PH&&PH.t},15,50);
function xt(k){return function(d){return d.x?d.x[k]:null}}
met('nd','net','Download','Mbit/s',1,xt('dn'));met('nu','net','Upload','Mbit/s',1,xt('up'));met('np','net','Ping','ms',0,function(d){return d.x&&d.x.ping>=0?d.x.ping:null});met('pw','pow','Verbrauch','W',0,function(d){return powNow(d)});
met('vm','sys','Speicher belegt','GB',1,sub('ram','used'));
function avg(a){var s=0;for(var i=0;i<a.length;i++)s+=a[i];return a.length?s/a.length:null}
function fanName(f){return nm('f:'+f.k,f.n)}
// Selbst vergebene Namen. ORIG merkt sich, wie etwas von sich aus heißt.
var ORIG={};function nm(id,n){ORIG[id]=n;return CFG.names[id]||n}
function fanText(f){return has(f.v)?(f.v>0?'<b>'+num(f.v)+'</b> U/min':'steht gerade'):has(f.p)?'<b>'+num(f.p)+'</b> %':'kein Signal'}
function dynamic(d){(d.fans||[]).forEach(function(f){var id='f:'+f.k,k=f.k;if(!M[id])met(id,'fans','','',0,function(d){var x=fanOf(d,k);return x?(has(x.v)?x.v:x.p):null});M[id].n=fanName(f);M[id].u=has(f.p)&&!has(f.v)?'%':'U/min'});
 (d.disks||[]).forEach(function(k){var id='d:'+k.n.slice(0,2);if(!M[id])met(id,'disk','','°C',0,function(d){var x=diskOf(d,id);return x?x.temp:null},15,80);M[id].n=k.n})}
function fanOf(d,k){return(d.fans||[]).filter(function(f){return f.k===k})[0]}
function diskOf(d,id){return(d.disks||[]).filter(function(x){return 'd:'+x.n.slice(0,2)===id})[0]}
function record(d){var s=Math.floor((Date.now()-T0)/1000);if(s===hsec)return;var gap=hsec<0?1:s-hsec;
 for(var id in M){var m=M[id],v=m.get(d);if(!m.h){if(!has(v))continue;m.h=new Float32Array(N);for(var i=0;i<N;i++)m.h[i]=NaN}
  // Eine ausgelassene Sekunde ist nur ein verspätetes Paket. Eine echte Pause bleibt als Lücke sichtbar.
  for(var j=Math.max(1,gap-N);j<=gap;j++)m.h[(hsec<0?s:hsec+j)%N]=j===gap||gap<=3?(has(v)?v:NaN):NaN}
 hsec=s}
function val(m,s){return m.h&&s>=0&&s<=hsec&&s>hsec-N?m.h[s%N]:NaN}

/* ---------- Verlauf zeichnen ---------- */
function rgba(hex,a){return 'rgba('+parseInt(hex.slice(1,3),16)+','+parseInt(hex.slice(3,5),16)+','+parseInt(hex.slice(5,7),16)+','+a+')'}
function fit(c){var w=c.clientWidth,h=c.clientHeight,q=Math.min(2,window.devicePixelRatio||1);if(!w)return null;if(c.width!==Math.round(w*q)||c.height!==Math.round(h*q)){c.width=Math.round(w*q);c.height=Math.round(h*q)}
 var x=c.getContext('2d');x.setTransform(q,0,0,q,0,0);x.clearRect(0,0,w,h);x.w=w;x.h=h;return x}
function nice(v){var p=Math.pow(10,Math.floor(Math.log(Math.max(v,1e-6))/Math.LN10)),f=v/p;return p*(f<=1?1:f<=2?2:f<=2.5?2.5:f<=4?4:f<=5?5:f<=8?8:10)}
// o: ids, cols, span in Sekunden, back = Abstand zur Gegenwart, cur = Sekunde unter dem Finger
function chart(c,o){var x=fit(c);if(!x)return;var u=rem(),L=(has(o.pad)?o.pad:5)*u,B=o.axis?2.8*u:.8*u,W=x.w-L-(o.right||0)*u,H=x.h-B-u,end=(Date.now()-T0)/1000-1-(o.back||0),beg=end-o.span,i,k;
 var m0=M[o.ids[0]],lo=m0.lo,hi=m0.hi,step=Math.max(1,Math.floor(o.span/(W*.8)));
 if(!has(hi)){hi=0;for(k=0;k<o.ids.length;k++)for(i=Math.floor(beg);i<=end;i+=1){var q=val(M[o.ids[k]],i);if(q>hi)hi=q}var top=hi*1.03;hi=nice(Math.max(hi*1.08,m0.d?1:10));lo=0;
  if(c._hi&&Math.abs(c._hi-hi)>.001&&c._id===o.ids[0]){c._hi=Math.max(top,c._hi+(hi-c._hi)*.18);if(Math.abs(c._hi-hi)<hi*.01)c._hi=hi;hi=c._hi}else c._hi=hi;c._id=o.ids[0]}
 function X(t){return L+W*(t-beg)/o.span}function Y(v){return u+H-H*(Math.max(lo,Math.min(hi,v))-lo)/(hi-lo)}
 x.font=1.6*u+'px Roboto,sans-serif';x.textBaseline='middle';
 for(i=0;i<=4;i++){var gv=lo+(hi-lo)*i/4,y=u+H-H*i/4;x.strokeStyle=GRID;x.lineWidth=1;x.beginPath();x.moveTo(L,y);x.lineTo(L+W,y);x.stroke();if(L){x.fillStyle='#8f8f96';x.textAlign='right';x.fillText(num(gv,hi-lo<8?1:0),L-u,y)}}
 if(o.axis){var st=[10,30,60,120,300,600,900,1800,3600];for(k=0;k<st.length&&o.span/st[k]>6;k++);st=st[Math.min(k,st.length-1)];x.textAlign='center';x.fillStyle='#8f8f96';
  var off=-new Date().getTimezoneOffset()*60,a0=Math.ceil((beg+T0/1000+off)/st)*st;for(;;a0+=st){var t=a0-off-T0/1000;if(t>end)break;var px=X(t);if(px<L+2*u||px>L+W-2*u)continue;var dd=new Date(T0+t*1000);x.fillText(dd.getHours()+':'+('0'+dd.getMinutes()).slice(-2)+(st<60?':'+('0'+dd.getSeconds()).slice(-2):''),px,x.h-1.2*u)}}
 x.save();x.beginPath();x.rect(L,0,W+u,x.h);x.clip();
 o.ids.forEach(function(id,ki){var m=M[id],col=o.cols[ki],pts=[],s0=Math.floor(beg/step)*step-step;
  function flush(){if(pts.length){x.beginPath();x.moveTo(pts[0][0],pts[0][1]);for(var i=1;i<pts.length-1;i++)x.quadraticCurveTo(pts[i][0],pts[i][1],(pts[i][0]+pts[i+1][0])/2,(pts[i][1]+pts[i+1][1])/2);if(pts.length>1)x.lineTo(pts[pts.length-1][0],pts[pts.length-1][1]);
    x.strokeStyle=col;x.lineWidth=.28*u;x.lineJoin='round';x.stroke();
    if(o.fill){x.lineTo(pts[pts.length-1][0],u+H);x.lineTo(pts[0][0],u+H);var g=x.createLinearGradient(0,u,0,u+H);g.addColorStop(0,rgba(col,.32));g.addColorStop(1,rgba(col,0));x.fillStyle=g;x.fill()}}pts=[]}
  for(var s=s0;s<=end+1+step;s+=step){var a=0,n=0;for(var j=0;j<step;j++){var v=val(m,s+j);if(v===v){a+=v;n++}}if(n)pts.push([X(s+(step-1)/2),Y(a/n)]);else if(s<=hsec)flush()}flush()});
 if(has(o.cur)){var cv=val(m0,Math.round(o.cur));if(cv===cv){var cx=X(Math.round(o.cur)),cy=Y(cv);x.strokeStyle='#77777e';x.lineWidth=1;x.beginPath();x.moveTo(cx,u);x.lineTo(cx,u+H);x.stroke();x.fillStyle='#fff';x.beginPath();x.arc(cx,cy,.75*u,0,7);x.fill();
   var dt=new Date(T0+Math.round(o.cur)*1000),lab=num(cv,m0.d)+' '+m0.u+'   '+dt.getHours()+':'+('0'+dt.getMinutes()).slice(-2)+':'+('0'+dt.getSeconds()).slice(-2);x.font='500 '+1.9*u+'px Roboto,sans-serif';var lw=x.measureText(lab).width+2.4*u,lx=Math.max(L,Math.min(L+W-lw,cx-lw/2)),ly=cy>7*u?cy-5*u:cy+2*u;x.fillStyle='#f1f1f2';x.beginPath();rr(x,lx,ly,lw,3.6*u,u);x.fill();x.fillStyle='#111';x.textAlign='left';x.fillText(lab,lx+1.2*u,ly+1.85*u)}}
 x.restore()}
function rr(x,a,b,w,h,r){x.moveTo(a+r,b);x.arcTo(a+w,b,a+w,b+h,r);x.arcTo(a+w,b+h,a,b+h,r);x.arcTo(a,b+h,a,b,r);x.arcTo(a,b,a+w,b,r)}

/* ---------- FPS-Graph der Startseite: vier Punkte pro Sekunde, läuft gleichmäßig durch ---------- */
var GRID='#2a2a2e',LJ={},LV={},inGame=false,still=false,newest=null,head=null,top=60,topTo=60,lt=0,lraf=0,half=false,calmAt=0,calmV=null;
function feed(s,hz){if(!s){newest=null;return}inGame=!!s.g;
 if(newest!==null&&(s.n<newest-8||s.n>newest+80)){LV={};LJ={};newest=null}
 for(var i=0;i<s.v.length;i++){var k=s.n-s.v.length+1+i;if(LV[k]===undefined)LV[k]=s.v[i];if(s.s&&s.s[i])LJ[k]=1}
 if(newest===null||head===null)head=s.n-5;newest=s.n;
 var m=hz||60;for(k in LV){if(k<head-245){delete LV[k];delete LJ[k]}else if(k>head-CFG.tile.fps.span*4&&LV[k]>m)m=LV[k]}topTo=m>(hz||60)?nice(m):m;
 if(!lraf){lt=0;lraf=requestAnimationFrame(live)}}
// Steht das Bild, zeigt die Kachel gedämpft, wie oft die Grafikkarte dasselbe Bild an den Monitor schickt.
function calmText(d){var e=$('fpsb');if(!e||!d)return;var st=still&&d.shown;e.className='big num'+(st?' still':'');txt($('fpsu'),st&&has(d.hz)?' Hz':'');txt($('fpsg'),st?'Bild steht still':d.fps?esc(d.fps.game):d.shown?'':'wartet auf Werte')}
function live(now){var c=$('live');if(newest===null||offline||page!==0||!c||sheet){lraf=0;head=null;return}
 lraf=requestAnimationFrame(live);half=!half;if(half||CFG.eco&&now-lt<240)return; // 30 Bilder pro Sekunde reichen und halten das Handy kühl
 var o=CFG.tile.fps,SPAN=o.span*4,dt=lt?Math.min(CFG.eco?.5:.1,(now-lt)/1000):0,gap=newest-5-head;lt=now;
 if(Math.abs(gap)>14)head=newest-5;else head+=dt*4*Math.max(0,Math.min(2,1+gap*.08));
 if(head>newest)head=newest;top+=(topTo-top)*Math.min(1,dt*3);
 var h=Math.floor(head),k,v,lc=tint(o.c);
 // Die Zahl ist der Schnitt der letzten Sekunden und wechselt nur im eingestellten Takt.
 if(now-calmAt>o.every*1000||calmV===null){var a=[];for(k=h-Math.max(3,o.every*4)+1;k<=h;k++)if(has(LV[k]))a.push(LV[k]);if(a.length){v=rate(a,inGame);calmAt=now;still=v===null;if(still)v=last&&last.hz;if(calmV===null||!has(v)||Math.abs(v-calmV)>=1)calmV=has(v)?v:null;odo($('fpsn'),calmV);calmText(last)}}
 var x=fit(c);if(!x)return;var u=rem(),R=x.w-2.6*u,step=R/SPAN,pad=2.3*u,B=x.h-.3*u;
 function Y(v){return B-(B-pad)*Math.min(1,v/top)}
 x.strokeStyle=GRID;x.lineWidth=1;[0,.5,1].forEach(function(g){x.beginPath();x.moveTo(0,Y(g*top));x.lineTo(x.w,Y(g*top));x.stroke()});
 var fr=head-h,pts=[];for(k=h-SPAN-1;k<=h;k++)if(has(LV[k]))pts.push([R-(head-k)*step,Y((has(LV[k-1])&&has(LV[k+1]))?(LV[k-1]+2*LV[k]+LV[k+1])/4:LV[k])]);
 if(!pts.length)return;var p=has(LV[h])?LV[h]:0,q=has(LV[h+1])?LV[h+1]:p,e=fr*fr*(3-2*fr),ey=Y(p+(q-p)*e);pts.push([R,ey]);
 function path(){x.beginPath();x.moveTo(pts[0][0],pts[0][1]);for(var i=1;i<pts.length-1;i++){var p=pts[i],n=pts[i+1];x.quadraticCurveTo(p[0],p[1],(p[0]+n[0])/2,(p[1]+n[1])/2)}x.lineTo(R,ey)}
 path();x.lineTo(R,B);x.lineTo(pts[0][0],B);x.closePath();var gr=x.createLinearGradient(0,pad,0,B);gr.addColorStop(0,rgba(lc,.3));gr.addColorStop(1,rgba(lc,0));x.fillStyle=gr;x.fill();
 path();x.strokeStyle=lc;x.lineWidth=.32*u;x.lineJoin='round';x.stroke();
 // Ruckler: ein roter Strich von oben bis zur Linie
 x.strokeStyle='#ff4d4f';x.lineWidth=.45*u;for(k=h-SPAN;k<=h;k++)if(LJ[k]&&has(LV[k])){var jx=R-(head-k)*step;x.beginPath();x.moveTo(jx,pad);x.lineTo(jx,Y(LV[k]));x.stroke()}
 var pu=(now%1600)/1600;x.fillStyle=rgba(lc,(.35*(1-pu)).toFixed(3));x.beginPath();x.arc(R,ey,(.7+1.5*pu)*u,0,7);x.fill();
 x.fillStyle=lc;x.beginPath();x.arc(R,ey,.7*u,0,7);x.fill()}

/* ---------- Symbole ---------- */
var P={prev:'M6 6h2v12H6zm3.500 6 8.500 6V6z',next:'M6 18l8.500-6L6 6v12zM16 6v12h2V6z',play:'M8 5v14l11-7z',pause:'M6 5h4v14H6zM14 5h4v14h-4z',minus:'M5 11h14v2H5z',plus:'M11 5h2v6h6v2h-6v6h-2v-6H5v-2h6z',
 vol:'M3 9v6h4l5 5V4L7 9H3zm13.500 3A4.500 4.500 0 0 0 14 8v8a4.500 4.500 0 0 0 2.500-4z',mute:'M3 9v6h4l5 5V4L7 9H3zm18.500.9-1.400-1.400L17.500 11.100l-2.600-2.600-1.400 1.400 2.600 2.600-2.600 2.600 1.400 1.400 2.600-2.600 2.600 2.600 1.400-1.400-2.600-2.600z',
 mic:'M12 14a3 3 0 0 0 3-3V5a3 3 0 0 0-6 0v6a3 3 0 0 0 3 3zm5.300-3c0 3-2.540 5.100-5.300 5.100S6.700 14 6.700 11H5c0 3.410 2.720 6.230 6 6.720V21h2v-3.280c3.280-.48 6-3.300 6-6.720z',
 micoff:'M19 11h-1.700c0 .74-.16 1.430-.43 2.050l1.230 1.230c.56-.98.9-2.090.9-3.280zm-4.020.17c0-.06.02-.11.02-.17V5a3 3 0 0 0-6 0v.18l5.980 5.990zM4.270 3 3 4.270l6.010 6.010V11a3 3 0 0 0 3.670 2.920l1.660 1.660A5.200 5.200 0 0 1 12 16.100c-2.760 0-5.300-2.100-5.300-5.100H5c0 3.410 2.720 6.230 6 6.720V21h2v-3.280c.91-.13 1.770-.45 2.540-.9L19.730 21 21 19.730z',
 note:'M12 3v10.550A4 4 0 1 0 14 17V7h4V3z',mixer:'M4 4h2v8H4zM3 13h4v2H6v5H4v-5H3zM11 4h2v3h-2zM10 8h4v2h-1v10h-2V10h-1zM18 4h2v10h-2zM17 15h4v2h-1v3h-2v-3h-1z',chat:'M4 4h16a2 2 0 0 1 2 2v10a2 2 0 0 1-2 2H8l-5 4V6a2 2 0 0 1 1-2z',
 back:'M20 11H7.830l5.590-5.590L12 4l-8 8 8 8 1.410-1.410L7.830 13H20z',x:'M19 6.410 17.590 5 12 10.590 6.410 5 5 6.410 10.590 12 5 17.590 6.410 19 12 13.410 17.590 19 19 17.590 13.410 12z',back10:'M12 5V1L7 6l5 5V7a6 6 0 1 1-6 6H4a8 8 0 1 0 8-8z',fwd10:'M12 5V1l5 5-5 5V7a6 6 0 1 0 6 6h2a8 8 0 1 1-8-8z',tune:'M3 17v2h6v-2zM3 5v2h10V5zm10 16v-2h8v-2h-8v-2h-2v6zM7 9v2H3v2h4v2h2V9zm14 4v-2H11v2zm-6-4h2V7h4V5h-4V3h-2z'};
function svg(p){return '<svg viewBox="0 0 24 24"><path d="'+P[p]+'"/></svg>'}
var ICON={};
function ic(k,n){return '<div class="ic'+(ICON[k]?' has" style="background-image:url(data:image/png;base64,'+ICON[k]+')"></div>':'">'+esc(n.charAt(0).toUpperCase())+'</div>')}

/* ---------- Startseite ---------- */
var TILES={fps:'FPS',cpu:'CPU',gpu:'GPU',ram:'RAM',vram:'Grafikspeicher',fans:'Lüfter',clock:'Uhr',strom:'Strom',v0:'Eigene Werte 1',v1:'Eigene Werte 2',v2:'Eigene Werte 3',v3:'Eigene Werte 4',none:'Nichts'};
var RING={cpu:'cl',gpu:'gl',ram:'rl',vram:'vl'},TGRP={fps:'fps',cpu:'cpu',gpu:'gpu',ram:'ram',vram:'gpu',fans:'fans',clock:'sys',strom:'pow'};
var SUBS={cpu:['ct','cc','cp'],gpu:['gt','gh','gc','gp','gv'],ram:['ru','rt'],vram:['gv','gt']};
function tileVal(t,d){return t==='vram'?(d.gpu&&d.gpu.vt?100*d.gpu.vu/d.gpu.vt:null):M[RING[t]].get(d)}
function arc(share){var a0=135,a=a0+270*Math.max(0,Math.min(1,share)),r=44,R=Math.PI/180;function Q(x){return (50+r*Math.cos(x*R)).toFixed(2)+' '+(50+r*Math.sin(x*R)).toFixed(2)}
 return 'M'+Q(a0)+'A'+r+' '+r+' 0 '+(a-a0>180?1:0)+' 1 '+Q(a)}
function tname(t){return esc(own(t)?CFG.tile[t].n||TILES[t]:nm('t:'+t,TILES[t]))}
function buildHome(){S={};calmV=null;var h='';CFG.tiles.forEach(function(t,i){if(t==='none')return;var a=' data-tap="tile:'+i+'" data-hold="tileset:'+i+'"',o=CFG.tile[t];
  if(t==='fps')h+='<div class="card tile wide'+(o.sub2?' fuss':'')+'"'+a+'><h2>'+tname(t)+'<small id="fpsg"></small></h2><div class="big num" id="fpsb"><span id="fpsn"></span><small id="fpsu"></small></div><canvas id="live"></canvas><div class="foot"><span id="lspan">letzte '+(o.span<60?o.span+' Sekunden':'Minute')+'</span><span id="brake"></span></div>'+xval(t)+'</div>';
  else if(t==='strom')h+=stromHtml(i,a);else if(own(t))h+=ownHtml(t,i,a);
  else if(t==='fans')h+='<div class="card tile"'+a+'><h2>'+tname(t)+'</h2><div class="rows" id="tfans"></div></div>';
  else if(t==='clock')h+='<div class="card tile"'+a+'><div class="big clk" id="tclk"></div><div class="clkd" id="tclkd"></div>'+xval(t)+'</div>';
  else if(o.style==='line')h+='<div class="card tile" id="t'+i+'"'+a+'><h2>'+tname(t)+'</h2><div class="big num"><span id="tv'+i+'"></span></div><canvas id="tc'+i+'"></canvas><div class="foot"><span id="ts'+i+'"></span></div>'+xval(t)+'</div>';
  else h+='<div class="card tile" id="t'+i+'"'+a+'><h2>'+tname(t)+'</h2><svg class="ring" viewBox="0 0 100 100"><path fill="none" stroke="'+GRID+'" stroke-width="8" stroke-linecap="round" d="'+arc(1)+'"/><path id="tr'+i+'" fill="none" stroke="'+tint(o.c)+'" stroke-width="8" stroke-linecap="round"/></svg><div class="big mid" id="tv'+i+'"></div><div class="low" id="ts'+i+'"></div>'+xval(t)+'</div>'});barHtml();
 $('tiles').innerHTML=h;$('keys').innerHTML=CFG.keys.map(function(k,i){return k==='none'?'':'<div class="key'+(k==='play'?' main':'')+(i===3?' gap':'')+'" id="key'+i+'" data-tap="key:'+i+'" data-hold="keyset:'+i+'"><svg viewBox="0 0 24 24"><path/></svg><span></span></div>'}).join('');
 $('song').style.display=CFG.song?'':'none';$('keys').style.flex=CFG.song?'':'1';[].forEach.call($('keys').children,function(e){e.style.flex=CFG.song?'':'1'});
 ['date','up','phone'].forEach(function(k){$(k).style.display=CFG.bar[k]?'':'none'})}
function subText(id,d,x){var m=M[id],v=has(x)?x:m.get(d);if(!has(v))return '';if(id==='ru')return num(v,1)+'<small> von '+num(d.ram.total)+' GB</small>';if(id==='gv')return num(v,1)+'<small> von '+num(d.gpu.vt)+' GB</small>';return num(v,m.d)+' '+m.u}
function home(d){CFG.tiles.forEach(function(t,i){
  if(t==='none')return;xdraw(t,d);if(t==='strom'){stromTile(i,d);return}if(own(t)){ownDraw(t,i,d);return}if(t==='fps'){calmText(d);var bk=brake(d,1);txt($('brake'),bk);$('lspan').style.display=bk?'none':'';if(!d.shown)odo($('fpsn'),d.fps?d.fps.v:null);return}
  if(t==='fans'){txt($('tfans'),(d.fans||[]).slice(0,4).map(function(f){return '<div class="row" style="display:block;padding:.7rem 0"><div class="sub">'+esc(fanName(f))+'</div><div style="font-size:2.6rem">'+fanText(f)+'</div></div>'}).join('')||'<div class="sub">Kein Lüfterwert</div>');return}
  if(t==='clock'){txt($('tclk'),hhmm(d.clock));txt($('tclkd'),d.date);return}
  var o=CFG.tile[t],v=tileVal(t,d),cl='card tile'+(o.style==='line'?o.sub2?' fuss':'':(o.pos?' mitte':'')+(o.sub2?' zwei':'')),lc='low',ar='',tv=t==='cpu'?M.ct.get(d):t==='gpu'?M.gt.get(d):null;
  if(o.warn&&has(tv)){if(tv>=o.warn+10){cl+=' critc';lc+=' crit';ar=' <small>▲ zu heiß</small>'}else if(tv>=o.warn){cl+=' hotc';lc+=' hot';ar=' <small>▲ heiß</small>'}}
  $('t'+i).className=cl+($('t'+i)._down?' down':'');
  glide('t'+i,v,function(x){if(o.style==='line')return;var p=$('tr'+i);if(!p)return;p.setAttribute('d',arc((x||0)/100));p.setAttribute('stroke',tint(o.c));p.style.visibility=x>=.5?'':'hidden';txt($('tv'+i),x===null?'–':Math.round(x)+'<small> %</small>')});
  if(o.style==='line'){if(!$('tv'+i)._o)$('tv'+i).insertAdjacentHTML('afterend','<small>%</small>');odo($('tv'+i),v);if(M[RING[t]])chart($('tc'+i),{ids:[RING[t]],cols:[tint(o.c)],span:60,pad:0,fill:1});else chart($('tc'+i),{ids:['gv'],cols:[tint(o.c)],span:60,pad:0,fill:1})}
  else $('ts'+i).className=lc;
  // Ist es zu heiß, zählt nur noch die Temperatur.
  var sb=ar?(t==='cpu'?'ct':'gt'):o.sub;showVal('ts'+i+sb,sb,d,function(h){txt($('ts'+i),h===null?'<small>'+(sb.slice(1)==='t'?'kein Fühler':'–')+'</small>':h+ar)})});
 barDraw();song(d);keys(d)}
function song(d){var m=d.media;txt($('title'),m?esc(m.title):'Keine Musik');txt($('artist'),m?esc(m.artist):'Tippen für die Tonzentrale');$('songp').style.width=m&&m.dur?100*m.pos/m.dur+'%':0}
function all(d){return d.mute&&d.mic!==true}
var ACT={prev:['Zurück','prev'],play:['Start und Pause','play'],next:['Weiter','next'],mute:['Alles stumm','vol'],mic:['Nur Mikrofon','mic'],out:['Nur Ton','vol'],voldown:['Leiser','minus'],volup:['Lauter','plus'],mixer:['Tonzentrale','mixer'],jumpb:['10 Sek. zurück','back10'],jumpf:['10 Sek. vor','fwd10'],spotify:['Spotify','note'],discord:['Discord','chat'],none:['Leer','x']};
function keys(d){CFG.keys.forEach(function(k,i){var e=$('key'+i);if(!e)return;var n=ACT[k][0],p=ACT[k][1],c='key'+(k==='play'?' main':'')+(i===3?' gap':'');
  if(k==='play'){var on=d.media&&d.media.playing;p=on?'pause':'play';n=on?'Pause':'Start'}
  else if(k==='mute'){var al=all(d);c+=al?' on':d.mute||d.mic===false?' part':'';p=d.mute?'mute':d.mic===false?'micoff':'vol';n=al?(d.mic===false?'Alles aus':'Ton aus'):d.mute?'Mikro an':d.mic===false?'Mikro aus':'Stumm'}
  else if(k==='mic'){if(d.mic===false){c+=' on';p='micoff'}n=d.mic===false?'Mikro aus':has(d.mic)?'Mikro an':'Kein Mikro'}
  else if(k==='out'){if(d.mute){c+=' on';p='mute'}n=d.mute?'Ton aus':'Ton an'}
  else if(k==='vflip'){var vk=voiceNow();if(vk)c+=' von';n=vk?VOICES[vk][0]:'Stimme'}
  else if(k==='volup'){n=has(volNow(d))?volNow(d)+' %':'Lauter'}
  if(CFG.names['k:'+k])n=esc(CFG.names['k:'+k]);e.className=c+(e._down?' down':'');e.querySelector('path').setAttribute('d',P[p]);txt(e.querySelector('span'),n)})}
var ACTDO={};
function act(k){if(ACTDO[k]){ACTDO[k]();return}var s=CFG.step,d=last||{};if(k==='voldown'||k==='volup'){send('step '+(k==='volup'?s:-s));if(has(d.vol)){hold('vol',Math.max(0,Math.min(100,volNow(d)+(k==='volup'?s:-s))));keys(d)}}else if(k==='mixer')music();else if(k==='jumpb')send('jump -10');else if(k==='jumpf')send('jump 10');else send(k)}
// Nach einer Eingabe gilt kurz der eigene Wert, sonst springt der Regler zurück, bis der PC antwortet.
var HOLD={};function hold(k,v){HOLD[k]={v:v,t:Date.now()+1300}}function held(k,v){var h=HOLD[k];return h&&h.t>Date.now()?h.v:v}
function volNow(d){return held('vol',d.vol)}

/* ---------- Seiten 2 bis 5 ---------- */
function card(id,name,cls,tap,inner){var own=CFG.names['c:'+id];nm('c:'+id,name);if(own){name=esc(own);inner=inner.replace(/<h2>[^<]*/,function(){return '<h2>'+name})}return CFG.hide[id]?'':'<div class="card '+cls+'" data-tap="'+tap+'" data-hold="cardset:'+id+'" data-name="'+name+'">'+inner+'</div>'}
var HNAMES={h1:'Verlauf Auslastung',h2:'Verlauf Temperatur',c0:'CPU-Auslastung',c1:'CPU-Temperatur',c2:'CPU-Takt',c3:'CPU-Verbrauch',c4:'CPU-Kerne',g0:'GPU-Auslastung',g1:'GPU-Temperatur',g2:'Heißeste Stelle',g3:'GPU-Verbrauch',g4:'Grafikspeicher und Takt',g5:'Verlauf GPU',s0:'Größte Verbraucher',s1:'Festplatten',s2:'Lüfter',d0:'Download',d1:'Upload',d2:'Ping',d3:'Stromverbrauch',d4:'Heute',d5:'Letzte 7 Tage',e0:'Aktuelles Spiel',e1:'Spielzeit',e2:'Rekorde'};
var VIS=[0],coreN=-1;
function statc(id,m,t){return card(id,HNAMES[id],'st','met:'+m,'<h2>'+t+'</h2><div class="big" id="x'+id+'">–</div>')}
function rowOf(cls,inner){return '<div class="row1 '+cls+(inner?'':' no')+'">'+inner+'</div>'}
function buildPages(){var c=last&&last.cpu||{},g=last&&last.gpu||{},n=(c.cores||[]).length,i,h='';coreN=n;
 $('p1').innerHTML=rowOf('',card('h1',HNAMES.h1,'','met:cl','<h2>Auslastung in %<small>10 Minuten</small></h2><div class="leg" id="leg1"></div><canvas class="ch" id="ch1"></canvas>')+card('h2',HNAMES.h2,'','met:ct','<h2>Temperatur in °C<small>10 Minuten</small></h2><div class="leg" id="leg2"></div><canvas class="ch" id="ch2"></canvas>'));
 for(i=0;i<n;i++)h+='<div><s><b id="k'+i+'" style="background:'+CFG.tile.cpu.c+'"></b></s><em>'+(i+1)+'</em></div>';
 $('p2').innerHTML=rowOf('r0',statc('c0','cl','CPU')+statc('c1','ct','Temperatur')+statc('c2','cc','Takt')+statc('c3','cp','Verbrauch'))+rowOf('',card('c4',HNAMES.c4,'','grp:cpu','<h2>Kerne<small>'+esc(c.name||'')+'</small></h2><div class="cores">'+h+'</div>'));
 $('p3').innerHTML=rowOf('r0',statc('g0','gl','GPU')+statc('g1','gt','Temperatur')+statc('g2','gh','Heißeste Stelle')+statc('g3','gp','Verbrauch'))+rowOf('',card('g4',HNAMES.g4,'','met:gv','<h2>'+esc(g.name||'Grafikkarte')+'</h2><div class="row" style="margin-top:1.6rem;font-size:2.5rem"><span class="n">Grafikspeicher</span><span class="v" id="xg4"></span></div><div class="meter" style="height:1.4rem;border-radius:.7rem;margin-top:.6rem"><b id="xg4b" style="background:'+CFG.tile.gpu.c+'"></b></div><div class="row" style="margin-top:2rem;font-size:2.5rem"><span class="n">Takt</span><span class="v" id="xg6"></span></div><div class="row" style="margin-top:1rem;font-size:2.5rem"><span class="n">Lüfter</span><span class="v" id="xg7"></span></div>')+card('g5',HNAMES.g5,'','met:gl','<h2>Auslastung in %<small>10 Minuten</small></h2><canvas class="ch" id="ch3"></canvas>'));
 $('p4').innerHTML=rowOf('',card('s0',HNAMES.s0,'','grp:sys','<h2>Größte Verbraucher<small>CPU und Speicher</small></h2><div class="rows top" id="ptop"></div>')+((CFG.hide.s1&&CFG.hide.s2)?'':'<div style="flex:1;display:flex;flex-direction:column;min-width:0">'+card('s1',HNAMES.s1,'','grp:disk','<h2>Festplatten</h2><div class="rows" id="pdisk"></div>')+card('s2',HNAMES.s2,'','grp:fans','<h2>Lüfter</h2><div class="rows" id="pfans"></div>')+'</div>'));
 extraPages();VIS=[0];[9,1,2,3,4,5,6,7].forEach(function(i){var e=$('p'+i).querySelector('.card,.btn,.dk');$('p'+i).style.display=e&&!CFG.hide['p'+i]?'':'none';if(e&&!CFG.hide['p'+i])VIS.push(i)});
 $('dots').innerHTML=VIS.map(function(){return '<i></i>'}).join('');place(false)}
function pages(d){var c=d.cpu||{},g=d.gpu||{},cc=CFG.tile.cpu.c,gc=CFG.tile.gpu.c;
 if(page===1){if($('ch1')){leg('leg1',[['CPU',cc,c.load],['GPU',gc,g.load]]);chart($('ch1'),{ids:['cl','gl'],cols:[cc,gc],span:600})}if($('ch2')){leg('leg2',[['CPU',cc,c.temp],['GPU',gc,g.temp]]);chart($('ch2'),{ids:['ct','gt'],cols:[cc,gc],span:600})}}
 else if(page===2){if((c.cores||[]).length!==coreN)buildPages();[['c0','cl'],['c1','ct'],['c2','cc'],['c3','cp']].forEach(function(q){st(q[0],q[1],d)});(c.cores||[]).forEach(function(v,i){glide('k'+i,v,function(x){var e=$('k'+i);if(e)e.style.height=(x||0).toFixed(1)+'%'})})}
 else if(page===3){[['g0','gl'],['g1','gt'],['g2','gh'],['g3','gp']].forEach(function(q){st(q[0],q[1],d)});
  if($('xg4')){var gf=fanOf(d,'g');txt($('xg7'),gf?fanText(gf):'–');glide('xg4',g.vu,function(x){txt($('xg4'),x===null?'–':'<b>'+num(x,1)+'</b> von '+num(g.vt)+' GB');$('xg4b').style.width=x===null?0:(100*x/g.vt).toFixed(2)+'%'});glide('xg6',g.clock,function(x){txt($('xg6'),x===null?'–':'<b>'+num(x)+'</b> MHz')})}
  if($('ch3'))chart($('ch3'),{ids:['gl'],cols:[gc],span:600,fill:1})}
 else if(page===4){list($('ptop'),d.top||[],7);txt($('pdisk'),(d.disks||[]).slice(0,4).map(diskRow).join(''));txt($('pfans'),(d.fans||[]).slice(0,4).map(function(f){return '<div class="row" data-tap="met:f:'+f.k+'" data-hold="fanset:'+f.k+'"><span class="n">'+esc(fanName(f))+'</span><span class="v">'+fanText(f)+'</span></div>'}).join('')||'<div class="row sub">Kein Lüfterwert vom Mainboard</div>')}
 else extraDraw(d)}
function diskRow(k){return '<div class="row" data-tap="met:d:'+esc(k.n.slice(0,2))+'"><span class="n">'+esc(k.n)+'</span><span class="v"><b>'+num(k.free)+'</b> GB frei'+(has(k.temp)?', '+num(k.temp)+' °C':'')+'</span></div><div class="meter"><b style="width:'+100*(1-k.free/k.total)+'%"></b></div>'}
function st(id,m,d){var e=$('x'+id);if(e)gnum('x'+id,M[m].get(d),M[m].d,M[m].u)}
function leg(id,a){txt($(id),a.map(function(e){return '<i style="background:'+e[1]+'"></i>'+e[0]+' '+(has(e[2])?Math.round(e[2]):'–')}).join(''))}
// Die Programme wandern an ihren neuen Platz, statt die Reihenfolge schlagartig zu tauschen.
function list(box,a,n,mem){if(!box)return;var R=box._rows||(box._rows={}),seen={},hh=5.05;a.slice(0,n).forEach(function(t,i){var e=R[t.k];seen[t.k]=1;
  if(!e){e=R[t.k]=document.createElement('div');e.className='row';e.setAttribute('data-tap','prog:'+t.k);e.setAttribute('data-hold','prog:'+t.k);e.style.opacity=0;e.style.transform='translateY('+hh*i+'rem)';e.innerHTML=ic(t.k,t.n)+'<span class="n">'+esc(t.n)+'</span><span class="v"></span>';e._i=!!ICON[t.k];box.appendChild(e);e.offsetWidth}
  if(!e._i&&ICON[t.k]){e._i=true;e.replaceChild(el(ic(t.k,t.n)),e.firstChild)}
  e.style.opacity=1;e.style.transform='translateY('+hh*i+'rem)';txt(e.lastChild,mem?'<b>'+num(t.mem,1)+'</b> GB':mem===false?'<b>'+num(t.cpu,1)+'</b> %':'<b>'+num(t.cpu,1)+' %</b> &nbsp; '+num(t.mem,1)+' GB')});
 Object.keys(R).forEach(function(k){if(!seen[k]){var e=R[k];delete R[k];e.style.opacity=0;setTimeout(function(){if(e.parentNode)e.parentNode.removeChild(e)},600)}})}
function el(h){var d=document.createElement('div');d.innerHTML=h;return d.firstChild}

/* ---------- Seiten wechseln ---------- */
var page=0,idle=0;
// Die Einstellungen (Seite 8) liegen über den Wischseiten und sind nur über das Zahnrad zu erreichen. Dort steht dann ein Haus.
function place(an,dx){var se=page===8,g=$('gear');$('view').className=se?'set8':'';$('dots').style.display=se?'none':'';g.className=se?'house':'';g.setAttribute('data-tap',se?'tohome':'settings');g.setAttribute('data-hold',se?'tohome':'settings');if(se)return;var i=Math.max(0,VIS.indexOf(page)),t=$('track');t.className=an?'an':'';t.style.transform='translate3d('+(-i*$('view').clientWidth+(dx||0))+'px,0,0)';var d=$('dots').children;for(var j=0;j<d.length;j++)d[j].className=j===i?'on':''}
function go(p,an){if(p!==8&&VIS.indexOf(p)<0)p=0;page=p;S={};place(an!==false);idle=0;if(last){feed(last.shown,last.hz);render(last)}}

/* ---------- Große Ansichten ---------- */
var sheet=null,V=null;
// Auch große Ansichten merken sich, woher man kam: aus einer anderen Ansicht, einem Fenster oder beidem.
var SS=[];function reopen(o){if(o.re)o.re();else run(o.k)}
function open(o,at){var s=$('sheet'),i;if(sheet&&sheet.k!==o.k||popWas)SS.push({s:sheet&&sheet.k!==o.k?sheet:null,p:popWas});popWas=null;for(i=0;i<SS.length;i++)if(SS[i].s&&SS[i].s.k===o.k){SS=SS.slice(0,i);break}if(!sheet){s.style.transformOrigin=at?at[0]+'px '+at[1]+'px':'50% 50%'}sheet=o;S={};s.innerHTML=o.html();s.style.display='flex';s.offsetWidth;s.className='in';if(o.ready)o.ready();if(last)o.draw(last);spin()}
function goBack(){if(pop){popBack();return}var b=SS.pop(),l=SS;if(!b){close();return}if(b.s){sheet=null;reopen(b.s)}else close();SS=l;if(b.p){PS=b.p;popShow()}}
function close(){SS=[];if(!sheet)return;sheet=null;V=null;var s=$('sheet');s.className='';setTimeout(function(){if(!sheet){s.style.display='none';s.innerHTML=''}},260);S={};if(last){feed(last.shown,last.hz);render(last)}}
function headBar(t,p,right){return '<div class="head"><div class="ib" data-tap="back">'+svg('back')+'</div><h1>'+t+'</h1><p>'+(p||'')+'</p>'+(right||'')+'</div>'}
var RNG=[[60,'1 Min'],[300,'5 Min'],[600,'10 Min'],[1800,'30 Min'],[7200,'2 Std']];
function col(g){return g==='net'?BLUE:g==='pow'?ORNG:g==='fps'?CFG.tile.fps.c:g==='gpu'?CFG.tile.gpu.c:g==='ram'||g==='sys'?CFG.tile.ram.c:g==='cpu'?CFG.tile.cpu.c:ORNG}
function detail(id,at){var g=M[id].g,gr=G[g];V={id:id,span:V&&V.g===g?V.span:300,back:0,cur:null,g:g};
 var info=g==='cpu'?last&&last.cpu&&last.cpu.name:g==='gpu'?last&&last.gpu&&last.gpu.name:g==='sys'?'PC läuft seit '+dur(last?last.up:0):g==='ram'&&last&&last.ram?num(last.ram.total)+' GB eingebaut':'';
 var v=V;open({k:'detail',re:function(){detail(v.id)},html:function(){var ms=gr.m.filter(function(m){return g==='ha'?m===id:M[m].h||m===id||g==='fans'});
  return headBar(g==='ha'?esc(haName(id.slice(2))):gr.n,esc(info||''),TGRP[g]||g==='cpu'?'<div class="ib" data-tap="groupset:'+g+'">'+svg('tune')+'</div>':'')+(ms.length>1?'<div class="chips" id="chips">'+ms.map(function(m){return '<div class="chip" id="cp-'+m+'" data-tap="sel:'+m+'"'+(g==='fans'?' data-hold="fanset:'+m.slice(2)+'"':'')+'><span>'+esc(M[m].n)+'</span><b></b></div>'}).join('')+'</div>':'')+
   '<div class="body"><div class="card zoom" id="zoom"><div class="stats" id="zst"></div><div class="rng">'+RNG.map(function(r){return '<div data-tap="rng:'+r[0]+'" id="r'+r[0]+'">'+r[1]+'</div>'}).join('')+'</div><canvas id="zc"></canvas></div><div class="card side" id="side"></div></div>'},
  ready:function(){SIDE[g]&&SIDE[g].build&&($('side').innerHTML=SIDE[g].build());if(!SIDE[g])$('side').style.display='none'},
  draw:function(d){gr.m.forEach(function(m){var e=$('cp-'+m);if(!e)return;e.className='chip'+(m===V.id?' on':'')+(e._down?' down':'');e.style.borderColor=m===V.id?col(g):'transparent';txt(e.firstChild,esc(M[m].n));glide('cp-'+m,M[m].get(d),function(x){txt(e.lastChild,x===null?'–':num(x,M[m].d)+'<small> '+M[m].u+'</small>')})});
   if(SIDE[g])SIDE[g].draw(d)}},at)}
function zoomDraw(){if(!V||!$('zc'))return;var m=M[V.id],end=hsec-V.back,a=0,n=0,lo=1e9,hi=-1e9;for(var s=Math.max(0,Math.floor(end-V.span));s<=end;s++){var v=val(m,s);if(v===v){a+=v;n++;if(v<lo)lo=v;if(v>hi)hi=v}}
 txt($('zst'),n?'<span>Schnitt <b>'+num(a/n,m.d)+'</b></span><span>von <b>'+num(lo,m.d)+'</b> bis <b>'+num(hi,m.d)+'</b> '+m.u+'</span>'+(V.back>1?'<span style="color:var(--warn)">angehalten</span>':''):'Noch keine Werte');
 RNG.forEach(function(r){$('r'+r[0]).className=Math.abs(V.span-r[0])<r[0]*.02?'on':''});
 chart($('zc'),{ids:[V.id],cols:[col(m.g)],span:V.span,back:V.back,cur:V.cur,axis:1,fill:1,right:1.6})}
var srun=0,stick=0;function spin(){if(srun)return;srun=1;(function f(now){if(!sheet||sheet.k!=='detail'){srun=0;return}requestAnimationFrame(f);if(!now||now-stick<(V.span>900?400:V.span>300?120:45)*(CFG.eco?5:1)&&!V.dirty)return;stick=now;V.dirty=false;zoomDraw()})()}
function kvr(n,id){return '<div class="row"><span class="n">'+n+'</span><span class="v" id="'+id+'"></span></div>'}
var SIDE={
 fps:{build:function(){return '<h2>Genauer</h2><div class="rows">'+kvr('Monitor höchstens','v0')+kvr('Spiel','v1')+kvr('Schnitt, 1 Minute','v2')+kvr('Langsamste 1 %','v3')+kvr('Ruckler, 1 Minute','v4')+kvr('Was bremst','v6')+'</div><div class="hint" id="v5"></div>'},
  draw:function(d){var f=d.fps;txt($('v0'),has(d.hz)?'<b>'+d.hz+'</b> Hz':'–');txt($('v1'),f?'<b>'+esc(f.game)+'</b>':'keins');txt($('v2'),f?'<b>'+num(f.avg)+'</b>':'–');txt($('v3'),f?'<b>'+num(f.low)+'</b>':'–');txt($('v4'),f?'<b>'+f.stut+'</b>':'–');txt($('v6'),'<b>'+(brake(d)||'–')+'</b>');txt($('v5'),f?(f.stut?'Ruckler sind im Graphen der Startseite rot.':''):'Ohne Spiel zählen die neuen Bilder am Monitor, solange sich etwas bewegt. Steht das Bild, gibt es keine FPS.')}},
 cpu:{build:function(){var n=(last&&last.cpu&&last.cpu.cores||[]).length,h='';for(var i=0;i<n;i++)h+='<div><s><b id="sk'+i+'" style="background:'+CFG.tile.cpu.c+'"></b></s><em>'+(i+1)+'</em></div>';return '<h2>Kerne</h2><div class="cores">'+h+'</div>'},
  draw:function(d){(d.cpu&&d.cpu.cores||[]).forEach(function(v,i){glide('sk'+i,v,function(x){var e=$('sk'+i);if(e)e.style.height=(x||0).toFixed(1)+'%'})})}},
 gpu:{build:function(){return '<h2>Grafikspeicher</h2><div class="row" style="font-size:2.6rem;margin-top:1.4rem"><span id="v0"></span></div><div class="meter" style="margin:1rem 0 1.6rem"><b id="v1" style="background:'+CFG.tile.gpu.c+'"></b></div><div class="rows" id="v2"></div>'},
  draw:function(d){var g=d.gpu||{};txt($('v0'),has(g.vu)?num(g.vu,1)+' von '+num(g.vt)+' GB':'–');$('v1').style.width=g.vt?100*g.vu/g.vt+'%':0;var f=fanOf(d,'g');txt($('v2'),f?'<div class="row" data-tap="met:f:g"><span class="n">Lüfter</span><span class="v">'+fanText(f)+'</span></div>':'')}},
 ram:{build:function(){return '<h2>Am meisten Speicher</h2><div class="rows top" id="v0"></div>'},draw:function(d){list($('v0'),d.topm||[],6,true)}},
 sys:{build:function(){return '<h2>Am meisten Prozessor</h2><div class="rows top" id="v0"></div>'},draw:function(d){list($('v0'),d.top||[],7,false)}},
 fans:{build:function(){return '<h2>Alle Lüfter</h2><div class="rows" id="v0"></div><div class="hint">Welcher Lüfter wo sitzt, verrät das Mainboard nicht. Halte oben auf einen Lüfter, um ihn umzubenennen.</div>'},draw:function(d){txt($('v0'),(d.fans||[]).map(function(f){return '<div class="row"><span class="n">'+esc(fanName(f))+'</span><span class="v">'+fanText(f)+(has(f.v)&&has(f.p)?', '+num(f.p)+' %':'')+'</span></div>'}).join(''))}},
 disk:{build:function(){return '<h2>Platz</h2><div class="rows" id="v0"></div>'},draw:function(d){txt($('v0'),(d.disks||[]).map(function(k){return '<div style="margin:1rem 0"><div class="row" style="min-height:3rem"><span class="n">'+esc(k.n)+'</span><span class="v"><b>'+num(k.free)+'</b> GB frei</span></div><div class="meter"><b style="width:'+100*(1-k.free/k.total)+'%"></b></div><div class="sub" style="margin-top:.5rem;font-size:1.6rem">'+num(k.total)+' GB insgesamt</div></div>'}).join(''))}},
 net:{build:function(){return '<h2>Heute</h2><div class="rows">'+kvr('Geladen','v0')+kvr('Gesendet','v1')+kvr('Verbindung','v2')+'</div><div class="hint">Ein Ping unter 40 ms ist zum Spielen gut. Springt er stark, liegt das Ruckeln am Netz.</div>'},draw:function(d){var x=d.x;if(!x)return;txt($('v0'),bytes(x.day.dn));txt($('v1'),bytes(x.day.up));txt($('v2'),x.ping===-1?'<b style="color:#ff6b6b">keine Antwort</b>':has(x.ping)?'<b>steht</b>':'–')}},
 pow:{build:function(){return '<h2>Kosten</h2><div class="rows">'+kvr('Heute','v0')+kvr('Letzte 30 Tage','v1')+'</div><div class="hint">Geschätzt aus Prozessor und Grafikkarte plus 30 W für den Rest, ohne Monitor. Gerechnet mit '+num(CFG.price)+' '+(CUR[CFG.cur]||CUR.eur)[1]+' je kWh.</div>'},draw:function(d){if(!d.x)return;txt($('v0'),money(d.x.day.wh));txt($('v1'),HIST?money(sumDays(30,'wh')):'–')}},
 phone:{build:function(){return '<h2>Helligkeit</h2><div style="display:flex;margin-top:1.4rem">'+slider('bright')+'</div><div style="display:flex">'+opt('Automatisch','bauto','autob',!CFG.bright)+'</div><div class="hint">Hell verbraucht mehr Strom und macht das Handy wärmer.</div>'},draw:function(){var e=$('autob');if(e)e.className='opt'+(CFG.bright>0||CFG.bright===-2?'':' on');sync('bright')}}};

/* ---------- Schieberegler ---------- */
var SL={bright:{min:2,max:100,get:function(){return CFG.bright>0?CFG.bright:60},set:function(v){CFG.bright=v;if(window.A5&&A5.bright)A5.bright(v)},done:save},
 vol:{min:0,max:100,get:function(){return last?volNow(last)||0:0},set:function(v){hold('vol',v);later('vol','vol '+v)}},
 seek:{min:0,max:1,get:function(){return mpos()},set:function(v){hold('seek',v)},done:function(v){send('seek '+Math.round(v));hold('seek',v)}}};
function slider(id){return '<div class="sl" data-sl="'+id+'"><u><b></b><em></em><q></q></u>'+(id.slice(0,4)==='app:'?'<s></s>':'')+'<i></i></div>'}
function sl(id){if(SL[id])return SL[id];var k=id.slice(4);return SL[id]={min:0,max:200,snap:100,get:function(){var a=appOf(k);return a?held(id,a.v):0},lim:function(){var a=appOf(k);return a?a.max:200},
  set:function(v){hold(id,v);later(id,'app '+k+' '+v)},done:function(v){var a=appOf(k);if(a&&v>a.max+1)toast(a.max>100?'Mehr geht gerade nicht. Stell zuerst „Gesamt“ leiser, dann ist wieder Luft.':a.max===100&&last.vol>90?'Der PC ist schon ganz laut. Stell zuerst „Gesamt“ leiser.':'Hier gehen gerade höchstens 100 %.')}}}
function appOf(k){return((last&&last.mix&&last.mix.apps)||[]).filter(function(a){return a.k===k})[0]}
function sync(id,v){[].forEach.call(document.querySelectorAll('[data-sl="'+id+'"]'),function(e){sync1(e,id,v)})}
function sync1(e,id,v){var o=sl(id);if(!has(v))v=o.get();var f=function(x){return 100*(Math.max(o.min,Math.min(o.max,x))-o.min)/(o.max-o.min)},p=f(v),c=e.firstChild.children,mid=o.snap?f(o.snap):100;
 c[0].style.width=Math.min(p,mid)+'%';c[1].style.left=mid+'%';c[1].style.width=Math.max(0,p-mid)+'%';c[2].style.left=o.lim?f(o.lim())+'%':'100%';e.lastChild.style.left=p+'%'}
var LT={};function later(k,cmd){var o=LT[k]||(LT[k]={});o.c=cmd;if(o.t)return;send(cmd);o.c=null;o.t=setTimeout(function f(){if(o.c){send(o.c);o.c=null;o.t=setTimeout(f,90)}else o.t=0},90)}
function slideTo(e,x,done){var id=e.getAttribute('data-sl'),o=sl(id),r=e.getBoundingClientRect(),v=o.min+(o.max-o.min)*Math.max(0,Math.min(1,(x-r.left)/r.width));if(o.snap&&Math.abs(v-o.snap)<5)v=o.snap;if(id!=='seek')v=Math.round(v);if(!done||v!==e._v){e._v=v;o.set(v)}if(done&&o.done)o.done(v);sync(id,v);label(id,v)}
function label(id,v){var lv=$('pbox').querySelector('[data-live="'+id+'"]');if(lv)txt(lv,v+' %');if(id==='vol'){txt($('pc-vol'),v+' %')}else if(id.slice(0,4)==='app:'){var e=$('pc-'+id);if(e){e.className='pc'+(v>100?' b':'');txt(e,v+' %')}}else if(id==='seek')txt($('mp'),mmss(v))}

/* ---------- Musik und Tonzentrale ---------- */
var art='',posAt=0;
function mpos(){var m=last&&last.media;return m&&has(m.pos)?held('seek',Math.min(m.dur,m.pos+(m.playing?(Date.now()-posAt)/1000:0))):0}
function appRow(a){return '<div class="app" data-hold="appset:'+a.k+'" id="ar-'+a.k+'">'+ic(a.k,a.n)+'<div class="nm">'+esc(a.n)+'<div class="lv" data-lv="'+a.k+'"><b></b></div></div>'+slider('app:'+a.k)+'<div class="pc" id="pc-app:'+a.k+'" data-tap="appset:'+a.k+'"></div><div class="mu" data-tap="appmute:'+a.k+'"></div></div>'}
function music(at){var ids='';open({k:'music',html:function(){return headBar('Musik und Ton','','<div class="ib" data-tap="lyrics">'+svg('text')+'</div><div class="ib" data-tap="devs">'+svg('phones')+'</div><div class="ib" data-tap="board">'+svg('pad')+'</div><div class="ib" data-tap="voices">'+svg('mask')+'</div><div class="ib" data-tap="spot">'+svg('note')+'</div>')+
  '<div class="body"><div id="ml"><div class="cover'+(art?' art':'')+'" id="mc" style="'+art+'">'+svg('note')+'<canvas id="mviz"></canvas></div><div class="t" id="mt"></div><div class="a" id="ma"></div><div class="ort" data-tap="place">'+svg('cast')+'<span id="mort"></span></div><div style="display:flex;width:100%" id="mseek">'+slider('seek')+'</div><div class="tm" id="mtm"><span id="mp"></span><span id="md"></span></div><div class="kk"><div class="ib" data-tap="do:prev">'+svg('prev')+'</div><div class="ib main" data-tap="do:play" id="mplay"></div><div class="ib" data-tap="do:next">'+svg('next')+'</div></div></div>'+
  '<div class="card" style="padding:1rem .8rem;display:flex;flex-direction:column"><div class="app all" data-hold="volset"><div class="ic">'+svg('vol').replace('<svg','<svg style="width:2.4rem;fill:#ededee"')+'</div><div class="nm">Gesamt</div>'+slider('vol')+'<div class="pc" id="pc-vol" data-tap="volset"></div><div class="mu" id="mu-vol" data-tap="do:out"></div></div><div class="scroll" id="apps" style="flex:1;min-height:0"></div></div></div>'},
 draw:function(d){var m=d.media;placeDraw();txt($('mt'),m?esc(m.title):'Keine Musik');txt($('ma'),m?esc(m.artist+(m.album&&m.album!==m.title?' · '+m.album:'')):'Mit Start öffnet sich Spotify');txt($('mplay'),svg(m&&m.playing?'pause':'play'));
  var ok=m&&has(m.dur);$('mseek').style.visibility=$('mtm').style.visibility=ok?'':'hidden';$('mseek').style.pointerEvents=ok&&m.seek?'':'none';if(ok){SL.seek.max=m.dur;txt($('md'),mmss(m.dur));seekTick()}
  if(drag!=='vol'){sync('vol');label('vol',SL.vol.get())}txt($('mu-vol'),svg(d.mute?'mute':'vol'));$('mu-vol').className='mu'+(d.mute?' x':'');
  var a=(d.mix&&d.mix.apps)||[],k=a.map(function(x){return x.k+(ICON[x.k]?1:0)}).join();if(k!==ids&&!drag){ids=k;rankNew(a);$('apps').innerHTML=rank(a).map(appRow).join('')||'<div class="hint" style="padding:2rem">Gerade gibt kein Programm Ton aus. Sobald eines loslegt, steht es hier.</div>'}
  a.forEach(function(x){var id='app:'+x.k,r=$('ar-'+x.k);if(!r)return;r.className='app'+(x.on?'':' quiet')+(r._down?' down':'');if(drag!==id){sync(id);label(id,sl(id).get())}txt(r.lastChild,svg(x.m?'mute':'vol'));r.lastChild.className='mu'+(x.m?' x':'')});reRank(a)}},at)}
function seekTick(){if(!$('mp'))return;if(drag!=='seek'){sync('seek');txt($('mp'),mmss(mpos()))}}
setInterval(function(){if(sheet&&sheet.k==='music'&&!offline)seekTick()},250);

/* ---------- Einstellungen ---------- */
// Offene Fenster liegen in PS übereinander. Der Pfeil geht genau eines zurück, das Kreuz oder ein Tipp daneben schließt alle.
// Hat ein Fenster ein out, wird es vor dem Verlassen gefragt und sichert, was noch nicht gespeichert ist (out(true): mit dem Pfeil, true heißt erledigt).
var pop=null,PS=[],popWas=null;
function pt(o){return typeof o.t==='function'?o.t():o.t}
function popTop(){var s=$('pbox').querySelector('.scroll');if(s&&PS.length)PS[PS.length-1].y=s.scrollTop}
function popShow(){pop=function(){var o=PS[PS.length-1],b=$('pbox'),s=b.querySelector('.scroll'),y=o.y===undefined?s?s.scrollTop:0:o.y;delete o.y;b.innerHTML='<div class="head"><div class="ib" data-tap="popback">'+svg('back')+'</div><h1>'+pt(o)+'</h1><div class="ib" data-tap="closepop">'+svg('x')+'</div></div><div class="scroll">'+o.r()+'</div>';b.querySelector('.scroll').scrollTop=y;[].forEach.call(b.querySelectorAll('[data-sl]'),function(e){sync(e.getAttribute('data-sl'))});if(last)popLive()};pop();var p=$('pop');p.style.display='flex';p.offsetWidth;p.className='in'}
function popup(title,rows,out){var o={t:title,r:rows,out:out,y:0},n=pt(o),i;if(!pop)PS=[];popTop();for(i=0;i<PS.length;i++)if(pt(PS[i])===n){if(i===PS.length-1)o.y=PS[i].y;PS=PS.slice(0,i);break}PS.push(o);popShow()}
function popBack(){if(!pop)return;var o=PS[PS.length-1];if(o.out&&o.out(true))return;if(PS.length<2){closepop();return}PS.pop();popShow()}
function popLive(){if(!pop)return;var e=$('pbox').querySelector('[data-live]');if(e&&!drag){var id=e.getAttribute('data-live');sync(id);txt(e,sl(id).get()+' %')}}
function closepop(){if(!pop)return;kbSave();var o=PS[PS.length-1];if(o.out)o.out();popWas=PS;setTimeout(function(){popWas=null},0);pop=null;PS=[];var p=$('pop');p.className='';setTimeout(function(){if(!pop)p.style.display='none'},220)}
function set(l,o){return '<div class="set"><div class="l">'+l+'</div><div class="o">'+o+'</div></div>'}
function opt(t,a,id,on,cls){return '<div class="opt'+(on?' on':'')+(cls||'')+'" data-tap="'+a+'"'+(id?' id="'+id+'"':'')+'>'+t+'</div>'}
function pick(path,vals,cur){return vals.map(function(v){return opt(v[1],'set:'+path+'='+v[0],'',String(cur)===String(v[0]))}).join('')}
function colors(t){return COLORS.map(function(c){return '<div class="sw'+(CFG.tile[t].c===c?' on':'')+'" style="background:'+c+'" data-tap="set:tile.'+t+'.c='+c+'"></div>'}).join('')}
function put(s){touched=Date.now();var i=s.indexOf('='),p=s.slice(0,i).split('.'),v=s.slice(i+1),o=CFG,k;for(i=0;i<p.length-1;i++)o=o[p[i]];k=p[p.length-1];o[k]=/^-?\d+$/.test(v)?+v:v;if(p[0]==='nt'){send('notify '+(CFG.nt.on?1:0));if(p[1]==='on'&&sheet&&sheet.k==='msgs'){MS=undefined;send('toasts')}msgDraw();badge()}if(p[0]==='lamp')lampDraw();if(p[0]==='look')dress();if(p[0]==='autopause')send('autopause '+(CFG.autopause?1:0));changed()}
function changed(){save();ecoSet();buildHome();buildPages();if(pop)pop();if(last){if(sheet){if(sheet.k==='detail'){$('side').innerHTML='';sheet.ready()}sheet.draw(last)}render(last)}}
function look(t){var o=CFG.tile[t],h='';if(!o)return '';if(own(t))return ownRows(t)+set('Farbe',colors(t));if(o.style)h+=set('Aussehen',pick('tile.'+t+'.style',[['ring','Kreis'],['line','Zahl mit Verlauf']],o.style));
 if(SUBS[t])h+=(o.style==='ring'?set('Zweiter Wert steht',pick('tile.'+t+'.pos',[['','Unter dem Kreis'],['mitte','Im Kreis']],o.pos)):'')+set('Zweiter Wert',pick('tile.'+t+'.sub',SUBS[t].filter(function(m){return M[m].h||m===o.sub}).map(function(m){return[m,m==='ru'||m==='gv'?'Belegter Speicher':M[m].n]}),o.sub)+(SUBS[t].indexOf(o.sub)<0?opt(esc(mname(o.sub)),'nothing','',true):'')+opt('Anderer Wert …','subpick:'+t+':sub'));if(o.sub2!==undefined)h+=xrow(t);
 if(t==='fps')h+=set('Zahl wechselt',pick('tile.fps.every',[[1,'jede Sekunde'],[2,'alle 2'],[3,'alle 3'],[5,'alle 5 Sekunden']],o.every))+set('Graph zeigt',pick('tile.fps.span',[[10,'10 Sekunden'],[20,'20 Sekunden'],[30,'30 Sekunden'],[60,'1 Minute']],o.span));
 if(o.warn)h+=set('Warnen ab',opt('−','set:tile.'+t+'.warn='+Math.max(50,o.warn-1))+'<span style="width:9rem;text-align:center;margin-right:.8rem">'+o.warn+' °C</span>'+opt('+','set:tile.'+t+'.warn='+Math.min(100,o.warn+1)));
 return h+set('Farbe',colors(t))}
function tileset(i){popup('Kachel anpassen',function(){var t=CFG.tiles[i];return set('Hier steht',Object.keys(TILES).map(function(k){return opt(k==='none'?TILES[k]:tname(k),'tileto:'+i+':'+k,'',t===k)}).join(''))+(own(t)||t==='none'||t==='clock'?'':nrow('t:'+t))+look(t)})}
function keyset(i){nm('k:'+CFG.keys[i],ACT[CFG.keys[i]][0]);popup('Taste anpassen',function(){var k=CFG.keys[i],h='';if(k==='volup'||k==='voldown'||k==='mixer')h+=volRows();return (k==='none'?'':nrow('k:'+k))+h+set('Diese Taste macht',Object.keys(ACT).map(function(a){return opt(ACT[a][0],'keyto:'+i+':'+a,'',a===k)}).join(''))})}
function volRows(){return '<div class="set"><div class="l">Lautstärke</div><div class="o">'+slider('vol')+'<div style="width:9rem;text-align:right" data-live="vol"></div></div></div>'+set('Ein Tipp ändert um',pick('step',[[1,'1 %'],[2,'2 %'],[5,'5 %'],[10,'10 %'],[20,'20 %']],CFG.step))}
function appset(k){var a=appOf(k);if(!a)return;popup(function(){return esc((appOf(k)||a).n)},function(){var id='app:'+k,a=appOf(k)||{v:0,max:100};return '<div class="set"><div class="l">Lautstärke</div><div class="o">'+slider(id)+'<div style="width:9rem;text-align:right" data-live="'+id+'"></div></div></div>'+set('Schritt',opt('− '+CFG.step+' %','appstep:'+k+':-1')+opt('+ '+CFG.step+' %','appstep:'+k+':1'))+set('Direkt auf',[0,25,50,75,100,125,150,200].map(function(v){return opt(v+' %','appto:'+k+':'+v)}).join(''))+nrow('a:'+k)+
  set('Schrittweite',pick('step',[[1,'1 %'],[2,'2 %'],[5,'5 %'],[10,'10 %'],[20,'20 %']],CFG.step))+'<div class="hint">'+(a.max>=200?'Über 100 % wird der PC lauter und alle anderen Programme im selben Maß leiser gestellt.':a.max>100?'Im Moment sind höchstens '+a.max+' % möglich, weil der PC schon recht laut ist.':'Im Moment sind höchstens 100 % möglich.')+'</div>'})}
function appgo(k,v){var a=appOf(k);if(!a)return;v=Math.max(0,Math.min(200,v));sl('app:'+k).set(v);sl('app:'+k).done(v);sync('app:'+k,v);var e=$('pbox').querySelector('[data-live]');if(e)txt(e,v+' %')}
function yes(p,on){return pick(p,[[1,'Zeigen'],[0,'Ausblenden']],on?1:0)}
function barset(){popup('Obere Leiste',function(){return set('Datum',yes('bar.date',CFG.bar.date))+set('Laufzeit vom PC',yes('bar.up',CFG.bar.up))+set('Akku vom Handy',yes('bar.phone',CFG.bar.phone))+barRows()})}
function songset(){popup('Musikbereich',function(){return set('Auf der Startseite',yes('song',CFG.song))+'<div class="hint">Ohne Musikbereich werden die Tasten breiter. Zur Tonzentrale kommst du dann über eine Taste, die du damit belegst.</div>'})}
function cardset(id){popup(function(){return esc(nm('c:'+id,HNAMES[id]))},function(){return set('Dieses Feld',opt('Genauer ansehen','seecard:'+id)+opt('Ausblenden','hide:'+id))+nrow('c:'+id)+'<div class="hint">Ausgeblendete Felder holst du oben rechts über das Zahnrad unter „Seiten und Felder“ zurück.</div>'})}
var FANS=['CPU-Lüfter','Gehäuselüfter','Gehäuselüfter vorne','Gehäuselüfter hinten','Grafikkarten-Lüfter','Netzteil-Lüfter','Pumpe'];
function fanset(k){var f=last&&fanOf(last,k);if(!f)return;popup('Lüfter umbenennen',function(){return set('Name',FANS.map(function(n){return opt(n,'fanto:'+k+':'+n,'',fanName(f)===n)}).join(''))+nrow('f:'+k)+'<div class="hint">So findest du heraus, welcher es ist: Der CPU-Lüfter wird schneller, sobald der Prozessor viel zu tun hat.</div>'})}
var wipe=0,tt=0;function toast(s){var t=$('toast');t.textContent=s;t.className='in';clearTimeout(tt);tt=setTimeout(function(){t.className=''},3200)}

/* ---------- Was Tippen und Halten auslöst ---------- */
var DO={nothing:function(){},tohome:function(){closepop();if(sheet)close();go(0,false)},closepop:closepop,popback:popBack,back:goBack,settings:function(){closepop();if(sheet)close();go(8)},barset:barset,songset:songset,volset:function(){popup('Lautstärke',volRows)},
 music:function(a,at){music(at)},spot:function(){send('spotify')},tile:function(i,at){var tt=CFG.tiles[i],g=TGRP[tt];if(tt==='strom'){strom(at);return}if(own(tt)){owntap(tt,at);return}detail(g==='ram'?'ru':CFG.tiles[i]==='vram'?'gv':first(g),at)},tileset:tileset,key:function(i){act(CFG.keys[i])},keyset:keyset,
 grp:function(g,at){detail(first(g),at)},met:function(m,at){if(M[m])detail(m,at)},sel:function(m){V.id=m;V.cur=null;V.dirty=true;if(last)sheet.draw(last)},rng:function(s){V.span=+s;V.back=0;V.cur=null;V.dirty=true},
 groupset:function(g){var i=CFG.tiles.indexOf(g);if(CFG.tile[g])popup(G[g].n,function(){return look(g)+(i<0?'<div class="hint">Steht gerade nicht auf der Startseite.</div>':'')});else fanHint()},cardset:cardset,seecard:function(id,at){closepop();var e=document.querySelector('[data-hold="cardset:'+id+'"]');if(e)run(e.getAttribute('data-tap'),at)},
 hide:function(id){CFG.hide[id]=1;closepop();changed();toast('Ausgeblendet. Über das Zahnrad kommt es zurück.')},show:function(id){delete CFG.hide[id];changed()},toggle:function(id){if(CFG.hide[id])delete CFG.hide[id];else CFG.hide[id]=1;if(page&&page!==8&&VIS.indexOf(page)<0)page=0;changed();if(page!==8&&VIS.indexOf(page)<0)go(0)},
 set:put,tileto:function(s){var a=s.split(':');if(a[1]==='none'&&CFG.tiles.filter(function(t){return t!=='none'}).length<2){toast('Eine Kachel muss bleiben.');return}var j=CFG.tiles.indexOf(a[1]);if(j>=0&&a[1]!=='none')CFG.tiles[j]=CFG.tiles[+a[0]];CFG.tiles[+a[0]]=a[1];changed()},
 keyto:function(s){var a=s.split(':');CFG.keys[+a[0]]=a[1];changed()},'do':send,appset:appset,appmute:function(k){send('appmute '+k)},appto:function(s){var a=s.split(':');appgo(a[0],+a[1])},appstep:function(s){var a=s.split(':');appgo(a[0],sl('app:'+a[0]).get()+a[1]*CFG.step)},
 fanset:fanset,fanto:function(s){var a=s.split(':');CFG.names['f:'+a[0]]=a[1];if(last)dynamic(last);changed()},bauto:function(){CFG.bright=0;if(window.A5&&A5.bright)A5.bright(-1);save();if(pop)pop();if(sheet&&last)sheet.draw(last)},
 reset:function(){if(!wipe){wipe=1;pop();setTimeout(function(){wipe=0;if(pop)pop()},4000);return}wipe=0;CFG=defaults();reAlarm();if(window.A5&&A5.bright)A5.bright(-1);dress();closepop();changed();go(0);toast('Alles ist wieder wie am Anfang.')}};
function fanHint(){toast('Halte auf einen Lüfter, um ihn umzubenennen.')}
function first(g){var m=G[g].m.filter(function(m){return M[m].h});return m[0]||G[g].m[0]}
function run(s,at){var i=s.indexOf(':'),n=i<0?s:s.slice(0,i);if(DO[n])DO[n](i<0?undefined:s.slice(i+1),at)}

var tc=null,drag=null;
function up(n,a){while(n&&n.getAttribute){if(n.getAttribute(a))return n;if(n.id==='sheet'||n.id==='pbox')return a==='data-tap'&&n.id==='pbox'?n:null;n=n.parentNode}return null}
function downOff(){if(tc&&tc.vis){tc.vis._down=false;tc.vis.classList.remove('down')}if(tc)clearTimeout(tc.timer)}
document.addEventListener('touchstart',function(e){idle=0;touched=Date.now();if(wakeSaver()){tc=null;return}var t=e.touches[0],z=$('zoom');
 if(e.touches.length===2&&tc&&tc.zoom){downOff();tc.moved=true;tc.pin={d:Math.abs(e.touches[0].clientX-e.touches[1].clientX)+30,span:V.span,mid:(e.touches[0].clientX+e.touches[1].clientX)/2,back:V.back};return}
 if(e.touches.length>1)return;
 tc={x:t.clientX,y:t.clientY,t:Date.now(),tap:up(t.target||e.target,'data-tap'),hold:up(e.target,'data-hold'),sl:up(e.target,'data-sl'),moved:false,free:!pop&&!sheet&&!full&&page!==8,zoom:!pop&&z&&z.contains(e.target)&&e.target.tagName==='CANVAS'};
 if(tc.sl){drag=null;return}
 if(tc.zoom){tc.back=V.back;return}
 var v=tc.vis=tc.tap&&tc.tap.id!=='pop'&&tc.tap.id!=='pbox'?tc.tap:null;if(v){v._down=true;v.classList.add('down')}
 if(tc.hold)tc.timer=setTimeout(function(){if(!tc||tc.moved)return;var h=tc.hold;downOff();tc.moved=true;tc.done=true;buzz();run(h.getAttribute('data-hold'),[tc.x,tc.y])},480)},{passive:true});
document.addEventListener('touchmove',function(e){if(!tc)return;idle=0;var t=e.touches[0],dx=t.clientX-tc.x,dy=t.clientY-tc.y;
 if(tc.sl){if(!drag&&Math.abs(dx)>6&&Math.abs(dx)>Math.abs(dy))drag=tc.sl.getAttribute('data-sl');if(drag){tc.moved=true;slideTo(tc.sl,t.clientX)}return}
 if(tc.zoom){var w=$('zc').clientWidth-6.6*rem();if(tc.pin&&e.touches.length===2){var d=Math.abs(e.touches[0].clientX-e.touches[1].clientX)+30,ns=Math.max(15,Math.min(N,tc.pin.span*tc.pin.d/d)),r=$('zc').getBoundingClientRect(),f=1-(tc.pin.mid-r.left-5*rem())/w;V.span=ns;V.back=lim(tc.pin.back+(tc.pin.span-ns)*Math.max(0,Math.min(1,f)));V.cur=null;V.dirty=true}
  else if(!tc.pin&&(tc.moved||Math.abs(dx)>8)){tc.moved=true;V.cur=null;V.back=lim(tc.back+dx/w*V.span);V.dirty=true}return}
 if(!tc.moved&&Math.abs(dx)+Math.abs(dy)>14){tc.moved=true;downOff()}
 if(tc.moved&&!tc.done&&tc.free){var i=VIS.indexOf(page),edge=i===0&&dx>0||i===VIS.length-1&&dx<0;place(false,edge?dx*.25:dx)}},{passive:true});
function lim(b){return Math.max(0,Math.min(Math.max(0,hsec-V.span*.3),b))}
document.addEventListener('touchend',function(e){if(!tc||e.touches.length)return;var t=e.changedTouches[0],dx=t.clientX-tc.x,c=tc;downOff();tc=null;
 if(c.sl){if(drag||!c.moved&&Math.abs(t.clientY-c.y)<14)slideTo(c.sl,t.clientX,true);drag=null;return}
 if(c.zoom){if(c.pin||c.moved)return;var now=Date.now();if(now-(V.tapAt||0)<320){V.back=0;V.span=300;V.cur=null}else{var r=$('zc').getBoundingClientRect(),u=rem(),q=(t.clientX-r.left-5*u)/(r.width-6.6*u);V.cur=V.cur===null?(Date.now()-T0)/1000-1-V.back-V.span*(1-q):null}V.tapAt=now;V.dirty=true;return}
 if(c.done)return;if(c.moved){if(c.free&&page!==8){var i=VIS.indexOf(page),fast=Math.abs(dx)/(Date.now()-c.t)>.35;if((Math.abs(dx)>window.innerWidth*.2||fast)&&Math.abs(dx)>24)i=Math.max(0,Math.min(VIS.length-1,i+(dx<0?1:-1)));go(VIS[i])}return}
 if(c.tap){click()}if(c.tap)run(c.tap.getAttribute('data-tap'),[c.x,c.y])},{passive:true});
document.addEventListener('touchcancel',function(){downOff();if(tc&&tc.free&&tc.moved)place(true);tc=null;drag=null},{passive:true});

/* ---------- Vom PC ---------- */
function render(d){if(!sheet){if(page===0)home(d);else pages(d)}}
window.onData=function(d){nameData(d);last=d;posAt=Date.now();if(offline){offline=false;found()}else if(byeAt&&Date.now()-byeAt>8000){byeAt=0;kStop()}dynamic(d);record(d);feed(d.shown,d.hz);
 txt($('clock'),hhmm(d.clock));txt($('date'),d.date);txt($('up'),'PC läuft '+dur(d.up));
 if(sheet)sheet.draw(d);else render(d);popLive();extra(d);musik(d);mehr();haWatch()};
setInterval(function(){if(offline||tc)return;idle++;if(CFG.home&&idle>CFG.home&&(!sheet||!/music|watch|timer|lyrics|board|msgs|lamps|haus|strom/.test(sheet.k))&&(page&&page!==9||sheet||pop)){closepop();if(sheet)close();if(page&&page!==9)go(0)}},1000);
window.onArt=function(b){art=b?'background-image:url(data:image/jpeg;base64,'+b+')':'';[$('song').querySelector('.cover'),$('mc')].forEach(function(c){if(!c)return;c.className='cover'+(b?' art':'');c.style.backgroundImage=b?'url(data:image/jpeg;base64,'+b+')':''});artGlow(b)};
window.onIcon=function(s){var i=s.indexOf(' ');ICON[s.slice(0,i)]=s.slice(i+1)};
window.onPhone=function(p,t,ch){PH={p:p,t:t};var e=$('phone'),hot=t>=43;e.className=hot||(p<=15&&!ch)?'alarm':'';txt(e,(hot?'▲ Handy zu heiß ':'Handy ')+p+' %, '+Math.round(t)+' °C')};
window.onOffline=function(){offline=true;haW=null;HV={};$('mchip').style.display='none';greeted=false;mhi=false;offAt=Date.now();clearTimeout(byeT);byeT=setTimeout(lost,full==='bye'?0:1300)};
var step=0,PX=[[0,0],[.5,.3],[.9,0],[.5,-.4],[0,-.7],[-.5,-.4],[-.9,0],[-.5,.4]];
setInterval(function(){step=(step+1)%PX.length;$('shift').style.transform='translate('+PX[step][0]+'rem,'+PX[step][1]+'rem)'},120000);
window._t={go:go,run:run,cfg:function(){return CFG},M:M,back:function(s){T0-=s*1000},V:function(){return V},live:function(){return{calm:calmV}}};

