/* ========== Alles umbenennen ========== */
// CFG.names: h Home Assistant, a Programme, d Tongeräte, b Akkus, s Geräusche, q Spotify-Geräte, f Lüfter, l Festplatten, t Kacheln, k Tasten, c Felder, w Werkzeuge.
P.pen='M4 17.250V20h2.750L17.800 8.940l-2.750-2.750zM19.900 6.850a1 1 0 0 0 0-1.400l-1.350-1.350a1 1 0 0 0-1.400 0L16 5.250 18.750 8z';
function named(l,p){(l||[]).forEach(function(x){if(x.n0===undefined)x.n0=x.n;x.n=nm(p+x.k,x.n0)});return l}
function nameData(d){named(d.top,'a:');named(d.topm,'a:');named(d.mix&&d.mix.apps,'a:');var x=d.x;if(x){named(x.hung,'a:');named(x.bat,'b:');if(x.fg)named([x.fg],'a:')}if(d.fps&&d.fps.k){if(d.fps.g0===undefined)d.fps.g0=d.fps.game;d.fps.game=nm('a:'+d.fps.k,d.fps.g0)}
 // Der Buchstabe vom Laufwerk bleibt stehen, daran erkennt man es.
 (d.disks||[]).forEach(function(k){if(k.n0===undefined)k.n0=k.n;var c=k.n0.slice(0,2);k.n=c+' '+nm('l:'+c.charAt(0),k.n0.slice(3)||'Laufwerk')})}
function nrow(id){var o=ORIG[id],n=CFG.names[id];return set('Name',opt(svg('pen')+esc(n||o||'')+' ändern','rename:'+id,'',false,' pen')+(n&&o?opt('Wieder „'+esc(o)+'“','unname:'+id):''))}
function rename(id){kbOpen('Neuer Name',CFG.names[id]||ORIG[id]||'',id.charAt(0)==='k'||id.charAt(0)==='w'?16:32,function(v){if(!v||v===ORIG[id])delete CFG.names[id];else CFG.names[id]=v;renamed(id)})}
function renamed(id){var k=id.slice(2);if(last){nameData(last);dynamic(last)}if(HAL)named(HAL.l,'h:');for(var h in HV)if(HV[h].n)named([HV[h]],'h:');if(LK)named(LK.l,'h:');if(DV){named(DV.out,'d:');named(DV.mic,'d:')}named(SB,'s:');if(SP)named(SP.l,'q:');
 if(id.charAt(0)==='h'){if(CFG.ha.n[k]&&ORIG[id])CFG.ha.n[k]=CFG.names[id]||ORIG[id];if(M['x:'+k])M['x:'+k].n=haName(k)}
 var a=$('apps');if(a)[].forEach.call(a.children,function(e){var x=appOf((e.id||'').slice(3)),n=e.querySelector('.nm');if(x&&n)n.firstChild.textContent=x.n});var p=$('ptop');if(p){p._rows=null;p.innerHTML=''}
 changed();hausDraw();lampDraw();boardDraw();placeDraw()}
/* Eine Liste mit allem, was einen Namen hat */
var NG='t';
var NGR=[['t','Kacheln'],['k','Tasten'],['c','Felder'],['w','Werkzeuge'],['a','Programme'],['d','Tongeräte'],['s','Geräusche'],['q','Spotify'],['b','Akkus'],['f','Lüfter'],['l','Laufwerke'],['h','Home Assistant']];
function nameIds(g){var l=[];function a(k,n){var id=g+':'+k;if(l.indexOf(id)<0){nm(id,n);l.push(id)}}function all(x){(x||[]).forEach(function(q){a(q.k,q.n0===undefined?q.n:q.n0)})}
 if(g==='t')Object.keys(TILES).forEach(function(t){if(!own(t)&&t!=='none'&&t!=='clock')a(t,TILES[t])});
 else if(g==='k')CFG.keys.forEach(function(k){if(k!=='none')a(k,ACT[k][0])});
 else if(g==='c')Object.keys(HNAMES).forEach(function(k){a(k,HNAMES[k])});
 else if(g==='w')[].forEach.call(document.querySelectorAll('#p7 .btn'),function(e){var k=e.getAttribute('data-tap');a(k,ORIG['w:'+k])});
 else if(g==='a'&&last){all(last.mix&&last.mix.apps);all(last.top);all(last.topm)}
 else if(g==='d'&&DV){all(DV.out);all(DV.mic)}else if(g==='s')all(SB);else if(g==='q')all(SP&&SP.l);else if(g==='b')all(bats());
 else if(g==='f'&&last)all(last.fans);else if(g==='l'&&last)(last.disks||[]).forEach(function(k){a(k.n0.charAt(0),k.n0.slice(3)||'Laufwerk')});
 else if(g==='h')(HAL&&HAL.l||[]).filter(hfit).slice(0,150).forEach(function(t){a(t.k,t.n0===undefined?t.n:t.n0)});return l}
function names(g){if(g)NG=g;if(NG==='d')send('devices');if(NG==='s'&&!SB)send('sounds');if(NG==='q')send('spot');if(NG==='h'&&!HAL)haAsk();
 popup('Namen',function(){var l=nameIds(NG);return set('Umbenennen',NGR.map(function(q){return opt(q[1],'names:'+q[0],'',NG===q[0])}).join(''))+(NG==='h'?set('Suche',opt(HQ?esc(HQ):'Suchen','hasearch','',!!HQ)+(HQ?opt('Suche beenden','haclear'):'')):'')+
  '<div class="rows">'+(l.map(function(id){var n=CFG.names[id],o=ORIG[id];return '<div class="row pk" data-tap="rename:'+id+'"><span class="n">'+esc(id.charAt(0)==='l'?id.charAt(2)+': '+(n||o):n||o)+'</span><span class="v">'+(n?'<small>eigentlich '+esc(o)+'</small>':svg('pen'))+'</span></div>'}).join('')||'<div class="row sub">Hier gibt es gerade nichts.</div>')+'</div><div class="hint">Tippen gibt einen neuen Namen. Lässt du das Feld leer, gilt wieder der alte. Umbenannt wird nur hier in der Anzeige.</div>'})}

/* ========== Wo Spotify spielt ========== */
P.cast='M4 4h16a2 2 0 0 1 2 2v12a2 2 0 0 1-2 2h-6v-2h6V6H4v3H2V6a2 2 0 0 1 2-2zM2 17v3h3a3 3 0 0 0-3-3zm0-4v2a5 5 0 0 1 5 5h2a7 7 0 0 0-7-7z';
var SP=null;
function spName(x){return x.here&&!CFG.names['q:'+x.k]?'Dieser PC':x.n}
function spOn(){return(SP&&SP.l||[]).filter(function(x){return x.on})[0]}
function placeDraw(){var e=$('mort');if(!e)return;var o=spOn();txt(e,'Spielt auf: <b>'+esc(o?spName(o):'Dieser PC')+'</b>')}
function spotWo(){closepop();send('spot');popup('Spotify spielt auf',function(){if(!SP)return '<div class="hint">Wird geholt …</div>';
 if(!SP.set)return '<div class="hint">Melde Spotify einmal am PC an, dann kannst du hier das Gerät wechseln, zum Beispiel auf eine Alexa. Dafür brauchst du Spotify Premium. Am PC geht ein Fenster auf, das dich durchführt.</div>'+set('Anmelden',opt('Am PC anmelden','spotset','',true));
 var on=spOn(),pc=SP.l.some(function(x){return x.here});
 return(SP.err?'<div class="hint">'+esc(SP.err)+'</div>':'')+'<div class="rows sp">'+(pc?'':'<div class="row pk" data-tap="spot"><span class="n">Dieser PC</span><span class="v"><small>Spotify öffnen</small></span></div>')+SP.l.map(function(x){return '<div class="row pk'+(x.on?' on':'')+(x.off?' nix':'')+'" data-tap="spotgo:'+x.k+'" data-hold="rename:q:'+x.k+'"><span class="n">'+esc(spName(x))+'</span><span class="v"><small>'+(x.on?'spielt hier':x.off?'nur über die Spotify-App':'')+'</small></span></div>'}).join('')+'</div>'+
  (on&&!on.here&&has(on.v)?set('Lautstärke dort',opt('−','spotv:-5')+'<span class="hval">'+on.v+' %</span>'+opt('+','spotv:5')):'')+set('Liste',opt('Neu laden','place')+opt('Umbenennen','names:q')+opt('Anmeldung am PC','spotset'))+'<div class="hint">Manche Geräte meldet Spotify erst, wenn sie an sind und dort schon einmal etwas gelaufen ist. Fehlt deine Alexa, spiel dort kurz etwas über Spotify ab und lade die Liste neu.</div>'})}
under(ACT,{place:['Spotify-Gerät','cast']});under(ACTDO,{place:spotWo});
under(DO,{names:names,rename:rename,unname:function(id){delete CFG.names[id];renamed(id)},place:spotWo,spotset:function(){send('spotset')},spotgo:function(k){var x=(SP&&SP.l||[]).filter(function(q){return q.k===k})[0];if(!x)return;if(x.off){toast('Dieses Gerät lässt sich nur in der Spotify-App auswählen.');return}SP.l.forEach(function(q){q.on=q===x});send('spotgo '+k);pop();placeDraw();toast('Spotify wechselt zu '+spName(x)+' …')},
 spotv:function(d){var o=spOn();if(!o||!has(o.v))return;o.v=Math.max(0,Math.min(100,o.v+ +d));later('spotvol','spotvol '+o.k+' '+o.v);pop()}});
var line5=window.onLine;window.onLine=function(k,v){if(k==='Q'){if(v)named(v.l,'q:');SP=v;placeDraw();if(pop&&!drag&&/^(Spotify|Namen|Names)/.test(pt(PS[PS.length-1])))pop()}else line5(k,v)};
