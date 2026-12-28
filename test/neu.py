"""Prüft die hinteren Seiten, Effekte, Wecker, Warnungen und Hinweise. Aufruf: neu.py <Ordner für Bilder>"""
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
    pg.evaluate("a=>a.forEach(x=>{onData(x);_t.back(1)})",[d(i) for i in range(900)]);pg.evaluate("onPhone(97,33,true)");pg.wait_for_timeout(2600);pg.screenshot(path=f"{o}/begruessung.png");ok("Alex" in pg.inner_text("#full"),"Begrüßung",repr(pg.inner_text("#full")));pg.wait_for_timeout(4200);ok(pg.evaluate("_t.X().full")==None,"Begrüßung geht weg");ok("hist" in pg.evaluate("SENT.splice(0)"),"fragt nach dem Tagebuch")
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
    import datetime
    def day(k): t=datetime.date.today()-datetime.timedelta(days=k);return t.isoformat()
    H=dict(today=day(0),apps={KEY[1]:"Chrome",KEY[4]:"Discord",KEY[3]:"Spotify",KEY[0]:"FlightGear"},names={KEY[0]:"FlightGear","BBBB0001":"PEAK","BBBB0002":"Gnomium"},play=12.5,rec=dict(fps=dict(v=118.2,t="FlightGear",d=day(3)),gt=dict(v=79,t="PEAK",d=day(1)),ct=dict(v=71,t="",d=day(1)),long=dict(v=190,t="PEAK",d=day(1))),rep=None,
     days={day(k):dict(on=9000+900*k,act=7000+800*(k%5),wh=300+40*(k%6),dn=2e9+3e8*k,up=1e8,h={str(q):[60,30+q,50+q,40,55+q,60+q,58+q] for q in range(9,20)},g={KEY[0]:3600*(k%3),"BBBB0001":1800*(k%4)},p={KEY[1]:7000,KEY[4]:1500,KEY[3]:600,KEY[0]:60}) for k in range(12)})
    pg.evaluate("h=>onLine('H',h)",H);X=lambda:pg.evaluate("_t.X()");wait=pg.wait_for_timeout
    shot("neu-start");ok(pg.evaluate("document.querySelector('#pet svg')!==null"),"Haustier da")
    for n,name in [(5,"netz"),(6,"spiele"),(7,"werkzeuge")]: pg.evaluate(f"_t.go({n})");data();wait(900);data();shot("neu-"+name)
    data(fps=None,x=dict(d(1)["x"],rep=dict(id="1",k=KEY[0],n="FlightGear",mins=95,avg=88.4,low=51,gt=77,ct=66,stut=14)));wait(400);ok("Bericht" in pg.inner_text("#sheet"),"Bericht nach dem Spiel");shot("neu-bericht");tap("[data-tap=back]")
    data(fps=None,x=dict(d(1)["x"],rep=dict(id="1",k=KEY[0],n="FlightGear",mins=95,avg=88.4,low=51,gt=77,ct=66,stut=14)));wait(400);ok(not vis("#sheet"),"Bericht kommt nur einmal")
    pg.evaluate("_t.go(5)");data();wait(400);tap("#p5 [data-hold='cardset:d5']");ok(vis("#wk"),"Wochen offen");shot("neu-wochen");tap("#wk");ok(":" in pg.inner_text("#wst"),"Tag antippen",pg.inner_text("#wst"));tap("#wc-gt");tap("[data-tap='weekn:1']");wait(200);shot("neu-stunden");tap("[data-tap='weekn:31']");tap("#wc-wh");shot("neu-monat");tap("[data-tap=back]")
    # Spielzeit: nur Spiele oder alles
    pg.evaluate("_t.go(6)");data();wait(500);L=lambda s="#glist":pg.locator(s+" .n").all_inner_texts();ok(L() and "Chrome" not in L() and pg.locator("#ga0.on").count()==1,"nur Spiele wie bisher",L());shot("neu-zeit-spiele");a0=pg.inner_text("#glist")
    tap("#ga1");ok("Chrome" in L() and "FlightGear" in L() and pg.locator("#ga1.on").count()==1,"alles, auch die Spiele",L());shot("neu-zeit-alles");tap("#glist");ok(set(L("#gall"))=={"Chrome","Discord","Spotify","FlightGear","PEAK"},"ganze Liste",L("#gall"));shot("neu-zeit-liste");tap("#pbox [data-tap='gspan:30']");ok(pg.locator("#gs30.on").count()==1,"Monat");tap("#pbox [data-tap=gweeks]");ok(vis("#wk"),"Verlauf");tap("#sheet [data-tap=back]");ok(vis("#gall"),"Pfeil zurück zur Liste");tap("#pbox [data-tap='gspan:7']");tap("#pbox [data-tap=popback]")
    r=pg.evaluate("['ga1','ga0','gs7','gs30'].map(i=>{var b=document.getElementById(i).getBoundingClientRect();return[b.left,b.right]})");ok(all(r[i][1]<=r[i+1][0]+1 for i in range(3)),"Umschalter überlappen nicht",r)
    ok(pg.evaluate("JSON.parse(CFGS).gall")==1,"gemerkt");tap("#ga0");ok(pg.inner_text("#glist")==a0,"wieder nur Spiele");tap("#glist");ok(vis("#wk"),"Spielzeit öffnet wie bisher den Verlauf");tap("#sheet [data-tap=back]")
    # Werkzeuge
    pg.evaluate("_t.go(7)");data();wait(500);tap("#p7 [data-tap=timer]");tap("[data-tap='timerset:5']");due=X()["due"]-time.time()*1000;ok(295000<due<301000 and pg.evaluate("AL")==X()["due"],"Timer gestellt, Handy kennt ihn",round(due));wait(1100);shot("neu-timer");tap("[data-tap=back]");ok(vis("#tchip"),"Timer läuft oben mit")
    pg.evaluate("_t.cfg().timer=Date.now()+300;_t.ring()");wait(400);ok(X()["full"]=="ring","klingelt");shot("neu-klingelt");pg.evaluate("onAlarm()");tap("[data-tap=ringoff]");wait(900);ok(X()["full"]==None and pg.evaluate("AO")>=1 and pg.evaluate("_t.cfg().timer")==0,"Aus");pg.evaluate("onAlarm()");ok(X()["full"]==None,"klingelt nicht doppelt")
    tap("[data-tap=alarmset]");tap("[data-tap=alnew]");tap("[data-tap='al:0:h:1']");tap("[data-tap='al:0:d:1']");shot("neu-wecker");wait(2200);t=datetime.datetime.fromtimestamp(pg.evaluate("AL")/1000);ok(t.hour==8 and t.minute==0,"Wecker auf 8:00",t);tap("[data-tap='al:0:x:0']");ok(pg.evaluate("AL")==0,"Wecker gelöscht");tap("#pbox [data-tap=closepop]")
    tap("#p7 [data-tap=watch]");tap("[data-tap=swgo]");wait(1200);tap("[data-tap=swlap]");wait(500);tap("[data-tap=swlap]");shot("neu-stoppuhr");tap("[data-tap=swgo]");ok(X()["sw"]["acc"]>1500,"Stoppuhr");tap("[data-tap=swzero]");tap("[data-tap=back]")
    tap("[data-tap='luck:dice']");tap("[data-tap='dicen:3']");wait(800);shot("neu-wuerfel");tap("[data-tap=back]");tap("[data-tap='luck:coin']");wait(1000);shot("neu-muenze");tap("[data-tap=back]")
    tap("[data-tap=wheel]");tap("#wheel");wait(5200);ok(pg.inner_text("#wres") in ("FlightGear","PEAK","Gnomium"),"Glücksrad",pg.inner_text("#wres"));shot("neu-rad");tap("#sheet .head [data-tap=wheelset]");tap("[data-tap='ask:wheel']");wait(300);[tap(f"[data-k='={c}']") for c in "minecraft"];shot("neu-tippen");tap("[data-k=ok]");ok("Minecraft" in pg.evaluate("_t.cfg().wheel"),"Spiel dazugeschrieben");tap("#pbox [data-tap=closepop]");tap("[data-tap=back]")
    tap("[data-tap=speak]");ok("Grad" in pg.evaluate("SP"),"Vorlesen",pg.evaluate("SP"));tap("#p7 [data-tap=drink]");ok(pg.evaluate("_t.cfg().drink.n")==1,"Trinken gezählt");wait(3400)
    # Einstellungen
    pg.evaluate("_t.go(8)");data();wait(400);shot("neu-einstellungen")
    for k in "homeset keysset pageset lookset fxset warnset drinkset lightset soundset langset petset backset".split(): tap(f"#p8 [data-tap={k}]");ok(vis("#pbox"),k);shot("set-"+k);tap("#pbox [data-tap=closepop]")
    tap("#p8 [data-tap=lightset]");tap("[data-tap=broom]");ok(pg.evaluate("BR")==-2,"Licht im Zimmer");tap("#pbox [data-tap=closepop]")
    for t in ("mitternacht","neon","retro"):
        pg.evaluate("_t.go(8)");wait(500);tap("#p8 [data-tap=lookset]");tap(f"[data-tap='theme:{t}']");tap("[data-tap='set:look.heat=0']");tap("#pbox [data-tap=closepop]");pg.evaluate("_t.go(0)");data();wait(1300);shot("design-"+t)
    pg.evaluate("sent=>0",sent());pg.evaluate("_t.go(8)");wait(500);tap("#p8 [data-tap=backset]");tap("[data-tap=backup]");q=[c for c in sent() if c.startswith("backup")][0].split(" ")[1];import json;b64=json.loads(base64.b64decode(q));ok(b64["look"]["theme"]=="retro","Sicherung vollständig",len(q));tap("#pbox [data-tap=closepop]");b64["look"]["theme"]="schwarz";b64["look"]["heat"]=1;pg.evaluate("v=>onLine('R',v)",b64);ok(pg.evaluate("_t.cfg().look.theme")=="schwarz","Wiederhergestellt")
    # Hitze, Feuer, Warnung, Hänger
    pg.evaluate("_t.go(0)");hot=dict(name="G",load=99,temp=84,hot=95,clock=1800,power=74,vu=3.6,vt=4)
    for _ in range(14): data(gpu=hot);wait(130)
    ok("84" in pg.inner_text("#note") and pg.evaluate("WN")>=1,"Hitzewarnung mit Vibration",pg.inner_text("#note"));shot("neu-heiss");ok(pg.evaluate("getComputedStyle(document.getElementById('fire')).opacity")>"0.3","Feuer brennt");ok("Grafikkarte bremst" in pg.inner_text("#brake"),"was bremst",pg.inner_text("#brake"));tap("#note [data-tap=noteoff]");wait(700);shot("neu-feuer")
    s0=shown();s0["s"]=[0,0,1,0,0,0,1,0,0,0];data(shown=s0);wait(3200);shot("neu-ruckler")
    for _ in range(7): data(x=dict(d(1)["x"],hung=[dict(k="BBBB0009",n="Hängendes Spiel")]));wait(60)
    wait(400);ok("reagiert nicht" in pg.inner_text("#note"),"Hänger gemeldet");sent();tap("#note [data-tap^='end:']");ok("kill BBBB0009" in sent(),"beenden");wait(600)
    data(fps=None,x=dict(d(1)["x"],tabs=44));wait(500);ok(vis("#note") and len(pg.inner_text("#note"))>10,"frecher Spruch",pg.inner_text("#note"));tap("#note [data-tap=noteoff]");wait(500)
    pg.evaluate("_t.go(4)");data();wait(700);tap("#ptop .row:nth-child(2)");ok("Sofort beenden" in pg.inner_text("#pbox"),"Programm antippen");shot("neu-programm");tap("#pbox [data-tap=closepop]");pg.evaluate("_t.go(0)");wait(500);tap("#pet");shot("neu-haustier");tap("#pbox [data-tap=closepop]")
    # Ruhebild, Albumfarben, Abschied
    im=pg.evaluate("(()=>{var c=document.createElement('canvas');c.width=c.height=64;var x=c.getContext('2d');x.fillStyle='#c0207a';x.fillRect(0,0,32,64);x.fillStyle='#2060d0';x.fillRect(32,0,32,64);return c.toDataURL('image/jpeg').split(',')[1]})()");pg.evaluate("b=>onArt(b)",im);data();wait(1900);shot("neu-albumfarben")
    pg.evaluate("_t.touch(700000)");idle=dict(d(1)["x"],idle=700);data(fps=None,x=idle);wait(900);ok(X()["full"]=="saver","Ruhebild");shot("neu-ruhebild");sent();tap("#sck");wait(500);ok(X()["full"]==None and not vis("#pbox") and not vis("#sheet"),"Tippen weckt nur auf")
    pg.evaluate("onLine('B',{})");wait(2500);shot("neu-abschied");pg.evaluate("onOffline()");wait(3000);ok(X()["full"]==None and pg.evaluate("document.getElementById('off').style.display")=="block","danach schwarz")
    ok(not errs,"keine Fehler auf der Seite",errs);print("ALLES OK" if not bad else f"{bad} Fehler");b.close()
