# objgen.py — geometria low-poly -> .obj (sem dependências externas).
# Convenção de winding: (b-a)x(c-a) aponta para FORA da superfície
# (mesma convenção dos .obj já existentes em Assets/Models/Rig/).
# Frente do modelo: +Z. Origem: chão (y=0). Unidades: metros.
import math
import os

TAU = math.pi * 2.0


def hex2rgb(h):
    h = h.lstrip('#')
    return (int(h[0:2], 16) / 255.0, int(h[2:4], 16) / 255.0, int(h[4:6], 16) / 255.0)


def mat_name(hexcolor):
    return 'mat_' + hexcolor.lower().lstrip('#')


# ---------------- transformações (tris = lista de ((x,y,z),(x,y,z),(x,y,z))) ----
def xlate(tris, dx, dy, dz):
    return [((a[0] + dx, a[1] + dy, a[2] + dz),
             (b[0] + dx, b[1] + dy, b[2] + dz),
             (c[0] + dx, c[1] + dy, c[2] + dz)) for (a, b, c) in tris]


def scale(tris, sx, sy, sz):
    return [((a[0] * sx, a[1] * sy, a[2] * sz),
             (b[0] * sx, b[1] * sy, b[2] * sz),
             (c[0] * sx, c[1] * sy, c[2] * sz)) for (a, b, c) in tris]


def rot_x(tris, ang):
    co, si = math.cos(ang), math.sin(ang)
    def f(p):
        return (p[0], p[1] * co - p[2] * si, p[1] * si + p[2] * co)
    return [(f(a), f(b), f(c)) for (a, b, c) in tris]


def rot_y(tris, ang):
    co, si = math.cos(ang), math.sin(ang)
    def f(p):
        return (p[0] * co + p[2] * si, p[1], -p[0] * si + p[2] * co)
    return [(f(a), f(b), f(c)) for (a, b, c) in tris]


def rot_z(tris, ang):
    co, si = math.cos(ang), math.sin(ang)
    def f(p):
        return (p[0] * co - p[1] * si, p[0] * si + p[1] * co, p[2])
    return [(f(a), f(b), f(c)) for (a, b, c) in tris]


def _quad(a, b, c, d):
    """Dois triângulos do quad a-b-c-d (ordem a->b->c->d), winding p/ fora
    quando a,b,c,d giram no sentido do cilindro (ver sphere/cyl)."""
    return [(a, c, b), (a, d, c)]


# ---------------- primitivas -------------------------------------------------
def box(w, h, d):
    x, y, z = w / 2.0, h / 2.0, d / 2.0
    # cada face: 4 cantos; triângulos (c0,c2,c1),(c0,c3,c2) dão normal p/ fora
    faces = [
        [(x, -y, -z), (x, -y, z), (x, y, z), (x, y, -z)],    # +X
        [(-x, -y, z), (-x, -y, -z), (-x, y, -z), (-x, y, z)],  # -X
        [(-x, y, -z), (x, y, -z), (x, y, z), (-x, y, z)],    # +Y
        [(-x, -y, z), (x, -y, z), (x, -y, -z), (-x, -y, -z)],  # -Y
        [(-x, -y, z), (-x, y, z), (x, y, z), (x, -y, z)],    # +Z
        [(x, -y, -z), (x, y, -z), (-x, y, -z), (-x, -y, -z)],  # -Z
    ]
    out = []
    for f in faces:
        out += [(f[0], f[2], f[1]), (f[0], f[3], f[2])]
    return out


def cylinder(rt, rb, h, seg, hseg=1):
    """Cilindro ao longo de Y, centrado na origem. rt = raio do topo."""
    out = []
    rings = []
    for j in range(hseg + 1):
        t = j / float(hseg)
        y = -h / 2.0 + t * h
        r = rb + (rt - rb) * t
        ring = [(r * math.cos(TAU * i / seg), y, r * math.sin(TAU * i / seg))
                for i in range(seg)]
        rings.append(ring)
    for j in range(hseg):
        for i in range(seg):
            i2 = (i + 1) % seg
            a, b = rings[j][i], rings[j][i2]
            d, c = rings[j + 1][i], rings[j + 1][i2]
            out += _quad(a, b, c, d)
    # tampa de cima (+Y): (centro, próximo, atual)
    ct = (0.0, h / 2.0, 0.0)
    for i in range(seg):
        i2 = (i + 1) % seg
        out.append((ct, rings[-1][i2], rings[-1][i]))
    # tampa de baixo (-Y): (centro, atual, próximo)
    cb = (0.0, -h / 2.0, 0.0)
    for i in range(seg):
        i2 = (i + 1) % seg
        out.append((cb, rings[0][i], rings[0][i2]))
    return out


def cone(r, h, seg):
    apex = (0.0, h / 2.0, 0.0)
    base = [(r * math.cos(TAU * i / seg), -h / 2.0, r * math.sin(TAU * i / seg))
            for i in range(seg)]
    out = []
    for i in range(seg):
        i2 = (i + 1) % seg
        out.append((apex, base[i2], base[i]))
    cb = (0.0, -h / 2.0, 0.0)
    for i in range(seg):
        i2 = (i + 1) % seg
        out.append((cb, base[i], base[i2]))
    return out


def sphere(r, wseg, hseg, phi_start=0.0, phi_len=TAU, theta_start=0.0, theta_len=math.pi):
    """Parametrização igual à SphereGeometry do THREE.js:
    x=-r*cos(phi)*sin(theta), y=r*cos(theta), z=r*sin(phi)*sin(theta)."""
    out = []
    # grade de vértices (linhas theta 0..hseg, colunas phi 0..wseg)
    grid = []
    for j in range(hseg + 1):
        th = theta_start + theta_len * j / float(hseg)
        row = []
        for i in range(wseg + 1):
            ph = phi_start + phi_len * i / float(wseg)
            row.append((-r * math.cos(ph) * math.sin(th),
                        r * math.cos(th),
                        r * math.sin(ph) * math.sin(th)))
        grid.append(row)
    top_pole = abs(math.sin(theta_start)) < 1e-9
    bot_pole = abs(math.sin(theta_start + theta_len)) < 1e-9
    for j in range(hseg):
        for i in range(wseg):
            a, b = grid[j][i], grid[j][i + 1]
            d, c = grid[j + 1][i], grid[j + 1][i + 1]
            if j == 0 and top_pole:
                out.append((a, d, c))          # leque do polo superior
            elif j == hseg - 1 and bot_pole:
                out.append((a, c, b))          # leque do polo inferior
            else:
                out += _quad(a, b, c, d)
    return out


def torus(R, tube, radial_seg, tubular_seg):
    """Toro no plano XY (eixo Z), como a TorusGeometry do THREE.js."""
    out = []
    grid = []
    for j in range(tubular_seg + 1):
        u = TAU * j / tubular_seg
        row = []
        for i in range(radial_seg + 1):
            v = TAU * i / radial_seg
            row.append(((R + tube * math.cos(v)) * math.cos(u),
                        (R + tube * math.cos(v)) * math.sin(u),
                        tube * math.sin(v)))
        grid.append(row)
    for j in range(tubular_seg):
        for i in range(radial_seg):
            a, b = grid[j][i], grid[j][i + 1]
            d, c = grid[j + 1][i], grid[j + 1][i + 1]
            out += _quad(a, b, c, d)
    return out


def disc(r, seg):
    """Círculo no plano XY, normal +Z (CircleGeometry do THREE.js)."""
    out = []
    ring = [(r * math.cos(TAU * i / seg), r * math.sin(TAU * i / seg), 0.0)
            for i in range(seg)]
    c = (0.0, 0.0, 0.0)
    for i in range(seg):
        i2 = (i + 1) % seg
        out.append((c, ring[i], ring[i2]))
    return out


def octahedron(r, detail=1):
    top = (0.0, r, 0.0)
    bot = (0.0, -r, 0.0)
    px, nx = (r, 0.0, 0.0), (-r, 0.0, 0.0)
    pz, nz = (0.0, 0.0, r), (0.0, 0.0, -r)
    tris = [(top, pz, px), (top, px, nz), (top, nz, nx), (top, nx, pz),
            (bot, px, pz), (bot, pz, nx), (bot, nx, nz), (bot, nz, px)]

    def mid(p, q):
        m = ((p[0] + q[0]) / 2.0, (p[1] + q[1]) / 2.0, (p[2] + q[2]) / 2.0)
        n = math.sqrt(m[0] ** 2 + m[1] ** 2 + m[2] ** 2) or 1.0
        return (m[0] * r / n, m[1] * r / n, m[2] * r / n)

    for _ in range(detail):
        new = []
        for (a, b, c) in tris:
            ab, bc, ca = mid(a, b), mid(b, c), mid(c, a)
            new += [(a, ab, ca), (ab, b, bc), (ca, bc, c), (ab, bc, ca)]
        tris = new
    return tris


def plane(w, h, wseg, hseg, zfn):
    """Grade no plano XY; z = zfn(x, y). Normal +Z."""
    out = []
    grid = []
    for j in range(hseg + 1):
        y = -h / 2.0 + h * j / hseg
        row = []
        for i in range(wseg + 1):
            x = -w / 2.0 + w * i / wseg
            row.append((x, y, zfn(x, y)))
        grid.append(row)
    for j in range(hseg):
        for i in range(wseg):
            a, b = grid[j][i], grid[j][i + 1]
            d, c = grid[j + 1][i], grid[j + 1][i + 1]
            out.append((a, b, c))
            out.append((a, c, d))
    return out


# ---------------- malha / escrita ------------------------------------------------
class Mesh(object):
    """Coleção de triângulos por material (cor hex)."""

    def __init__(self):
        self.groups = {}   # hex -> [tris]

    def add(self, hexcolor, tris):
        if not tris:
            return
        self.groups.setdefault(hexcolor.lower(), []).extend(tris)

    def add_at(self, hexcolor, tris, x, y, z):
        self.add(hexcolor, xlate(tris, x, y, z))

    def tris_total(self):
        return sum(len(t) for t in self.groups.values())

    def colors(self):
        return sorted(self.groups.keys())

    def bbox(self):
        mn = [1e9, 1e9, 1e9]
        mx = [-1e9, -1e9, -1e9]
        for tris in self.groups.values():
            for tri in tris:
                for p in tri:
                    for k in range(3):
                        mn[k] = min(mn[k], p[k])
                        mx[k] = max(mx[k], p[k])
        return mn, mx

    def transform(self, fn):
        for k in self.groups:
            self.groups[k] = fn(self.groups[k])

    def write_obj(self, path, name, mtllib):
        verts = {}
        vlist = []
        lines = ['mtllib ' + mtllib, 'o ' + name]
        faces_by_mat = {}
        for mat in sorted(self.groups.keys()):
            fl = []
            for (a, b, c) in self.groups[mat]:
                idx = []
                for p in a, b, c:
                    key = (round(p[0], 4), round(p[1], 4), round(p[2], 4))
                    i = verts.get(key)
                    if i is None:
                        vlist.append(key)
                        i = len(vlist)
                        verts[key] = i
                    idx.append(i)
                fl.append(idx)
            faces_by_mat[mat] = fl
        for v in vlist:
            lines.append('v %.4f %.4f %.4f' % v)
        for mat in sorted(faces_by_mat.keys()):
            lines.append('usemtl ' + mat_name(mat))
            for (a, b, c) in faces_by_mat[mat]:
                lines.append('f %d %d %d' % (a, b, c))
        with open(path, 'w') as f:
            f.write('\n'.join(lines) + '\n')
        return len(vlist)

    def write_mtl(self, path, extra_colors=()):
        colors = set(self.colors()) | set(c.lower() for c in extra_colors)
        lines = []
        for c in sorted(colors):
            r, g, b = hex2rgb(c)
            lines.append('newmtl ' + mat_name(c))
            lines.append('Kd %.3f %.3f %.3f' % (r, g, b))
            lines.append('illum 1')
            lines.append('')
        with open(path, 'w') as f:
            f.write('\n'.join(lines))
        return sorted(colors)


def count_tris(path):
    n = 0
    with open(path) as f:
        for ln in f:
            if ln.startswith('f '):
                n += 1
    return n
