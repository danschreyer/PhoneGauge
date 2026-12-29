
/* ========== Trinkerinnerung: ein Glas Wasser über den ganzen Bildschirm ========== */
var WS=null,WLINE=[['Durst?','Ein kaltes Glas Wasser wäre jetzt genau richtig.'],['Trinkpause','Eiskalt, mit Zitrone. Hol dir eins.'],['Zeit für Wasser','Dein Kopf arbeitet besser, wenn du trinkst.'],['Na, trocken?','Steh kurz auf und hol dir ein Glas.']];
function water(){if(full==='ring'||full==='water')return;closepop();var q=WLINE[rnd(WLINE.length)],n=drinks();
 showFull('water','<canvas id="wc"></canvas><div id="wt"><div class="wh">'+q[0]+'</div><div class="wl">'+q[1]+'</div><div class="wn">'+(n?'Heute schon '+n+(n===1?' Glas':' Gläser'):'Heute noch kein Glas')+'</div><div class="bt"><div data-tap="wdrunk">Getrunken</div><div data-tap="wlater">Später</div></div></div>','water');waterRun();
 // Rührt niemand das Handy an, geht das Glas von selbst wieder weg.
 var id=WS;setTimeout(function(){if(WS===id&&!id.done)waterOff()},90000)}
function part(w,h,f){var c=document.createElement('canvas');c.width=w;c.height=h;f(c.getContext('2d'));return c}
function waterRun(){var c=$('wc'),x=c.getContext('2d'),W=c.width=960,H=c.height=Math.round(960*window.innerHeight/window.innerWidth),id={},T0w=Date.now(),old=0,lvl=0,out=0,i,snd=0;WS=id;id.drink=function(){out=Date.now()};
 // Das Glas: oben breiter als unten.
 var gx=262,gt=H*.19,gb=H*.84,gh=gb-gt,rt=104,rb=78;function hw(y){return rt+(rb-rt)*(y-gt)/gh}
 var back=part(W,H,function(p){var g=p.createRadialGradient(gx+40,H*.45,30,gx+90,H*.5,W*.8);g.addColorStop(0,'#1583b8');g.addColorStop(.35,'#0a4f7d');g.addColorStop(1,'#031a30');p.fillStyle=g;p.fillRect(0,0,W,H)});
 var ray=part(300,H,function(p){var g=p.createLinearGradient(0,0,0,H);g.addColorStop(0,'rgba(190,235,255,.2)');g.addColorStop(1,'rgba(190,235,255,0)');p.fillStyle=g;p.beginPath();p.moveTo(110,0);p.lineTo(190,0);p.lineTo(300,H);p.lineTo(0,H);p.fill()});
 function shape(p,d){p.beginPath();p.moveTo(gx-rt+d,gt);p.lineTo(gx-rb+d,gb-14);p.quadraticCurveTo(gx-rb+d,gb-d,gx-rb+14+d,gb-d);p.lineTo(gx+rb-14-d,gb-d);p.quadraticCurveTo(gx+rb-d,gb-d,gx+rb-d,gb-14);p.lineTo(gx+rt-d,gt)}
 var drops=[];for(i=0;i<46;i++){var dy=gt+30+Math.random()*(gh-60);drops.push([gx+(Math.random()*2-1)*(hw(dy)-14),dy,1.5+Math.random()*Math.random()*6])}
 var glass=part(W,H,function(p){var g=p.createLinearGradient(gx-rt,0,gx+rt,0);g.addColorStop(0,'rgba(255,255,255,.34)');g.addColorStop(.09,'rgba(255,255,255,.07)');g.addColorStop(.2,'rgba(255,255,255,.2)');g.addColorStop(.28,'rgba(255,255,255,.02)');g.addColorStop(.86,'rgba(255,255,255,.03)');g.addColorStop(1,'rgba(255,255,255,.3)');
  shape(p,0);p.fillStyle=g;p.fill();p.strokeStyle='rgba(235,250,255,.75)';p.lineWidth=3;p.stroke();p.fillStyle='rgba(255,255,255,.2)';p.beginPath();p.ellipse(gx,gb-11,rb-10,8,0,0,7);p.fill();
  drops.forEach(function(d){p.fillStyle='rgba(225,246,255,.3)';p.beginPath();p.ellipse(d[0],d[1],d[2],d[2]*1.15,0,0,7);p.fill();p.fillStyle='rgba(255,255,255,.85)';p.beginPath();p.arc(d[0]-d[2]*.3,d[1]-d[2]*.4,d[2]*.28,0,7);p.fill()})});
 var rim=part(W,60,function(p){p.strokeStyle='rgba(240,252,255,.9)';p.lineWidth=3;p.beginPath();p.ellipse(gx,30,rt,15,0,0,7);p.stroke()});
 var ice=part(84,84,function(p){p.translate(42,42);p.rotate(.25);var g=p.createLinearGradient(-30,-30,30,30);g.addColorStop(0,'rgba(255,255,255,.85)');g.addColorStop(.5,'rgba(200,235,250,.35)');g.addColorStop(1,'rgba(255,255,255,.6)');p.fillStyle=g;p.strokeStyle='rgba(255,255,255,.9)';p.lineWidth=2;p.lineJoin='round';p.beginPath();p.rect(-27,-27,54,54);p.fill();p.stroke();p.strokeStyle='rgba(255,255,255,.5)';p.beginPath();p.moveTo(-15,-18);p.lineTo(4,2);p.lineTo(-2,18);p.moveTo(4,2);p.lineTo(18,-6);p.stroke()});
 var lemon=part(120,120,function(p){p.translate(60,60);p.fillStyle='#f4c20d';p.beginPath();p.arc(0,0,55,0,7);p.fill();p.fillStyle='#fff6c9';p.beginPath();p.arc(0,0,48,0,7);p.fill();for(var k=0;k<9;k++){p.fillStyle=k%2?'#ffdf4d':'#ffe66e';p.save();p.rotate(k*Math.PI*2/9);p.beginPath();p.moveTo(0,-5);p.lineTo(13,-38);p.quadraticCurveTo(0,-47,-13,-38);p.closePath();p.fill();p.restore()}});
 var fly=[],bub=[],run1={i:0,y:0,on:0};
 function wave(t,y,a,k,s){x.moveTo(0,H);for(var px=0;px<=W;px+=24)x.lineTo(px,y+Math.sin(px*k+t*s)*a+Math.sin(px*k*2.3-t*s*.7)*a*.45);x.lineTo(W,H)}
 function draw(){if(WS!==id||full!=='water'||!$('wc')){if(WS===id)WS=null;return}
  var now=Date.now(),t=(now-T0w)/1000,dt=old?Math.min(.1,(now-old)/1000):.03;old=now;
  // Die erste Minute flüssig, danach sparsamer, falls gerade niemand hinschaut.
  setTimeout(function(){requestAnimationFrame(draw)},CFG.eco?90:t<60||out?22:90);
  var pour=t>.7&&t<4.1,o=out?(now-out)/1000:0;if(pour)lvl=Math.min(.84,lvl+dt*.25);if(out)lvl=Math.max(0,.84*(1-Math.pow(Math.min(1,o/1.9),1.4)));
  if(CFG.drink.snd&&!offline){if(pour&&t>snd){snd=t+.07+Math.random()*.06;beep(260+t*130+rnd(160),0,.07,.05)}if(out&&o<1.8&&o>(id.g||0)){id.g=o+.24;beep(330-o*70,0,.13,.16);beep(180,.05,.1,.1)}}
  x.drawImage(back,0,0);x.globalAlpha=.75+.25*Math.sin(t*.6);x.save();x.translate(260+Math.sin(t*.13)*60,0);x.rotate(.28);x.drawImage(ray,-150,-40);x.restore();x.globalAlpha=.6+.3*Math.sin(t*.43+2);x.save();x.translate(640+Math.sin(t*.1+1)*70,0);x.rotate(.2);x.drawImage(ray,-150,-40);x.restore();x.globalAlpha=1;
  // Hinter dem Glas steigt Wasser am Boden an.
  var up=Math.min(1,t/3.5),fy=H-H*.2*up*(out?Math.max(.25,1-o/2.4):1);x.fillStyle='rgba(40,160,215,.35)';x.beginPath();wave(t,fy-14,9,.011,1.1);x.fill();
  var sy=gb-14-(gh-34)*lvl,sw=hw(sy)-5,tip=Math.sin(t*2.1)*(pour||out?5:2.2);
  if(pour||t<4.1&&t>.4){var end=t<.75?(t-.4)/.35*sy:sy,wob=Math.sin(t*17)*1.6,s0=t>3.85?Math.min(1,(t-3.85)/.25)*sy:0;x.fillStyle='rgba(190,235,252,.72)';x.beginPath();x.moveTo(gx+12,s0-4);x.lineTo(gx+34,s0-4);x.quadraticCurveTo(gx+29+wob,(s0+end)/2,gx+25+wob,end+8);x.lineTo(gx+12-wob,end+8);x.quadraticCurveTo(gx+14,(s0+end)/2,gx+12,s0-4);x.fill();x.fillStyle='rgba(255,255,255,.6)';x.fillRect(gx+16,s0,3,Math.max(0,end-s0));
   if(t>.75&&fly.length<40)for(i=0;i<2;i++)fly.push([gx+20,sy,(Math.random()*2-1)*120,-90-Math.random()*190,1+Math.random()*3])}
  if(lvl>.004||out){x.save();shape(x,5);x.clip();var g=x.createLinearGradient(0,sy,0,gb);g.addColorStop(0,'rgba(120,214,248,.8)');g.addColorStop(1,'rgba(20,120,185,.86)');x.fillStyle=g;x.beginPath();x.moveTo(gx-sw-10,gb);x.lineTo(gx-sw-10,sy+tip);x.quadraticCurveTo(gx,sy+Math.sin(t*3.3)*3,gx+sw+10,sy-tip);x.lineTo(gx+sw+10,gb);x.fill();
   if(bub.length<22&&Math.random()<(pour?.9:.16))bub.push([gx+(Math.random()*2-1)*(rb-16),gb-22,1+Math.random()*(pour?5:2.6),Math.random()*6]);
   x.strokeStyle='rgba(255,255,255,.75)';x.lineWidth=1.4;bub=bub.filter(function(b){b[1]-=dt*(46+b[2]*22);if(b[1]<sy+6)return false;x.beginPath();x.arc(b[0]+Math.sin(t*4+b[3])*2,b[1],b[2],0,7);x.stroke();return true});
   if(t>3.6)[[-38,3.6,0],[26,3.85,2]].forEach(function(e){var a=t-e[1];if(a<0)return;var dn=Math.min(sy+22+Math.sin(t*1.7+e[2])*4,gb-58),iy=a<.3?-60+(dn+60)*a/.3:dn+Math.exp(-(a-.3)*3)*Math.sin((a-.3)*11)*46;if(a>=.3&&!e.d&&a<.36&&!pour)for(var k=0;k<5;k++)fly.push([gx+e[0],sy,(Math.random()*2-1)*150,-110-Math.random()*170,1.5+Math.random()*3]);x.save();x.translate(gx+e[0]*Math.min(1,.55+lvl),iy);x.rotate(Math.sin(t*.9+e[2])*.16);x.drawImage(ice,-42,-42);x.restore()});
   x.restore();x.fillStyle='rgba(205,242,255,.5)';x.beginPath();x.ellipse(gx,sy,sw,Math.max(3,sw*.13),-tip/130,0,7);x.fill()}
  x.drawImage(glass,0,0);x.drawImage(rim,0,gt-30);
  if(t>4.3){var z=Math.min(1,(t-4.3)/.35);z=1+(z-1)*(z-1)*(2.7*(z-1)+1.7);x.save();x.translate(gx+rt-6,gt-4);x.rotate(.35+Math.sin(t*.8)*.02);x.scale(z,z);x.drawImage(lemon,-60,-60);x.restore()}
  // Hin und wieder läuft ein Tropfen außen am Glas hinunter.
  if(!run1.on&&t>5&&Math.random()<dt*.5){run1={x:gx+(Math.random()*2-1)*60,y:gt+60+rnd(120),v:0,on:1}}
  if(run1.on){run1.v=Math.max(8,run1.v+(Math.random()*150-62)*dt*4);run1.y+=run1.v*dt;x.strokeStyle='rgba(235,250,255,.3)';x.lineWidth=5;x.beginPath();x.moveTo(run1.x,Math.max(gt+40,run1.y-70));x.lineTo(run1.x,run1.y);x.stroke();x.fillStyle='rgba(240,252,255,.9)';x.beginPath();x.ellipse(run1.x,run1.y,4.5,6.5,0,0,7);x.fill();if(run1.y>gb-10)run1.on=0}
  x.fillStyle='rgba(215,244,255,.9)';fly=fly.filter(function(f){f[3]+=620*dt;f[0]+=f[2]*dt;f[1]+=f[3]*dt;if(f[1]>H)return false;x.beginPath();x.arc(f[0],f[1],f[4],0,7);x.fill();return true});
  x.fillStyle='rgba(26,132,190,.6)';x.beginPath();wave(t,fy+4,10,.013,-1.4);x.fill();x.fillStyle='rgba(12,92,150,.72)';x.beginPath();wave(t,fy+30,8,.017,1.8);x.fill()}
 draw()}
function waterOff(){if(full==='water'){if(CFG.drink.every)drinkAt=Math.max(drinkAt,Date.now());hideFull()}}
function wdrunk(){if(!WS||WS.done)return;WS.done=1;WS.drink();buzz();var n=drinks()+1;CFG.drink.n=n;CFG.drink.day=today();drinkAt=Date.now();save();
 $('wt').innerHTML='<div class="wh">Prost!</div><div class="wl">'+(n===1?'Das erste Glas heute.':'Glas Nummer '+n+' heute.')+'</div>';setTimeout(waterOff,3400);if(last&&page===7&&!sheet)extraDraw(last)}
// „Später“ hält sich an den eingestellten Abstand, außer man wählt dafür einen eigenen.
function wlater(){var l=CFG.drink.later,e=CFG.drink.every;waterOff();drinkAt=Date.now()-(l&&e?(e-l)*60000:0)}
under(DO,{wdrunk:wdrunk,wlater:wlater,wshow:water});
