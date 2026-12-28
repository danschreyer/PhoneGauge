"""Eigene Tastatur am Handy, in drei Bildschirmformen. Aufruf: tasta.py <Ordner für Bilder> [de|en|43]"""
import math,random,sys,time,re
from playwright.sync_api import sync_playwright
o=sys.argv[1];NUR=sys.argv[2:];T0=time.time();random.seed(1)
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
    for name,datei,vp in (("de","index.html",(640,360)),("en","index.en.html",(800,360)),("43","index.html",(640,480))):
        if NUR and name not in NUR: continue
        pg=seite(datei,vp=vp);cdp=pg.context.new_cdp_session(pg);pg.evaluate("a=>a.forEach(onData)",[d(i) for i in range(5)]);pg.wait_for_timeout(6500)
        def touch(t,pts): cdp.send("Input.dispatchTouchEvent",dict(type=t,touchPoints=[dict(x=x,y=y,id=i) for i,x,y in pts]))
        def mid(s): r=pg.locator(s).first.bounding_box();assert r,s;return r["x"]+r["width"]/2,r["y"]+r["height"]/2
        def tap(s,w=40): x,y=mid(s);touch("touchStart",[(0,x,y)]);touch("touchEnd",[]);pg.wait_for_timeout(w)
        def key(c): tap('[data-k="%s"]'%c)
        def text(): return "".join(pg.locator("#kbt span").all_text_contents())
        offen=lambda: pg.evaluate("getComputedStyle(document.getElementById('tast')).display!='none'")
        shot=lambda n: pg.screenshot(path=f"{o}/tast-{name}-{n}.png")
        ok(pg.locator("input,textarea,[contenteditable]").count()==0,name+": kein Feld, das die Tastatur vom Handy öffnet")
        pg.evaluate("_t.go(8)");pg.wait_for_timeout(500);tap("#p8 [data-tap=fxset]",400);tap("[data-tap='ask:look.name']",400);ok(offen() and text()=="Alex",name+": offen mit altem Namen",text());shot("auf")
        # Alles liegt im Bild und jede Taste ist groß genug für einen Finger
        r=pg.evaluate("[].map.call(document.querySelectorAll('#tast [data-k],#kbt'),e=>{var b=e.getBoundingClientRect();return[b.left,b.top,b.right,b.bottom]})");ok(all(a>=0 and b>=0 and c<=vp[0]+.5 and e<=vp[1]+.5 for a,b,c,e in r),name+": alles im Bild");ok(min(c-a for a,b,c,e in r)>vp[0]*.07 and min(e-b for a,b,c,e in r)>41,name+": Tasten groß genug",(round(min(c-a for a,b,c,e in r)),round(min(e-b for a,b,c,e in r))))
        key("clear");ok(text()=="",name+": geleert");reihe=pg.locator("#kbk .kr").nth(1).inner_text().split();ok("".join(reihe)==("QWERTZUIOPÜ" if name!="en" else "QWERTYUIOP"),name+": Anordnung","".join(reihe))
        for c in ("=j","=o","= ","=m"): key(c)
        ok(text()=="Jo M",name+": Großbuchstaben von selbst",text())
        key("left");key("left");key("=e");ok(text()=="Joe M",name+": mitten im Wort",text())
        x=pg.locator("#kbt span").first.bounding_box();touch("touchStart",[(0,x["x"]+1,x["y"]+5)]);touch("touchEnd",[]);key("shift");key("shift");
        key("=a");key("=b");ok(text()=="ABJoe M",name+": Marke versetzt, Feststelltaste",text());shot("fest");key("shift")
        key("p:akz");shot("akz");key("=é");ok(text()=="ABéJoe M" and pg.locator('[data-k="=q"]').count()==1,name+": Akzent, danach wieder Buchstaben",text())
        key("p:sym");shot("sym");key("=&");key("=\\\"");key("='");key("=7");ok(text()=="ABé&\"'7Joe M",name+": Zeichen",text());key("p:abc")
        # Zwei Finger überlappend: beide Buchstaben zählen
        a,b2=mid('[data-k="=l"]'),mid('[data-k="=a"]');key("clear");touch("touchStart",[(0,*a)]);touch("touchStart",[(0,*a),(1,*b2)]);touch("touchEnd",[(1,*b2)]);touch("touchEnd",[]);ok(text()=="La",name+": schnelles Tippen mit zwei Fingern",text())
        for _ in range(30): key("=w")
        ok(len(text())==24,name+": Grenze 24");r=pg.evaluate("[document.getElementById('kbt').scrollWidth,document.getElementById('kbt').clientWidth]");ok(r[0]<=r[1]+1,name+": langer Text passt",r);key("clear");key("shift");key("shift")
        for _ in range(24): key("=w")
        r=pg.evaluate("[document.getElementById('kbt').scrollWidth,document.getElementById('kbt').clientWidth]");ok(r[0]<=r[1]+1,name+": 24 große W passen",r);shot("voll")
        x,y=mid("[data-k=del]");touch("touchStart",[(0,x,y)]);pg.wait_for_timeout(2600);touch("touchEnd",[]);n=len(text());ok(n<4,name+": Löschen halten",n);pg.wait_for_timeout(300);ok(len(text())==n,name+": hört beim Loslassen auf")
        # Leeres Feld und Pfeil: der alte Name bleibt. Mit Text übernimmt auch der Pfeil.
        key("clear");tap("[data-k=x]",400);ok(not offen() and pg.evaluate("_t.cfg().look.name")=="Alex" and pg.evaluate("document.getElementById('pop').className")=="in",name+": leer zurück")
        tap("[data-tap='ask:look.name']",300);key("clear");key("=z");tap("[data-k=x]",400);ok(pg.evaluate("_t.cfg().look.name")=="Z",name+": Pfeil übernimmt")
        tap("[data-tap='ask:look.name']",300);key("clear")
        for c in "kim": key("="+c)
        tap("[data-k=ok]",400);ok(not offen() and pg.evaluate("_t.cfg().look.name")=="Kim" and "Kim" in pg.inner_text("#pbox"),name+": übernommen");shot("danach")
        titel=lambda: pg.inner_text("#pbox h1");zu="#pbox [data-tap=closepop]";zur="#pbox [data-tap=popback]"
        tap(zur,400);ok(pg.evaluate("getComputedStyle(document.getElementById('pop')).display")=="none",name+": Pfeil im ersten Fenster schließt")
        tap("#p8 [data-tap=deckset]",300);a=titel();tap("#pbox [data-tap=keysset]",300);b2=titel();tap("[data-tap='keyset:0']",300);ok(len({a,b2,titel()})==3,name+": drei Fenster tief");tap(zur,300);ok(titel()==b2,name+": eins zurück");tap(zur,300);ok(titel()==a,name+": noch eins zurück");tap(zu,400)
        pg.evaluate("_t.go(9)");pg.wait_for_timeout(600);x,y=mid(".dk:nth-child(1)");touch("touchStart",[(0,x,y)]);pg.wait_for_timeout(560);touch("touchEnd",[]);pg.wait_for_timeout(300);t1=titel()
        S=lambda: pg.evaluate("_t.cfg().deck.sets['*'][0].s.map(x=>x.c)");n=len(S())
        tap("[data-tap=stepadd]",200);tap("[data-tap=stepkeys]",200);tap("[data-tap='cmod:ctrl']",100);tap(zur,200);ok(len(S())==n,name+": halbes Kürzel noch nicht drin");tap("[data-tap=stepkeys]",200);ok(pg.locator("[data-tap='cmod:ctrl'].on").count()==1,name+": halbes Kürzel noch da")
        tap("[data-tap='ckey:b']",200);shot("kuerzel");tap(zur,300);ok(S()[n:]==["keys ctrl+b"] and titel()==t1,name+": Pfeil übernimmt das Kürzel",S());shot("taste")
        tap("[data-tap=stepadd]",200);tap("[data-tap=stepkeys]",200);ok(pg.locator("#pbox .opt.on").count()==0,name+": neues Kürzel beginnt leer");tap("[data-tap='ckey:k']",200);tap(zu,400);ok(S()[n:]==["keys ctrl+b","keys k"],name+": Kreuz übernimmt das Kürzel",S())
        tap(".dk:nth-child(1)",50);x,y=mid(".dk:nth-child(1)");touch("touchStart",[(0,x,y)]);pg.wait_for_timeout(560);touch("touchEnd",[]);pg.wait_for_timeout(300);tap("[data-tap=stepadd]",200);tap("[data-tap=stepkeys]",200);tap("[data-tap='ckey:j']",200);touch("touchStart",[(0,3,vp[1]/2)]);touch("touchEnd",[]);pg.wait_for_timeout(400);ok(S()[n:]==["keys ctrl+b","keys k","keys j"],name+": daneben tippen übernimmt das Kürzel",S())
        # Große Ansichten: Musik, Songtext, zurück zur Musik, zurück zur Startseite
        k=lambda: pg.evaluate("(document.querySelector('#sheet h1')||{}).textContent||''");pg.evaluate("_t.go(0)");pg.wait_for_timeout(500);tap("#song",400);m=k();tap("#sheet [data-tap=lyrics]",400);ok(k()!=m,name+": Songtext offen");tap("#sheet [data-tap=back]",400);ok(k()==m and pg.locator("#apps .app").count()>1,name+": zurück zur Musik");tap("#sheet [data-tap=board]",400);tap("[data-tap=boardset]",300);f=titel();tap("#pbox [data-tap=voices]",400);tap("#sheet [data-tap=back]",400);ok(vis(pg,"#pbox") and titel()==f and pg.locator("#sbg").count()==1,name+": von den Stimmen zurück ins Fenster vom Soundboard");shot("zurueck");tap(zur,300);tap("#sheet [data-tap=back]",300);ok(k()==m,name+": wieder Musik");tap("#sheet [data-tap=back]",500);ok(not vis(pg,"#sheet"),name+": Startseite");pg.close()
    ok(not errs,"keine Fehler",errs);b.close()
print("ALLES OK" if not bad else f"{bad} Fehler");sys.exit(bool(bad))
