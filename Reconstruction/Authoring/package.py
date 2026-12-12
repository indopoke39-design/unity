"""Process the unsigned standard Godot Android template. No changes after APK signing."""
import struct,sys,zipfile as zipf
from pathlib import Path
def manifest(b):
    b=bytearray(b)
    seen={}
    pos=8
    while pos<len(b):
        kind,header,size=struct.unpack_from('<HHI',b,pos)
        assert size>=8
        if kind==0x180:
            ids=struct.unpack_from('<%dI'%((size-header)//4),b,pos+header)
        if kind==0x102:
            ext=pos+header
            start,stride,count=struct.unpack_from('<HHH',b,ext+8)
            for i in range(count):
                a=ext+start+stride*i
                index=struct.unpack_from('<I',b,a+4)[0]
                if index>=len(ids):continue
                key=ids[index]
                val=struct.unpack_from('<I',b,a+16)[0]
                seen[key]=val
                if key==0x0101020c:
                    assert b[a+15]==16 and val<=29
                    struct.pack_into('<I',b,a+8,0xffffffff)
                    struct.pack_into('<I',b,a+16,29)
    # Native libraries must be extracted if compressed.
        pos+=size
    assert 0x0101020c in seen and seen[0x01010270]==36 and seen[0x010104ea]!=0
    return bytes(b)
with zipf.ZipFile(sys.argv[1]) as z,zipf.ZipFile(sys.argv[2],'w') as output:
    assert z.testzip() is None
    for item in z.infolist():
        name=item.filename
        if name.startswith('lib/') and name.endswith('.a'):continue
        content=z.read(item)
        if name=='AndroidManifest.xml':content=manifest(content)
        if name.endswith('IronSovereign.dll'):
            assert content==Path('Phone/.godot/mono/temp/bin/ExportRelease/android-arm64/IronSovereign.dll').read_bytes()
        if name.startswith('assets/Art/') and name.endswith('.bin'):
            assert content==Path('Phone',name[7:]).read_bytes()
        method=zipf.ZIP_DEFLATED if name.endswith('.so') else item.compress_type
        ent=zipf.ZipInfo(name,item.date_time)
        ent.compress_type=method
        if method==zipf.ZIP_STORED:
            pad=(-(output.fp.tell()+30+len(name.encode())))%4
            if pad:ent.extra=struct.pack('<HH',0xcafe,pad)+bytes(pad)
        output.writestr(ent,content)
