
/* ========== Eigene Tastatur ========== */
// Liegt über dem ganzen Bildschirm, damit die Tastatur vom Handy nie aufgeht und der Text immer zu sehen ist.
// Die drei Reihen mit Umlaut stehen in sprachen/xx.json, so bekommt jede Sprache ihre gewohnte Anordnung.
P.shift='M12 3 3 12.500h5V20h8v-7.500h5z';P.del='M8 5h13v14H8l-6-7zm3.400 3L10 9.400l2.600 2.600L10 14.600l1.400 1.400 2.600-2.600 2.600 2.600 1.400-1.400-2.600-2.600L18 9.400 16.600 8 14 10.600z';P.curl='M15.500 5 14 3.500 5.500 12l8.500 8.500 1.500-1.500-7-7z';P.curr='M8.500 5 10 3.500l8.500 8.500-8.500 8.500L8.500 19l7-7z';
var KB=null,kbDown={},KBZ='1 2 3 4 5 6 7 8 9 0'.split(' '),KBP={
 abc:['qwertzuiopü'.split(''),'asdfghjklöä'.split(''),'yxcvbnmß'.split('')],
 sym:['- _ . , : ; ! ? \' "'.split(' '),'( ) [ ] & @ # % + ='.split(' '),'/ * ~ ° € $ £ ♥'.split(' ')],
 akz:['à á â ä ã å æ ç č ć'.split(' '),'è é ê ë ę ì í î ï ł ñ'.split(' '),'ò ó ô ö õ ø ù ú û ü'.split(' '),'œ ß ś š ý ź ż ž ğ ş'.split(' ')]};
function kbChars(s){return String(s).match(/[\uD800-\uDBFF][\uDC00-\uDFFF]|[\s\S]/g)||[]}
function kbOpen(title,text,max,ok){KB={was:text,t:kbChars(text),max:max,ok:ok,p:'abc',cap:0};KB.at=KB.t.length;KB.up=!KB.at;var e=$('tast');
 e.innerHTML='<div class="kc"><div class="kx" data-k="x">'+svg('back')+'</div><div class="kf"><div class="kl"><span>'+title+'</span><span id="kbn"></span></div><div id="kbt"></div></div><div class="kx kok" data-k="ok">Fertig</div></div><div id="kbk"></div>';kbKeys();kbText();e.style.display='flex';e.offsetWidth;e.className='in'}
function kbClose(){if(!KB)return;KB=null;kbFree();var e=$('tast');e.className='';setTimeout(function(){if(!KB){e.style.display='none';e.innerHTML=''}},200)}
// Fertig übernimmt immer. Der Pfeil oder das Schließen des Fensters übernimmt auch, nur ein leeres Feld lässt dann den alten Text stehen.
function kbSave(ok){if(!KB)return;var f=KB.ok,v=KB.t.join('').trim(),w=KB.was;kbClose();if(ok||v&&v!==w)f(v)}
function kbFree(){for(var i in kbDown){clearTimeout(kbDown[i].timer);if(kbDown[i].e)kbDown[i].e.classList.remove('d')}kbDown={}}
function kbKeys(){function k(id,h,w){return '<div class="k'+(id.charAt(0)==='='?'':' f')+'" data-k="'+esc(id)+'" style="flex:'+(w||1)+' 1 0%"><b>'+h+'</b></div>'}
 function row(l){return l.map(function(c){return k('='+c,esc(c))}).join('')}
 var r=KBP[KB.p],akz=KB.p==='akz',h=akz?'':'<div class="kr">'+row(KBZ)+'</div>';kbFree();
 r.forEach(function(l,i){var z=i===r.length-1;h+='<div class="kr">'+(z&&KB.p!=='sym'?k('shift',svg('shift'),1.4):'')+row(l)+(z?k('del',svg('del'),1.4):'')+'</div>'});
 h+='<div class="kr">'+k(KB.p==='abc'?'p:sym':'p:abc',KB.p==='abc'?'#+?':'ABC',1.4)+k(akz?'p:sym':'p:akz',akz?'#+?':'é ñ',1.4)+k('= ','Leerzeichen',5)+k('left',svg('curl'),1.1)+k('right',svg('curr'),1.1)+k('clear','Leeren',1.6)+'</div>';$('kbk').innerHTML=h;kbCaps()}
function kbBig(c){var u=c.toUpperCase();return KB.p!=='sym'&&(KB.up||KB.cap)&&u.length===c.length?u:c}
function kbCaps(){[].forEach.call($('kbk').querySelectorAll('[data-k]'),function(e){var c=e.getAttribute('data-k');if(c.charAt(0)==='='&&c!=='= ')txt(e.firstChild,kbBig(c.slice(1)));if(c==='shift')e.className='k f'+(KB.cap?' cap':KB.up?' on':'')})}
function kbText(){var h=KB.t.map(function(c,i){return(i===KB.at?'<i></i>':'')+'<span>'+esc(c)+'</span>'}).join('')+(KB.at===KB.t.length?'<i></i>':'');$('kbt').innerHTML=h;txt($('kbn'),KB.t.length+' / '+KB.max);$('kbn').className=KB.t.length>=KB.max?'voll':''}
function kbAt(x){var s=$('kbt').querySelectorAll('span'),n=0;for(var i=0;i<s.length;i++){var r=s[i].getBoundingClientRect();if(x>r.left+r.width/2)n=i+1}if(n!==KB.at){KB.at=n;kbText()}}
function kbPress(k){var c;idle=0;touched=Date.now();
 if(k.charAt(0)==='='){if(KB.t.length>=KB.max){buzz();return}c=kbBig(k.slice(1));KB.t.splice(KB.at++,0,c);KB.up=c===' ';kbText();if(KB.p==='akz'){KB.p='abc';kbKeys()}else kbCaps()}
 else if(k==='del'){if(KB.at){KB.t.splice(--KB.at,1);if(!KB.t.length)KB.up=true;kbText();kbCaps()}}
 else if(k==='left'||k==='right'){KB.at=Math.max(0,Math.min(KB.t.length,KB.at+(k==='left'?-1:1)));kbText()}
 else if(k==='clear'){KB.t=[];KB.at=0;KB.up=true;kbText();kbCaps()}
 else if(k==='shift'){var now=Date.now();if(KB.cap){KB.cap=0;KB.up=false}else if(KB.up&&now-(KB.sAt||0)<400)KB.cap=1;else KB.up=!KB.up;KB.sAt=now;kbCaps()}
 else if(k.slice(0,2)==='p:'){KB.p=k.slice(2);kbKeys()}}
function kbKey(n){while(n&&n.getAttribute){var k=n.getAttribute('data-k');if(k)return n;if(n.id==='kbt')return n;n=n.parentNode}return null}
// Getippt wird schon beim Aufsetzen und jeder Finger zählt für sich, sonst gehen beim schnellen Tippen Buchstaben verloren.
$('tast').addEventListener('touchstart',function(e){e.stopPropagation();idle=0;touched=Date.now();[].forEach.call(e.changedTouches,function(t){if(!KB)return;var n=kbKey(t.target),k=n&&n.getAttribute('data-k'),d;if(!n)return;
 if(!k){kbDown[t.identifier]={text:true};kbAt(t.clientX);return}
 d=kbDown[t.identifier]={e:n,k:k};n.classList.add('d');click();if(k==='x'||k==='ok')return;
 if(k==='del'||k==='left'||k==='right'){var again=function(){kbPress(k);d.timer=setTimeout(again,70)};d.timer=setTimeout(again,420)}
 kbPress(k)})},{passive:true});
$('tast').addEventListener('touchmove',function(e){e.stopPropagation();[].forEach.call(e.changedTouches,function(t){var d=kbDown[t.identifier];if(KB&&d&&d.text)kbAt(t.clientX)})},{passive:true});
function kbUp(e){e.stopPropagation();[].forEach.call(e.changedTouches,function(t){var d=kbDown[t.identifier];if(!d)return;delete kbDown[t.identifier];clearTimeout(d.timer);if(!d.e)return;d.e.classList.remove('d');
 if(!KB||e.type!=='touchend'||d.k!=='x'&&d.k!=='ok'||kbKey(document.elementFromPoint(t.clientX,t.clientY))!==d.e)return;kbSave(d.k==='ok')})}
$('tast').addEventListener('touchend',kbUp,{passive:true});$('tast').addEventListener('touchcancel',kbUp,{passive:true});
