"""Prüft Nachrichten, Lampen und Akkus. Aufruf: mehr.py <Ordner für Bilder>"""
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
    wait=pg.wait_for_timeout;js=pg.evaluate;line=lambda k,v: js("a=>onLine(a[0],a[1])",[k,v])
    M=lambda i,k="AAAA0001",a="Discord",t="Lena",b="Kommst du heute Abend online?\nWir spielen PEAK.": dict(id=i,k=k,a=a,t=t,b=b,at="18:24")
    bat=lambda *v: dict(d(1)["x"],bat=[dict(k=f"BBBB000{i}",n=n,v=x) for i,(n,x) in enumerate(v)])
    pg.reload();data();wait(6200);data();ok("notify 1" in sent(),"meldet sich für Nachrichten an")
    # Nachrichten
    line("N",M(1));wait(500);ok(vis("#note") and "Lena" in pg.inner_text("#note"),"Hinweis erscheint");shot("me-hinweis");ok("1 Nachricht" in pg.inner_text("#mail"),"Zähler oben")
    for i in range(2,9): line("N",M(i,t=f"Nr {i}"))
    ok(js("_t.X().q")==3,"ein Schwung gibt höchstens drei Hinweise",js("_t.X().q"));ok("8 Nachrichten" in pg.inner_text("#mail"),"alle gezählt")
    line("N",M(9,t="<img src=x onerror=alert(1)>"));tap("#note [data-tap=msgs]");ok("toasts" in sent() and not vis("#mail"),"Liste geholt, Zähler weg");wait(500);ok(js("_t.X().q")==0 and not js("_t.X().note"),"Hinweise weg")
    line("M",[M(3),M(2,"AAAA0002","Outlook","Rechnung","Ihre Rechnung ist da. "*20),M(4,t="<b>fett</b>")]);wait(300);shot("me-nachrichten");ok("<b>fett</b>" in pg.inner_text("#msl"),"Text bleibt Text");tap(".msg:nth-child(1) .ib");ok("toastclose 3" in sent() and pg.locator(".msg").count()==2,"weggeräumt")
    hold(".msg:nth-child(1) b");tap("[data-tap='msgmute:AAAA0002']");tap("#pbox [data-tap=closepop]");sent();tap("[data-tap=back]");line("N",M(10,"AAAA0002","Outlook"));wait(200);ok(not js("_t.X().note") and not vis("#mail"),"stumme App bleibt still")
    line("N",M(11));wait(200);ok(js("_t.X().note")is not None,"andere App nicht");tap("#note [data-tap=noteoff]");wait(600);tap("#mail");line("M",None);ok("nicht her" in pg.inner_text("#msl"),"kein Zugriff erklärt");line("M",[]);ok("nichts Neues" in pg.inner_text("#msl"),"leere Liste")
    tap("#sheet [data-tap=msgset]");shot("me-nachrichten-einstellen");tap("[data-tap='set:nt.on=0']");ok("notify 0" in sent(),"ausgeschaltet");tap("#pbox [data-tap='set:nt.on=1']");tap("[data-tap='set:nt.game=0']");tap("#pbox [data-tap=closepop]");tap("[data-tap=back]");data();line("N",M(12));wait(200);ok(not js("_t.X().note") and vis("#mail"),"beim Spielen nur der Zähler",[js("_t.X()"),js("_t.cfg().nt"),vis("#mail")])
    # Lampen
    L=lambda k,n,on=False,**o: dict(dict(k=k,n=n,on=on,v=None,dim=False,t=None,tmin=0,tmax=0,c=None,col=False,plug=False,gone=False),**o)
    ALL=[L("CCCC0001","Schreibtisch",True,v=80,dim=True,c="0A84FF",col=True,tmin=2000,tmax=6500),L("CCCC0002","Decke",True,v=45,dim=True,t=2700,tmin=2200,tmax=6500),L("CCCC0003","Flur"),L("CCCC0004","Ein sehr langer Lampenname im Wohnzimmer",gone=True),L("CCCC0005","Kaffeemaschine",plug=True)]
    js("_t.go(7)");wait(500);shot("me-werkzeuge");tap("#p7 [data-tap=lamps]");ok("lamps" in sent(),"Lampen geholt");line("K",dict(set=False,err="",l=[]));shot("me-lampen-neu");tap("[data-tap=lampsetup]");ok("lampsetup" in sent(),"Fenster am PC")
    line("K",dict(set=True,err="Home Assistant ist gerade nicht erreichbar.",l=[]));ok("nicht erreichbar" in pg.inner_text("#lml"),"Fehler steht da");line("K",dict(set=True,err="",l=ALL));wait(400);shot("me-lampen");ok(pg.locator(".lmp").count()==4 and "2 an" in pg.inner_text("#lms"),"vier Lampen, Steckdose versteckt")
    tap(".lmp:nth-child(3)");ok("lamp CCCC0003 1" in sent() and "3 an" in pg.inner_text("#lms"),"Flur an");wait(1000);ok("lamps" in sent(),"danach nachgefragt");tap(".lmp:nth-child(4)");ok(not [c for c in sent() if c.startswith("lamp ")],"nicht erreichbare Lampe bleibt")
    hold(".lmp:nth-child(1)");shot("me-lampe");r=pg.locator("#pbox [data-sl=lampdim]").bounding_box();drag((r["x"]+r["width"]*.8,r["y"]+r["height"]/2),(r["x"]+r["width"]*.3,r["y"]+r["height"]/2));s=[c for c in sent() if c.startswith("lampdim")];ok(s and s[-1] in("lampdim CCCC0001 30","lampdim CCCC0001 31"),"gedimmt",s[-3:]);ok("30" in pg.inner_text("[data-live=lampdim]") or "31" in pg.inner_text("[data-live=lampdim]"),"Prozent daneben",pg.inner_text("[data-live=lampdim]"))
    tap("[data-tap='lampcol:FF3B30']");tap("[data-tap='lampmode:t']");tap("[data-tap='lampct:2000']");s=sent();ok("lampcol CCCC0001 FF3B30" in s and "lampct CCCC0001 2000" in s,"Farbe und Weiß",s);tap("[data-tap='lamphide:CCCC0001']");wait(300);ok(pg.locator(".lmp").count()==3,"ausgeblendet");tap("#sheet [data-tap=lampset]");tap("[data-tap='set:lamp.plugs=1']");tap("#pbox [data-tap=closepop]");ok(pg.locator(".lmp").count()==4,"Steckdose dazu");tap("#sheet [data-tap=lampsoff]");ok("lampsoff" in sent() and "alle aus" in pg.inner_text("#lms"),"alle aus");tap("[data-tap=back]")
    # Lampe auf eine Taste legen
    js("_t.go(9)");wait(500);hold(".dk:nth-child(1)");tap("[data-tap='stepdel:0']");tap("[data-tap=stepadd]");tap("[data-tap=steplamps]");tap("[data-tap^='step:lamp CCCC0002 2']");tap("#pbox [data-tap=closepop]");sent();tap(".dk:nth-child(1)");ok(sent()==["lamp CCCC0002 2"],"Taste schaltet Lampe")
    # Akkus
    js("_t.go(0)");wait(400);data(x=bat(("WH-1000XM4",62),("MX Master",12)));wait(400);ok("12 %" in pg.inner_text("#accu") and "MX Master" in pg.inner_text("#note"),"leerster Akku oben, Warnung");shot("me-akku");tap("#note [data-tap=noteoff]");wait(500);tap("#accu");wait(300);shot("me-akkus");tap("[data-tap='set:bat.bar=0']");tap("#pbox [data-tap=closepop]");data(x=bat(("WH-1000XM4",62)));ok(not vis("#accu"),"Leiste ohne Akku");js("_t.go(8)");wait(500);shot("me-einstellungen")
    ok(not errs,"keine Fehler auf der Seite",errs);print("ALLES OK" if not bad else f"{bad} Fehler");b.close()
