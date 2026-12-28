"""Handy schonen: spart das wirklich, und stimmt die Anzeige trotzdem? Aufruf: schonen.py <Ordner für Bilder>"""
import math,random,sys,time,re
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
def vis(pg,s): return pg.evaluate("s=>{var e=document.querySelector(s);return !!e&&getComputedStyle(e).display!=='none'&&e.getBoundingClientRect().width>0}",s)
INIT="window.SENT=[];window.GONE=0;window.A5={gone:()=>GONE++,send:c=>SENT.push(c),save:s=>window.CFGS=s,load:()=>window.CFGS||'%s',bright:b=>0,buzz:()=>0,alarm:t=>0,alarmOff:()=>0,speak:t=>0,loud:()=>0,warn:()=>0}"
with sync_playwright() as p:
    b=p.chromium.launch(executable_path="/usr/bin/google-chrome",args=["--no-sandbox"]);errs=[]
    def seite(datei,cfg='{\\"v\\":2,\\"look\\":{\\"name\\":\\"Alex\\"}}',vp=(640,360)):
        pg=b.new_page(viewport=dict(width=vp[0],height=vp[1]),device_scale_factor=2,has_touch=True);pg.set_default_timeout(4000);pg.on("pageerror",lambda e:errs.append(str(e)));pg.add_init_script(INIT%cfg)
        pg.goto("file:///home/user/a5/android/assets/"+datei);return pg
    def last(eco):
        pg=seite("index.html",vp=(640,360));pg.evaluate("a=>a.forEach(onData)",[d(i) for i in range(5)]);pg.evaluate("e=>onLine('Z',{lang:'de',name:'Alex',eco:e,ecot:1000+e})",eco)
        c=pg.context.new_cdp_session(pg);c.send("Performance.enable");pg.wait_for_timeout(6500);m=lambda:{x["name"]:x["value"] for x in c.send("Performance.getMetrics")["metrics"]}
        a=m();t=time.time()
        for i in range(12): pg.evaluate("a=>onData(a)",d(10+i,x=dict(idle=5,dn=42.5,up=3.1,ping=18,w=182,day=dict(on=9000,act=7800,wh=410.5,dn=3.4e9,up=2.1e8),hung=[],tabs=12,rep=None,me=dict(cpu=.42,mb=78))));pg.evaluate("v=>window.SENT.some(s=>s==='viz 1')&&onLine('S',v)",[int(random.uniform(0,90)) for _ in range(24)]);pg.wait_for_timeout(1000)
        b2=m();s=time.time()-t;pg.screenshot(path=f"{o}/schonen-{eco}.png");return pg,100*(b2["TaskDuration"]-a["TaskDuration"])/s
    p0,voll=last(0);v0=p0.evaluate("SENT.filter(s=>/^viz/.test(s)).slice(-1)[0]");p0.close();p1,sp=last(1)
    ok(sp<voll*.6,"schonen spart Arbeit im Hauptfaden",f"voll {voll:.1f} %, schonen {sp:.1f} %");ok(v0=="viz 1" and p1.evaluate("SENT.filter(s=>/^viz [12]/.test(s)).length")==0,"keine Balken vom PC verlangt",v0)
    ok(p1.evaluate("_t.cfg().eco")==1 and p1.evaluate("document.documentElement.className")=="eco","Wahl vom PC übernommen")
    ok(p1.locator("#fpsn").count()==1 and p1.evaluate("document.getElementById('fire').style.opacity") in ("0",""),"kein Feuer")
    p1.evaluate("_t.run('fxset')");p1.wait_for_timeout(300);ok("78 MB" in p1.inner_text("#meh") and "0,4 %" in p1.inner_text("#meh"),"Verbrauch vom PC steht da",p1.inner_text("#meh"));p1.screenshot(path=f"{o}/schonen-wahl.png")
    p1.evaluate("_t.run('set:eco=0')");p1.evaluate("onLine('Z',{lang:'de',name:'Alex',eco:1,ecot:1001})");ok(p1.evaluate("_t.cfg().eco")==0,"am Handy geändert bleibt geändert");p1.evaluate("onLine('Z',{lang:'de',name:'Alex',eco:1,ecot:2000})");ok(p1.evaluate("_t.cfg().eco")==1,"neue Wahl in der Einrichtung gilt")
    p1.evaluate("_t.run('demo:start')");p1.wait_for_timeout(2600);p1.screenshot(path=f"{o}/schonen-start.png");p1.wait_for_timeout(4500);ok(p1.evaluate("document.getElementById('full').style.display")=="none","Startfilm geht zu Ende")
    ok(not errs,"keine Fehler",errs);b.close()
print("ALLES OK" if not bad else f"{bad} Fehler");sys.exit(bool(bad))
