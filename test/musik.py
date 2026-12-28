"""Prüft Balken, Songtext, Geräte, Soundboard und Tastenseite. Aufruf: musik.py <Ordner für Bilder>"""
import math,random,sys,time,base64,io
from playwright.sync_api import sync_playwright
o=sys.argv[1];T0=time.time();random.seed(1)
KEY=["AAAA0001","AAAA0002","AAAA0003","AAAA0004","AAAA0005","AAAA0006"]
def shown():
    n=int((time.time()-T0)*4)+200;return dict(n=n,v=[max(0,round(38+20*math.sin(k/9)+random.uniform(-3,3))) for k in range(n-9,n+1)])
def d(i,**k):
    b=dict(clock="18:25",date="Sa, 26. Dez.",up=11520,hz=60,shown=shown(),fps=dict(v=118,avg=112.4,low=74,stut=3,game="FlightGear"),ver="2.0",
     cpu=dict(name="Beispiel-CPU, 6 Kerne",load=42+20*math.sin(i/40)+random.uniform(-4,4),temp=61+8*math.sin(i/70),clock=4350,power=78,cores=[random.uniform(5,95) for _ in range(6)]),
     gpu=dict(name="Beispiel-Grafikkarte",load=70+20*math.sin(i/30),temp=74+4*math.sin(i/90),hot=86,clock=1800,power=74,vu=2.6,vt=4),
     ram=dict(used=8.3+math.sin(i/50),total=16,temp=None),fans=[dict(k="b0",n="CPU-Lüfter",v=1240,p=None),dict(k="b1",n="Gehäuselüfter",v=None,p=None),dict(k="g",n="Grafikkarten-Lüfter",v=None,p=38)],
     disks=[dict(n="C: Windows",free=147,total=446,temp=40)],
     top=[dict(k=KEY[j],n=n,cpu=c,mem=m) for j,(n,c,m) in enumerate([("FlightGear",24.1,3.8),("Chrome",6.3,2.4),("Claude",2.2,0.9),("Spotify",0.8,0.4),("Discord",0.4,0.2),("Windows-Oberfläche",0.3,0.1)])],
     topm=[dict(k=KEY[j],n=n,cpu=c,mem=m) for j,(n,c,m) in enumerate([("FlightGear",24.1,3.8),("Chrome",6.3,2.4),("Claude",2.2,0.9),("Spotify",0.8,0.4),("Discord",0.4,0.2)])],
     vol=38,mute=False,mic=True,mix=dict(max=200,apps=[dict(k=KEY[0],n="FlightGear",v=80,m=False,on=True,max=200),dict(k=KEY[1],n="Chrome",v=100,m=False,on=False,max=200),dict(k=KEY[4],n="Discord",v=150,m=False,on=True,max=200),dict(k=KEY[3],n="Spotify",v=60,m=True,on=True,max=200),dict(k=KEY[2],n="Ein ganz langer Programmname",v=100,m=False,on=False,max=100),dict(k=KEY[5],n="Systemtöne",v=40,m=False,on=False,max=200)]+[dict(k=f"BBBB000{j}",n=f"Programm {j}",v=70,m=False,on=False,max=130) for j in range(3)]),
     media=dict(title="Ein ziemlich langer Songtitel zum Testen",artist="Beispielband",playing=True,album="Beispielalbum",pos=71.5,dur=214,seek=True),
     x=dict(idle=5,dn=42.5,up=3.1,ping=18,w=182,day=dict(on=9000,act=7800,wh=410.5,dn=3.4e9,up=2.1e8),hung=[],tabs=12,rep=None))
    b.update(k);return b
bad=0
def ok(c,n,x=""):
    global bad;print("ok    " if c else "FEHLER",n,x);bad+=not c
with sync_playwright() as p:
    b=p.chromium.launch(executable_path="/usr/bin/google-chrome",args=["--no-sandbox"]);pg=b.new_page(viewport=dict(width=640,height=360),device_scale_factor=2,has_touch=True);pg.set_default_timeout(4000)
    errs=[];pg.on("pageerror",lambda e:errs.append(str(e)))
    pg.add_init_script("window.SENT=[];window.A5={send:c=>SENT.push(c),save:s=>window.CFGS=s,load:()=>window.CFGS||'{\"v\":2,\"look\":{\"name\":\"Alex\"},\"hide\":{}}',bright:b=>window.BR=b,buzz:()=>window.BZ=(window.BZ||0)+1,alarm:t=>window.AL=+t,alarmOff:()=>window.AO=(window.AO||0)+1,speak:t=>window.SP=t,loud:()=>0,warn:()=>window.WN=(window.WN||0)+1}")
    pg.goto("file:///home/user/a5/android/assets/index.html");cdp=pg.context.new_cdp_session(pg)
    pg.evaluate("a=>a.forEach(x=>{onData(x);_t.back(1)})",[d(i) for i in range(900)]);pg.evaluate("onPhone(97,33,true)");pg.wait_for_timeout(2600);pg.screenshot(path=f"{o}/begruessung.png");ok("Alex" in pg.inner_text("#full"),"Begrüßung");pg.wait_for_timeout(4200);ok(pg.evaluate("_t.X().full")==None,"Begrüßung geht weg");ok("hist" in pg.evaluate("SENT.splice(0)"),"fragt nach dem Tagebuch")
    def data(**k): pg.evaluate("a=>onData(a)",d(900,**k))
    def touch(t,pts): cdp.send("Input.dispatchTouchEvent",dict(type=t,touchPoints=[dict(x=x,y=y,id=i) for i,(x,y) in enumerate(pts)]))
    def mid(s): r=pg.locator(s).first.bounding_box();assert r,s;return r["x"]+r["width"]/2,r["y"]+r["height"]/2
    def tap(s): touch("touchStart",[mid(s)]);touch("touchEnd",[]);pg.wait_for_timeout(380)
    def hold(s): touch("touchStart",[mid(s)]);pg.wait_for_timeout(560);touch("touchEnd",[]);pg.wait_for_timeout(330)
    def drag(a,b,n=8):
        touch("touchStart",[a])
        for i in range(1,n+1): touch("touchMove",[(a[0]+(b[0]-a[0])*i/n,a[1]+(b[1]-a[1])*i/n)]);pg.wait_for_timeout(16)
        touch("touchEnd",[]);pg.wait_for_timeout(420)
    def shot(n): pg.screenshot(path=f"{o}/{n}.png")
    def sent(): r=pg.evaluate("SENT.splice(0)");return r
    vis=lambda s: pg.evaluate("s=>{var e=document.querySelector(s);return !!e&&e.offsetParent!==null&&getComputedStyle(e).display!=='none'}",s)
    wait=pg.wait_for_timeout;js=pg.evaluate;PNG=js("(()=>{var c=document.createElement('canvas');c.width=c.height=48;var x=c.getContext('2d');x.fillStyle='#e33';x.arc(24,24,22,0,7);x.fill();return c.toDataURL().split(',')[1]})()")
    line=lambda k,v: js("a=>onLine(a[0],a[1])",[k,v]);fg=lambda n: dict(d(1)["x"],fg=n)
    pg.reload();data();wait(6200);data();s=sent();ok("autopause 1" in s and "viz 1" in s,"beim Verbinden",s)
    for i in range(12): line("S",[abs(round(90*math.sin(i/3+k/2))) for k in range(16)]);wait(70)
    px=js("(()=>{var c=document.getElementById('sviz'),p=c.getContext('2d').getImageData(0,0,c.width,c.height).data,n=0;for(var i=3;i<p.length;i+=4)if(p[i])n++;return n/(p.length/4)})()");ok(px>.1,"Balken tanzen",round(px,2));shot("mu-start")
    line("S",[0]*16);wait(1800);data(media=None);wait(100);ok("viz 0" in sent(),"ohne Musik keine Messung")
    data();tap("#song");data();wait(300);ok("viz 2" in sent(),"Pegel an")
    for i in range(8): line("S",[abs(round(95*math.sin(i/3+k/2))) for k in range(16)]);line("L",{KEY[0]:70,KEY[4]:35});wait(80)
    ok(js("document.querySelector('.lv b').style.width")=="70%","Pegel je Anwendung");shot("mu-tonzentrale")
    # Songtext
    tap("#sheet [data-tap=lyrics]");wait(1500);ok("lyrics" in sent(),"Songtext angefragt");T="Ein ziemlich langer Songtitel zum Testen"
    line("Y",dict(title=T,artist="Beispielband",state="ok",sync=True,lines=[dict(t=5*i,s=f"Das ist Zeile Nummer {i}" if i%6 else "") for i in range(40)]));data();wait(900);on=pg.inner_text(".ly.on");ok("14" in on,"richtige Zeile leuchtet",on);shot("mu-songtext")
    tap(".ly:nth-child(17)");ok("seek 80" in sent(),"Zeile antippen springt");data(media=dict(d(1)["media"],title="Anderes Lied"));wait(200);ok("gesucht" in pg.inner_text("#lyl"),"neues Lied, neue Suche");line("Y",dict(title="Anderes Lied",artist="Beispielband",state="none",sync=False,lines=[]));ok("keinen freien" in pg.inner_text("#lyl"),"kein Text");line("Y",dict(title="Anderes Lied",artist="Beispielband",state="ok",sync=False,lines=[dict(t=0,s=f"Zeile {i}") for i in range(60)]));shot("mu-text-ohne-zeit");tap("[data-tap=back]");sent()
    # Geräte
    DV=dict(out=[dict(k="AAAA1111",n="Lautsprecher, Realtek",on=True,v=0),dict(k="AAAA2222",n="Kopfhörer, USB",on=False,v=0)],mic=[dict(k="CCCC1111",n="Mikrofon, USB",on=True,v=64),dict(k="CCCC2222",n="Webcam",on=False,v=80)],cable=False,board=False,boardvol=80)
    data();tap("#song");tap("#sheet [data-tap=devs]");line("O",DV);wait(200);ok("64" in pg.inner_text("[data-live=micvol]"),"Mikrofon-Lautstärke");shot("mu-geraete");tap("[data-tap='outdev:AAAA2222']");ok("outdev AAAA2222" in sent(),"Kopfhörer gewählt");r=pg.locator("#pbox [data-sl=micvol]").bounding_box();drag((r["x"]+r["width"]*.6,r["y"]+r["height"]/2),(r["x"]+r["width"]*.3,r["y"]+r["height"]/2));s=sent();ok(s and s[-1]=="micvol CCCC1111 30","Mikrofon leiser",s[-2:]);tap("[data-tap='micdev:CCCC2222']");ok("micdev CCCC2222" in sent(),"Mikrofon gewählt");tap("#pbox [data-tap=closepop]")
    # Soundboard
    tap("#sheet [data-tap=board]");line("O",DV);line("G",[]);shot("mu-board-leer");ok("Noch keine" in pg.inner_text("#sbg"),"leeres Soundboard");line("G",[dict(k=f"DDDD000{i}",n=n) for i,n in enumerate(["Trommelwirbel","Hupe","Applaus","Lachen","Das war knapp","Sieg","Oh nein"])]);sent();tap(".pad:nth-child(2)");ok(sent()==["sound DDDD0001"],"Geräusch");shot("mu-board");tap("[data-tap=boardset]");tap("[data-tap=cable]");ok("cable" in sent(),"Treiber einrichten");shot("mu-board-einstellen");line("O",dict(DV,cable=True));tap("[data-tap='sbon:1']");ok("board 1" in sent(),"Freunde hören mit");tap("#pbox [data-tap=closepop]");ok("Freunde" in pg.inner_text("#sbs"),"steht oben");tap("[data-tap=back]");tap("[data-tap=back]")
    # Tastenseite
    js("_t.go(9)");data();wait(600);sent();shot("mu-tasten");tap(".dk:nth-child(1)");ok(sent()==["keys ctrl+c"],"Kopieren");tap(".dk:nth-child(6)");ok(vis("#sbg"),"Taste öffnet Soundboard");tap("[data-tap=back]");tap("#p9 [data-tap=deckset]");tap("[data-tap='set:deck.size=12']");tap("#pbox [data-tap=closepop]");ok(pg.locator(".dk").count()==12,"zwölf Tasten")
    tap(".dk:nth-child(9)");tap("[data-tap=stepadd]");shot("mu-schritt");tap("[data-tap=stepapps]");ok("apps" in sent(),"Programmliste");line("A",[dict(k="EEEE0001",n="Discord"),dict(k="EEEE0002",n="Spotify")]);shot("mu-programme");tap("[data-tap='stepapp:EEEE0001']");ok("appicon EEEE0001" in sent(),"Symbol geholt");js("p=>onIcon('EEEE0001 '+p)",PNG)
    tap("[data-tap=stepadd]");tap("[data-tap=stepapps]");tap("[data-tap='stepapp:EEEE0002']");tap("[data-tap=stepadd]");tap("[data-tap^='step:vol 30']");shot("mu-taste");tap("#pbox [data-tap=closepop]");sent();tap(".dk:nth-child(9)");ok(sent()==["run EEEE0001"],"erster Schritt sofort");wait(3200);ok(sent()==["run EEEE0002","vol 30"],"die anderen danach")
    hold(".dk:nth-child(10)");tap("[data-tap=stepadd]");tap("[data-tap=stepkeys]");shot("mu-kuerzel");tap("[data-tap='cmod:ctrl']");tap("[data-tap='cmod:shift']");tap("[data-tap='ckey:m']");tap("[data-tap^='step:keys ctrl+shift+m']");tap("[data-tap=deckname]");wait(300);tap("[data-k=clear]");[tap(f"[data-k='={c}']") for c in "discord"];tap("[data-k='= ']");tap("[data-k=shift]");[tap(f"[data-k='={c}']") for c in "stumm"];tap("[data-k=ok]");tap("#pbox [data-tap=closepop]");tap(".dk:nth-child(10)");ok(sent()==["keys ctrl+shift+m"] and "Discord stumm" in pg.inner_text(".dk:nth-child(10)"),"eigenes Kürzel mit Namen")
    data(x=fg(dict(k="FFFF0001",n="PEAK")));wait(200);shot("mu-tasten-peak");tap("[data-tap=decknew]");ok(pg.locator(".dk.leer").count()==8,"eigene Tasten für PEAK");hold(".dk:nth-child(1)");tap("[data-tap=deckdel]");ok(pg.locator(".dk.leer").count()==9,"geleert");data(x=fg(dict(k="FFFF0002",n="Chrome")));ok(pg.locator(".dk.leer").count()==2,"anderes Programm, normale Tasten");data(x=fg(dict(k="FFFF0001",n="PEAK")));ok(pg.locator(".dk.leer").count()==9,"PEAK vorne, eigene Tasten zurück")
    shot("mu-tasten-voll");js("_t.go(0)");data();wait(400);hold("#key0");tap("[data-tap='keyto:0:shot']");tap("#pbox [data-tap=closepop]");sent();tap("#key0");ok(sent()==["keys win+print"],"Bildschirmfoto auf der Startseite");js("_t.go(8)");wait(500);tap("#p8 [data-tap=musicset]");ok("lrclib" in pg.inner_text("#pbox"),"Musik einstellen");tap("[data-tap='set:autopause=0']");ok("autopause 0" in sent(),"Pause bei Videos aus")
    c=js("CFGS");pg.add_init_script("window.CFGS="+repr(c));pg.reload();data();wait(400);s=sent();ok("appicon EEEE0001" in s and "autopause 0" in s and js("_t.cfg().deck.size")==12,"nach Neustart alles da",s)
    # Das Bild wandert gegen Einbrennen: In keiner Lage darf am Rand der Hintergrund durchscheinen.
    wait(5600);js("_t.go(0)");wait(400);tap("#tiles .card:nth-child(2)");wait(500)
    for x,y in [(-1,-1),(1,1),(-1,1),(1,-1)]:
        js("a=>{var e=document.getElementById('shift');e.style.transition='none';e.style.transform='translate('+a[0]+'rem,'+a[1]+'rem)'}",[x,y])
        n=js("['sheet','pop'].map(function(i){var e=document.getElementById(i),s=e.style.display;if(i==='pop')e.style.display='flex';var r=e.getBoundingClientRect();e.style.display=s;return r.left<=0&&r.top<=0&&r.right>=innerWidth&&r.bottom>=innerHeight})");ok(n==[True,True],f"randlos bei {x},{y}",n)
    shot("mu-rand")
    ok(not errs,"keine Fehler auf der Seite",errs);print("ALLES OK" if not bad else f"{bad} Fehler");b.close()
