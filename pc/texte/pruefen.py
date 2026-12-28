"""Sucht alle Texte in T("…") und die Programmnamen aus AppInfo.cs und meldet, was in den Übersetzungen fehlt. Aufruf: python3 pruefen.py"""
import glob,json,os,re,sys
d=os.path.dirname(os.path.abspath(__file__));K=[]
for f in sorted(glob.glob(d+"/../*.cs")):
    s=open(f,encoding="utf-8-sig").read()
    K+=[json.loads('"'+m+'"') for m in re.findall(r'(?<![A-Za-z])T\("((?:[^"\\]|\\.)*)"',s)]
    if f.endswith("AppInfo.cs"): K+=re.findall(r'\] = "([^"]*)"',s)
K=list(dict.fromkeys(K));bad=0
for f in glob.glob(d+"/*.json"):
    t=json.load(open(f))
    for k in K:
        if k not in t: print(os.path.basename(f),"fehlt:",json.dumps(k,ensure_ascii=False));bad+=1
        elif re.findall(r"\{\d\}",k)!=re.findall(r"\{\d\}",t[k]): print("Platzhalter:",k);bad+=1
    for k in t:
        if k not in K: print(os.path.basename(f),"übrig:",k);bad+=1
if len(sys.argv)>1: open(sys.argv[1],"w").write("\n".join(json.dumps(k,ensure_ascii=False) for k in K))
print(len(K),"Texte,",bad,"Fehler");sys.exit(bad>0)
