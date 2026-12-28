/* ========== Start und Abschied über den ganzen Bildschirm ==========
   Start: Ein Lichtstrahl schießt quer über den Bildschirm, daraus wird ein Sternenflug mit drei Ringen, dann reißt der Film von der Mitte her auf und dahinter steht die Anzeige.
   Abschied: dasselbe rückwärts. Er läuft allein am Handy, deshalb geht er auch, wenn der PC schon weg ist. */
var KI=null,byeT=0,KLEN={start:5200,bye:4800};
function kEase(a,b,t){t=Math.max(0,Math.min(1,(t-a)/(b-a)));return t*t*(3-2*t)}
function kText(h,s,wait){var n=h.length,z=Math.min(8.4,Math.max(4.2,120/Math.max(1,n)));
 return '<canvas id="kc"></canvas><div class="kt" id="kt"><div class="kh" style="font-size:'+z+'rem">'+h.split('').map(function(c,i){return '<span style="animation-delay:'+(wait+i*Math.min(55,700/n)|0)+'ms">'+(c===' '?'&nbsp;':esc(c))+'</span>'}).join('')+'</div><div class="ks" style="animation-delay:'+(wait+750)+'ms">'+esc(s)+'</div></div>'}
function film(kind,h,s,done){
 var c,x,W,H,i,cols=[accent(),CFG.tile.gpu.c,CFG.tile.ram.c].map(function(v){return lavaRgb(v).map(Math.round).join()}),st=[],sp=[];
 showFull(kind,kText(h,s,kind==='start'?1300:1250),'kino');c=$('kc');W=c.width=960;H=c.height=Math.round(960*window.innerHeight/window.innerWidth);x=c.getContext('2d');x.lineCap='round';x.fillRect(0,0,W,H);
 for(i=0;i<170;i++)st.push({a:Math.random()*6.283,r:Math.random(),v:.35+Math.random()*.9,k:i%5===0?'255,255,255':cols[i%3],w:.7+Math.random()*1.9});
 for(i=0;i<70;i++)sp.push({a:Math.random()*6.283,v:.4+Math.random(),k:i%3?cols[i%3]:'255,255,255',o:Math.random()});
 var me=KI={kind:kind,c:c,x:x,W:W,H:H,R:Math.sqrt(W*W+H*H)/2,cols:cols,st:st,sp:sp,t:0,then:0,slow:0,n:CFG.eco?60:st.length,done:done};
 if(kind==='start'){$('view').className='';setTimeout(function(){if(KI===me){$('view').className='auf';setTimeout(function(){$('view').className=''},1500)}},3700)}
 requestAnimationFrame(function run(now){if(KI!==me)return;if(!me.then)me.then=now;if(CFG.eco&&now-me.then<45){requestAnimationFrame(run);return}var dt=Math.min(100,now-me.then);me.then=now;me.t+=dt;
  // Kommt das Handy nicht mit, fliegen weniger Sterne. Die Dauer bleibt gleich.
  if(dt>42&&!CFG.eco&&++me.slow%8===0&&me.n>50)me.n-=30;
  if(me.t>=KLEN[kind]){KI=null;me.done();return}kDraw(me,dt/1000);requestAnimationFrame(run)})}
function kGlow(x,X,Y,r,k,a){if(r<1||a<=0)return;var g=x.createRadialGradient(X,Y,0,X,Y,r);g.addColorStop(0,'rgba('+k+','+a+')');g.addColorStop(.4,'rgba('+k+','+a*.35+')');g.addColorStop(1,'rgba('+k+',0)');x.fillStyle=g;x.fillRect(X-r,Y-r,2*r,2*r)}
// Der Strahl: w ist die halbe Breite als Anteil vom Bildschirm, a die Helligkeit.
function kBeam(m,w,a,thick){if(w<=0||a<=0)return;var x=m.x,W=m.W,Y=m.H/2,b=W/2*w,g=x.createLinearGradient(W/2-b,0,W/2+b,0);g.addColorStop(0,'rgba('+m.cols[0]+',0)');g.addColorStop(.15,'rgba('+m.cols[0]+','+a+')');g.addColorStop(.5,'rgba(255,255,255,'+a+')');g.addColorStop(.85,'rgba('+m.cols[2]+','+a+')');g.addColorStop(1,'rgba('+m.cols[2]+',0)');x.fillStyle=g;
 x.fillRect(W/2-b,Y-thick,2*b,2*thick);x.globalAlpha=.35;x.fillRect(W/2-b,Y-2.2*thick,2*b,4.4*thick);
 // Der Schein ist ein runder Verlauf, der in die Breite gezogen wird.
 [[m.cols[0],-.4],[m.cols[2],.4],['255,255,255',0]].forEach(function(l){x.save();x.translate(W/2+l[1]*b,Y);x.scale(b/100,(26+thick*2.4)/100);x.globalAlpha=1;kGlow(x,0,0,100,l[0],a*.5);x.restore()});x.globalAlpha=1;
 kGlow(x,W/2-b*.93,Y,60*a,m.cols[0],a*.9);kGlow(x,W/2+b*.93,Y,60*a,m.cols[2],a*.9);kGlow(x,W/2,Y,150*a,'255,255,255',a*.55)}
function kStars(m,dt,speed,a){if(a<=0)return;var x=m.x,X=m.W/2,Y=m.H/2,R=m.R;for(var i=0;i<m.n;i++){var s=m.st[i],o=s.r;s.r+=dt*speed*s.v*(.25+s.r*1.5);if(s.r>1.05){s.r=.03+Math.random()*.1;s.a=Math.random()*6.283;o=s.r}if(s.r<.02){s.r=1;s.a=Math.random()*6.283;o=1}
  var l=(.012+Math.abs(speed)*.075*s.v)*(.2+s.r),p=Math.max(.015,s.r-l),cx=Math.cos(s.a),sy=Math.sin(s.a);x.strokeStyle='rgba('+s.k+','+Math.min(1,a*(.15+s.r*1.3))+')';x.lineWidth=s.w*(.4+s.r*1.5);x.beginPath();x.moveTo(X+cx*p*R,Y+sy*p*R);x.lineTo(X+cx*s.r*R,Y+sy*s.r*R);x.stroke()}}
// Drei Ringe wie auf den Kacheln. f: wie weit sie gezeichnet sind, z: Größe.
function kRings(m,f,z,a){if(f<=0||a<=0)return;var x=m.x,X=m.W/2,Y=m.H/2,t=m.t/1000;for(var i=0;i<3;i++){var r=m.W*(.245+.03*i)*z,d=i%2?-1:1,s=d*t*(.9-.2*i)+i*2,e=s+d*f*(4.9-.5*i);
  [[13,.16],[4.5,.95]].forEach(function(l){x.strokeStyle='rgba('+m.cols[i]+','+a*l[1]+')';x.lineWidth=l[0]*Math.min(2,z);x.beginPath();x.arc(X,Y,r,s,e,d<0);x.stroke()});kGlow(x,X+Math.cos(e)*r,Y+Math.sin(e)*r,26*z,'255,255,255',a*.9)}
 var n=60;x.lineWidth=1.5;for(i=0;i<n*f;i++){var q=i/n*6.283-1.57+t*.12,u=m.W*.22*z;x.strokeStyle='rgba(255,255,255,'+a*(i%5?.16:.42)+')';x.beginPath();x.moveTo(X+Math.cos(q)*u,Y+Math.sin(q)*u);x.lineTo(X+Math.cos(q)*(u-(i%5?6:12)),Y+Math.sin(q)*(u-(i%5?6:12)));x.stroke()}}
// Die Öffnung zur Anzeige: innen durchsichtig, am Rand glüht es.
function kIris(m,r,a){var x=m.x,X=m.W/2,Y=m.H/2,i;if(r<=0)return;x.globalCompositeOperation='destination-out';x.fillStyle='#000';x.beginPath();x.arc(X,Y,r,0,6.284);x.fill();x.globalCompositeOperation='lighter';
 [[84,.05,0],[62,.06,0],[44,.08,0],[30,.11,1],[20,.16,1],[12,.3,2],[7,.55,2],[3,1,3]].forEach(function(l){x.strokeStyle='rgba('+(m.cols[l[2]]||'255,255,255')+','+a*l[1]+')';x.lineWidth=l[0];x.beginPath();x.arc(X,Y,r+l[0]/2,0,6.284);x.stroke()});
 for(i=0;i<m.sp.length;i++){var s=m.sp[i],q=r+(20+s.v*110)*(.3+s.o),l=14+s.v*34;x.strokeStyle='rgba('+s.k+','+a*(1-s.o*.6)+')';x.lineWidth=1+s.v*1.6;x.beginPath();x.moveTo(X+Math.cos(s.a)*q,Y+Math.sin(s.a)*q);x.lineTo(X+Math.cos(s.a)*(q+l),Y+Math.sin(s.a)*(q+l));x.stroke()}}
function kDraw(m,dt){var x=m.x,W=m.W,H=m.H,t=m.t/1000,e=$('kt'),far=m.R*1.12;x.globalCompositeOperation='source-over';x.globalAlpha=1;x.fillStyle='#000';x.fillRect(0,0,W,H);x.globalCompositeOperation='lighter';
 if(m.kind==='start'){
  var out=kEase(3.75,5,t),v=kEase(.45,1.1,t)*(2.6-2*kEase(1.1,2.1,t))+kEase(3.3,3.9,t)*4;
  kGlow(x,W/2,H/2,H*.95,m.cols[0],.3*kEase(.5,1.1,t)*(1-out));kStars(m,dt,v,kEase(.45,.8,t)*(1-out));
  kRings(m,kEase(.7,2.1,t),(.6+.4*kEase(.6,1.5,t))*(1-.12*kEase(3.1,3.7,t))+5*Math.pow(kEase(3.65,4.9,t),2),kEase(.6,1,t)*(1-kEase(4,4.6,t)));
  // Der Strahl läuft erst quer über den Bildschirm, dann bläht er sich auf und wird zum Sternenflug.
  kBeam(m,Math.pow(kEase(.05,.5,t),.8),kEase(0,.15,t)*(1-kEase(.6,1.15,t)),1.6+26*kEase(.5,1.1,t));
  var fl=kEase(3.55,3.8,t)*(1-kEase(3.8,4.3,t));kGlow(x,W/2,H/2,H*1.5*fl+1,'255,255,255',fl*.9);
  if(out>0)kIris(m,far*Math.pow(out,1.5),1-kEase(4.7,5.15,t));
  if(e){e.style.opacity=1-kEase(3.6,4,t);e.style.transform='scale('+(1+1.6*Math.pow(kEase(3.5,4,t),2))+')'}
 }else{
  var zu=kEase(0,1.15,t),end=kEase(3.55,4.05,t);
  kGlow(x,W/2,H/2,H*.9,m.cols[0],.24*kEase(.7,1.3,t)*(1-end));kStars(m,dt,-(2.6*(1-kEase(.9,1.8,t))+.32+4*end),kEase(.1,.7,t)*(1-kEase(3.8,4.1,t)));
  kRings(m,1-kEase(1.6,3.7,t)*.98,3.2-2.2*kEase(.15,1.3,t)-.95*end,kEase(.3,.9,t)*(1-kEase(3.9,4.1,t)));
  if(zu<1)kIris(m,far*(1-zu),kEase(0,.2,t));
  // Zum Schluss fällt alles zu einem Strich zusammen, wie bei einem alten Fernseher.
  kBeam(m,kEase(3.75,4,t)*(1-kEase(4.1,4.5,t)),kEase(3.75,3.95,t),2.2);var p=kEase(4.05,4.35,t)*(1-kEase(4.4,4.78,t));kGlow(x,W/2,H/2,120*p+1,'255,255,255',p);
  if(e){e.style.opacity=1-kEase(3.6,3.9,t);e.style.transform='scale('+(1+.3*end)+','+(1-.97*end)+')'}
 }}
function kStop(){KI=null;var e=$('full');if(full==='start'||full==='bye'){full=null;clearTimeout(fullT);e.className='';e.style.display='none';e.innerHTML='';showNote()}}

function hello(){if(full==='ring')return;if(full)hideFull();
 // Ein kurzer Aussetzer am Kabel ist kein neuer Start.
 if(!CFG.look.start||Date.now()-offAt<15000)return;film('start',daytime()+(CFG.look.name?', '+CFG.look.name:''),'Dein PC ist da',kStop)}
var byeAt=0;
/* why: 'B' der PC fährt herunter, 'off' die Verbindung ist weg, 'demo' nur ansehen */
function bye(why){if(full==='bye'&&KI)return;byeAt=why==='B'?Date.now():0;var n=last&&last.x?Math.round(last.x.day.act/60):0;
 film('bye','Bis bald'+(CFG.look.name?', '+CFG.look.name:''),n?'Heute '+hm(n*60)+' am PC':'Schlaf gut, PC',function(){if(why==='demo'&&!offline)kStop();else if(offline)dark()})}
// Ganz dunkel, das Handy darf danach schlafen.
function dark(){clearTimeout(byeT);if(!offline)return;$('off').style.display='block';if(sheet)close();closepop();if(page)go(0);if(full&&full!=='ring'){kStop();if(full)hideFull()}if(window.A5&&A5.gone)A5.gone()}
function lost(){if(upWait())return;if(!offline||full==='ring')return dark();if(full==='bye')return KI?0:dark();if(CFG.look.bye&&last)bye('off');else dark()}
function found(){clearTimeout(byeT);$('off').style.display='none';if(full==='bye')kStop();hello()}
