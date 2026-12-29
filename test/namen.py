"""Umbenennen, Lampen halten, Spotify-Gerät, Trinkerinnerung. Alle Daten sind erfunden.
Aufruf: namen.py <Ordner für Bilder> [de|en] [169|209|43]"""
import sys,re,datetime
src=open(__file__.replace("namen.py","schonen.py")).read();exec(src[:src.index("with sync_playwright")].replace("o=sys.argv[1]","o=sys.argv[1]"))
L=sys.argv[2] if len(sys.argv)>2 else "de";F=sys.argv[3] if len(sys.argv)>3 else "169";vp={"169":(640,360),"209":(800,360),"43":(640,480)}[F]
de=L=="de";datei="index.html" if de else "index.en.html"
with sync_playwright() as p:
    b=p.chromium.launch(executable_path="/usr/bin/google-chrome",args=["--no-sandbox"]);errs=[]
    def seite(cfg='{\\"v\\":2,\\"look\\":{\\"start\\":0}}',aus=0):
        pg=b.new_page(viewport=dict(width=vp[0],height=vp[1]),device_scale_factor=2,has_touch=True);pg.set_default_timeout(4000);pg.on("pageerror",lambda e:errs.append(str(e)+(e.stack or "")[:300]))
        pg.add_init_script("window.HAUSAUS=%d;"%aus+INIT.replace("send:c=>SENT.push(c)","send:c=>{SENT.push(c);window.ANTWORT&&ANTWORT(c)}")%cfg);pg.add_init_script(path=__file__.replace("namen.py","haus_daten.js"));pg.goto("file:///home/user/a5/android/assets/"+datei);return pg
    t=[0]
    def data(n=1,**k):
        for _ in range(n): t[0]+=1;x=d(t[0],**k);z=datetime.datetime.now();x["clock"]=z.strftime("%H:%M");x["date"]=(["Mo","Di","Mi","Do","Fr","Sa","So"] if de else ["Mon","Tue","Wed","Thu","Fri","Sat","Sun"])[z.weekday()]+(f", {z.day}. "+["Jan.","Feb.","März","Apr.","Mai","Juni","Juli","Aug.","Sep.","Okt.","Nov.","Dez."][z.month-1] if de else z.strftime(", %b ")+str(z.day));pg.evaluate("a=>onData(a)",x)
    def run(s,w=350): pg.evaluate("s=>_t.run(s)",s);pg.wait_for_timeout(w)
    def shot(n):
        if pg.evaluate("(()=>{var t=document.getElementById('toast'),i=t.className==='in';t.className='';return i})()"): pg.wait_for_timeout(350)
        pg.screenshot(path=f"{o}/nm-{n}-{L}{'' if F=='169' else '-'+F}.png")
    def sent(rx): return [s for s in pg.evaluate("SENT") if re.match(rx,s)]
    def txt(s): return re.sub(r"\s+"," ",pg.inner_text(s)).strip()
    def fit(sel,n): r=pg.evaluate("s=>[...document.querySelectorAll(s)].filter(e=>e.getClientRects().length&&(e.scrollWidth>e.clientWidth+1||e.scrollHeight>e.clientHeight+1)).map(e=>e.id+' '+e.className+' '+e.innerText.slice(0,40))",sel);ok(not r,n,r)
    def vor(n=700): # Verlauf auffüllen, damit die Kurven voll sind
        pg.evaluate("n=>_t.back(n)",n);data(1);pg.evaluate("""a=>{var M=_t.M,n=a[1];Object.keys(M).forEach(function(k){var m=M[k],v=null;try{v=m.get(a[0])}catch(e){}if(v==null||!m.h)return;var s=0;for(var i=0;i<7200;i++){s=s*.94+(Math.random()-.5)*.05;m.h[i]=m.hi===100?Math.min(99,v*(1+.2*Math.sin(i/60)+s)):v*(1+(k==='pw'?.25:.06)*Math.sin(i/50)+s)}})}""",[d(3),n])
    SPOT="""window.SPL=[{k:'AAAA1111',n:'DESKTOP-1',t:'computer',here:true,on:true,off:false,v:60},{k:'AAAA2222',n:'Echo Dot G0911',t:'speaker',here:false,on:false,off:false,v:35},{k:'AAAA3333',n:'TV',t:'tv',here:false,on:false,off:true,v:null}];
    (function(){var old=A5.send;A5.send=function(c){old(c);if(c==='spot')setTimeout(function(){onLine('Q',{set:!window.SPOFF,err:'',l:window.SPOFF?[]:SPL.map(function(x){return Object.assign({},x)})})},30);if(c.slice(0,6)==='spotgo'){SPL.forEach(function(x){x.on=x.k===c.slice(7)});A5.send('spot')}if(c==='devices')onLine('O',{out:[{k:'BBBB1111',n:'Kopfhörer',on:true}],mic:[{k:'BBBB2222',n:'Headset',on:true,v:80}],board:false,cable:false,boardvol:80})}})()"""
    def tippe(t):
        pg.locator('#tast [data-k="clear"]').tap();pg.wait_for_timeout(30)
        for c in t: pg.locator(f'#tast [data-k="={c.lower()}"]').tap();pg.wait_for_timeout(15)
        pg.locator('#tast [data-k="ok"]').tap();pg.wait_for_timeout(350)
    def cfg(p): return pg.evaluate("p=>p.split('.').reduce((o,k)=>o&&o[k],_t.cfg())",p)
    def halte(s): e=pg.locator(s).first.bounding_box();x,y=e["x"]+e["width"]/2,e["y"]+e["height"]/2;cdp.send("Input.dispatchTouchEvent",dict(type="touchStart",touchPoints=[dict(x=x,y=y)]));pg.wait_for_timeout(650);cdp.send("Input.dispatchTouchEvent",dict(type="touchEnd",touchPoints=[]));pg.wait_for_timeout(500)
    pg=seite();cdp=pg.context.new_cdp_session(pg);pg.evaluate(SPOT);data(3);H=pg.evaluate("HAUS");n=lambda:pg.evaluate("_t.cfg().names")
    # 1. Kachel, Taste, Feld, Programm, Home Assistant
    run("tileset:1");shot("kachel");run("rename:t:cpu",200);tippe("Rechner");run("closepop");ok(txt("#t1 h2").lower()=="rechner","Kachel heißt neu",txt("#t1 h2"))
    run("keyset:0");run("rename:k:prev",200);tippe("Davor");run("closepop");data(1);ok(txt("#key0").lower()=="davor","Taste heißt neu",txt("#key0"))
    pg.evaluate("_t.go(3,false)");data(1);run("cardset:g0");run("rename:c:g0",200);tippe("Last");run("closepop");ok(pg.inner_text("#p3 h2 >> nth=0").lower()=="last","Feld heißt neu");pg.evaluate("_t.go(0,false)")
    a=pg.evaluate("a=>a.mix.apps[1].k",d(1));run("music",500);run("appset:"+a);run("rename:a:"+a,200);tippe("Netz");ok(txt("#pbox h1").lower()=="netz","Fenster zeigt gleich den neuen Namen",txt("#pbox h1"));run("closepop");data(1);ok("netz" in txt("#ar-"+a).lower(),"Programm heißt neu",txt("#ar-"+a));shot("tonzentrale")
    ok("PC" in txt("#mort"),"Ort steht da",txt("#mort"));r=pg.evaluate("(()=>{var b=document.querySelector('#ml').getBoundingClientRect(),k=[...document.querySelectorAll('#ml .kk .ib')].map(e=>e.getBoundingClientRect().bottom);return Math.max(...k)<=innerHeight+1})()");ok(r,"Musikbereich passt")
    # 2. Spotify
    pg.locator(".ort").tap();pg.wait_for_timeout(500);ok(pg.locator("#pbox .sp .row").count()==3,"drei Geräte",txt("#pbox .sp"));shot("spotify");run("spotgo:AAAA3333",200);ok(not sent("spotgo"),"gesperrtes Gerät wird nicht versucht");run("spotgo:AAAA2222",500);ok(sent("spotgo")==["spotgo AAAA2222"] and "Echo" in txt("#mort"),"wechselt",txt("#mort"))
    run("spotv:5",150);ok(sent("spotvol")==["spotvol AAAA2222 40"],"Lautstärke dort",sent("spotvol"));run("rename:q:AAAA2222",200);tippe("Alexa");ok("Alexa" in txt("#mort") and "Alexa" in txt("#pbox .sp"),"Echo umbenannt",txt("#mort"));shot("spotify-alexa");run("closepop");run("tohome")
    pg.evaluate("SPOFF=1");run("place",500);ok(pg.locator("#pbox [data-tap=spotset]").count()==1,"ohne Anmeldung ein Hinweis");shot("spotify-anmelden");run("closepop")
    # 3. Home Assistant und Lampen
    run("haus",500);run("haone:"+H["boxen"]);run("rename:h:"+H["boxen"],200);tippe("Anlage");run("closepop");run("hacat:sw");ok("Anlage" in txt("#hhl"),"Gerät heißt neu");data(2);ok("Anlage" in txt("#hhl"),"bleibt auch nach neuen Werten");run("tohome")
    for k in ["boxen","lichtk"]: run("tileto:3:v0",50) if cfg("tiles")[3]!="v0" else None;run("ownadd:v0",60);run("mpicked:x:"+H[k],60)
    run("closepop");data(2);ok("Anlage" in txt("#t3"),"auch auf der Kachel",txt("#t3"));halte("#xr3-1");ok(pg.locator("#lring").count()==1,"Halten auf die Lampe öffnet den Farbring");shot("lampe-halten");run("rename:h:"+H["lichtk"],200);tippe("LED");run("closepop");data(1);ok("led" in txt("#t3").lower(),"Lampe heißt neu",txt("#t3"))
    # 4. Tastenseite
    pg.evaluate("H=>{var s=_t.cfg().deck.sets;(s['*']=s['*']||[])[0]={n:'LED',p:'lamp',s:[{t:'LED',c:'hado '+H.lichtk+' toggle'}]};s['*'][1]={n:'Boxen',p:'plug',s:[{t:'Boxen',c:'hado '+H.boxen+' toggle'}]}}",H);pg.evaluate("_t.go(9,false)");data(1);pg.wait_for_timeout(300)
    halte("#p9 .dk >> nth=0");ok(pg.locator("#lring").count()==1 and pg.locator("#pbox [data-tap='deckedit:0']").count()==1,"Halten auf die Lampentaste öffnet den Farbring");run("deckedit:0");ok(pg.locator("#pbox [data-tap=stepadd]").count()==1,"von dort neu belegen");run("closepop");halte("#p9 .dk >> nth=1");ok(pg.locator("#pbox [data-tap=stepadd]").count()==1,"andere Tasten wie bisher");run("closepop");run("tohome")
    # 5. Liste mit allen Namen, zurücksetzen
    for g in "tkcwadsqbflh": run("names:"+g,250);z=pg.locator("#pbox .row.pk").count();ok(z>0 or g in "sqb","Namen "+g,z);(shot("namen") if g=="t" else None)
    run("unname:t:cpu");run("closepop");ok(txt("#t1 h2")=="CPU","wieder der alte Name");data(1);z=pg.evaluate("CFGS");ok("Anlage" in z and "Alexa" in z,"gespeichert")
    pg.close()
    # 6. Trinken: der eingestellte Abstand zählt
    pg=seite();pg.evaluate("window.OFF=0;var N=Date.now;Date.now=function(){return N()+OFF}");data(2);kommt=lambda:pg.evaluate("_t.X().full")=="water"
    def vor_min(m): # die Uhr läuft in Schritten von einer Minute weiter
        for i in range(m):
            pg.evaluate("OFF+=60000");data(1)
            if kommt(): return i+1
        return None
    for e in (30,120):
        run(f"set:drink.every={e}",30);data(1);z=vor_min(e+3);ok(z and abs(z-e)<=1,f"kommt nach {e} Minuten",z);run("wlater",300);z=vor_min(e+3);ok(z and abs(z-e)<=1,f"nach Später wieder nach {e}",z);run("wlater",300)
    run("set:drink.later=15",30);vor_min(130);run("wlater",300);z=vor_min(40);ok(z and abs(z-15)<=1,"eigener Abstand für Später",z);run("wdrunk",3700);z=vor_min(118);ok(z is None,"nach dem Trinken der volle Abstand",z)
    run("set:drink.every=0",30);ok(vor_min(300) is None,"nie heißt nie");run("set:drink.every=60",30);run("drinkset");shot("erinnerung");pg.close()
    ok(not errs,"keine Fehler",errs[:3]);b.close()
print("ALLES OK" if not bad else f"{bad} Fehler");sys.exit(bool(bad))
