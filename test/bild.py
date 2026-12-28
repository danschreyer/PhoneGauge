"""Hintergründe, Schrift, Ecken, Nachricht antippen, neue Version. Aufruf: bild.py <Ordner für Bilder> [de|en]"""
import sys,re,io,base64
src=open(__file__.replace("bild.py","schonen.py")).read();exec(src[:src.index("with sync_playwright")].replace("o=sys.argv[1]","o=sys.argv[1]"))
from PIL import Image
L=sys.argv[2] if len(sys.argv)>2 else "de";datei="index.html" if L=="de" else "index.en.html"
with sync_playwright() as p:
    b=p.chromium.launch(executable_path="/usr/bin/google-chrome",args=["--no-sandbox"]);errs=[]
    pg=b.new_page(viewport=dict(width=640,height=360),device_scale_factor=2,has_touch=True);pg.set_default_timeout(4000);pg.on("pageerror",lambda e:errs.append(str(e)));pg.add_init_script(INIT.replace("bright:b","hold:m=>window.HOLD=m,bright:b")%'{\\"v\\":2,\\"look\\":{\\"start\\":0}}')
    pg.goto("file:///home/user/a5/android/assets/"+datei);t=[0]
    def data(n=1,**k):
        for _ in range(n): t[0]+=1;pg.evaluate("a=>onData(a)",d(t[0],**k))
    def run(s): pg.evaluate("s=>_t.run(s)",s)
    def shot(n): pg.screenshot(path=f"{o}/bi-{n}.png")
    data(5);pg.wait_for_timeout(900)
    run("settings");pg.wait_for_timeout(500);shot("einstellungen-"+L);ok(pg.evaluate("[...document.querySelectorAll('#p8 .btn')].every(e=>e.scrollWidth<=e.clientWidth+1&&e.scrollHeight<=e.clientHeight+1)"),"Knöpfe passen");ok(pg.evaluate("new Set([...document.querySelectorAll('#p8 .btn')].map(e=>Math.round(e.getBoundingClientRect().top))).size")==3,"drei Reihen")
    run("bgset");pg.wait_for_timeout(400);shot("auswahl-"+L);ok(pg.evaluate("[...document.querySelectorAll('.bgt')].every(e=>e.scrollWidth<=e.clientWidth+1)"),"Namen passen");n=pg.evaluate("[...document.querySelectorAll('canvas[data-bg]')].map(c=>[c.dataset.bg,c.getContext('2d').getImageData(0,0,c.width,c.height).data.some((v,i)=>i%4==3&&v>4)])")
    ok(all(v==(k not in("aus","bild")) for k,v in n),"jede Vorschau zeigt etwas",[k for k,v in n if not v])
    pg.evaluate("document.querySelector('#pbox .scroll').scrollTop=9999");pg.wait_for_timeout(100);shot("auswahl2-"+L)
    if L=="de":
        for k,_ in n:
            if k=="bild": continue
            run("bgto:"+k);run("closepop");run("tohome");data(2);pg.wait_for_timeout(3200);shot("bg-"+k)
            zeit=pg.evaluate("()=>{var c=document.getElementById('glow'),n=30,a=performance.now();return [c.width,c.height]}");ok(zeit[0]>100,"gezeichnet: "+k,zeit)
        run("bgto:bild");ok(pg.evaluate("SENT.slice(-1)[0]")=="bgpick" and pg.evaluate("_t.cfg().look.bg")=="aus","Bild am PC aussuchen")
        im=Image.radial_gradient("L").resize((960,540)).convert("RGB");f=io.BytesIO();im.save(f,"JPEG");pg.evaluate("b=>onLine('J',{b:b,pick:1})",base64.b64encode(f.getvalue()).decode());pg.wait_for_timeout(3200);ok(pg.evaluate("_t.cfg().look.bg")=="bild","eigenes Bild gewählt");shot("bg-bild")
        ok(max(pg.evaluate("[...document.getElementById('glow').getContext('2d').getImageData(0,0,960,1).data].slice(0,4)"))>30,"Bild steht im Hintergrund")
        for a in ["look.bg=lava","look.kart=rand","look.eck=rund","look.font=buch"]: run("set:"+a)
        run("theme:kirsche");data(1);pg.wait_for_timeout(2600);shot("mix1")
        for a in ["look.bg=stadt","look.bgc=#e8833a","look.kart=glas","look.eck=eckig","look.font=tipp"]: run("set:"+a)
        run("theme:wein");data(1);pg.wait_for_timeout(2600);shot("mix2")
        cl=pg.evaluate("document.body.className");ok("wein" in cl and "k-glas" in cl and "e-eckig" in cl and "f-tipp" in cl,"Klassen",cl)
        for a in ["look.font=","look.eck=","look.kart=","look.bg=stern","look.bgc=auto"]: run("set:"+a)
        ok("k-" not in pg.evaluate("document.body.className"),"wieder normal")
        run("lookset");pg.wait_for_timeout(300);shot("design");run("closepop")
    # Nachricht antippen
    m=dict(id=77,k="AAAA0002",a="Discord",t="Alex",b="Kommst du?",at="17:02");pg.evaluate("m=>onLine('N',m)",m);pg.wait_for_timeout(700);shot("hinweis-"+L);pg.locator("#note p").tap();pg.wait_for_timeout(600);ok(pg.evaluate("SENT.slice(-1)[0]")=="toastopen 77","Hinweis antippen öffnet die App");ok("in" not in pg.evaluate("document.getElementById('note').className").split(),"Hinweis geht weg")
    run("msgs");pg.evaluate("m=>onLine('M',[m,Object.assign({},m,{id:78,t:'Kim'})])",m);pg.wait_for_timeout(400);pg.locator(".msg b").nth(1).tap();pg.wait_for_timeout(200);ok(pg.evaluate("SENT.slice(-1)[0]")=="toastopen 78" and pg.locator(".msg").count()==1,"in der Liste auch")
    pg.locator(".msg .ib").first.tap();pg.wait_for_timeout(100);ok(pg.evaluate("SENT.slice(-1)[0]")=="toastclose 77","das Kreuz räumt nur weg");run("tohome");pg.wait_for_timeout(400)
    # Neue Version
    pg.evaluate("onLine('V',{st:'none',v:'',now:'3.3',auto:1})");ok(not vis(pg,"#uchip"),"keine Taste ohne neue Version");pg.evaluate("onLine('V',{st:'new',v:'3.4',now:'3.3',auto:1})");pg.wait_for_timeout(3400);ok(vis(pg,"#uchip"),"Taste da",pg.inner_text("#uchip"));shot("update-taste-"+L)
    run("upset");pg.wait_for_timeout(300);shot("update-fenster-"+L);run("closepop");pg.wait_for_timeout(300);pg.locator("#uchip").tap();pg.wait_for_timeout(200);ok(pg.evaluate("SENT.slice(-1)[0]")=="update","ein Tipp genügt")
    pg.evaluate("onLine('V',{st:'load',v:'3.4',now:'3.3',p:45,auto:1})");pg.wait_for_timeout(900);shot("update-laden-"+L);ok("45" in pg.inner_text("#utx"),"Fortschritt")
    pg.evaluate("onLine('V',{st:'go',v:'3.4',now:'3.3',auto:1})");ok(pg.evaluate("window.HOLD")==150000,"Bildschirm bleibt an");pg.evaluate("onOffline()");pg.wait_for_timeout(2500);ok(pg.evaluate("_t.X().full")=="up" and pg.evaluate("GONE")==0,"kein Abschied beim Einrichten");shot("update-einrichten-"+L)
    data(1);pg.evaluate("onLine('V',{st:'ok',v:'',now:'3.4',auto:1})");pg.wait_for_timeout(900);ok(pg.evaluate("_t.X().full") is None and "3.4" in pg.inner_text("#toast"),"danach wieder normal",pg.inner_text("#toast"))
    pg.evaluate("onLine('V',{st:'new',v:'3.5',now:'3.4',auto:1})");run("upgo");pg.evaluate("onLine('V',{st:'err',v:'3.5',now:'3.4',auto:1,t:'Ging nicht'})");pg.wait_for_timeout(200);ok(pg.evaluate("_t.X().full") is None and pg.inner_text("#toast")=="Ging nicht","Fehler steht da")
    ok(not errs,"keine Fehler",errs);b.close()
print("ALLES OK" if not bad else f"{bad} Fehler");sys.exit(bool(bad))
