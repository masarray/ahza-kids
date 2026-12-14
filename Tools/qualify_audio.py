#!/usr/bin/env python3
"""Verify admitted offline audio without Unity. Native import/playback separate."""
from pathlib import Path
import hashlib, json, re, wave, struct
ROOT=Path(__file__).resolve().parents[1]
folder=ROOT/'Assets/AhzaKids/WorldV2/Resources/AhzaAudio'
m=json.loads((ROOT/'docs/bright-play-audio-manifest.json').read_text())
assert len(m['tracks'])==16
recipe=json.loads((ROOT/'AudioSource/Suno/recipe.json').read_text())
expected={s['name']:s for s in recipe['tracks']}
assert len(expected)==8 and len(recipe['tracks'])==8
assert {t['name'] for t in m['tracks'] if t['source']=='Suno Pro user supplied MP3'}==set(expected), 'SUNO master library incomplete'
for t in m['tracks']:
    if t['name'] not in expected: continue
    s=expected[t['name']]; raw=(ROOT/s['path']).read_bytes()
    assert len(raw)==s['sourceBytes'] and hashlib.sha256(raw).hexdigest()==s['sourceSha256']==t['sourceSha256'], t['name']
    assert hashlib.sha1(b'blob '+str(len(raw)).encode()+bytes([0])+raw).hexdigest()==s['sourceGitBlob']==t['sourceGitBlob'], t['name']
    assert t['sunoId']==s['sunoId'] and t['sunoId'] in m['sunoCandidates'][t['name']], t['name']
    assert abs(t['seconds']-(s['end']-s['start']))<(.005 if t['name'].startswith('music_') else 1),t['name']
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
print('PASS: 8 immutable SUNO inputs, 8 mastered SUNO WAVs, 8 retained originals; 16 exact-source PCM, peak, loop seam and GUID checks')
