"""Materialize the unchanged licensed audio, fonts and notices from the pinned repository archive."""
from pathlib import Path
from hashlib import sha256
import zipfile, os, subprocess, sys
root=Path(__file__).resolve().parents[1]
os.chdir(root)
src=root.parent/'IronSovereign_Enhanced_Source.zip'
assert sha256(src.read_bytes()).hexdigest()=='04028baf43d12bf6b0f069d75b7c522859e9a0cd5c6c699216022db64b2d7547'
with zipfile.ZipFile(src) as z:
    for f in z.namelist():
        if f.startswith(('Phone/Audio/','Phone/Fonts/','Phone/Notices/')):z.extract(f)
for name in ['atelier','surfaces']:
    subprocess.run([sys.executable,'Authoring/'+name+'.py'],check=True)
