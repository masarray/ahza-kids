#!/usr/bin/env python3
"""Verify admitted offline audio without Unity. Native import/playback separate."""
from pathlib import Path
import hashlib, json, re, wave, struct
ROOT=Path(__file__).resolve().parents[1]
folder=ROOT/'Assets/AhzaKids/WorldV2/Resources/AhzaAudio'
m=json.loads((ROOT/'docs/bright-play-audio-manifest.json').read_text())
assert len(m['tracks'])==16
for a in m['tracks']:
    p=folder/(a['name']+'.wav'); raw=p.read_bytes()
    assert len(raw)==a['bytes'],p
    assert hashlib.sha1(b'blob '+str(len(raw)).encode()+bytes([0])+raw).hexdigest()==a['gitBlob'],p
    with wave.open(str(p),'rb') as w:
        assert (w.getnchannels(),w.getsampwidth(),w.getframerate())==(1,2,22050),p
        samples=struct.unpack('<'+'h'*w.getnframes(),w.readframes(w.getnframes()))
        assert max(map(abs,samples))<=.451*32768,p
        if a['name'].startswith('music_'):
            assert abs(samples[0]-samples[-1])/32768<.005,p
        else: assert samples[0]==0 and abs(samples[-1])<=1,p
    assert re.search(r'^guid: [a-f0-9]{32}$',p.with_suffix('.wav.meta').read_text(),re.M),p
print('PASS: 16 exact-source WAVs, PCM, peak, loop seam, and GUID format')
