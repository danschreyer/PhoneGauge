"""Bedient die Handy-Seite in Chrome: alle Ansichten, Tippen, Halten, Schieben, Zoomen. Aufruf: shot.py <Ordner für Bilder>"""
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
    pg.add_init_script("window.SENT=[];window.A5={send:c=>SENT.push(c),save:s=>window.CFGS=s,load:()=>window.CFGS||'{\"v\":2,\"look\":{\"name\":\"Alex\"},\"hide\":{\"p9\":1},\"viz\":0}',bright:b=>window.BR=b,buzz:()=>window.BZ=(window.BZ||0)+1,alarm:t=>window.AL=+t,alarmOff:()=>window.AO=(window.AO||0)+1,speak:t=>window.SP=t,loud:()=>0,warn:()=>window.WN=(window.WN||0)+1}")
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
    # Ruhige Zahl: wie oft wechselt sie?
    pg.evaluate("window.CH=[];setInterval(()=>{var v=_t.live().calm;if(!CH.length||CH[CH.length-1][1]!==v)CH.push([performance.now(),v])},30)")
    for i in range(7): data();pg.wait_for_timeout(1000)
    ch=pg.evaluate("CH");gaps=[y[0]-x[0] for x,y in zip(ch[1:],ch[2:])];ok(gaps and min(gaps)>1900,"FPS-Zahl wechselt höchstens alle 2 s",[round(x[1]) for x in ch if x[1]]);shot("start")
    # Wischen
    for n,name in [(1,"verlauf"),(2,"cpu"),(3,"gpu"),(4,"system")]:
        drag((500,120),(200,124));data();pg.wait_for_timeout(900);shot(name)
        ok(pg.evaluate("n=>document.querySelectorAll('#dots i')[n].className",n)=="on","Seite "+name)
    # Nach jeder großen Ansicht darf jede Zeile nur einmal dastehen.
    for _ in range(2):
        tap("#pdisk .row");data();tap("[data-tap=back]")
        x=d(900);x["top"]=x["top"][::-1];pg.evaluate("a=>onData(a)",x);pg.wait_for_timeout(1100)
    rows=pg.evaluate("[].map.call(document.querySelectorAll('#ptop .row'),e=>[Math.round(e.getBoundingClientRect().top),e.querySelector('.n').textContent])")
    ok(len(rows)==6 and len({r[0] for r in rows})==6 and len({r[1] for r in rows})==6,"Verbraucher überlappen nicht",rows);shot("verbraucher")
    tap("#pfans .row");ok(vis("#zc") and vis("#chips"),"Lüfter antippen öffnet Verlauf");data();shot("luefter")
    hold("#chips .chip:nth-child(2)");ok(vis("#pbox"),"Lüfter halten");tap("[data-tap='fanto:b1:Gehäuselüfter hinten']");ok("hinten" in pg.inner_text("#chips"),"Lüfter umbenannt");tap("#pbox [data-tap=closepop]");tap("[data-tap=back]")
    pg.evaluate("_t.go(0)");data();pg.wait_for_timeout(500)
    # Kacheln
    for s,n in [("#tiles .tile:nth-child(1)","gross-fps"),("#t1","gross-cpu"),("#t2","gross-gpu"),("#t3","gross-ram")]:
        tap(s);data();pg.wait_for_timeout(800);ok(vis("#zc"),n);shot(n);
        if n!="gross-cpu": tap("[data-tap=back]")
        else:
            tap("#cp-ct");ok(pg.evaluate("_t.V().id")=="ct","Temperatur gewählt");tap("#r600")
            r=pg.locator("#zc").bounding_box();x,y=r["x"]+r["width"]/2,r["y"]+r["height"]/2
            s0=pg.evaluate("_t.V().span");touch("touchStart",[(x-30,y)]);touch("touchStart",[(x-30,y),(x+30,y)])
            for i in range(10): touch("touchMove",[(x-30-8*i,y),(x+30+8*i,y)]);pg.wait_for_timeout(16)
            touch("touchEnd",[]);s1=pg.evaluate("_t.V().span");ok(s1<s0*.6,"Zoomen mit zwei Fingern",(s0,round(s1)))
            drag((x,y),(x+90,y));bk=pg.evaluate("_t.V().back");ok(bk>5,"Verschieben",round(bk));touch("touchStart",[(x,y)]);touch("touchEnd",[]);pg.wait_for_timeout(500);ok(pg.evaluate("_t.V().cur")!=None,"Wert unter dem Finger");shot("zoom");tap("[data-tap=back]")
    ok(not vis("#zc"),"Zurück schließt");sent()
    # Tasten und Musik
    for s in range(6): tap(f"#key{s}")
    ok(sent()==["prev","play","next","mute","step -2","step 2"],"Tasten senden");hold("#key5");shot("taste-halten");tap("[data-tap='set:step=5']");tap("#pbox [data-tap=closepop]");tap("#key5");ok(sent()==["step 5"],"Schrittweite 5")
    pg.wait_for_timeout(1300);tap("#song");data();ok(vis("#apps"),"Tonzentrale offen");shot("tonzentrale")
    def sl(i,v): r=pg.locator(i).bounding_box();return r["x"]+r["width"]*v,r["y"]+r["height"]/2
    a=f"#apps [data-sl='app:{KEY[0]}']";drag(sl(a,.4),sl(a,.9));x=sent();ok(x and x[-1]==f"app {KEY[0]} 180","Regler auf 180 %",x);ok("180" in pg.inner_text(f"[id='pc-app:{KEY[0]}']"),"Prozent stimmt")
    data();ok("180" in pg.inner_text(f"[id='pc-app:{KEY[0]}']"),"alter Wert vom PC reißt den Regler nicht zurück");drag(sl(a,.9),sl(a,.51));ok(sent()[-1]==f"app {KEY[0]} 100","rastet bei 100 ein");drag(sl(a,.5),sl(a,0));ok(sent()[-1]==f"app {KEY[0]} 0","ganz aus")
    tap(f"#ar-{KEY[0]} .mu");ok(sent()==[f"appmute {KEY[0]}"],"Programm stumm");y0=pg.evaluate("document.getElementById('apps').scrollTop");drag(mid(f"#ar-{KEY[1]} .nm"),(mid(f"#ar-{KEY[1]} .nm")[0],60),20);ok(pg.evaluate("document.getElementById('apps').scrollTop")>y0 and not sent(),"Liste scrollt, nichts verstellt")
    pg.evaluate("document.getElementById('apps').scrollTop=0");hold(f"#ar-{KEY[4]} .nm");ok("Discord" in pg.inner_text("#pbox"),"Programm halten");shot("programm-halten");w=pg.locator("#pbox .sl u b").first.bounding_box()["width"];ok(w>50,"Regler im Fenster steht richtig",w);tap(f"[data-tap='appto:{KEY[4]}:200']");ok(sent()[-1]==f"app {KEY[4]} 200","direkt auf 200 %");tap("#pbox [data-tap=closepop]")
    drag(sl("#sheet [data-sl=vol]",.38),sl("#sheet [data-sl=vol]",.6));ok(sent()[-1]=="vol 60","Gesamt");drag(sl("[data-sl=seek]",.3),sl("[data-sl=seek]",.5));ok(sent()[-1]=="seek 107","Stelle im Lied");tap("[data-tap=back]")
    # Einstellungen
    hold("#t1");shot("kachel-halten");tap("[data-tap='set:tile.cpu.style=line']");tap("[data-tap='set:tile.cpu.c=#e8833a']");tap("#pbox [data-tap=closepop]");data();hold("#t2");tap("[data-tap='tileto:2:fans']");tap("#pbox [data-tap=closepop]");data();pg.wait_for_timeout(1000);shot("umgebaut");ok(vis("#tfans") and vis("#tc1"),"Kacheln umgebaut")
    hold("#key0");tap("[data-tap='keyto:0:mixer']");tap("#pbox [data-tap=closepop]");tap("#key0");ok(vis("#apps"),"Taste neu belegt");tap("[data-tap=back]")
    pg.evaluate("_t.go(7)");data();pg.wait_for_timeout(400);drag((500,120),(200,124));data();pg.wait_for_timeout(500);ok(vis("#p7 .btn") and not vis("#p8") and vis("#gear .gz"),"Wischen führt nie in die Einstellungen")
    box=pg.locator("#gear").bounding_box();tap("#gear");data();pg.wait_for_timeout(400);shot("einstellungen");ok(vis("#p8") and vis("#gear .hs") is not None and pg.locator("#gear").bounding_box()==box and not vis("#dots"),"Haus an der Stelle vom Zahnrad")
    drag((200,120),(500,124));drag((500,120),(200,124));data();ok(vis("#p8"),"Wischen bleibt in den Einstellungen");tap("#gear");data();pg.wait_for_timeout(400);ok(not vis("#p8") and vis("#dots") and pg.evaluate("document.querySelector('#dots i').className")=="on","Haus führt zur ersten Seite");shot("nach-haus");tap("#gear");data();pg.wait_for_timeout(300)
    ok(pg.locator("#p8 .btn").count()==21,"alle Einstellungen da");tap("[data-tap=pageset]");tap("[data-tap='toggle:p1']");tap("#pbox [data-tap=closepop]");ok(vis("#p8") and pg.locator("#dots i").count()==7,"Seite ausgeblendet, Einstellungen bleiben offen")
    pg.evaluate("_t.go(2)");data();pg.wait_for_timeout(500);hold("#p2 .card");tap("[data-tap='hide:c0']");ok(pg.locator("#p2 .r0 .card").count()==3,"Feld ausgeblendet")
    cfg=pg.evaluate("CFGS");pg.evaluate("_t.go(0)")
    # Sonderfälle
    data(shown=None,fps=None,mute=True,mic=False,media=None,mix=None,cpu=dict(load=0,temp=97),gpu=None);pg.evaluate("onPhone(12,45,false)");pg.wait_for_timeout(1200);shot("warnung")
    pg.evaluate("a=>onData(a)",dict(clock="1",date="x",up=5))
    for n in range(9): pg.evaluate(f"_t.go({n})")
    pg.evaluate("_t.go(0)")
    for m,c in [(0,True),(1,True),(0,False),(1,False),(1,None)]: data(mute=bool(m),mic=c);print("     ",m,c,pg.inner_text("#key3"),pg.get_attribute("#key3","class"))
    pg.evaluate("onOffline()");pg.wait_for_timeout(6600);ok(vis("#off") or pg.evaluate("document.getElementById('off').style.display")=="block","ohne PC schwarz");data()
    pg.add_init_script("window.CFGS="+repr(cfg).replace("'{","'{"));pg.reload();data();pg.wait_for_timeout(3500);ok(pg.evaluate("_t.cfg().tile.cpu.style")=="line" and pg.evaluate("_t.cfg().keys[0]")=="mixer","Einstellungen überleben Neustart")
    ok(not errs,"keine Fehler auf der Seite",errs);print("ALLES OK" if not bad else f"{bad} Fehler");b.close()
