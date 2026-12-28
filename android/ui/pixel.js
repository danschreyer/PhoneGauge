
/* ========== Haustier: Zustände, Einlagen, Sprechblase, Füttern ========== */
under(P,{heart:'M12 21S3 14.500 3 8.500A4.800 4.800 0 0 1 12 6a4.800 4.800 0 0 1 9 2.500C21 14.500 12 21 12 21z'});
var INK='#0c0c0e',petState='',petAct='',petActT=0,petFx='',petNextAct=0,petNextSay=0,petHeard=[],filmN=0,petFat=0,petHat='';
var BROWSER=/chrome|edge|firefox|opera|brave|vivaldi/i,CHAT=/discord|whatsapp|telegram|teams|zoom|skype|signal/i,WORK=/word|excel|powerpoint|outlook|code|visual studio|claude|editor|notepad|onenote|blender|photoshop|gimp|premiere|resolve|autocad|solidworks|fusion|matlab|terminal/i;
// Was das Tier gerade macht. Das Wichtigste steht oben.
function petMood(d){var x=d.x||{},t=warmest(d),fg=x.fg?x.fg.n:'',m=d.media&&d.media.playing,mov=!d.fps&&d.shown&&BROWSER.test(fg)?rate(d.shown.v,false):null;
 filmN=has(mov)&&mov>=20?Math.min(filmN+1,12):Math.max(0,filmN-1);
 if(t!==null&&t>=75)return 'hot';if(voiceNow())return 'voice';if(d.fps)return 'play';if(m)return filmN>=8&&!d.media.album?'film':'music';if(filmN>=8)return 'film';
 if(x.idle>240)return 'sleep';if(d.cpu&&d.cpu.load>=80)return 'lift';if(x.dn>=40)return 'load';
 if(CHAT.test(fg))return 'chat';if(WORK.test(fg))return 'work';if(BROWSER.test(fg))return 'web';return ''}
var MOOD={hot:'schwitzt, dein PC ist ziemlich warm',voice:'hat sich verkleidet, genau wie deine Stimme',play:'spielt mit',music:'wippt zur Musik',film:'schaut mit und isst Popcorn',sleep:'schläft, gerade ist nichts los',lift:'stemmt Gewichte, dein Prozessor auch',load:'nimmt Pakete an, du lädst gerade etwas runter',chat:'plaudert mit',work:'arbeitet mit',web:'sucht im Internet mit','':'schaut dir zu'};
var KEG='<path d="M9 34h32v7H9z" fill="#3b3b42"/><path d="M12 36h26v1.600H12zM12 38.600h26v1.200H12z" fill="#8f8f98"/>';
var PROP={
 // vor und neben dem Körper
 hot:'<path class="drop" d="M46 8q4 6 0 8-4-2 0-8z" fill="#7cc8ff"/><path class="drop" style="animation-delay:.5s" d="M4 12q3 5 0 7-3-2 0-7z" fill="#7cc8ff"/>',
 play:'<path d="M12 33q13-4 26 0 4 1 4 6 0 4-4 3l-5-3H17l-5 3q-4 1-4-3 0-5 4-6z" fill="#3b3b42"/><circle class="paw1" cx="16" cy="35.500" r="2" fill="#ff5d5d"/><circle class="paw2" cx="34" cy="35.500" r="2" fill="#5dd0ff"/>',
 music:'<path class="nt1" d="M45 6v8a2.400 2.400 0 1 1-1.500-2.200V3l6 1.500v3z" fill="#fff"/><path class="nt2" d="M3 9v7a2.200 2.200 0 1 1-1.400-2V6l5 1.300V10z" fill="#fff"/>',
 film:'<path class="pop1" d="M41 27a2 2 0 1 1 3 1 2 2 0 1 1-3-1z" fill="#fff3c9"/><path d="M36 30h13l-2 12h-9z" fill="#e4574f"/><path d="M39.500 30h2l.6 12h-1.600zm4 0h2l-.8 12H43z" fill="#fff"/><path d="M35.500 30a2.600 2.600 0 0 1 4-2.500 2.600 2.600 0 0 1 5 0 2.600 2.600 0 0 1 5 2.500z" fill="#fff3c9"/>',
 sleep:'<g class="zz" fill="#c9c9ce" font-size="11" font-family="Roboto"><text x="41" y="11">z</text><text x="47" y="4" font-size="8">z</text></g>',
 lift:'<g class="bar"><path d="M4 11h42v2H4z" fill="#c9c9ce"/><path d="M4 4h4v16H4zm38 0h4v16h-4zM0 7h3v10H0zm47 0h3v10h-3z" fill="#5b5b64"/></g>',
 load:'<g class="box"><path d="M34 29h15v13H34z" fill="#b98a55"/><path d="M40 29h3v13h-3z" fill="#e2c08f"/></g>',
 chat:'<path d="M37-3h14a3 3 0 0 1 3 3v5a3 3 0 0 1-3 3h-8l-4 4V8h-2a3 3 0 0 1-3-3V0a3 3 0 0 1 3-3z" fill="#fff"/><circle class="d1" cx="39.500" cy="2.600" r="1.500"/><circle class="d2" cx="44" cy="2.600" r="1.500"/><circle class="d3" cx="48.500" cy="2.600" r="1.500"/>',
 work:KEG+'<circle class="paw1" cx="18" cy="34" r="3" fill="#C"/><circle class="paw2" cx="32" cy="34" r="3" fill="#C"/>',
 web:'<g class="lens"><circle cx="37" cy="22" r="6.500" fill="rgba(190,225,255,.35)" stroke="#e8e8ee" stroke-width="2"/><path d="M41.500 27l6 7" stroke="#b98a55" stroke-width="3" stroke-linecap="round"/></g>'};
// am Kopf, bewegt sich mit
var WEAR={voice:'<path d="M9 17q16-6 32 0 1 8-5 10-6 1-9-5h-4q-3 6-9 5-6-2-5-10z" fill="#8b5cf6"/><ellipse cx="18" cy="21.500" rx="3.600" ry="2.900" fill="#fff"/><ellipse cx="32" cy="21.500" rx="3.600" ry="2.900" fill="#fff"/><circle cx="18" cy="21.500" r="1.700"/><circle cx="32" cy="21.500" r="1.700"/>',
 music:'<path d="M7 22Q6 5 25 5t18 17" stroke="#e8e8ee" stroke-width="2.600" fill="none"/><rect x="3" y="18" width="6.500" height="11" rx="3" fill="#e4574f"/><rect x="40.500" y="18" width="6.500" height="11" rx="3" fill="#e4574f"/>',
 film:'<path d="M10 17h30v9H28l-3-3-3 3H10z" fill="#f1f1f2"/><path d="M12 19h10v5H12z" fill="#e4574f"/><path d="M28 19h10v5H28z" fill="#3f8cff"/>',
 work:'<g fill="none" stroke="#0c0c0e" stroke-width="1.500"><circle cx="18" cy="22" r="5"/><circle cx="32" cy="22" r="5"/><path d="M23 21q2-1 4 0"/></g>',
 lift:'<path d="M7 15q18-7 36 0v-4q-18-7-36 0z" fill="#e4574f"/>'};
var HATS={xmas:'<path d="M11 12Q16-6 34-3q6 2 6 9-3-4-6-3 3 4 4 9z" fill="#d8342f"/><path d="M9 11q16-5 32 0v4q-16-5-32 0z" fill="#fff"/><circle cx="40" cy="7" r="3" fill="#fff"/>',party:'<path d="M17 11 25-7l8 18q-8-3-16 0z" fill="#ffcf3f"/><path d="M20 4h9l1.500 3.500H18.500z" fill="#e4478f"/><circle cx="25" cy="-7" r="2.600" fill="#5dd0ff"/>',spook:'<path d="M5 12q20-6 40 0l-1 3Q25 9 6 15z" fill="#2b2140"/><path d="M14 10 27-7l9 17q-11-3-22 0z" fill="#2b2140"/><path d="M15 9q10-3 20 0l.5 2q-10-3-21 0z" fill="#ff8a1f"/>',night:'<path d="M10 13Q14-3 30-2q12 2 14 15l-3 2q-2-7-7-9l4 6q-14-4-28 1z" fill="#4461b8"/><circle cx="43" cy="16" r="3" fill="#fff"/>'};
function hatFor(st){var n=new Date(),m=n.getMonth()+1,t=n.getDate();return m===12&&t<=26?'xmas':m===12&&t===31||m===1&&t===1?'party':m===10&&t===31?'spook':st==='sleep'&&(n.getHours()>=22||n.getHours()<7)?'night':''}
function petBody(st,twin){var s=petStage(),c=twin?'#8f8f98':tint(CFG.tile.cpu.c),worn=WEAR[st]||'',hat=petHat,sing=st==='music'||st==='chat';
 return '<g class="b"><path d="M9 40c-4 0-5-7-3-15C8 13 15 8 25 8s17 5 19 17c2 8 1 15-3 15z" fill="'+c+'"/><path d="M11 14 9 4l9 5zM39 14l2-10-9 5z" fill="'+c+'"/><g class="face"><g class="eo" fill="'+INK+'"><circle cx="18" cy="22" r="3"/><circle cx="32" cy="22" r="3"/><circle cx="19" cy="21" r="1" fill="#fff"/><circle cx="33" cy="21" r="1" fill="#fff"/></g><path class="ec" d="M14 '+(st==='sleep'?'22q4 3 8 0M28 22q4 3 8 0':'23q4-4 8 0M28 23q4-4 8 0')+'" stroke="'+INK+'" stroke-width="2" fill="none"/>'+
 (sing?'<ellipse cx="25" cy="29.500" rx="2.600" ry="2.200" fill="'+INK+'"/>':'<path d="M22 28q3 3 6 0" stroke="'+INK+'" stroke-width="2" fill="none"/>')+'</g>'+
 (s>0?'<path d="M7 32q18 6 36 0v5q-18 6-36 0z" fill="#e4574f"/>':'')+(!hat&&(s===2||s===3)&&st!=='music'&&st!=='lift'?'<path d="M13 13q12-12 24 0l9 1q-1 3-6 3H13z" fill="#2f5fd0"/>':'')+(s>2&&!/voice|film|work|sleep/.test(st)?'<path d="M11 18h28v4q-1 5-6 5t-6-6h-4q-1 6-6 6t-6-5z" fill="#0c0c0e"/>':'')+(s>3&&!hat&&st!=='music'?'<path d="M14 10 12-1l7 5 6-7 6 7 7-5-2 11z" fill="#fbc02d"/>':'')+
 (hat&&st!=='lift'?HATS[hat]:'')+worn+'</g>'}
var UFO='<g class="ufo"><path d="M14 0h22l9 44H5z" fill="rgba(150,255,190,.28)"/><ellipse cx="25" cy="-3" rx="21" ry="5" fill="#aeb4c4"/><path d="M15-5Q16-14 25-14T35-5z" fill="#8fe3ff"/></g>';
function petSvg(st,fx){var z=.7+.075*petStage(),c=tint(CFG.tile.cpu.c);return '<svg viewBox="0 0 50 42">'+(fx==='twin'?'<g class="twin"><g transform="translate(26 21) scale(.5)">'+petBody('',true)+'</g></g>':'')+'<g class="all"><g transform="translate('+25*(1-z)+' '+42*(1-z)+') scale('+z+')"><g class="sc">'+petBody(st)+'</g></g><g transform="translate('+25*(1-z)+' '+42*(1-z)+') scale('+z+')">'+(PROP[st]||'').replace(/#C/g,c)+'</g></g>'+(fx==='ufo'?UFO:'')+'</svg>'}
function petDraw(force){var e=$('pet'),k=petStage()+tint(CFG.tile.cpu.c)+petState+petHat+petFx;if(force||e._k!==k){e._k=k;e.innerHTML=petSvg(petState,petFx)}petCls()}
function petCls(){var c='petx '+petState+(petAct?' a-'+petAct:'')+(Date.now()<petFat?' fat':''),e=$('pet'),b=$('petbig');if(e._c!==c){e._c=c;e.className=c}if(b){var bc=c+(Date.now()<petJoy?' joy':'');if(b._c!==bc){b._c=bc;b.className=bc}}}
function pet(d){var e=$('pet');e.style.display=CFG.pet.on?'':'none';if(!CFG.pet.on){petShut();return}var s=petMood(d),h=hatFor(s),old=petState;petState=s;petHat=h;petDraw();if(s!==old){var b=$('petbig');if(b){b.innerHTML=petSvg(s,'');b._c=''}txt($('petmood'),petMoodText())}petLife(d)}

/* Einlagen: ab und zu passiert etwas, selten etwas Besonderes */
var ACTS={jump:1500,spin:1100,look:2700,hide:4100,sneeze:1600,walk:7100,dizzy:2600,eat:1600,rain:6100,ufo:6100,twin:7100};
function petDo(a){if(petAct||!ACTS[a]||/walk|twin/.test(a)&&$('say').parentNode.clientWidth<16*rem())return false;petAct=a;petFx=a==='ufo'||a==='twin'?a:'';petDraw();clearTimeout(petActT);petActT=setTimeout(function(){petAct='';petFx='';petDraw()},ACTS[a]);return true}
function petSee(){return CFG.pet.on&&!offline&&!full&&!sheet&&!pop&&!note}
function petLife(d){var now=Date.now();if(!petNextAct){petNextAct=now+20000;petNextSay=now+(CFG.pet.talk>1?60000:180000)}if(!petSee())return;
 if(now>petNextAct){petNextAct=now+25000+rnd(50000);if(petState!=='sleep')petDo(!rnd(25)?['ufo','twin','rain'][rnd(3)]:petState==='music'?['spin','jump'][rnd(2)]:['jump','spin','look','look','hide','sneeze','walk'][rnd(7)])}
 if(!CFG.pet.talk)return;var sp=petSpecial(d);if(sp){if(petTell(sp[0])&&sp[1])petDo(sp[1]);return}
 if(now>petNextSay){petNextSay=now+(CFG.pet.talk>1?240000+rnd(300000):720000+rnd(900000));petTell(petLine(d))}}

/* Sprechblase: links neben dem Tier im freien Teil der Leiste */
var sayT=0;
function petTell(t){var e=$('say'),u=rem();if(!t||!CFG.pet.on||offline||full)return false;
 // Der Satz darf bis zur Uhr reichen, das Datum macht so lange Platz. Mehr als zwei Zeilen passen nicht.
 var room=($('pet').getBoundingClientRect().left-$('clock').getBoundingClientRect().right)/u-2,line=.86,one=t.length*line+2.6,need=Math.ceil(t.length/2+5)*line+2.6;if(room<Math.min(one,need))return false;
 e.style.whiteSpace=one<=Math.min(room,16)?'nowrap':'normal';e.style.width=one<=Math.min(room,16)?'auto':Math.min(room,need)*u+'px';e.textContent=t;e.className='in';$('bar').className=$('date').getBoundingClientRect().right>e.getBoundingClientRect().left-u?'talk':'';clearTimeout(sayT);sayT=setTimeout(petShut,4200+t.length*70);return true}
function petShut(){clearTimeout(sayT);$('say').className='';$('bar').className=''}
var SAY={
 '':['Na, was machen wir?','Ich hab nichts angestellt. Ehrlich.','Mir ist fad. Mach was Lustiges.','Psst. Ich beobachte die Maus.','Hast du heute schon gelüftet?','Ich wohne hier umsonst. Super Deal.','Wenn du blinzelst, tanze ich.','Rücken gerade! Ja, du.'],
 hot:['Puh, ist das warm hier drin.','Kann wer ein Fenster aufmachen?','Auf dem Prozessor geht jetzt ein Spiegelei.','Ich schmelze. Sag den Lüftern Bescheid.'],
 voice:['Wer spricht da? Ach, du bist das.','Mit der Stimme rufst du bitte nicht die Oma an.','Ich erkenn dich trotzdem.','Sag mal was Gruseliges!'],
 play:['Links! Nein, das andere Links!','Das war knapp.','Ich hätte den getroffen.','Der hat sicher geschummelt.','Noch eine Runde, dann ist Schluss. Oder zwei.','Nachladen nicht vergessen!','Ich halt dir den Rücken frei.'],
 music:['Oh, das Lied mag ich!','Lauter! Also, wenn du magst.','Ich hab den Takt. Meistens.','Dazu kann man super wippen.','Sing mit, es hört dich keiner.','Mein Ohrwurm für heute steht fest.'],
 film:['Nicht spoilern!','Popcorn? Ist aber nur aus Pixeln.','Wer ist der Typ nochmal?','Pst, jetzt wird es spannend.'],
 sleep:[],
 lift:['Dein Prozessor schwitzt, ich trainiere mit.','Noch zehn! Neun! Acht!','Schwer heute, was machst du da?'],
 load:['Ein Paket für dich!','Das passt nie alles auf die Platte.','Download läuft. Ich zähle die Bytes.'],
 chat:['Grüß alle von mir!','Mit wem schreibst du? Bin gar nicht neugierig.','Tipp tipp tipp.','Schreib ihnen, ich bin der Boss hier.'],
 work:['Fleißig, fleißig.','Speichern nicht vergessen!','Ich tippe auch. Siehst du?','Zwei Minuten Pause sind erlaubt.','Sieht wichtig aus. Ist es wichtig?'],
 web:['Noch ein Tab? Mutig.','Ich hab nur kurz geschaut. Drei Stunden lang.','Suchst du was Bestimmtes?','Cookies? Ich nehme zwei.']};
function petLine(d){var x=d.x||{},h=new Date().getHours(),l=(SAY[petState]||[]).slice(),n=CFG.look.name;if(petState==='sleep')return null;
 if(petState!=='voice'){if(h>=23||h<4)l.push('Ich geh dann mal schlafen. Du auch?','Ganz schön spät, oder?');if(h>=5&&h<9)l.push('So früh schon wach?');if(x.day&&x.day.act>10800)l.push('Schon '+hm(x.day.act)+' am PC heute. Streck dich mal!');if(x.tabs>20)l.push(x.tabs+' Tabs? Ich zähle lieber nicht weiter.');if(d.fans&&d.fans[0]&&d.fans[0].v>1800)l.push('Hörst du den Lüfter? Der hebt gleich ab.');if(n)l.push(n+'! Schau mal her. War nur Spaß.');if(CFG.pet.fed&&Date.now()-CFG.pet.fed>6*3600000)l.push('Mein Bauch knurrt. Hast du einen Keks?');if(!CFG.pet.fed)l.push('Tipp mich an, dann kannst du mich füttern.')}
 l=l.filter(function(t){return petHeard.indexOf(t)<0});if(!l.length){petHeard=petHeard.slice(-4);return null}var t=l[rnd(l.length)];petHeard.push(t);if(petHeard.length>24)petHeard.shift();return t}
/* Eastereggs: jedes höchstens einmal am Tag */
var EGG=[['leet',function(d){return d.clock==='13:37'},'13:37. Meine Lieblingszeit.','rain'],['eleven',function(d){return d.clock==='11:11'},'11:11! Wünsch dir was.','jump'],['count',function(d){return d.clock==='12:34'},'12:34. Fünf fehlt noch.','look'],['ghost',function(d){return d.clock==='00:00'},'Mitternacht. Huuuu!','hide'],
 ['rick',function(d){return d.media&&d.media.playing&&/never gonna give you up/i.test(d.media.title)},'Erwischt! Damit kriegst du mich jedes Mal.','spin'],['shark',function(d){return d.media&&d.media.playing&&/baby shark/i.test(d.media.title)},'Doo doo doo doo. Danke für den Ohrwurm.','dizzy'],['last',function(d){return d.media&&d.media.playing&&/last christmas/i.test(d.media.title)},'Whamageddon. Du bist raus!','spin'],
 ['answer',function(d){return d.cpu&&d.cpu.temp===42&&d.gpu&&Math.round(d.gpu.temp)===42},'Beide 42 Grad. Das ist die Antwort auf alles.','jump'],['many',function(d){return d.fps&&d.fps.v>=300},'Über 300 FPS? So schnell kann ich nicht schauen.','dizzy'],['paint',function(d){return d.x&&d.x.fg&&/^paint$/i.test(d.x.fg.n)},'Malst du mich? Bitte mit Krone.','jump'],
 ['weekend',function(){var n=new Date();return n.getDay()===5&&n.getHours()===15},'Freitagnachmittag. Wochenende!','jump'],['xmas',function(){var n=new Date();return n.getMonth()===11&&n.getDate()===24&&n.getHours()>=17},'Frohe Weihnachten! Ich nehm auch Kekse.','jump'],['newyear',function(){var n=new Date();return !n.getMonth()&&n.getDate()===1},'Frohes neues Jahr!','rain']];
var eggs={};
function petSpecial(d){var day=new Date().toDateString();for(var i=0;i<EGG.length;i++){var g=EGG[i];if(eggs[g[0]]!==day&&g[1](d)){eggs[g[0]]=day;return[g[2],g[3]]}}return null}

/* Im Takt wippen: der Bass aus den tanzenden Balken gibt den Schlag vor */
var pbAvg=0,pbAt=0,pbN=0,pbT=0;
function petBeat(v){if(petState!=='music'||petAct||!v.length)return;var b=(v[0]+v[1]+v[2]+v[3])/4,now=Date.now(),e=$('pet');if(b<4)return;pbAvg+=(b-pbAvg)*.12;
 if(b>pbAvg*1.08+3&&now-pbAt>230){pbAt=now;pbN++;e.classList.add('beat');e.classList.toggle('r',pbN%2===0);e.classList.toggle('k',pbN%8===0);clearTimeout(pbT);pbT=setTimeout(function(){e.classList.remove('beat');e.classList.remove('k')},1600)}}

/* Füttern und Streicheln */
var FOOD=[['Keks',['Mmh, Keks!','Krümel sind auch Essen.']],['Pizza',['Mit extra Käse, danke!','Ein Stück für dich, sieben für mich.']],['Fisch',['Blubb. Lecker.','Ein echter Fisch? Für mich?']],['Karotte',['Gesund. Na gut.','Knack!']],['USB-Stick',['Schmeckt nach Hausübung.','Hm. 64 GB. Sättigend.']]],petAte=[],petJoy=0,petPet=0,petTaps=[];
function petMoodText(){return '<b>'+esc(CFG.pet.name)+'</b> '+MOOD[petState]+'.'}
function petSpeak(t){txt($('petline'),esc(t))}
function petSay(){petShut();petTaps=[];var h=petHours(),i=petStage(),petJoy=0;
 popup(function(){return esc(CFG.pet.name)},function(){var n=esc(CFG.pet.name);return '<div style="display:flex;align-items:center;padding:0 0 1rem"><div id="petbig" class="petx '+petState+'" data-tap="petpoke">'+petSvg(petState,'')+'</div><div style="padding-left:3rem;flex:1;min-width:0"><div id="petline"><span id="petmood">'+petMoodText()+'</span></div><div class="hint" style="margin-top:1rem">'+n+' '+STAGE[i][1]+', nach '+num(h,1)+' Stunden Spielzeit. '+(i<STAGE.length-1?'Das nächste Mal wächst '+n+' bei '+STAGE[i+1][0]+' Stunden.':'Mehr geht nicht.')+' Zum Streicheln wisch mit dem Finger drüber.</div></div></div>'+
 set('Füttern',FOOD.map(function(f,j){return opt(f[0],'feed:'+j)}).join(''))+set('Anpassen',opt('Name ändern','ask:pet.name')+opt('Einstellungen','petset'))})}
function petset(){popup('Haustier',function(){return set('In der Leiste oben',yes('pet.on',CFG.pet.on))+set('Sprechblase',pick('pet.talk',[[2,'Oft'],[1,'Manchmal'],[0,'Nie']],CFG.pet.talk))+set('Name',opt(esc(CFG.pet.name)+' ändern','ask:pet.name'))+'<div class="hint">Es wächst mit deiner Spielzeit. Schal, Kappe, Sonnenbrille und Krone gibt es nach 2, 10, 25 und 60 Stunden. Was es sonst noch kann, musst du selbst herausfinden.</div>'})}
function hearts(n){var b=$('petbig');if(!b)return;for(var i=0;i<n;i++){var s=document.createElement('div');s.innerHTML=svg('heart');s=s.firstChild;s.setAttribute('class','heart');s.style.left=3+rnd(13)+'rem';s.style.top=rnd(7)+'rem';s.style.animationDelay=i*.12+'s';b.appendChild(s);setTimeout(function(e){if(e.parentNode)e.parentNode.removeChild(e)},1500+i*120,s)}}
function bigDo(a){petAct='';petDo(a);petCls()}
function feed1(j){var now=Date.now(),f=FOOD[j];petAte=petAte.filter(function(t){return now-t<300000});if(petAte.length>=6){petSpeak('Ich platze gleich. Später gern wieder.');bigDo('dizzy');return}petAte.push(now);CFG.pet.fed=now;save();if(petAte.length>=5)petFat=now+120000;petJoy=now+1800;bigDo('eat');hearts(2);buzz();petSpeak(petAte.length===6?'Nur noch ein Minzblättchen …':f[1][rnd(2)]);setTimeout(petCls,1900)}
function petPoke(){var now=Date.now();petTaps=petTaps.filter(function(t){return now-t<3500});petTaps.push(now);if(petTaps.length>=7){petTaps=[];petSpeak('Huiii! Mir ist schwindelig. Noch einmal!');bigDo('dizzy');return}petSpeak(['Hihi, das kitzelt.','He!','Ja?','Nochmal!','Ich bin wach, ich bin wach.'][rnd(5)]);bigDo('jump')}
document.addEventListener('touchmove',function(e){var b=$('petbig');if(!b||!b.contains(e.target))return;var now=Date.now();if(now-petPet<260)return;petPet=now;petJoy=now+1200;CFG.pet.love=(CFG.pet.love||0)+1;hearts(1);petCls();if(CFG.pet.love%6===0){save();buzz();petSpeak(CFG.pet.love%60===0?'Schon '+CFG.pet.love+' Mal gestreichelt. Du bist mein Lieblingsmensch.':['Schnurr.','Genau da. Weiter.','Hach.','Das tut gut.'][rnd(4)])}clearTimeout(hearts.t);hearts.t=setTimeout(petCls,1300)},{passive:true});
under(DO,{pet:petSay,petset:petset,petshut:petShut,petpoke:petPoke,feed:function(j){feed1(+j)}});
under(window._t,{petDo:function(a){petAct='';return petDo(a)},tell:petTell,mood:petMood,petX:function(){return{state:petState,act:petAct,hat:petHat,fat:petFat>Date.now(),say:$('say').className==='in'?$('say').textContent:''}},petSoon:function(){petNextSay=petNextAct=1},eggs:function(){eggs={}},SAY:SAY,EGG:EGG});
