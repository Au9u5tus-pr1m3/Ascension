"""names.py SRC_FOLDER : every plain text name handed to the engine becomes a stored one (Nm.Of), so that a frame leaves no garbage behind. Prints what it changed. Safe to run again."""
import re, sys, os
root = sys.argv[1]; ONE = r'\b(SetInstanceShaderParameter|GetInstanceShaderParameter|SetShaderParameter|GetShaderParameter|IsActionPressed|IsActionJustPressed|IsActionJustReleased|IsActionReleased|GetActionStrength|IsAction|ActionPress|ActionRelease|HasMeta|GetMeta|SetMeta|IsInGroup|GlobalShaderParameterSet)\((@?"[^"{}\n]*")'; n = {}
for d, _, fs in os.walk(root):
    for f in fs:
        if not f.endswith('.cs') or f == 'Nm.cs': continue
        p = os.path.join(d, f); s = open(p, encoding='utf-8-sig').read(); q, a = re.subn(ONE, r'\1(Nm.Of(\2)', s)
        q, b = re.subn(r'\b(GetAxis)\(("[^"\n]*"), ("[^"\n]*")\)', r'\1(Nm.Of(\2), Nm.Of(\3))', q); q, c = re.subn(r'\b(GetVector)\(("[^"\n]*"), ("[^"\n]*"), ("[^"\n]*"), ("[^"\n]*")', r'\1(Nm.Of(\2), Nm.Of(\3), Nm.Of(\4), Nm.Of(\5)', q)
        if a + b + c: open(p, 'w', encoding='utf-8').write(q); n[os.path.relpath(p, root)] = a + b + c
print(sum(n.values()), 'names in', len(n), 'files')
