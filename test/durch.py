"""Prüft ob durch eine Ansicht etwas von der Seite dahinter scheint. Aufruf: durch.py <Ordner für Bilder>"""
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
    b=p.chromium.launch(executable_path=sys.argv[2] if len(sys.argv)>2 else "/usr/bin/google-chrome",args=["--no-sandbox"]);pg=b.new_page(viewport=dict(width=640,height=360),device_scale_factor=3,has_touch=True);pg.set_default_timeout(4000)
    errs=[];pg.on("pageerror",lambda e:errs.append(str(e)))
    pg.add_init_script("window.SENT=[];window.A5={send:c=>SENT.push(c),save:s=>window.CFGS=s,load:()=>window.CFGS||'{\"v\":2,\"look\":{\"name\":\"Alex\"},\"hide\":{}}',bright:b=>window.BR=b,buzz:()=>window.BZ=(window.BZ||0)+1,alarm:t=>window.AL=+t,alarmOff:()=>window.AO=(window.AO||0)+1,speak:t=>window.SP=t,loud:()=>0,warn:()=>window.WN=(window.WN||0)+1}")
    pg.add_init_script("(()=>{var r=window.requestAnimationFrame.bind(window),q=[];window.requestAnimationFrame=f=>window.STARR?(q.push(f),0):r(f);window.weiter=()=>{window.STARR=0;q.splice(0).forEach(f=>r(f))}})()")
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
    import io;from PIL import Image,ImageChops
    wait=pg.wait_for_timeout;js=pg.evaluate;line=lambda k,v: js("a=>onLine(a[0],a[1])",[k,v]);snap=lambda: Image.open(io.BytesIO(pg.screenshot())).convert("RGB")
    pg.reload();data();wait(6200);data();print(js("navigator.userAgent"))
    js("""()=>{var s=document.createElement('style');s.textContent='*{animation:none!important;transition:none!important}';document.head.appendChild(s);window.GRELL=document.createElement('style');document.head.appendChild(GRELL)}""")
    def grell(sel): js("s=>{GRELL.textContent=s?s.split(',').map(x=>x+'{background:#f0f!important;color:#f0f!important;fill:#f0f!important;stroke:#f0f!important;opacity:1!important}').join(''):''}",sel);wait(60)
    js("_t.cfg().look.move=0");wait(4000) # Der Hintergrund bewegt sich sonst zwischen zwei Aufnahmen
    HOME="#track *,#track,#bar,#bar *,#dots i,#glow,#fire,#view"
    def dicht(name,sel):
        js("window.STARR=1");wait(40);box=None
        # Uhr und Liedzeit laufen weiter. Erst ein Unterschied, der jedes Mal kommt, ist echt.
        for _ in range(5):
            a=snap();grell(sel);b=snap();grell("");box=ImageChops.difference(a,b).getbbox()
            if not box: break
        js("weiter()")
        if box: b.save(f"{o}/durch-{re.sub('[^a-z0-9]','-',name.lower())}.png")
        ok(not box,"dicht: "+name,box)
    def shift(x,y): js("a=>{document.getElementById('shift').style.transform='translate('+a[0]+'rem,'+a[1]+'rem)'}",[x,y])
    import re
    a=snap();grell(HOME);ok(ImageChops.difference(a,snap()).getbbox(),"die Prüfung erkennt die Startseite");grell("")
    # Einstellungen über jeder Seite
    for p in [0,9,1,2,3,4,5,6,7]:
        js("p=>_t.go(p,false)",p);data();wait(120);js("_t.run('settings')");data();wait(150);dicht(f"Einstellungen über Seite {p}","#track *,#track");js("_t.run('tohome')")
    # Alle großen Ansichten, dazu die vier äußersten Lagen gegen Einbrennen
    V=["music","voices","lyrics","board","timer","watch","weeks:act","wheel","luck:dice","luck:coin","msgs","lamps","met:fps","met:cl","met:ct","met:gl","met:gt","met:ru","grp:cpu","grp:disk","grp:fans","grp:fps","grp:gpu","grp:net","grp:phone","grp:pow","grp:ram","grp:sys"]
    for v in V:
        js("_t.go(0,false)");data();wait(60);js("v=>_t.run(v)",v)
        if v=="lamps": line("K",dict(set=True,err="",l=[dict(k="CCCC0001",n="Decke",on=True,v=50,dim=True,t=None,tmin=0,tmax=0,c=None,col=False,plug=False,gone=False)]))
        if v=="msgs": line("M",[])
        data();wait(150);ok(vis("#sheet"),"offen: "+v)
        for x,y in ([(0,0),(.9,0),(-.9,0),(.5,-.7),(-.5,.7)] if v in("music","met:cl","lamps") else [(.9,.4)]): shift(x,y);dicht(f"{v} {x} {y}",HOME)
        shift(0,0);js("_t.run('back')");wait(30)
    # Kleine Fenster: dahinter darf nichts heller als abgedunkelt sein
    for v in ["volset","petset","devs","accus","lampset","deckset"]:
        js("v=>_t.run(v)",v);wait(120);grell(HOME);r=pg.locator("#pbox").bounding_box();im=snap();im.paste((0,0,0),[int(3*r["x"])-3,int(3*r["y"])-3,int(3*(r["x"]+r["width"]))+3,int(3*(r["y"]+r["height"]))+3]);m=max(x[1] for x in im.getextrema());grell("");ok(m<=80,"abgedunkelt hinter "+v,m);js("_t.run('closepop')");wait(260)
    js("_t.ring()");wait(200);dicht("Wecker",HOME);js("_t.run('ringoff')")
    ok(not errs,"keine Fehler auf der Seite",errs);print("ALLES OK" if not bad else f"{bad} Fehler");b.close()
