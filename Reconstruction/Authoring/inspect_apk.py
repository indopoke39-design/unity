from pathlib import Path
from zipfile import ZipFile
from hashlib import sha256
import sys
with ZipFile(sys.argv[1]) as z:
    entries=set(z.namelist())
    assert z.testzip() is None
    assert 'assets/.godot/mono/publish/arm64/IronSovereign.dll' in entries
    assert not any(k.endswith(('Distance.bin','Legions.bin','.fbx','.py','.key','.p12','.keystore')) for k in entries)
    for src in [Path('Phone/Art/Host.bin'),*sorted(Path('Phone/Shaders').glob('*.gdshader'))]:
        path='assets/'+src.relative_to('Phone').as_posix()
        assert src.read_bytes()==z.read(path)
        print(sha256(z.read(path)).hexdigest(),path)
    for src in sorted(Path('Phone/Art').glob('*.png')):
        assert 'assets/Art/'+src.name+'.import' in entries
        found=[n for n in entries if n.startswith('assets/.godot/imported/'+src.name+'-') and n.endswith('.ctex')]
        assert found,(src,found)
        print('PASS',found)
    print('PASS integrity, game assembly, current geometry, shaders, eight imported surface maps')
