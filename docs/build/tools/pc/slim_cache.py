"""slim_cache.py FOLDER : makes a shader store that is shipped with a build lighter, as src/Slim.cs does for the player's own.

FOLDER is a shader_cache, or a folder that has one in it (Ascension_vN/warm). Every file is rewritten in place, once; what is light already, or of another
kind, stays as it is. Why: see src/Slim.cs. Needs nothing but Python.

    python3 slim_cache.py Ascension_v3/warm          on Praj's PC, in the folder "Claude Build", where a copy of this file lies
"""
import struct, sys, os, glob
# variants that this game never asks for, by their place in the second kind of file; the same list as in src/Slim.cs
NEVER = {0, 1, 2, 3, 4, 5, 8, 9, 10, 11, 16, 17, 18, 19}
def nothing(stage):
    w = [0x07230203, 0x00010300, 0, 6, 0]
    def op(code, *a): w.extend([(len(a) + 1) << 16 | code, *a])
    op(17, 1); op(14, 0, 1); op(15, 4 if stage else 0, 4, 0x6e69616d, 0)
    if stage: op(16, 4, 7)
    op(19, 2); op(33, 3, 2); op(54, 2, 4, 0, 3); op(248, 5); op(253); op(56); return struct.pack(f'<{len(w)}I', *w)
def lighter(b, never):
    _, kind, box, ver, _ = struct.unpack_from('<5I', b, 0)
    if (kind, box, ver) != (2, 0x43565053, 1): raise ValueError('another kind of store')
    n, = struct.unpack_from('<I', b, 32); sets, = struct.unpack_from('<I', b, 64); name, = struct.unpack_from('<I', b, 80); at = 84 + (name + 3) // 4 * 4
    for _ in range(sets): k, = struct.unpack_from('<I', b, at); at += 4 + k * 28
    if not never: r = bytearray(b[:at] + b[at + n * 16:]); struct.pack_into('<I', r, 32, 0); return bytes(r)
    pipe, = struct.unpack_from('<I', b, 36); o = b[:20] + struct.pack('<Q14I', 0, 0, 0, pipe, 0, 0, 0, 0, 0, 0, 0, 0, 0, 2, name) + b[84:84 + (name + 3) // 4 * 4] + struct.pack('<2I', 0, 1)
    for s in (0, 1): p = nothing(s); o += struct.pack('<4I', s, len(p), 0, 0) + p
    return o
def trim(d):
    if d[:4] != b'GDSC' or struct.unpack_from('<I', d, 4)[0] != 4 or struct.unpack_from('<I', d, 8)[0] not in (8, 20) or struct.unpack_from('<I', d, 48)[0] == 0: return None
    n, = struct.unpack_from('<I', d, 8); at = 12; o = bytearray(d[:12])
    for v in range(n): s, = struct.unpack_from('<I', d, at); b = lighter(d[at + 4:at + 4 + s], n == 20 and v in NEVER); at += 4 + s; o += struct.pack('<I', len(b)) + b
    return bytes(o) if at == len(d) else None
if __name__ == '__main__':
    if len(sys.argv) != 2: sys.exit(__doc__)
    l = [f for f in glob.glob(os.path.join(sys.argv[1], '**', '*.cache'), recursive=True) if 'SceneForwardClusteredShaderRD' in f]; a = z = done = 0
    for f in l:
        d = open(f, 'rb').read(); t = trim(d); a += len(d); z += len(t or d)
        if t: done += 1; open(f, 'wb').write(t)
    print(f'{done} of {len(l)} stored surfaces made lighter, {a / 1048576:.0f} MB to {z / 1048576:.0f}')
    # the engine throws a pipeline cache away at the start when its head does not fit its length. That happens when it was saved while pipelines were still being built and the game was then stopped
    for f in glob.glob(os.path.join(sys.argv[1], '**', 'vulkan', '*.cache'), recursive=True):
        size = os.path.getsize(f); magic, held = struct.unpack('<2I', open(f, 'rb').read(8)); print(f'pipeline cache {size / 1048576:.0f} MB: ' + ('whole' if magic == 869 and held + 48 == size else 'CUT OFF, the next start builds everything again: play once more and let the game close by itself'))
