#!/usr/bin/env python3
"""Offline SUNO master admission. Input local authorized WAV/MP3; no credentials or URLs."""
from pathlib import Path
import argparse, hashlib, json, math, subprocess, wave
from array import array
import sys

ROOT=Path(__file__).resolve().parents[1]
FOLDER=ROOT/'Assets/AhzaKids/WorldV2/Resources/AhzaAudio'
MANIFEST=ROOT/'docs/bright-play-audio-manifest.json'
RATE=22050
p=argparse.ArgumentParser(description=__doc__)
p.add_argument('clip',help='Existing resource basename, e.g. music_menu')
p.add_argument('source',type=Path,help='Local file exported from authorized Suno account')
p.add_argument('--suno-id',required=True,help='Suno clip UUID in the candidate manifest')
p.add_argument('--start',type=float,required=True,help='Auditioned start/downbeat in seconds')
p.add_argument('--end',type=float,required=True,help='Auditioned end/downbeat in seconds')
a=p.parse_args()
m=json.loads(MANIFEST.read_text())
entry=next((t for t in m['tracks'] if t['name']==a.clip),None)
if not entry or a.suno_id not in m['sunoCandidates'].get(a.clip,[]): p.error('Unknown candidate/resource pairing')
if not a.source.is_file() or not math.isfinite(a.start) or not math.isfinite(a.end) or a.start<0 or a.end<=a.start: p.error('Invalid local file or range')
music=a.clip.startswith('music_')
length=round((a.end-a.start)*RATE)
if not (RATE*8<=length<=RATE*120 if music else RATE*.04<=length<=RATE*2): p.error('Range outside admitted music/one-shot bounds')
fade=min(round(RATE*.035),length//4) if music else 0
# Include a short continuation past the selected loop end; keep the selected musical period unchanged.
decoded=subprocess.run(['ffmpeg','-v','error','-ss',str(a.start),'-i',str(a.source),'-t',str((length+fade)/RATE),'-ac','1','-ar',str(RATE),'-af','highpass=f=45,lowpass=f=9500','-f','f32le','-'],check=True,capture_output=True).stdout
x=array('f');x.frombytes(decoded)
if sys.byteorder!='little': x.byteswap()
if len(x)<length+fade or not all(math.isfinite(v) for v in x): p.error('Insufficient or invalid source samples; leave continuation after loop endpoint')
if music:
    for i in range(fade):
        w=.5-.5*math.cos(math.pi*i/max(1,fade-1))
        x[i]=x[length+i]*(1-w)+x[i]*w
else:
    attack=min(round(.006*RATE),length//4);tail=min(round(.025*RATE),length//4)
    for i in range(attack): x[i]*=i/max(1,attack-1)
    for i in range(tail): x[length-1-i]*=i/max(1,tail-1)
x=x[:length]
peak=max(map(abs,x))
if peak<.001: p.error('Silent source')
gain=(.42 if music else .38)/peak
pcm=array('h',(round(v*gain*32767) for v in x))
if music and abs(pcm[0]-pcm[-1])/32768>=.005: p.error('Loop seam failed; choose better aligned endpoints')
if sys.byteorder!='little': pcm.byteswap()
dest=FOLDER/(a.clip+'.wav')
tmp=dest.with_suffix('.tmp.wav')
with wave.open(str(tmp),'wb') as f:
    f.setnchannels(1);f.setsampwidth(2);f.setframerate(RATE);f.writeframes(pcm.tobytes())
raw=tmp.read_bytes()
entry.update(source='Suno Pro authorized export',sunoId=a.suno_id,sourceRangeSeconds=[a.start,a.end],bytes=len(raw),seconds=round(length/RATE,3),gitBlob=hashlib.sha1(b'blob '+str(len(raw)).encode()+bytes([0])+raw).hexdigest())
tmp.replace(dest)
m['status']='mixed source library; per-asset provenance in tracks'
MANIFEST.write_text(json.dumps(m,indent=2)+'\n')
print('Admitted',a.clip,'— run Tools/qualify_audio.py and audition native Unity playback before commit')
