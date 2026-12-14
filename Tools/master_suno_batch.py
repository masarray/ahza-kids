#!/usr/bin/env python3
"""Master the eight authorized, immutable Suno MP3 inputs. Offline, no network or credentials."""
from pathlib import Path
import subprocess, json, hashlib, wave, tempfile, shutil
import numpy as np
from scipy.signal import butter, sosfiltfilt

ROOT=Path(__file__).resolve().parents[1]
R=22050
FOLDER=ROOT/'Assets/AhzaKids/WorldV2/Resources/AhzaAudio'
MANIFEST=ROOT/'docs/bright-play-audio-manifest.json'
recipe=json.loads((ROOT/'AudioSource/Suno/recipe.json').read_text())
manifest=json.loads(MANIFEST.read_text())
def blob(raw):
    return hashlib.sha1(b'blob '+str(len(raw)).encode()+bytes([0])+raw).hexdigest()
with tempfile.TemporaryDirectory() as tmp:
    pending=[]
    for s in recipe['tracks']:
        name=s['name'];p=ROOT/s['path']; raw=p.read_bytes()
        assert len(raw)==s['sourceBytes'] and blob(raw)==s['sourceGitBlob'] and hashlib.sha256(raw).hexdigest()==s['sourceSha256'], name
        tags=json.loads(subprocess.check_output(['ffprobe','-v','error','-show_entries','format_tags=comment','-of','json',str(p)]))
        suno_id=tags['format']['tags']['comment'].split('id=')[-1].strip()
        assert suno_id==s['sunoId'] and suno_id in manifest['sunoCandidates'][name],name
        decoded=subprocess.check_output(['ffmpeg','-v','error','-i',str(p),'-ac','1','-ar',str(R),'-f','f32le','-'])
        x=np.frombuffer(decoded,dtype='<f4').astype(float)
        assert len(x)>0 and np.isfinite(x).all(),name
        x=sosfiltfilt(butter(3,[45,9500],fs=R,btype='bandpass',output='sos'),x)
        start,end=s['start'],s['end'];a,b=round(start*R),round(end*R)
        music=name.startswith('music_'); n=round(.07*R)
        assert 0<=a<b<=len(x) and (not music or b+n<=len(x)),name
        y=x[a:b].copy()
        if music:
            w=.5-.5*np.cos(np.linspace(0,np.pi,n));y[:n]=x[b:b+n]*(1-w)+y[:n]*w
            n2=round(.003*R);y[:n2]+=(y[-1]-y[0])*(.5+.5*np.cos(np.linspace(0,np.pi,n2)))
        else:
            peak=np.max(abs(y));hits=np.flatnonzero(abs(y)>peak*.025)
            onset=max(0,int(hits[0])-round(.008*R)) if hits.size else 0
            y=y[onset:];start+=onset/R
            n=min(round(.006*R),len(y)//4);m=min(round(.04*R),len(y)//4)
            y[:n]*=np.linspace(0,1,n);y[-m:]*=np.linspace(1,0,m)
        assert np.max(abs(y))>.001 and np.isfinite(y).all(),name
        assert (8*R<=len(y)<=120*R if music else .04*R<=len(y)<=2*R),name
        y*=(.42 if music else .38)/np.max(abs(y))
        pcm=np.rint(y*32767).astype('<i2')
        assert abs(int(pcm[0])-int(pcm[-1]))/32768<.005,name
        if not music:assert pcm[0]==0 and pcm[-1]==0,name
        dest=FOLDER/(name+'.wav'); assert dest.is_file() and dest.with_suffix('.wav.meta').is_file(),name
        out=Path(tmp)/dest.name
        with wave.open(str(out),'wb') as f:
            f.setnchannels(1);f.setsampwidth(2);f.setframerate(R);f.writeframes(pcm.tobytes())
        raw=out.read_bytes()
        row=dict(name=name,source='Suno Pro user supplied MP3',sunoId=suno_id,sourceRangeSeconds=[round(start,6),end],sourceSha256=s['sourceSha256'],sourceGitBlob=s['sourceGitBlob'],bytes=len(raw),seconds=round(len(pcm)/R,3),gitBlob=blob(raw),peakDb=round(20*np.log10(np.max(abs(y))),2),rmsDb=round(20*np.log10(np.sqrt(np.mean(y*y))),2),seamDelta=round(abs(int(pcm[0])-int(pcm[-1]))/32768,6))
        pending.append((out,dest,row))
    assert len(pending)==8 and len({v[2]['name'] for v in pending})==8
    for out,dest,row in pending:
        entry=next(t for t in manifest['tracks'] if t['name']==row['name'])
        shutil.copyfile(out,dest);entry.update(row);print(json.dumps(row))
manifest['status']='Eight mastered Suno Pro MP3 exports; eight original deterministic synthesis clips retained'
manifest['format']='PCM16 mono 22050 Hz; downbeat-aligned music loops; short SFX'
MANIFEST.write_text(json.dumps(manifest,indent=2)+'\n')
