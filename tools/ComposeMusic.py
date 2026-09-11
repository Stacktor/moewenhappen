"""Original deterministic score 'Hafennachmittag', 40 bars, 80 BPM, 120 seconds.
No samples or third-party music. Circular mixing preserves release/reverb tails at loop.
"""
from pathlib import Path
import numpy as np
import wave
rate=32000
length=120
rng=np.random.default_rng(2042)
song=np.zeros(rate*length,dtype=np.float64)
def add(at,a,gain=1):
    indices=(np.arange(len(a))+round(at*rate))%len(song)
    np.add.at(song,indices,a*gain)
def note(midi,duration,kind):
    t=np.arange(int(rate*duration))/rate
    f=440*2**((midi-69)/12)
    if kind=='piano':
        a=(np.sin(2*np.pi*f*t+0.15*np.sin(2*np.pi*3*t))+.28*np.sin(2*np.pi*2*f*t)*np.exp(-t*3)+.06*np.sin(2*np.pi*3*f*t))*np.exp(-t*2.1)*np.minimum(t/.009,1)
    else:a=(np.sin(2*np.pi*f*t)+.12*np.sin(2*np.pi*f*2*t))*np.minimum(t/.018,1)*np.exp(-t*3.5)
    return a*np.minimum((duration-t)/.09,1)
chords=[[60,64,67,71],[57,60,64,67],[53,57,60,64],[55,59,62,69]]
for bar in range(40):
    start=bar*3
    chord=chords[(bar//2)%4]
    for beat in [0,1.5,2.25]:
        for k,n in enumerate(chord):add(start+beat+k*.016,note(n,2.4,'piano'),.05)
    for beat in [0,1.5,2.5]:add(start+beat,note(chord[0]-24,.9,'bass'),.13)
    if bar%4 in (1,3):
        for k in range(3):add(start+.75+k*.75,note(chord[(k+bar)%4]+12,1.3,'piano'),.035)
    for beat in np.arange(0,3,.375):
        t=np.arange(int(rate*.08))/rate
        noise=rng.normal(0,1,len(t));noise=np.concatenate(([0],np.diff(noise)))
        add(start+beat+(.035 if int(beat/.375)%2 else 0),noise*np.exp(-t*85),.009)
    for beat in [0,1.5]:
        t=np.arange(int(rate*.22))/rate
        add(start+beat,np.sin(2*np.pi*(48*t+2*(1-np.exp(-t*30))))*np.exp(-t*24),.12)
    for beat in [.75,2.25]:
        t=np.arange(int(rate*.14))/rate
        add(start+beat,rng.normal(0,1,len(t))*np.exp(-t*48),.025)
song+=np.roll(song,int(rate*.19))*.13+np.roll(song,int(rate*.37))*.08
song=np.tanh(song*1.3)*.65
root=Path(__file__).resolve().parents[1]/'Assets'
def wav(name,a):
    with wave.open(str(root/name),'wb') as f:f.setnchannels(1);f.setsampwidth(2);f.setframerate(rate);f.writeframes((np.clip(a,-1,1)*32767).astype('<i2').tobytes())
wav('coast.wav',song)
n=rate*24
noise=rng.normal(0,1,n)
smooth=np.zeros(n)
for offset in range(100):smooth+=np.roll(noise,offset)/100
t=np.arange(n)/rate
ambience=smooth*(.35+.2*np.sin(2*np.pi*t/8)+.1*np.sin(2*np.pi*t/12))
wav('sea.wav',ambience)
print('Original music: 120s, peak',round(float(np.max(np.abs(song))),3))
