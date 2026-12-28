"""Home Assistant, Strom, Farbring und die einstellbare Startseite. Alle Daten sind erfunden (haus_daten.js).
Aufruf: haus.py <Ordner für Bilder> [de|en] [169|209|43]   Mit einem vierten Wort "bilder" entstehen nur die Bilder, ohne Prüfungen."""
import sys,re,datetime
src=open(__file__.replace("haus.py","schonen.py")).read();exec(src[:src.index("with sync_playwright")].replace("o=sys.argv[1]","o=sys.argv[1]"))
L=sys.argv[2] if len(sys.argv)>2 else "de";F=sys.argv[3] if len(sys.argv)>3 else "169";vp={"169":(640,360),"209":(800,360),"43":(640,480)}[F]
de=L=="de";datei="index.html" if de else "index.en.html"
with sync_playwright() as p:
    b=p.chromium.launch(executable_path="/usr/bin/google-chrome",args=["--no-sandbox"]);errs=[]
    def seite(cfg='{\\"v\\":2,\\"look\\":{\\"start\\":0}}',aus=0):
        pg=b.new_page(viewport=dict(width=vp[0],height=vp[1]),device_scale_factor=2,has_touch=True);pg.set_default_timeout(4000);pg.on("pageerror",lambda e:errs.append(str(e)+(e.stack or "")[:300]))
        pg.add_init_script("window.HAUSAUS=%d;"%aus+INIT.replace("send:c=>SENT.push(c)","send:c=>{SENT.push(c);window.ANTWORT&&ANTWORT(c)}")%cfg);pg.add_init_script(path=__file__.replace("haus.py","haus_daten.js"));pg.goto("file:///home/user/a5/android/assets/"+datei);return pg
    t=[0]
    def data(n=1,**k):
        for _ in range(n): t[0]+=1;x=d(t[0],**k);z=datetime.datetime.now();x["clock"]=z.strftime("%H:%M");x["date"]=(["Mo","Di","Mi","Do","Fr","Sa","So"] if de else ["Mon","Tue","Wed","Thu","Fri","Sat","Sun"])[z.weekday()]+(f", {z.day}. "+["Jan.","Feb.","März","Apr.","Mai","Juni","Juli","Aug.","Sep.","Okt.","Nov.","Dez."][z.month-1] if de else z.strftime(", %b ")+str(z.day));pg.evaluate("a=>onData(a)",x)
    def run(s,w=350): pg.evaluate("s=>_t.run(s)",s);pg.wait_for_timeout(w)
    def shot(n):
        if pg.evaluate("(()=>{var t=document.getElementById('toast'),i=t.className==='in';t.className='';return i})()"): pg.wait_for_timeout(350)
        pg.screenshot(path=f"{o}/ha-{n}-{L}{'' if F=='169' else '-'+F}.png")
    def sent(rx): return [s for s in pg.evaluate("SENT") if re.match(rx,s)]
    def txt(s): return re.sub(r"\s+"," ",pg.inner_text(s)).strip()
    def fit(sel,n): r=pg.evaluate("s=>[...document.querySelectorAll(s)].filter(e=>e.getClientRects().length&&(e.scrollWidth>e.clientWidth+1||e.scrollHeight>e.clientHeight+1)).map(e=>e.id+' '+e.className+' '+e.innerText.slice(0,40))",sel);ok(not r,n,r)
    def vor(n=700): # Verlauf auffüllen, damit die Kurven voll sind
        pg.evaluate("n=>_t.back(n)",n);data(1);pg.evaluate("""a=>{var M=_t.M,n=a[1];Object.keys(M).forEach(function(k){var m=M[k],v=null;try{v=m.get(a[0])}catch(e){}if(v==null||!m.h)return;var s=0;for(var i=0;i<7200;i++){s=s*.94+(Math.random()-.5)*.05;m.h[i]=m.hi===100?Math.min(99,v*(1+.2*Math.sin(i/60)+s)):v*(1+(k==='pw'?.25:.06)*Math.sin(i/50)+s)}})}""",[d(3),n])
    # 1. Ohne Änderung bleibt alles wie bisher
    pg=seite();data(3);vor();data(3);pg.wait_for_timeout(1500);shot("start-wie-bisher");ok(txt("#ts1").startswith("6") and "°C" in txt("#ts1") and pg.locator(".xf").count()==0 and pg.locator(".mitte,.zwei,.fuss,.bx").count()==0,"Startseite unverändert",txt("#ts1"));ok(not sent("ha$|hawatch .|pow"),"ohne Wunsch keine Fragen an Home Assistant",sent("ha|pow"))
    H=pg.evaluate("HAUS")
    # 2. Temperatur im Kreis, Zusatzfeld unten
    for s in ["tile.cpu.pos=mitte","tile.cpu.sub2=cp","tile.gpu.pos=mitte","tile.gpu.sub2=x:"+H["wohn"],"tile.ram.sub2=vm","tile.fps.sub2=x:"+H["aussen"]]: run("set:"+s,30)
    data(2);pg.wait_for_timeout(1200);data(1);pg.wait_for_timeout(300);shot("start-im-kreis")
    ok("78" in txt("#xf-cpu") and "21" in txt("#xf-gpu") and "4" in txt("#xf-fps"),"Zusatzfelder gefüllt",[txt("#xf-cpu"),txt("#xf-gpu"),txt("#xf-fps")]);ok(set(sent("hawatch")[-1].split()[1:])=={H["wohn"],H["aussen"]},"nur diese Werte bestellt")
    g=pg.evaluate("()=>{var r=q=>document.querySelector(q).getBoundingClientRect(),s=r('#t1 svg.ring'),l=r('#ts1'),x=r('#xf-cpu'),v=r('#tv1');return [l.top>=v.bottom-3,l.bottom<=s.bottom,x.top>=s.bottom-12,x.bottom<=r('#t1').bottom]}");ok(all(g),"Temperatur im Kreis, Feld darunter",g)
    g=pg.evaluate("()=>{var r=q=>document.querySelector(q).getBoundingClientRect();return [r('#ts3').top>=r('#t3 svg.ring').bottom-14,r('#ts3').bottom<=r('#xf-ram').top+2]}");ok(all(g),"beides unter dem Kreis ohne Überlappung",g)
    run("tileset:1");shot("kachel-einstellen");run("subpick:cpu:sub2");shot("wert-aussuchen");run("hapick",500);shot("wert-aus-home-assistant");ok(pg.locator("#pbox .row.pk").count()>25,"Liste da",pg.locator("#pbox .row.pk").count())
    run("hapcat:temperature");n=pg.locator("#pbox .row.pk").count();ok(n==2,"nach Art gefiltert",n);pg.locator("#pbox .row.pk").first.tap();pg.wait_for_timeout(300);ok(pg.evaluate("_t.cfg().tile.cpu.sub2").startswith("x:") and pg.locator("#pbox h1").inner_text()==("Kachel anpassen" if de else pg.locator("#pbox h1").inner_text()),"gewählt, wieder im Kachelfenster",pg.locator("#pbox h1").inner_text())
    run("popback");ok(not vis(pg,"#pop") or "in" not in pg.evaluate("document.getElementById('pop').className"),"ein Schritt zurück schließt")
    run("set:tile.cpu.style=line");run("set:tile.gpu.style=line");data(2);pg.wait_for_timeout(700);shot("start-zahl-mit-verlauf");run("set:tile.cpu.style=ring",20);run("set:tile.gpu.style=ring",20)
    # 3. Eigene Kacheln, Strom auf der Startseite, Leiste
    run("tileto:0:strom",50);run("tileto:3:v0",100);data(1);shot("eigene-kachel-leer");run("tileset:3");run("ownadd:v0");run("hapick");run("mpicked:x:"+H["wohn"]);
    for k in ["boxen","film","fenster"]: run("ownadd:v0",60);run("mpicked:x:"+H[k],60)
    shot("eigene-kachel-einstellen");run("closepop",300);run("habar:"+H["aussen"],50);run("powsrc-los" if 0 else "powset",300);shot("stromquelle");run("powsrc:0",200);run("closepop",3000);vor(700);data(3);pg.wait_for_timeout(1300);data(1);pg.wait_for_timeout(400);shot("start-zuhause")
    x=txt("#t3");ok("21,8" in x or "21.8" in x,"eigene Kachel zeigt Werte",x);ok(("zu" if de else "closed") in x,"Fenster als Wort",x);ok("412" in txt("#t0") and "kWh" in txt("#t0"),"Stromkachel",txt("#t0"));ok("4" in txt("#bx0"),"Leiste oben",txt("#bx0"));fit("#bar>div:not(.sp),.xr b","nichts abgeschnitten")
    pg.locator("#xr3-1").tap();pg.wait_for_timeout(150);ok(sent("hado")[-1]==f"hado {H['boxen']} off","Schalter in der Kachel",sent("hado")[-1]);pg.locator("#xr3-2").tap();pg.wait_for_timeout(100);ok(sent("hado")[-1]==f"hado {H['film']} run","Szene in der Kachel")
    # 4. Strom
    run("tile:0",500);shot("strom-tag");ok("kWh" in txt("#stc") and ("€" in txt("#stc")),"Verbrauch und Kosten",txt("#stc"));ok(pg.locator("#stl .row").count()>=1,"Liste wann wie viel",pg.locator("#stl .row").count())
    for r in "hwmya": run("powr:"+r,350);shot("strom-"+dict(h="6stunden",w="woche",m="monat",y="jahr",a="insgesamt")[r]);ok(pg.locator("#stl .row").count()>0,"Zeitraum "+r,txt("#stn"))
    run("powr:d",200);run("powgo:1",300);ok(txt("#stn") in("Gestern","Yesterday") and pg.locator("#stl .row").count()==24,"gestern mit 24 Stunden",pg.locator("#stl .row").count());run("powi:19",200);shot("strom-stunde");ok(("19:00 bis 20:00" if de else "19:00 to 20:00") in txt("#stc"),"eine Stunde genau",txt("#stc"));run("powm:c",200);shot("strom-kosten");run("powm:w",200);shot("strom-watt")
    g=pg.locator("#stb").bounding_box();pg.touchscreen.tap(g["x"]+g["width"]*.5,g["y"]+g["height"]*.6);pg.wait_for_timeout(150);ok(pg.locator("#stl .row.on").count()==1,"Balken antippen");fit("#stc .chip b,.rng div,#stn,#stl .row .v","Zahlen passen")
    run("powlive",500);shot("strom-live");run("back",300);ok(vis(pg,"#stb"),"zurück zum Verlauf");run("powset",400);ok(pg.locator("#pbox .opt.on").count()>=2,"Quelle markiert");pg.evaluate("document.querySelector('#pbox .scroll').scrollTop=9999");shot("strompreis");run("powsrc:-1",300);run("closepop",300);ok("pc - - d" in sent("pow ")[-1],"zurück zum PC",sent("pow ")[-1]);shot("strom-pc")
    run("back",300);pg.evaluate("_t.go(5,false)");data(1);pg.wait_for_timeout(700);shot("seite-strom");pg.locator("#today .pfeil").tap();pg.wait_for_timeout(400);ok(vis(pg,"#stb"),"Strom heute antippen öffnet den Verlauf");run("back",300)
    # 5. Übersicht und Geräte
    run("haus",500)
    for c in ["sw","sc","cl","co","me","va"]: run("hacat:"+c,200);shot("zuhause-"+dict(sw="schalter",sc="szenen",cl="heizung",co="rollos",me="medien",va="messwerte")[c]);fit("#hhl .lmp b","Namen passen "+c)
    ok(pg.evaluate("(()=>{var c=document.querySelector(\"#hhc\"),r=c.getBoundingClientRect();return [...c.children].every(e=>e.scrollWidth<=e.clientWidth+1&&e.getBoundingClientRect().right<=r.right+1)})()"),"alle Arten passen in eine Zeile");run("hafav:"+H["film"],50);run("hafav:"+H["heiz"],50);run("hafav:"+H["wohn"],50);run("hafav:"+H["kaffee"],50);run("hafav:"+H["tuer"],50);run("hafav:"+H["wetter"],50);run("hacat:fav",200);shot("zuhause-favoriten");ok(pg.locator("#hhl .lmp").count()==6,"Favoriten")
    run("hatap:"+H["heiz"],300);shot("heizung");run(f"hastep:{H['heiz']}:1",100);ok(sent("hado")[-1]==f"hado {H['heiz']} temp 21.5","halbes Grad wärmer",sent("hado")[-1]);run("closepop",300)
    for k in ["rollo","tuer","tv"]: run("haone:"+H[k],250);shot("geraet-"+k);run("closepop",250)
    run("hatap:"+H["kaffee"],100);ok(sent("hado")[-1]==f"hado {H['kaffee']} on","Tippen schaltet");run("hasearch",200);ok(vis(pg,"#tast"),"Suche mit eigener Tastatur");pg.locator('#tast [data-k="x"]').tap();pg.wait_for_timeout(50)
    run("tohome",300)
    # 6. Farbring
    run("lamps",400);shot("lampen");run("lampone:"+H["lichtk"],500);shot("farbring");c=pg.locator("#lring").bounding_box();mx,my,R=c["x"]+c["width"]/2,c["y"]+c["height"]/2,c["width"]/2
    cdp=pg.context.new_cdp_session(pg);tp=lambda typ,x,y:cdp.send("Input.dispatchTouchEvent",dict(type=typ,touchPoints=[dict(x=x,y=y)] if typ!="touchEnd" else []))
    def zieh(a,r,z=None):
        import math as m;tp("touchStart",mx+R*r*m.cos(a),my+R*r*m.sin(a))
        for i in range(1,9 if z is not None else 1): tp("touchMove",mx+R*r*m.cos(a+(z-a)*i/8),my+R*r*m.sin(a+(z-a)*i/8));pg.wait_for_timeout(30)
        tp("touchEnd",0,0);pg.wait_for_timeout(250)
    zieh(-math.pi/2,.84,0);z=sent("lampcol")[-1].split()[2];r,g,bb=[int(z[i:i+2],16) for i in(0,2,4)];ok(g>200 and r<200 and bb<r+80,"Vierteldrehung landet bei Grün",z);n=len(sent("lampcol"));ok(n>=2,"färbt schon beim Drehen",n);zieh(math.pi*1.5,.55);z=sent("lampcol")[-1].split()[2];ok(min(int(z[i:i+2],16) for i in(0,2,4))>90,"innen blasser",z);shot("farbring-gedreht")
    tp("touchStart",mx,my);tp("touchEnd",0,0);pg.wait_for_timeout(200);ok(sent("lamp ")[-1].endswith(" 0"),"Mitte schaltet aus",sent("lamp ")[-1]);tp("touchStart",mx,my);tp("touchEnd",0,0);pg.wait_for_timeout(200);run("lampmode:t",300);zieh(-math.pi/2,.84);z=int(sent("lampct")[-1].split()[2]);ok(4200<z<4500,"Weiß in der Mitte",z);shot("weissring");run("closepop",300);run("back",200);run("tohome",300)
    # 7. Taste und Einstellungen
    run("settings",300);shot("einstellungen");ok(pg.evaluate("[...document.querySelectorAll('#p8 .btn')].every(e=>e.scrollWidth<=e.clientWidth+1&&e.scrollHeight<=e.clientHeight+1)"),"Knöpfe passen");run("haset",300);shot("home-assistant-einstellungen");run("closepop",250);run("tohome",300);pg.evaluate("_t.go(7,false)");data(1);pg.wait_for_timeout(400);shot("werkzeuge");ok(pg.evaluate("[...document.querySelectorAll('#p7 .btn')].every(e=>e.scrollWidth<=e.clientWidth+1&&e.getBoundingClientRect().bottom<=innerHeight)"),"Werkzeuge passen")
    # 8. Verbindung weg, wieder da
    run("tohome",200);pg.evaluate("onLine('W',{})");data(1);pg.wait_for_timeout(200);ok("21" not in txt("#t3"),"weg heißt Strich",txt("#t3"));n=len(sent("hawatch"));pg.evaluate("onOffline()");pg.wait_for_timeout(100);data(2);pg.wait_for_timeout(200);ok(len(sent("hawatch"))==n+1,"nach dem Wiederverbinden neu bestellt")
    c=pg.evaluate("CFGS");ok("4210" not in c and "geheim" not in c,"keine Messwerte gespeichert");pg.close()
    # 9. Ohne Home Assistant
    pg=seite(aus=1);data(5);pg.wait_for_timeout(400);run("haus",400);shot("nicht-verbunden");ok(pg.locator("#hhl .opt").count()==2,"Hinweis zum Verbinden");run("back",300);run("strom",400);ok("PC" in txt("#sts") and pg.locator("#str div").count()==5,"Strom geht auch ohne",txt("#sts"));run("powset",300);ok(pg.locator("#pbox .opt").count()>=6,"Preis einstellbar");run("closepop",200)
    ok(not errs,"keine Fehler",errs[:3]);b.close()
print("ALLES OK" if not bad else f"{bad} Fehler");sys.exit(bool(bad))
