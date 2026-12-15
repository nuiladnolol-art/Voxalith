"""Sample the grip surface in the exported VXM2; no Blender installation needed."""
import math
import struct
from pathlib import Path

def sub(a, b):
    return tuple(x-y for x, y in zip(a, b))

def dot(a, b):
    return sum(x*y for x, y in zip(a, b))

def cross(a, b):
    return a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0]

def hit(p, d, tri):
    q, b, c = tri
    u, v = sub(b, q), sub(c, q)
    h = cross(d, v)
    k = dot(u, h)
    if abs(k) < 1e-10:
        return None
    s = sub(p, q)
    a = dot(s, h)/k
    if not 0 <= a <= 1:
        return None
    r = cross(s, u)
    if not 0 <= dot(d, r)/k <= 1-a:
        return None
    t = dot(v, r)/k
    return t if t >= 0 else None

def check():
    total = 0
    minimum = math.inf
    with Path('assets/models/items.vxm').open('rb') as f:
        tag, count = struct.unpack('<4sH', f.read(6))
        if tag != b'VXM2':
            raise ValueError('Expected VXM2')
        for _ in range(count):
            ident, v, t, axis = struct.unpack('<HHHB', f.read(7))
            *anchor, radius = [s/30000 for s in struct.unpack('<hhhh', f.read(8))]
            points = [tuple(s/30000 for s in struct.unpack('<hhh', f.read(6))) for _ in range(v)]
            tris = [tuple(points[k] for k in struct.unpack('<HHHBBB', f.read(9))[:3]) for _ in range(t)]
            if axis == 0:
                continue
            total += 1
            # Directions along the grip-section facet normals and their diagonals.
            # Intersect all close surfaces; e.g. a pail has a steel core inside the wooden grip.
            # Very distant parts (the walls of the pail, for example) aren't in this section.
            for x in (-.075, -.035, .001, .035, .075):
                for k in range(16):
                    a = math.tau*k/16
                    u, w = math.cos(a), math.sin(a)
                    p = anchor.copy()
                    p[axis-1] += x
                    d = (0, u, w) if axis == 1 else (u, 0, w)
                    near = [dist*max(abs(u), abs(w)) for tri in tris
                            if (dist := hit(p, d, tri)) is not None and dist*max(abs(u), abs(w)) < radius*1.7]
                    if not near:
                        raise ValueError(f'Item {ident}: bare part at grip section {x:.3f}')
                    # Keep the small seam allowance used by DrawGripped.
                    clearance = radius + .0045 - max(near)
                    if clearance <= 0:
                        raise ValueError(f'Item {ident}: fingers enter grip by {-clearance:.4f}')
                    minimum = min(minimum, clearance)
        if f.read():
            raise ValueError('Trailing bytes')
    if total != 32:
        raise ValueError(f'Expected 32 marked grips, found {total}')
    print(f'{total} grips checked at 80 sample points each; min clearance {minimum:.4f} model units.')

if __name__ == '__main__':
    check()
