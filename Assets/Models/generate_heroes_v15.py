# generate_heroes_v15.py — regenera as partes do rig dos heróis (v15) em .obj.
# Fonte da verdade: ~/workspace/your_files/vila-do-paulo-v15.html
# (buildPaulo/buildThiago/buildFrancisco/buildBase/buildFrancisca/buildTimoteo
#  + heroBase/heroLimb/heroCape). Cores = hex exatos do navegador.
# Saída: Assets/Models/Rig/<heroi>/<Parte>.obj  (vértices relativos ao pivô)
#        Assets/Models/timoteo.obj e paulo.obj (inteiros, visuais novos)
#        Assets/Models/Rig/characters.mtl e Assets/Models/characters.mtl
# Uso: python3 generate_heroes_v15.py   (rode dentro de Assets/Models/)
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import objgen as G

HERE = os.path.dirname(os.path.abspath(__file__))       # Assets/Models/
RIG = os.path.join(HERE, 'Rig')

PIVOTS = {
    'Head': (0.0, 1.48, 0.0),
    'Torso': (0.0, 0.95, 0.0),
    'ArmL': (-0.29, 1.45, 0.0),
    'ArmR': (0.29, 1.45, 0.0),
    'LegL': (-0.11, 0.95, 0.0),
    'LegR': (0.11, 0.95, 0.0),
    'Cape': (0.0, 1.48, -0.15),
    'Robe': (0.0, 0.95, 0.0),
}

PARTS = {
    'francisco': ['Head', 'Torso', 'ArmL', 'ArmR', 'LegL', 'LegR', 'Cape'],
    'timoteo': ['Head', 'Torso', 'ArmL', 'ArmR', 'Cape', 'Robe'],
    'thiago': ['Head', 'Torso', 'ArmL', 'ArmR', 'LegL', 'LegR'],
    'paulo': ['Head', 'Torso', 'ArmL', 'ArmR', 'LegL', 'LegR'],
    'francisca': ['Head', 'Torso', 'ArmL', 'ArmR', 'Cape', 'Robe'],
    'base': ['Head', 'Torso', 'ArmL', 'ArmR', 'LegL', 'LegR'],
}

SKIN = 'skin'
EYE = '111111'
BOOT = '2a2118'
GOLD = 'd4a017'
WOOD = '4a3320'


def sc(tris, s):
    return G.scale(tris, s, s, s)


def at(mesh, color, tris, s, x, y, z):
    """Adiciona tris (coords locais do navegador) ao mesh, em coords absolutas."""
    mesh.add(color, G.xlate(sc(tris, s), x * s, y * s, z * s))


def put(mesh, color, tris, s, ax, ay, az):
    """Adiciona tris ao mesh; (ax,ay,az) já é a posição ABSOLUTA."""
    mesh.add(color, G.xlate(sc(tris, s), ax, ay, az))


def limb_mesh(color, skin, is_arm, W, S, ox, oy, oz):
    """heroLimb do navegador, em coords absolutas (origem do membro = ox,oy,oz)."""
    m = G.Mesh()
    r = 0.10 if is_arm else 0.13
    length = 0.5 if is_arm else 0.6
    cy = -0.28 if is_arm else -0.42
    put(m, color, G.cylinder(r, r, length, 20, 2), S, ox, oy + cy * S, oz)
    top_y = -0.03 if is_arm else -0.12
    bot_y = -0.53 if is_arm else -0.67  # perna: -0.67 p/ não afundar no chão
    put(m, color, G.sphere(r, 14, 10), S, ox, oy + top_y * S, oz)
    put(m, color, G.sphere(r, 14, 10), S, ox, oy + bot_y * S, oz)
    hand_r = 0.085 if is_arm else 0.13
    hand_y = -0.66 if is_arm else -0.67  # pé em -0.67 p/ a esfera não afundar no chão
    put(m, skin, G.sphere(hand_r, 14, 10), S, ox, oy + hand_y * S, oz)
    if not is_arm:
        put(m, BOOT, G.box(0.26 * W, 0.12, 0.34), S, ox, oy - 0.74 * S, oz + 0.04 * S)
    return m


def hero_base(o):
    """heroBase do navegador. Retorna dict parte -> Mesh em coords ABSOLUTAS."""
    W = o.get('wide', 1.0)
    sk, sh, pa, ha = o['skin'], o['shirt'], o['pants'], o['hair']
    S = 0.93 * o.get('scale', 1.0)
    sleeve = o.get('sleeve', sh)
    parts = {}

    # pernas (origem absoluta: x do pivô, y 0.80*S p/ a bota tocar o chão)
    for name, sx in (('LegL', -0.11), ('LegR', 0.11)):
        parts[name] = limb_mesh(pa, sk, False, W, S, sx, 0.80 * S, 0.0)

    # torso
    t = G.Mesh()
    torso = G.scale(G.cylinder(0.30 * W, 0.34 * W, 0.74, 26, 3), 1, 1, 0.62)
    at(t, sh, torso, S, 0, 1.17, 0)
    belt = G.rot_x(G.torus(0.32 * W, 0.035, 6, 20), math.pi / 2)
    at(t, WOOD, belt, S, 0, 0.86, 0)
    parts['Torso'] = t

    # cabeça (origem absoluta 1.74*S)
    h = G.Mesh()
    hy = 1.74 * S
    put(h, sk, G.sphere(0.19, 22, 16), S, 0, hy, 0)
    put(h, EYE, G.sphere(0.02, 12, 10), S, -0.07 * S, hy + 0.02 * S, 0.17 * S)
    put(h, EYE, G.sphere(0.02, 12, 10), S, 0.07 * S, hy + 0.02 * S, 0.17 * S)
    hair = G.sphere(0.20, 18, 12, math.pi * 0.78, math.pi * 1.44, 0, math.pi * 0.62)
    put(h, ha, hair, S, 0, hy + 0.05 * S, -0.03 * S)
    parts['Head'] = h

    # braços (origem absoluta: x do pivô, y 1.50*S)
    for name, sx in (('ArmL', -0.29), ('ArmR', 0.29)):
        parts[name] = limb_mesh(sleeve, sk, True, W, S, sx, 1.50 * S, 0.0)

    return parts, S, W


def cape_mesh(w, h, color, S, cy=1.05, cz=-0.24, shoulder_color=None,
              shoulders=True):
    """heroCape do navegador + ombreiras + gola, em coords absolutas.
    shoulders=False: sem ombreiras (Timóteo e Francisca não têm no navegador)."""
    m = G.Mesh()
    geo = G.plane(w, h, 14, 18, lambda x, y: 0.18 * (x / (w / 2.0)) ** 2 - 0.05)
    geo = G.rot_x(geo, 0.12)
    at(m, color, geo, S, 0, cy, cz)
    if shoulders:
        for sx in (-1, 1):
            at(m, shoulder_color or GOLD, G.sphere(0.19, 12, 10), S, sx * 0.42, 1.56, 0)
    collar = G.rot_x(G.torus(0.24, 0.04, 6, 16), math.pi / 2)
    at(m, color, collar, S, 0, 1.52, 0)
    return m


def robe_mesh(rt, rb, color, S):
    m = G.Mesh()
    at(m, color, G.cylinder(rt, rb, 1.0, 28, 4), S, 0, 0.52, 0)
    return m


def staff_mesh(wood, S, ox, oy, oz, orb_color, orb_r, with_prongs):
    """Cajado simples (v15): madeira escura, 3 faixas douradas, ponta dourada.
    ox,oy,oz = origem absoluta do braço; coords locais do navegador."""
    m = G.Mesh()

    def put2(color, tris, x, y, z):
        put(m, color, tris, S, ox + x * S, oy + y * S, oz + z * S)

    put2(wood, G.cylinder(0.03, 0.035, 1.9, 10), 0, -0.3, 0.12)
    for y in (0.35, -0.3, -0.9):
        put2(GOLD, G.cylinder(0.04, 0.04, 0.05, 12), 0, y, 0.12)
    put2(GOLD, G.rot_x(G.cone(0.04, 0.12, 10), math.pi), 0, -1.28, 0.12)
    if with_prongs:
        for sx, ang in ((-0.09, 0.35), (0.09, -0.35)):
            put2(wood, G.rot_z(G.cylinder(0.02, 0.02, 0.2, 8), ang), sx, 0.72, 0.12)
        put2(GOLD, G.torus(0.12, 0.02, 6, 16), 0, 0.62, 0.12)
        put2(orb_color, G.octahedron(0.13, 1), 0, 0.76, 0.12)
        put2(GOLD, G.cylinder(0.012, 0.012, 0.18, 6), 0.19, 0.56, 0.12)
        put2(GOLD, G.torus(0.055, 0.012, 6, 14), 0.19, 0.44, 0.12)
        put2('ff3050', G.sphere(0.05, 12, 10), 0.19, 0.44, 0.12)
    else:
        put2(GOLD, G.cylinder(0.09, 0.11, 0.09, 12), 0, 0.58, 0.12)
        put2(GOLD, G.torus(0.11, 0.018, 6, 16), 0, 0.62, 0.12)
        put2(orb_color, G.sphere(orb_r, 16, 12), 0, 0.74, 0.12)
    return m


def merge_into(dst, src):
    for color, tris in src.groups.items():
        dst.add(color, list(tris))


def relativize(mesh, pivot):
    mesh.transform(lambda t: G.xlate(t, -pivot[0], -pivot[1], -pivot[2]))
    return mesh


# ---------------- heróis ------------------------------------------------------
def build_francisco():
    o = dict(skin='e9c7a4', shirt='f0f0f0', pants='3a3a46', hair='e0c070',
             wide=1.15, scale=1.03, sleeve='f0f0f0')
    parts, S, W = hero_base(o)
    # cruz dourada + cruz vermelha no peito (ombreiras douradas vão na Capa)
    t = parts['Torso']
    at(t, GOLD, G.box(0.5, 0.52, 0.1), S, 0, 1.22, 0.2)
    at(t, 'b71c1c', G.box(0.08, 0.4, 0.04), S, 0, 1.22, 0.26)
    at(t, 'b71c1c', G.box(0.26, 0.08, 0.04), S, 0, 1.28, 0.26)
    # cavanhaque
    put(parts['Head'], 'e0c070', G.sphere(0.09, 12, 8), S, 0, 1.74 * S - 0.12 * S, 0.14 * S)
    # espada longa no braço direito
    arm = parts['ArmR']
    ox, oy = 0.29, 1.50 * S
    put(arm, 'cfd8e0', G.box(0.07, 0.02, 0.85), S, ox, oy - 0.66 * S, 0.5 * S)
    put(arm, 'cfd8e0', G.rot_x(G.cone(0.05, 0.18, 4), math.pi / 2), S,
        ox, oy - 0.66 * S, 1.0 * S)
    put(arm, GOLD, G.box(0.3, 0.06, 0.08), S, ox, oy - 0.66 * S, 0.06 * S)
    put(arm, WOOD, G.rot_x(G.cylinder(0.03, 0.03, 0.16, 12), math.pi / 2), S,
        ox, oy - 0.66 * S, -0.06 * S)
    put(arm, GOLD, G.sphere(0.045, 10, 8), S, ox, oy - 0.66 * S, -0.16 * S)
    # escudo redondo no braço esquerdo
    sh = parts['ArmL']
    put(sh, 'b71c1c', G.rot_z(G.cylinder(0.28, 0.28, 0.05, 24), math.pi / 2), S,
        -0.29, oy - 0.35 * S, 0)
    put(sh, GOLD, G.rot_y(G.torus(0.28, 0.03, 8, 24), math.pi / 2), S,
        -0.29, oy - 0.35 * S, 0)
    put(sh, GOLD, G.sphere(0.07, 12, 10), S, -0.29 - 0.04 * S, oy - 0.35 * S, 0)
    # capa vermelha
    parts['Cape'] = cape_mesh(0.62, 1.05, 'b71c1c', S)
    return parts


def build_timoteo():
    o = dict(skin='c98f62', shirt='4b1f78', pants='2d1048', hair='14101c',
             scale=0.98, sleeve='4b1f78')
    parts, S, W = hero_base(o)
    del parts['LegL'], parts['LegR']
    # manto roxo simples (sem faixa vermelha, sem amuleto)
    parts['Robe'] = robe_mesh(0.34, 0.5, '4b1f78', S)
    parts['Cape'] = cape_mesh(0.64, 1.1, '2d1048', S, cy=1.0, shoulders=False)
    # só um fecho dourado pequeno no colar
    at(parts['Torso'], GOLD, G.box(0.12, 0.05, 0.04), S, 0, 1.5, 0.2)
    # cabelo preto atrás + cavanhaque preto pequeno
    hy = 1.74 * S
    put(parts['Head'], '14101c', G.cylinder(0.16, 0.2, 0.5, 20, 2), S,
        0, hy - 0.28 * S, -0.2 * S)
    put(parts['Head'], '14101c', G.box(0.1, 0.12, 0.05), S, 0, hy - 0.14 * S, 0.18 * S)
    # dois livros na cintura: preto (combate) à esquerda, verde à direita
    t = parts['Torso']
    at(t, '111111', G.box(0.05, 0.24, 0.18), S, -0.26, 0.95, 0.08)
    at(t, 'e8e0c8', G.box(0.05, 0.22, 0.02), S, -0.26, 0.95, 0.17)
    at(t, '2e7d32', G.box(0.05, 0.24, 0.18), S, 0.26, 0.95, 0.08)
    at(t, 'e8e0c8', G.box(0.05, 0.22, 0.02), S, 0.26, 0.95, 0.17)
    # cajado simples: cristal roxo + orbe vermelho na correntinha dourada
    staff = staff_mesh('4a3320', S, 0.29, 1.50 * S, 0.0, 'b03cff', 0.13, True)
    merge_into(parts['ArmR'], staff)
    return parts


def build_thiago():
    o = dict(skin='c98f62', shirt='1d1d24', pants='2b2b33', hair='15110e',
             wide=1.25, scale=1.08, sleeve='c98f62')
    parts, S, W = hero_base(o)
    t = parts['Torso']
    at(t, 'b71c1c', G.box(0.2, 0.76, 0.38), S, 0, 1.17, 0)
    for sx in (-1, 1):
        at(t, '8a8a90', G.sphere(0.19, 12, 10), S, sx * 0.42, 1.56, 0)
    at(t, 'b71c1c', G.rot_x(G.torus(0.24, 0.05, 8, 20), math.pi / 2), S, 0, 1.5, 0)
    # joelheiras
    for name in ('LegL', 'LegR'):
        leg = parts[name]
        sx = -0.11 if name == 'LegL' else 0.11
        put(leg, '8a8a90', G.sphere(0.14, 12, 10), S, sx, 0.80 * S + 0.42 * S, 0.12 * S)
    # bandana / lenço vermelhos
    hy = 1.74 * S
    put(parts['Head'], 'd62828', G.box(0.4, 0.09, 0.4), S, 0, hy + 0.1 * S, 0)
    put(parts['Head'], 'd62828', G.box(0.1, 0.1, 0.1), S, 0, hy + 0.1 * S, -0.22 * S)
    put(parts['Head'], 'd62828', G.box(0.06, 0.24, 0.04), S, -0.05 * S, hy - 0.02 * S, -0.25 * S)
    put(parts['Head'], 'd62828', G.box(0.06, 0.24, 0.04), S, 0.05 * S, hy - 0.02 * S, -0.25 * S)
    # espadão nas costas (preso ao torso)
    sg = G.Mesh()
    at(sg, 'aeb6c2', G.box(0.16, 1.15, 0.04), S, 0, 0.4, 0)
    at(sg, 'aeb6c2', G.rot_x(G.cone(0.11, 0.22, 4), math.pi / 2), S, 0, 1.08, 0)
    at(sg, WOOD, G.box(0.3, 0.06, 0.07), S, 0, -0.2, 0)
    at(sg, '2b1a12', G.cylinder(0.035, 0.035, 0.22, 12), S, 0, -0.32, 0)
    at(sg, 'c8202a', G.cylinder(0.045, 0.045, 0.14, 12), S, 0, -0.28, 0)
    at(sg, GOLD, G.sphere(0.05, 12, 10), S, 0, -0.45, 0)
    sg.transform(lambda tr: G.rot_z(tr, 0.6))
    sg.transform(lambda tr: G.xlate(tr, 0.05 * S, 1.25 * S, -0.28 * S))
    merge_into(t, sg)
    return parts


def build_paulo():
    o = dict(skin='e0b08c', shirt='4a2a80', pants='1c1a26', hair='3a2418', scale=1.0)
    parts, S, W = hero_base(o)
    t = parts['Torso']
    at(t, '15101f', G.box(0.14, 0.76, 0.38), S, 0, 1.17, 0)
    at(t, 'c8202a', G.box(0.44, 0.16, 0.44), S, 0, 1.58, 0)
    at(t, 'c8202a', G.box(0.12, 0.46, 0.07), S, 0.14, 1.34, 0.2)
    at(t, '1b2a30', G.box(0.54, 0.05, 0.08), S, 0, 1.52, -0.2)
    at(t, '5a3416', G.sphere(0.11, 12, 10), S, -0.2, 0.86, 0.2)
    for k in (-1, 0, 1):
        at(t, GOLD, G.sphere(0.03, 10, 8), S, k * 0.08, 1.05 + k * 0.18, 0.21)
    # cabeça: chapéu, barba, brinco — SEM óculos (regra medieval)
    hy = 1.74 * S
    put(parts['Head'], '222a33', G.box(0.4, 0.07, 0.4), S, 0, hy + 0.14 * S, 0)
    put(parts['Head'], '2b1a12', G.box(0.3, 0.14, 0.06), S, 0, hy - 0.12 * S, 0.18 * S)
    put(parts['Head'], 'f0c040', G.box(0.05, 0.08, 0.05), S, -0.2 * S, hy - 0.04 * S, 0.02 * S)
    # violão nas costas (preso ao torso)
    gb = G.Mesh()
    body = G.scale(G.sphere(0.24, 20, 16), 1, 1.25, 0.35)
    at(gb, 'b5651d', body, S, 0, 0, 0)
    at(gb, '1a0f08', G.rot_y(G.disc(0.09, 20), math.pi), S, 0, 0.05, -0.085)
    at(gb, '5a3416', G.box(0.07, 0.6, 0.05), S, 0, 0.5, 0)
    at(gb, '2b1a12', G.box(0.09, 0.16, 0.06), S, 0, 0.82, 0)
    at(gb, '2b1a12', G.box(0.16, 0.04, 0.06), S, 0, -0.12, 0)
    for sx in (-1, 1):
        at(gb, GOLD, G.cylinder(0.02, 0.02, 0.08, 8), S, sx * 0.07, 0.82, 0)
    for i in range(6):
        at(gb, 'd8d8d8', G.cylinder(0.004, 0.004, 0.95, 5), S,
           -0.025 + i * 0.01, 0.35, -0.09)
    gb.transform(lambda tr: G.rot_z(tr, 0.25))
    gb.transform(lambda tr: G.xlate(tr, 0, 1.1 * S, -0.27 * S))
    merge_into(t, gb)
    return parts


def build_francisca():
    o = dict(skin='f2dccb', shirt='1f7a3b', pants='14502a', hair='0d0d12',
             scale=1.03, sleeve='14502a')
    parts, S, W = hero_base(o)
    del parts['LegL'], parts['LegR']
    parts['Robe'] = robe_mesh(0.34, 0.52, '2e9e4f', S)
    parts['Cape'] = cape_mesh(0.6, 1.0, '14502a', S, shoulders=False)
    # cabelo longo atrás
    hy = 1.74 * S
    put(parts['Head'], '0d0d12', G.cylinder(0.16, 0.20, 0.7, 20, 2), S,
        0, hy - 0.3 * S, -0.2 * S)
    put(parts['Head'], '0d0d12', G.sphere(0.17, 14, 10), S, 0, hy - 0.55 * S, -0.2 * S)
    # brincos ankh dourados (sem caveira, sem chama verde)
    for sx in (-1, 1):
        put(parts['Head'], GOLD, G.torus(0.035, 0.012, 6, 12), S,
            sx * 0.20 * S, hy - 0.04 * S, 0.02 * S)
    # cajado simples com orbe verde
    staff = staff_mesh('3a2a1a', S, 0.29, 1.50 * S, 0.0, '5dff8a', 0.11, False)
    merge_into(parts['ArmR'], staff)
    return parts


def build_base():
    o = dict(skin='e0b08c', shirt='d8d8d8', pants='555560', hair='3a2a1a',
             wide=1.1, scale=1.02, sleeve='d8d8d8')
    parts, S, W = hero_base(o)
    at(parts['Torso'], '8a8a90', G.box(0.5, 0.1, 0.1), S, 0, 1.22, 0.2)
    # espada simples no braço direito
    arm = parts['ArmR']
    ox, oy = 0.29, 1.50 * S
    put(arm, 'cfd8e0', G.box(0.06, 0.02, 0.7), S, ox, oy - 0.66 * S, 0.45 * S)
    put(arm, 'cfd8e0', G.rot_x(G.cone(0.045, 0.16, 4), math.pi / 2), S,
        ox, oy - 0.66 * S, 0.88 * S)
    put(arm, '8a8a90', G.box(0.24, 0.05, 0.06), S, ox, oy - 0.66 * S, 0.06 * S)
    put(arm, WOOD, G.rot_x(G.cylinder(0.028, 0.028, 0.14, 10), math.pi / 2), S,
        ox, oy - 0.66 * S, -0.05 * S)
    return parts


BUILDERS = {
    'francisco': build_francisco,
    'timoteo': build_timoteo,
    'thiago': build_thiago,
    'paulo': build_paulo,
    'francisca': build_francisca,
    'base': build_base,
}


def old_whole_colors():
    """Cores usadas pelos OBJs inteiros que NÃO serão regenerados."""
    colors = set()
    for name in ('francisco', 'thiago', 'francisca'):
        p = os.path.join(HERE, name + '.obj')
        if not os.path.exists(p):
            continue
        with open(p) as f:
            for ln in f:
                if ln.startswith('usemtl mat_'):
                    colors.add(ln.split('mat_')[1].strip().lower())
    return colors


def main():
    all_rig_colors = set()
    report = {}
    for hero, builder in BUILDERS.items():
        parts_abs = builder()   # coords absolutas
        # OBJ inteiro (só timoteo e paulo são regenerados)
        if hero in ('timoteo', 'paulo'):
            whole = G.Mesh()
            for part in PARTS[hero]:
                merge_into(whole, parts_abs[part])
            whole.write_obj(os.path.join(HERE, hero + '.obj'), hero, 'characters.mtl')
            report[hero + ' (inteiro)'] = whole.tris_total()
        # partes do rig (relativas ao pivô)
        total = 0
        for part in PARTS[hero]:
            mesh = relativize(parts_abs[part], PIVOTS[part])
            all_rig_colors |= set(mesh.colors())
            d = os.path.join(RIG, hero)
            os.makedirs(d, exist_ok=True)
            mesh.write_obj(os.path.join(d, part + '.obj'), part, '../characters.mtl')
            total += mesh.tris_total()
            report['%s/%s' % (hero, part)] = mesh.tris_total()
        report[hero + ' TOTAL'] = total
        print('%-10s %5d triângulos' % (hero, total))
    # materiais do rig
    rig_mtl = G.Mesh()
    rig_mtl.groups = {c: [] for c in all_rig_colors}
    rig_mtl.write_mtl(os.path.join(RIG, 'characters.mtl'))
    # materiais raiz: cores novas + cores dos inteiros não regenerados
    root_colors = set()
    for hero in ('timoteo', 'paulo'):
        p = os.path.join(HERE, hero + '.obj')
        with open(p) as f:
            for ln in f:
                if ln.startswith('usemtl mat_'):
                    root_colors.add(ln.split('mat_')[1].strip().lower())
    root_colors |= old_whole_colors()
    dummy = G.Mesh()
    dummy.groups = {c: [] for c in root_colors}
    dummy.write_mtl(os.path.join(HERE, 'characters.mtl'))
    print('Rig/characters.mtl: %d cores' % len(all_rig_colors))
    print('characters.mtl:     %d cores' % len(root_colors))
    print('OK')


if __name__ == '__main__':
    main()
