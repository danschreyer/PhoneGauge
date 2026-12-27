"""Misst die verstellten Stimmen aus S.cs: Lautheit, Spitze, Tonhöhe, Verzögerung, Knackser. Aufruf: schau.py <Ordner>"""
import sys,numpy as np
from PIL import Image
D=sys.argv[1];R=48000;N=["Echt","Roboter","Monster","Eichhörnchen","Funkgerät","Außerirdischer","Geist","Höhle","Megafon","Unter Wasser","Betrunken"]
def f0(x):
    r=[]
    for i in range(0,len(x)-4096,2400):
        w=x[i:i+4096]*np.hanning(4096)
        if np.sqrt((w**2).mean())<.03:continue
        a=np.fft.irfft(np.abs(np.fft.rfft(w,16384))**2);lo,hi=R//450,R//45;k=lo+a[lo:hi].argmax()
        if a[k]>.35*a[0]:r.append(R/k)
    return np.median(r) if r else 0
def env(x,ms=5):
    n=R*ms//1000;m=len(x)//n;return np.sqrt((x[:m*n].reshape(m,n)**2).mean(1))
e=np.fromfile(D+"/ein.raw",np.float32);E=env(e,1);loud=E>.02;im=[]
for k,n in enumerate(N):
    x=np.fromfile(f"{D}/{k}.raw",np.float32);X=env(x,1)
    rms=20*np.log10(np.sqrt((X[loud]**2).mean())/np.sqrt((E[loud]**2).mean()))
    s=lambda v:np.convolve(np.log10(v+1e-3),np.ones(15)/15,'same')
    a,b=s(E)-s(E).mean(),s(X)-s(X).mean();c=[(a[:len(a)-L]*b[L:]).sum() for L in range(0,120)];L=int(np.argmax(c))
    tail=20*np.log10(X[-300:].mean()+1e-9);d=np.abs(np.diff(x,2));knack=(d>40*np.median(d[d>1e-6])).sum() if (d>1e-6).any() else 0
    print(f"{n:15s} Lautheit {rms:+5.1f} dB  Spitze {np.abs(x).max():.2f}  Tonhöhe {f0(x):4.0f} Hz  Verzögerung {L:3d} ms  Verlauf {max(c)/np.sqrt((a*a).sum()*(b*b).sum()):.2f}  Ende {tail:4.0f} dB")
    w=np.lib.stride_tricks.sliding_window_view(x[:R*4],1024)[::480]*np.hanning(1024);S=20*np.log10(np.abs(np.fft.rfft(w))[:,:200].T[::-1]+1e-4)
    im.append(Image.fromarray(np.uint8(np.clip((S+45)*3.2,0,255))).resize((950,170)))
o=Image.new("L",(1910,180*6))
for i,p in enumerate(im):o.paste(p,(i%2*960,i//2*180))
o.save(D+"/bild.png")
