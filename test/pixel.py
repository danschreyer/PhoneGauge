"""Haustier und Stimmverzerrer. Bedient die Handy-Seite in Chrome: alle Ansichten, Tippen, Halten, Schieben, Zoomen. Aufruf: shot.py <Ordner für Bilder>"""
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
    wait=pg.wait_for_timeout
    X=dict(idle=5,dn=1,up=1,ping=18,w=100,day=dict(on=9000,act=7800,wh=410.5,dn=3.4e9,up=2.1e8),hung=[],tabs=12,rep=None,voice=0,heard=False)
    M=dict(title="Lied",artist="Band",playing=True,album="Album",pos=5,dur=200,seek=True)
    cool=dict(cpu=dict(name="CPU",load=20,temp=45,clock=4000,power=30,cores=[20]*6),gpu=dict(name="GPU",load=10,temp=40,hot=50,clock=300,power=12,vu=1,vt=4))
    def x(**k): return dict(X,**k)
    def n(): return int((time.time()-T0)*4)+200
    def go(**k):
        k.setdefault("hz",60)
        b=dict(fps=None,media=dict(M,playing=False),shown=dict(n=n(),v=[0]*10,g=False),x=X,**cool);b.update(k);data(**b)
    px=lambda: pg.evaluate("_t.petX()")
    wait(2500);go();ok(px()["state"]=="","nichts los",px())
    S=[("music",dict(media=M)),("play",dict(fps=dict(v=100,avg=99,low=70,stut=0,game="Spiel"))),("hot",dict(gpu=dict(cool["gpu"],temp=80))),("voice",dict(x=x(voice=2,heard=True))),("sleep",dict(x=x(idle=600))),("lift",dict(cpu=dict(cool["cpu"],load=92))),
       ("load",dict(x=x(dn=120))),("chat",dict(x=x(fg=dict(k="AAAA0005",n="Discord")))),("work",dict(x=x(fg=dict(k="AAAA0009",n="Microsoft Word")))),("web",dict(x=x(fg=dict(k="AAAA0002",n="Google Chrome"))))]
    crops=[]
    from PIL import Image
    def crop(w=None):
        im=Image.open(io.BytesIO(pg.screenshot())).convert("RGB");r=pg.locator(w or "#pet").bounding_box();q=[int(v*2) for v in (r["x"]-22,max(0,r["y"]-12),r["x"]+r["width"]+22,r["y"]+r["height"]+10)];return im.crop(q)
    for s,k in S: go(**k);wait(300);go(**k);wait(250);ok(px()["state"]==s,"Zustand "+s,px());crops.append(crop())
    for _ in range(12): go(x=x(fg=dict(k="AAAA0002",n="Google Chrome")),shown=dict(n=n(),v=[30]*10,g=False));wait(20)
    ok(px()["state"]=="film","Video im Browser",px());wait(250);crops.append(crop())
    for _ in range(14): go()
    # groß, jeder Zustand
    big=[]
    for s,k in S+[("",{})]:
        go(**k);pg.evaluate("_t.run('pet')");wait(350);big.append(crop("#petbig"));pg.evaluate("_t.run('closepop')");wait(250)
    W=max(c.width for c in big);H=max(c.height for c in big);o1=Image.new("RGB",(W*4,H*3))
    for i,c in enumerate(big): o1.paste(c,(i%4*W,i//4*H))
    o1.save(f"{o}/px-gross.png");o2=Image.new("RGB",(6*260,2*130))
    for i,c in enumerate(crops): o2.paste(c.resize((260,130)),(i%6*260,i//6*130))
    o2.save(f"{o}/px-klein.png")
    # Sprechblase: jeder Satz passt, nichts überlappt
    go();worst=[]
    for t in pg.evaluate("[].concat.apply([],Object.keys(_t.SAY).map(function(k){return _t.SAY[k]})).concat(_t.EGG.map(function(g){return g[2]})).concat(['Schon 12 Std 45 Min am PC heute. Streck dich mal!','Alex! Schau mal her. War nur Spaß.'])"):
        ok2=pg.evaluate("t=>_t.tell(t)",t);r=pg.evaluate("(function(){var s=document.getElementById('say'),a=s.getBoundingClientRect(),d=document.getElementById('clock').getBoundingClientRect(),p=document.getElementById('pet').getBoundingClientRect(),h=s.offsetHeight,u=innerWidth/100;return [a.left-d.right,h/u,s.scrollWidth-s.clientWidth]})()")
        if not ok2 or r[0]<-1 or r[1]>5.2 or r[2]>8: worst.append((t,r))
    ok(not worst,"alle Sätze passen in die Leiste",worst[:4])
    pg.evaluate("_t.tell('Mit der Stimme rufst du bitte nicht die Oma an.')");wait(400);shot("px-blase");tap("#say");wait(300);ok(px()["say"]=="","Blase antippen macht sie zu")
    data(x=x(voice=5,heard=True),media=dict(M,playing=False));pg.evaluate("onLine('N',{id:9,k:'AAAA0005',a:'Discord',t:'Hallo',b:'',at:'18:20'})");wait(300);pg.evaluate("_t.run('noteoff')");wait(600);pg.evaluate("_t.tell('Ich halt dir den Rücken frei.')");wait(400);shot("px-voll")
    data(x=x(voice=5,heard=True,bat=[dict(k="AAAA0001",n="Maus",v=55)]),media=dict(M,playing=False));pg.evaluate("_t.run('timer')");wait(200);pg.evaluate("_t.run('back')");wait(400);shot("px-eng");rr=pg.evaluate("[].map.call(document.querySelectorAll('#bar>div'),function(e){var r=e.getBoundingClientRect();return [e.id,Math.round(r.left),Math.round(r.right)]}).filter(function(r){return r[2]>r[1]})");ok(all(a[2]<=b2[1]+2 for a,b2 in zip(rr,rr[1:])) and rr[-1][2]<=641 and any(q[0]=="pet" and q[2]-q[1]>25 for q in rr),"volle Leiste überlappt nicht",rr)
    # von selbst: Spruch und Einlage
    go();pg.evaluate("_t.petSoon()");go();wait(200);ok(px()["act"] or px()["say"],"macht von selbst etwas",[px(),pg.evaluate("[(_t.X().note||{}).t,_t.X().full,_t.X().q,document.getElementById('sheet').className]")])
    for a in "jump spin look hide sneeze walk dizzy rain ufo twin".split(): pg.evaluate("a=>_t.petDo(a)",a);wait(1500 if a in("walk","ufo","twin","hide") else 500);crops=[crop()];crops[0].save(f"{o}/px-a-{a}.png")
    wait(5000)
    pg.evaluate("_t.petDo('walk')");wait(3200);shot("px-walk");wait(4200)
    pg.evaluate("_t.eggs()");go(media=dict(M,title="Never Gonna Give You Up"));wait(200);ok("Erwischt" in px()["say"],"Easteregg",px());pg.evaluate("_t.run('petshut')");go(media=dict(M,title="Never Gonna Give You Up"));ok(px()["say"]=="","nur einmal am Tag")
    # Takt
    go(media=M);wait(1300)
    for i in range(12): pg.evaluate("v=>onLine('S',v)",[90 if i%4==0 else 15]*16);wait(90)
    ok("beat" in pg.evaluate("document.getElementById('pet').className"),"wippt im Takt",pg.evaluate("document.getElementById('pet').className"))
    # Füttern, Kitzeln, Streicheln
    go();tap("#pet");ok(vis("#petbig"),"Haustier öffnen");shot("px-fenster");tap("[data-tap='feed:0']");ok("Keks" in pg.inner_text("#petline") or "rümel" in pg.inner_text("#petline"),"Keks",pg.inner_text("#petline"));shot("px-keks")
    for i in range(6): tap("[data-tap='feed:1']")
    ok(px()["fat"] and "platze" in pg.inner_text("#petline"),"satt",pg.inner_text("#petline"))
    r=pg.locator("#petbig").bounding_box();touch("touchStart",[(r["x"]+20,r["y"]+50)])
    for i in range(20): touch("touchMove",[(r["x"]+20+(i%5)*18,r["y"]+50)]);wait(90)
    shot("px-streicheln");touch("touchEnd",[]);ok(pg.evaluate("_t.cfg().pet.love")>=5,"Streicheln zählt",pg.evaluate("_t.cfg().pet.love"))
    for i in range(7): touch("touchStart",[mid("#petbig")]);touch("touchEnd",[]);wait(150)
    ok("schwindelig" in pg.inner_text("#petline"),"siebenmal tippen",pg.inner_text("#petline"));pg.evaluate("_t.run('closepop')");wait(300)
    hold("#pet");ok("Sprechblase" in pg.inner_text("#pbox"),"Einstellungen");shot("px-set");pg.evaluate("_t.run('set:pet.talk=0')");pg.evaluate("_t.run('closepop')");wait(300);pg.evaluate("_t.petSoon()");go();ok(px()["say"]=="","Nie heißt nie")
    # Stimmverzerrer
    sent();pg.evaluate("_t.run('voices')");DVV=dict(out=[],mic=[],cable=False,board=False,boardvol=80);pg.evaluate("v=>onLine('O',v)",DVV);wait(400);ok("VB-CABLE" in pg.inner_text("#vog"),"ohne Treiber");shot("vo-treiber")
    DVV["cable"]=True;pg.evaluate("v=>onLine('O',v)",DVV);go();wait(200);ok(pg.locator("#vog .dk").count()==12,"zwölf Kacheln");shot("vo-aus");sent()
    tap("[data-tap='voice:2']");ok("voice 2" in sent(),"Monster an");go(x=x(voice=2,heard=False));wait(100);ok("hört kein" in pg.inner_text("#vos"),"niemand hört zu",pg.inner_text("#vos"));go(x=x(voice=2,heard=True));ok("Monster ist an" in pg.inner_text("#vos") and vis("#vchip"),"Anzeige an");shot("vo-an")
    tap("[data-tap=voicetest]");ok("voicetest" in sent(),"Probehören");tap("[data-tap='voice:2']");ok("voice 0" in sent(),"noch einmal: aus");wait(3200);go();ok(not vis("#vchip"),"Anzeige weg");pg.evaluate("_t.run('back')");wait(400)
    pg.evaluate("_t.cfg().keys[2]='vflip';_t.run('closepop')");pg.evaluate("_t.run('keyto:2:vflip')");wait(200);sent();tap("#key2");ok("voice 2" in sent(),"Taste schaltet die letzte Stimme");go(x=x(voice=2,heard=True));wait(300);shot("vo-taste");ok("Monster" in pg.inner_text("#key2"),"Taste zeigt Stimme")
    pg.evaluate("_t.run('deckedit:0');_t.run('stepadd');_t.run('stepvoice')");wait(300);shot("vo-schritt");ok("Echte Stimme" in pg.inner_text("#pbox"),"Tastenseite kennt Stimmen");pg.evaluate("_t.run('closepop')")
    ok(not errs,"keine Fehler",errs)
print("ALLES OK" if not bad else f"{bad} FEHLER")
