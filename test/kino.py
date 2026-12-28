"""Version 3.0: Film beim Start und beim Abschied, Sprache. Aufruf: kino.py <Ordner für Bilder>"""
import math,random,sys,time,re
from playwright.sync_api import sync_playwright
o=sys.argv[1];TEIL=sys.argv[2] if len(sys.argv)>2 else '';T0=time.time();random.seed(1)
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
INIT="window.SENT=[];window.GONE=0;window.A5={gone:()=>GONE++,send:c=>SENT.push(c),save:s=>window.CFGS=s,load:()=>window.CFGS||'%s',bright:b=>0,buzz:()=>0,alarm:t=>0,alarmOff:()=>0,speak:t=>0,loud:()=>0,warn:()=>0}"
with sync_playwright() as p:
    b=p.chromium.launch(executable_path="/usr/bin/google-chrome",args=["--no-sandbox"]);errs=[]
    def seite(datei,cfg='{\\"v\\":2,\\"look\\":{\\"name\\":\\"Alex\\"}}',vp=(640,360)):
        pg=b.new_page(viewport=dict(width=vp[0],height=vp[1]),device_scale_factor=2,has_touch=True);pg.on("pageerror",lambda e:errs.append(str(e)));pg.add_init_script(INIT%cfg)
        # Die Uhr der Animation lässt sich anhalten, damit jedes Bild zur selben Zeit entsteht.
        pg.add_init_script("window.STEP=null;var R=window.requestAnimationFrame.bind(window),F=0;window.requestAnimationFrame=function(f){return R(function(n){f(window.STEP===null?n:(F+=window.STEP))})}")
        pg.goto("file:///home/user/a5/android/assets/"+datei);return pg
    if TEIL in ('','film'):
        pg=seite("index.html");X=lambda:pg.evaluate("_t.X().full");off=lambda:pg.evaluate("document.getElementById('off').style.display")
        data=lambda:pg.evaluate("a=>onData(a)",d(900))
        data();t=time.time()
        for w in [350,800,1500,2600,3750,4100,4500,4850]:
            pg.wait_for_timeout(max(0,w-(time.time()-t)*1000));pg.screenshot(path=f"{o}/kino-start-{w}.png")
        ok(X()=="start","Start läuft");pg.wait_for_timeout(900);ok(X() is None and off()=="none","Start endet von selbst")
        pg.evaluate("onOffline()");pg.wait_for_timeout(600);ok(X() is None and off()=="none","kurzer Aussetzer: noch nichts zu sehen");data();pg.wait_for_timeout(1500);ok(X() is None and off()=="none" and pg.evaluate("GONE")==0,"kurzer Aussetzer: geht einfach weiter")
        pg.evaluate("onOffline()");pg.wait_for_timeout(1300);t=time.time()
        for w in [300,700,1100,2300,3300,3900,4200]:
            pg.wait_for_timeout(max(0,w-(time.time()-t)*1000));pg.screenshot(path=f"{o}/kino-ende-{w}.png")
        ok(X()=="bye" and pg.evaluate("GONE")==0,"Abschied läuft ohne PC");pg.wait_for_timeout(1300);ok(X() is None and off()=="block" and pg.evaluate("GONE")==1,"danach schwarz, Handy darf schlafen")
        data();pg.wait_for_timeout(300);ok(X() is None and off()=="none","nach kurzer Zeit wieder da ohne Film")
        pg.evaluate("onLine('B',{})");pg.wait_for_timeout(900);pg.evaluate("onOffline()");pg.wait_for_timeout(1500);ok(X()=="bye","Meldung vom PC, dann Abriss: ein Film");data();pg.wait_for_timeout(100);ok(X() is None,"PC wieder da: Film bricht ab")
        pg.evaluate("_t.cfg().look.bye=0;onOffline()");pg.wait_for_timeout(1500);ok(off()=="block" and pg.evaluate("GONE")==2,"ausgeschaltet: gleich schwarz")
        pg.close();pg=seite("index.html");pg.evaluate("onOffline()");pg.wait_for_timeout(1500);ok(off()=="block" and pg.evaluate("GONE")==1,"ohne PC gestartet: schwarz");pg.close()
    # Englisch, Name vom PC, andere Bildschirme
    for name,vp in [("169",(640,360)),("209",(800,360)),("1610",(960,600)),("43",(800,600))]:
        if TEIL not in ("",name): continue
        pg=seite("index.en.html",'{\\"v\\":2,\\"hide\\":{}}',vp);data=lambda:pg.evaluate("a=>onData(a)",d(900));pg.evaluate("onLine('Z',{lang:'en',name:'Sam'})");data();pg.wait_for_timeout(2600);ok("Sam" in pg.inner_text("#full"),"Name aus der Einrichtung");pg.screenshot(path=f"{o}/en-{name}-start.png");pg.wait_for_timeout(3200);data();pg.wait_for_timeout(1200);pg.screenshot(path=f"{o}/en-{name}-home.png")
        rest=set()
        for v in ["settings","fxset","langset","priceset","voices","lyrics","board","grp:cpu","grp:pow","music"]+["p%d"%i for i in range(1,8)]:
            if v[0]=="p" and v[1:].isdigit(): pg.evaluate("p=>{_t.run('closepop');_t.run('back');_t.go(p,false)}",int(v[1:]))
            else: pg.evaluate("v=>{_t.run('closepop');_t.run('back');_t.run(v)}",v)
            data();pg.wait_for_timeout(500);pg.screenshot(path=f"{o}/en-{name}-{v.replace(':','')}.png")
            for w in re.findall(r"[^\n]*[äöüß„][^\n]*",pg.inner_text("body")): rest.add(w)
            r=pg.evaluate("[].filter.call(document.querySelectorAll('#view .btn,#tiles .tile,#keys .key,#pbox .opt,#dots'),e=>{var r=e.getBoundingClientRect();return r.width&&r.left>=0&&r.left<innerWidth-12&&(r.right>innerWidth+1||r.bottom>innerHeight+1&&!e.closest('#pbox'))}).length");ok(r==0,f"{name} {v} passt",r)
        ok(all(re.search("(?i)lüfter|Oberfläche|Systemtöne",w) for w in rest),"kein deutscher Text",rest);pg.close()
    ok(not errs,"keine Fehler auf der Seite",errs);print("ALLES OK" if not bad else f"{bad} Fehler");b.close()
