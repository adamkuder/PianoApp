"""Prepare Tone.js Salamander recordings for Android SoundPool (CC BY 3.0).
Run after downloading salamander/*.ogg and README from Tonejs/audio.
Requires numpy, scipy, soundfile. Does not normalize individual notes.
"""
from pathlib import Path
import json
import hashlib
import math
import numpy as np
import soundfile as sf
from scipy.signal import resample_poly

source = Path('tmp/piano-source')
output = Path('src/PianoApp.Android/Assets/piano')
output.mkdir(parents=True, exist_ok=True)
rate = 22050
manifest=[]
recordings={}
for path in sorted(source.glob('*.ogg')):
    note=path.stem
    pitch=(int(note[-1])+1)*12+{'A':9,'C':0,'Ds':3,'Fs':6}[note[:-1]]
    data, original_rate = sf.read(path, always_2d=True)
    divisor=math.gcd(rate,original_rate)
    mono=resample_poly(data.mean(axis=1),rate//divisor,original_rate//divisor)
    recordings[pitch]=mono
    manifest.append({'pitch':pitch,'source':path.name,'sha256':hashlib.sha256(path.read_bytes()).hexdigest()})
assert len(recordings)==30
# Extend beyond the physical piano range without exceeding SoundPool's 0.5–2 rate range.
recordings[9]=resample_poly(recordings[21],2,1)
recordings[120]=resample_poly(recordings[108],1,2)
for pitch,data in sorted(recordings.items()):
    data=data[:rate*20].copy()
    fade=min(len(data),int(rate*.15))
    data[-fade:]*=np.linspace(1,0,fade)
    path=output/f'p{pitch:03}.wav'
    sf.write(path,data,rate,subtype='PCM_16')
    assert path.stat().st_size < 1000000
    print(pitch,round(len(data)/rate,2),path.stat().st_size)
(output/'sources.json').write_text(json.dumps(manifest,indent=2))
