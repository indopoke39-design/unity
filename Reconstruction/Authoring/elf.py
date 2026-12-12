import sys, struct, zipfile
with zipfile.ZipFile(sys.argv[1]) as z:
    names=z.namelist()
    if len(names)!=len(set(names)) or z.testzip() is not None:sys.exit('corrupt or duplicate ZIP entry')
    if 'AndroidManifest.xml' not in names or 'classes.dex' not in names:sys.exit('missing manifest or bytecode')
    if any(n.endswith(('.obb','.apk')) for n in names):sys.exit('unexpected nested package')
    libs=[n for n in z.namelist() if n.startswith('lib/') and n.endswith('.so')]
    if not {'lib/arm64-v8a/libgodot_android.so','lib/arm64-v8a/libmonosgen-2.0.so'}<=set(libs):
        sys.exit('missing Godot ARM64 Mono')
    for n in libs:
        b=z.read(n)
        if not n.startswith('lib/arm64-v8a/') or b[:6]!=b'\x7fELF\x02\x01' or struct.unpack_from('<H',b,18)[0]!=183:
            sys.exit('unexpected architecture '+n)
        start=struct.unpack_from('<Q',b,32)[0]
        stride,count=struct.unpack_from('<HH',b,54)
        loads=0
        for i in range(count):
            kind,_,off,va,_,_,_,align=struct.unpack_from('<IIQQQQQQ',b,start+i*stride)
            if kind==1:
                loads+=1
                if align<16384 or align&(align-1) or (va-off)%align:sys.exit('unaligned '+n)
        if not loads:sys.exit('no load segments '+n)
        print(n,loads,'aligned LOAD segments')
