"""Version 2.5: Trinkerinnerung, Mikrofon vom A5, Reihenfolge der Tonzentrale, bewegter Hintergrund. Aufruf: wasser.py <Ordner für Bilder>"""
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
    wait=pg.wait_for_timeout;js=pg.evaluate
    def line(k,v): js("a=>onLine(a[0],a[1])",[k,v])
    def names(): return [x.split("\n")[0] for x in js("[].map.call(document.querySelectorAll('#apps .app .nm'),e=>e.innerText)")]
    wait(2200);data(fps=None);js("_t.go(0,false)");wait(300)
    # Trinkerinnerung
    js("window.DR=(function(){var o=Date.now;return 0})()");n0=js("_t.cfg().drink.n")
    js("_t.run('drinkset')");wait(300);shot("w-einstellung");tap("[data-tap=wshow]")
    for t in (900,1300,1400,1200,1500): wait(t);shot(f"w-{t}")
    ok(vis("#wc") and vis("[data-tap=wdrunk]"),"Wasser füllt den Bildschirm");wait(4000);ok(vis("#wc"),"bleibt stehen");touch("touchStart",[(120,200)]);touch("touchEnd",[]);wait(900);ok(vis("#wc"),"daneben tippen lässt es stehen")
    tap("[data-tap=wdrunk]");wait(600);shot("w-trinken");wait(1300);shot("w-prost");wait(2700);ok(not vis("#full"),"danach weg");ok(js("_t.cfg().drink.n")==n0+1,"Glas gezählt")
    js("var c=_t.cfg();c.drink.every=30;c.drink.later=15");data(fps=None);js("_t.run('wshow')");wait(700);tap("[data-tap=wlater]");wait(900);ok(not vis("#full") and js("_t.cfg().drink.n")==n0+1,"Später: weg, nicht gezählt")
    js("var D=Date.now;Date.now=function(){return D()+16*60000}");data(fps=None);wait(800);ok(vis("#wc"),"nach 15 Minuten wieder da");tap("[data-tap=wlater]");wait(800)
    # Mikrofone
    dv=dict(out=[dict(k="0A000001",n="Kopfhörer",on=True,v=0)],mic=[dict(k="0B000001",n="Mikrofon, USB",on=True,v=80),dict(k="0B000002",n="Galaxy A5",on=False,v=100)],cable=True,board=False,boardvol=80,micmax=200)
    js("_t.run('devs')");line("O",dv);wait(300);shot("w-geraete");sent();r=pg.locator("#pbox .sl").bounding_box();y=r["y"]+r["height"]/2;drag((r["x"]+r["width"]*.4,y),(r["x"]+r["width"]*.9,y));s=sent();v=[int(q.split()[-1]) for q in s if q.startswith("micvol 0B000001")];ok(v and v[-1]>150,"Mikrofon über 100 %",v[-3:]);shot("w-mikro-laut")
    tap("[data-tap='micdev:0B000002']");ok("micdev 0B000002" in sent(),"A5 ausgesucht");line("O",dict(dv,cable=False,micmax=100));wait(200);ok(js("_t.S().max")==100 if js("!!_t.S") else True,"ohne Treiber bis 100 %");shot("w-ohne-treiber");tap("#pbox [data-tap=closepop]")
    js("_t.run('voices')");line('O',dv);data(fps=None);wait(400);ok('aus' in pg.inner_text('#vself'),'Mich hören aus');tap('#vself');ok('selfhear 1' in sent() and 'an' in pg.inner_text('#vself'),'Mich hören an');shot('w-selbst');tap('[data-tap=voicetest]');ok('voicetest' in sent(),'Mikrofon testen ohne Verzerrer');js("_t.run('back')");wait(3400)
    line("U",1);wait(200);ok(vis("#mchip") and pg.inner_text("#mchip").strip()=="","rotes Mikrofon ohne Text");shot("w-chip");line("U",0);ok(not vis("#mchip"),"Anzeige weg")
    # Reihenfolge
    A=lambda *on:dict(max=200,apps=[dict(k=k,n=n,v=100,m=False,on=k in on or n=="PC-Anzeige",max=200) for k,n in zip(KEY,["Chrome","Discord","FlightGear","PC-Anzeige","Spotify","Steam"])])
    def play(sec,lv,on):
        for i in range(sec*7):
            line("L",lv);wait(125)
            if i%7==0: data(fps=None,mix=A(*on))
    data(fps=None,mix=A(KEY[4]));js("_t.run('music')");data(fps=None,mix=A(KEY[4]));wait(400);ok(names()[0]=="Spotify","was läuft, steht oben",names());ok(names()[1:]==["Chrome","Discord","FlightGear","PC-Anzeige","Steam"],"der Rest bleibt, wie er war");shot("w-reihe")
    play(2,{KEY[4]:60},[KEY[4]]);play(7,{KEY[4]:60,KEY[1]:20},[KEY[4],KEY[1]]);ok(names()[:2]==["Spotify","Discord"],"zweites Programm rückt auf",names())
    play(3,{KEY[4]:60,KEY[1]:0},[KEY[4],KEY[1]]);ok(names()[:2]==["Spotify","Discord"],"kurze Pause ändert nichts",names())
    play(14,{KEY[4]:20,KEY[1]:80},[KEY[4],KEY[1]]);ok(names()[:2]==["Discord","Spotify"],"das lautere steht oben",names());shot("w-reihe2")
    js("_t.run('back')");wait(400)
    # Hintergrund
    js("_t.cfg().look.heat=1;_t.cfg().viz=1");data(fps=None);wait(600);wait(3500);g=lambda:js("[].slice.call(document.getElementById('glow').getContext('2d').getImageData(0,0,128,72).data).filter((v,i)=>i%4===3)")
    diff=lambda a,b:sum(abs(x-y) for x,y in zip(a,b))/len(a)
    a=g();shot("w-lava1");wait(1000);b1=g();wait(9000);b2=g();shot("w-lava2");ok(max(a)>60,"Farbe da",max(a));ok(0<diff(a,b1)<6 and diff(a,b2)>diff(a,b1),"Hintergrund bewegt sich leicht",(round(diff(a,b1),2),round(diff(a,b2),2)))
    js("_t.cfg().look.move=0");wait(3000);a=g();wait(1500);ok(a==g(),"abschaltbar");js("_t.cfg().look.move=1;_t.run('fxset')");wait(300);ok("puls" not in pg.inner_text("#pbox"),"kein Pulsieren mehr");shot("w-effekte");js("_t.run('closepop')");wait(300)
    ok(not errs,"keine Fehler auf der Seite",errs);print("ALLES OK" if not bad else f"{bad} Fehler");b.close()
