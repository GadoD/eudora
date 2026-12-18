# generate_monsters.py — gera os 25 monstros low-poly em .obj.
# Fonte da verdade: ~/workspace/your_files/vila-do-paulo-v15.html
# (buildSlime/buildGoblin/buildKnight/buildBat/buildWolf/buildOrc/buildGolem/
#  buildEsqueleto/buildBruxa/buildAranha/buildTroll/buildBoss + humanoid).
# Cada modelo é construído nas coords do navegador (escala de grupo = 1) e
# depois normalizado para a altura `h` do ETYPES da v15. Origem no chão,
# frente +Z. Saída: Assets/Models/Monsters/<tipo>.obj + monsters.mtl
# Uso: python3 generate_monsters.py   (rode dentro de Assets/Models/Monsters/)
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import objgen as G

HERE = os.path.dirname(os.path.abspath(__file__))       # Assets/Models/Monsters/

# tipo -> (nome, altura h da v15)
MONSTERS = {
    'slime': ('Slime', 1.5),
    'goblin': ('Goblin', 2.0),
    'knight': ('Cavaleiro Sombrio', 3.0),
    'morcego': ('Morcego Sombrio', 2.2),
    'lobo': ('Lobo Cinzento', 2.2),
    'orc': ('Orc Brutal', 2.6),
    'golem': ('Golem de Pedra', 3.4),
    'colosso': ('Colosso das Montanhas', 5.2),
    'dragao': ('Dragão de Cinzas', 5.6),
    'rainha': ('Rainha Aranha', 3.4),
    'reitroll': ('Rei Troll Ancestral', 5.0),
    'esqueleto': ('Esqueleto Guerreiro', 2.2),
    'bruxa': ('Bruxa Sombria', 2.4),
    'aranha': ('Aranha Gigante', 2.0),
    'troll': ('Troll das Cavernas', 3.8),
    'javali': ('Javali Selvagem', 1.8),
    'serpente': ('Serpente do Brejo', 1.6),
    'minotauro': ('Minotauro', 3.4),
    'necromante': ('Necromante', 2.6),
    'golemgelo': ('Golem de Gelo', 3.6),
    'vampiro': ('Vampiro Menor', 2.6),
    'hidra': ('Hidra do Lago', 5.4),
    'lich': ('Lich Ancestral', 4.2),
    'fenix': ('Fenix de Brasas', 4.8),
    'tita': ('Tita da Terra', 6.2),
}


# ---------------- helpers (coords do navegador, escala de grupo = 1) ------------
class B(object):
    def __init__(self):
        self.m = G.Mesh()

    def put(self, color, tris, x, y, z, rx=0.0, ry=0.0, rz=0.0):
        if rx:
            tris = G.rot_x(tris, rx)
        if ry:
            tris = G.rot_y(tris, ry)
        if rz:
            tris = G.rot_z(tris, rz)
        self.m.add(color, G.xlate(tris, x, y, z))

    def box(self, color, w, h, d, x, y, z, rx=0.0, ry=0.0, rz=0.0):
        self.put(color, G.box(w, h, d), x, y, z, rx, ry, rz)

    def sph(self, color, r, x, y, z, ws=12, hs=10):
        self.put(color, G.sphere(r, ws, hs), x, y, z)

    def cyl(self, color, rt, rb, h, x, y, z, seg=10, rx=0.0, ry=0.0, rz=0.0):
        self.put(color, G.cylinder(rt, rb, h, seg), x, y, z, rx, ry, rz)

    def cone(self, color, r, h, x, y, z, seg=10, rx=0.0, ry=0.0, rz=0.0):
        self.put(color, G.cone(r, h, seg), x, y, z, rx, ry, rz)

    def armR(self, W):
        return (0.31 * W + 0.11, 1.5, 0.0)

    def at_armR(self, color, tris, W, x, y, z, rx=0.0, ry=0.0, rz=0.0):
        ox, oy, oz = self.armR(W)
        self.put(color, tris, ox + x, oy + y, oz + z, rx, ry, rz)

    def at_head(self, color, tris, x, y, z, rx=0.0, ry=0.0, rz=0.0):
        self.put(color, tris, x, 1.74 + y, z, rx, ry, rz)


def humanoid(b, o):
    """humanoid() do navegador (escala de grupo = 1). Retorna W."""
    W = o.get('wide', 1.0)
    sk, sh, pa, ha = o['skin'], o['shirt'], o['pants'], o['hair']
    for sx in (-0.17 * W, 0.17 * W):
        b.box(pa, 0.24 * W, 0.8, 0.26, sx, 0.4, 0)
        b.box(o.get('shoes', '2a2118'), 0.26 * W, 0.12, 0.34, sx, 0.06, 0.04)
    b.box(sh, 0.62 * W, 0.74, 0.36, 0, 1.17, 0)
    b.box(sk, 0.36, 0.38, 0.36, 0, 1.74, 0)
    b.box(ha, 0.38, 0.12, 0.38, 0, 1.94, -0.01)
    b.box(ha, 0.38, 0.3, 0.1, 0, 1.76, -0.15)
    ec = o.get('eye', '1a1a1a')
    b.box(ec, 0.07, 0.07, 0.04, -0.09, 1.77, 0.185)
    b.box(ec, 0.07, 0.07, 0.04, 0.09, 1.77, 0.185)
    for sx in (-(0.31 * W + 0.11), 0.31 * W + 0.11):
        b.box(o.get('sleeve', sh), 0.2, 0.62, 0.22, sx, 1.22, 0)
        b.box(sk, 0.17, 0.17, 0.19, sx, 0.84, 0)
    return W


def club(b, W, wood, head_color, head_size, arm_y=-0.7, head_y=-1.05, z=0.25,
         shaft_w=0.1, shaft_h=0.6):
    b.at_armR(wood, G.box(shaft_w, shaft_h, shaft_w), W, 0, arm_y, z)
    b.at_armR(head_color, G.box(head_size, head_size, head_size), W,
              0, head_y, z)


# ---------------- monstros -------------------------------------------------------
def build_slime():
    b = B()
    body = G.scale(G.sphere(0.75, 14, 10), 0.95, 1.0, 0.95)
    b.put('4cd964', body, 0, 0.75, 0)
    for sx in (-1, 1):
        b.sph('ffffff', 0.12, sx * 0.25, 1.17, 0.55)
        b.sph('111111', 0.06, sx * 0.25, 1.17, 0.65)
    return b.m


def build_goblin():
    b = B()
    W = humanoid(b, dict(skin='78b13f', shirt='6b4a2a', pants='4a3320',
                         hair='3b5a1a', eye='ffe44d', scale=0.74, shoes='2a1a10'))
    for sx in (-1, 1):
        b.at_head('78b13f', G.box(0.24, 0.08, 0.06), sx * 0.3, 0.06, 0,
                  rz=sx * 0.3)
    club(b, W, '5a3a1a', '4a2e14', 0.22)
    return b.m


def build_knight():
    b = B()
    W = humanoid(b, dict(skin='15151b', shirt='2a2a38', pants='1b1b26',
                         hair='15151b', eye='ff2222', wide=1.3, scale=1.22,
                         sleeve='2a2a38', shoes='111116'))
    for sx in (-1, 1):
        b.box('3b3b4f', 0.34, 0.2, 0.38, sx * (0.31 * 1.3 + 0.11), 1.58, 0)
    b.at_head('2f2f40', G.box(0.42, 0.22, 0.42), 0, 0.22, 0)
    b.at_head('b3122b', G.box(0.08, 0.16, 0.4), 0, 0.38, 0)
    b.box('1a1a26', 0.6, 1.2, 0.05, 0, 1.0, -0.24)
    b.at_armR('777788', G.box(0.1, 0.12, 1.4), W, 0, -0.66, 0.8)
    b.at_armR('3b3b4f', G.box(0.4, 0.08, 0.1), W, 0, -0.66, 0.15)
    return b.m


def build_morcego():
    b = B()
    W = humanoid(b, dict(skin='3a2a4a', shirt='2a1a3a', pants='2a1a3a',
                         hair='1a1026', eye='ff2222', wide=0.7, scale=0.72,
                         sleeve='2a1a3a', shoes='1a1026'))
    for sx in (-1, 1):
        b.box('4a2a6a', 0.9, 0.06, 0.5, sx * 0.6, 1.45, 0, rz=sx * 0.35)
        b.at_head('3a2a4a', G.box(0.2, 0.08, 0.06), sx * 0.14, 0.08, 0)
    return b.m


def build_lobo():
    b = B()
    W = humanoid(b, dict(skin='8a8a90', shirt='6a6a72', pants='4a4a52',
                         hair='5a5a62', eye='ffaa00', wide=1.05, scale=0.95,
                         sleeve='6a6a72', shoes='3a3a42'))
    for sx in (-1, 1):
        b.at_head('5a5a62', G.box(0.12, 0.22, 0.06), sx * 0.13, 0.26, 0,
                  rz=-sx * 0.25)
    b.at_head('6a6a72', G.box(0.16, 0.12, 0.2), 0, -0.08, 0.2)
    b.box('5a5a62', 0.12, 0.5, 0.12, 0, 0.7, -0.28, rx=0.6)
    return b.m


def build_orc():
    b = B()
    W = humanoid(b, dict(skin='5a8a3a', shirt='4a2a1a', pants='2a1a10',
                         hair='1a2a10', eye='ffe44d', wide=1.35, scale=1.12,
                         sleeve='4a2a1a', shoes='2a1a10'))
    for sx in (-1, 1):
        b.box('6a6a72', 0.3, 0.16, 0.34, sx * (0.31 * 1.35 + 0.11), 1.56, 0)
        b.at_head('ffffff', G.box(0.14, 0.1, 0.06), sx * 0.08, -0.12, 0.19)
    club(b, W, '5a3a1a', '3a2a1a', 0.24, shaft_h=0.7)
    return b.m


def build_golem():
    b = B()
    W = humanoid(b, dict(skin='8a8a90', shirt='7a7a82', pants='6a6a72',
                         hair='8a8a90', eye='40e0ff', wide=1.5, scale=1.3,
                         sleeve='7a7a82', shoes='5a5a62'))
    for sx in (-1, 1):
        b.box('9a9aa2', 0.36, 0.22, 0.4, sx * (0.31 * 1.5 + 0.11), 1.58, 0)
    b.at_head('9a9aa2', G.box(0.5, 0.2, 0.44), 0, 0.2, 0)
    b.sph('40e0ff', 0.12, 0, 1.35, 0.1)
    club(b, W, '5a5a62', '7a7a82', 0.3, arm_y=-0.7, head_y=-1.1, z=0.3,
         shaft_w=0.12, shaft_h=0.8)
    return b.m


def build_esqueleto():
    b = B()
    W = humanoid(b, dict(skin='e8e6d8', shirt='d8d6c6', pants='c4c2b2',
                         hair='e8e6d8', eye='33ff77', wide=0.8, scale=1.0,
                         sleeve='d8d6c6', shoes='c4c2b2'))
    b.at_armR('aaa898', G.box(0.07, 0.07, 0.7), W, 0, -0.66, 0.4)
    club(b, W, 'aaa898', '8a8a80', 0.22)
    b.box('6a6a72', 0.6, 0.9, 0.05, 0, 1.0, -0.24)
    return b.m


def build_bruxa():
    b = B()
    W = humanoid(b, dict(skin='d8b8e0', shirt='2a1048', pants='1a0a30',
                         hair='ffffff', eye='40ff40', wide=0.9, scale=1.0,
                         sleeve='2a1048', shoes='1a0a30'))
    b.at_head('2a1048', G.cone(0.32, 0.7, 10), 0, 0.5, 0)
    b.at_armR('4a3320', G.cylinder(0.03, 0.03, 1.7, 6), W, 0, -0.3, 0.12)
    b.at_armR('40ff40', G.sphere(0.13, 12, 10), W, 0, 0.6, 0.12)
    return b.m


def build_aranha(abdomen_color='2a2a38', leg_color='1a1a22', eye='ff2222',
                 skin='1a1a22', shirt='2a2a38', abdomen_r=0.45):
    b = B()
    W = humanoid(b, dict(skin=skin, shirt=shirt, pants=skin, hair=skin,
                         eye=eye, wide=1.1, scale=0.9, sleeve=shirt,
                         shoes=skin))
    b.sph(abdomen_color, abdomen_r, 0, 1.1, -0.3, ws=14, hs=10)
    for sx in (-1, 1):
        for i in range(3):
            b.box(leg_color, 0.06, 0.06, 0.9, sx * 0.5, 0.9 + i * 0.15, -0.2,
                  ry=sx * (0.5 + i * 0.3))
    return b.m


def build_troll(club_size=0.36, crown=False):
    b = B()
    W = humanoid(b, dict(skin='7a9a5a', shirt='3a2a1a', pants='2a1a10',
                         hair='2a3a1a', eye='ffaa00', wide=1.6, scale=1.45,
                         sleeve='3a2a1a', shoes='2a1a10'))
    for sx in (-1, 1):
        b.box('8a8a90', 0.4, 0.24, 0.42, sx * (0.31 * 1.6 + 0.11), 1.58, 0)
    if crown:
        b.at_head('d4a017', G.cylinder(0.32, 0.36, 0.3, 8), 0, 0.32, 0)
        for sx in (-0.2, 0.0, 0.2):
            b.at_head('d4a017', G.cone(0.07, 0.2, 6), sx, 0.55, 0)
        club(b, W, '5a3a1a', '4a3320', 0.5, arm_y=-0.7, head_y=-1.3, z=0.3,
             shaft_w=0.2, shaft_h=1.2)
    else:
        club(b, W, '5a3a1a', '4a3320', club_size, arm_y=-0.7, head_y=-1.2,
             z=0.3, shaft_w=0.14, shaft_h=0.9)
    return b.m


def build_colosso(skin='9a8a7a', shirt='5a3a2a', pants='3a2a1a', hair='2a1a10',
                  eye='ff2222', pauldron='8a8a90', crown='d4a017',
                  spike='d4a017', plate='8a8a90', core='ff2222',
                  wings=False):
    b = B()
    W = humanoid(b, dict(skin=skin, shirt=shirt, pants=pants, hair=hair,
                         eye=eye, wide=1.7, scale=2.1, sleeve=shirt,
                         shoes='2a1a10'))
    for sx in (-1, 1):
        b.box(pauldron, 0.5, 0.3, 0.55, sx * (0.31 * 1.7 + 0.11), 1.58, 0)
    b.at_head(crown, G.box(0.6, 0.3, 0.6), 0, 0.24, 0)
    b.at_head(spike, G.cylinder(0.08, 0.08, 0.3, 6), -0.2, 0.42, 0)
    b.at_head(spike, G.cylinder(0.08, 0.08, 0.3, 6), 0.2, 0.42, 0)
    b.at_head(spike, G.cylinder(0.08, 0.08, 0.4, 6), 0, 0.46, 0)
    b.box(plate, 0.7, 1.2, 0.06, 0, 1.0, -0.26)
    club(b, W, '4a3320', '6a6a72', 0.5, arm_y=-0.7, head_y=-1.5, z=0.35,
         shaft_w=0.16, shaft_h=1.6)
    b.sph(core, 0.18, 0, 1.4, 0.15)
    if wings:
        for sx in (-1, 1):
            b.box('5a2a2a', 1.0, 0.08, 0.8, sx * 0.95, 1.6, -0.35, rz=sx * 0.35)
            b.at_head('8a8a90', G.cone(0.06, 0.25, 6), sx * 0.15, 0.3, 0,
                      rz=-sx * 0.4)
    return b.m


def build_javali():
    b = B()
    body = G.scale(G.sphere(0.62, 14, 10), 0.9, 0.85, 1.35)
    b.put('6b4a2a', body, 0, 0.78, -0.1)
    b.sph('7a5636', 0.42, 0, 0.82, 0.72)
    b.cyl('4a3320', 0.2, 0.24, 0.32, 0, 0.72, 1.08, seg=10, rx=1.57)
    for sx in (-1, 1):
        b.sph('111111', 0.06, sx * 0.2, 0.98, 1.02)
        b.cone('5a3a1a', 0.12, 0.28, sx * 0.28, 1.22, 0.62, seg=6, rz=-sx * 0.35)
        b.cone('ffffff', 0.07, 0.34, sx * 0.24, 0.62, 1.12, seg=6, rx=-0.5, rz=-sx * 0.35)
        for z in (0.48, -0.58):
            b.cyl('4a3320', 0.11, 0.13, 0.62, sx * 0.34, 0.31, z, seg=8)
    for i in range(5):
        b.cone('3b2a1a', 0.11, 0.34, 0, 1.3, 0.45 - i * 0.28, seg=6, rx=-0.35)
    b.cyl('4a3320', 0.04, 0.06, 0.5, 0, 0.85, -0.95, seg=6, rx=0.8)
    return b.m


def build_serpente():
    b = B()
    for i, (x, z, r) in enumerate([(0, -0.45, 0.62), (0.28, -0.1, 0.52), (-0.18, 0.22, 0.44)]):
        coil = G.scale(G.sphere(r, 14, 10), 1.15, 0.48, 1.15)
        b.put('2e8b57' if i % 2 == 0 else '3cb371', coil, x, 0.28 + i * 0.16, z)
    b.cyl('2e8b57', 0.2, 0.3, 1.05, 0, 0.95, 0.28, seg=10, rx=-0.28)
    head = G.scale(G.sphere(0.34, 14, 10), 0.9, 0.75, 1.25)
    b.put('3cb371', head, 0, 1.52, 0.48)
    for sx in (-1, 1):
        b.sph('ffe44d', 0.07, sx * 0.16, 1.62, 0.78)
        b.cone('ffffff', 0.045, 0.2, sx * 0.13, 1.34, 0.82, seg=6, rx=3.14)
    b.box('ff3355', 0.05, 0.03, 0.34, 0, 1.43, 0.98)
    b.cone('2e8b57', 0.16, 0.7, 0.55, 0.3, -0.72, seg=8, rx=1.2, rz=-0.5)
    return b.m


def build_minotauro():
    b = B()
    W = humanoid(b, dict(skin='8a5a3a', shirt='4a2a1a', pants='2a1a10',
                         hair='5a3a1a', eye='ffaa00', wide=1.45, scale=1.25,
                         sleeve='8a5a3a', shoes='2a1a10'))
    b.at_head('6b4423', G.box(0.5, 0.42, 0.55), 0, 0.02, 0.08)
    b.at_head('4a3320', G.box(0.36, 0.24, 0.28), 0, -0.1, 0.38)
    for sx in (-1, 1):
        b.at_head('e8e0c8', G.cone(0.11, 0.62, 8), sx * 0.42, 0.28, 0, rz=-sx * 1.15)
        b.at_head('5a3a1a', G.box(0.24, 0.1, 0.08), sx * 0.34, 0.02, 0, rz=sx * 0.25)
    b.at_head('d4a017', G.cylinder(0.13, 0.13, 0.05, 10), 0, -0.24, 0.52, rx=1.57)
    b.at_armR('5a3a1a', G.cylinder(0.05, 0.05, 1.25, 8), W, 0, -0.55, 0.25)
    b.at_armR('9aa2b2', G.box(0.08, 0.55, 0.42), W, 0, -0.05, 0.42)
    return b.m


def build_necromante():
    b = B()
    W = humanoid(b, dict(skin='cfd8c8', shirt='241536', pants='180f28',
                         hair='241536', eye='40ff9a', wide=0.95, scale=1.05,
                         sleeve='241536', shoes='120a1e'))
    b.cyl('241536', 0.3, 0.58, 1.05, 0, 0.55, 0, seg=12)
    b.at_head('180f28', G.cone(0.34, 0.72, 10), 0, 0.42, -0.04)
    b.at_armR('4a3320', G.cylinder(0.035, 0.035, 1.9, 6), W, 0, -0.25, 0.14)
    b.at_armR('e8e6d8', G.sphere(0.17, 12, 10), W, 0, 0.78, 0.14)
    b.at_armR('40ff9a', G.sphere(0.09, 10, 8), W, 0, 0.78, 0.28)
    b.sph('40ff9a', 0.11, 0, 1.28, 0.24)
    return b.m


def build_golemgelo():
    b = B()
    W = humanoid(b, dict(skin='a8d8f0', shirt='7ab8dd', pants='5a96bd',
                         hair='dff4ff', eye='00cfff', wide=1.5, scale=1.3,
                         sleeve='7ab8dd', shoes='4a7a9a'))
    for sx in (-1, 1):
        b.cone('dff4ff', 0.24, 0.72, sx * (0.31 * 1.5 + 0.11), 1.82, 0, seg=6, rz=-sx * 0.35)
        b.cone('a8d8f0', 0.16, 0.5, sx * 0.28, 1.25, -0.28, seg=6, rx=-0.5)
    b.at_head('dff4ff', G.cone(0.2, 0.55, 6), 0, 0.48, 0)
    b.sph('00cfff', 0.15, 0, 1.32, 0.24)
    club(b, W, '5a96bd', 'dff4ff', 0.34, arm_y=-0.7, head_y=-1.15, z=0.3,
         shaft_w=0.12, shaft_h=0.85)
    return b.m


def build_vampiro():
    b = B()
    W = humanoid(b, dict(skin='e8d8d8', shirt='2a0f1e', pants='180a14',
                         hair='111111', eye='ff2244', wide=0.95, scale=1.05,
                         sleeve='2a0f1e', shoes='0d060b'))
    b.box('4a0f28', 0.78, 1.35, 0.07, 0, 0.95, -0.3, rx=0.12)
    for sx in (-1, 1):
        b.box('3a1a34', 0.95, 0.06, 0.55, sx * 0.68, 1.42, -0.18, rz=sx * 0.42, ry=-sx * 0.25)
        b.at_head('ffffff', G.cone(0.045, 0.2, 6), sx * 0.09, -0.18, 0.2, rx=3.14)
        b.at_head('111111', G.box(0.1, 0.3, 0.06), sx * 0.24, 0.18, 0, rz=-sx * 0.3)
    b.at_head('8a1030', G.cylinder(0.3, 0.42, 0.32, 10), 0, 0.18, -0.08)
    b.sph('ff2244', 0.09, 0, 1.3, 0.24)
    return b.m


def build_hidra():
    b = B()
    body = G.scale(G.sphere(0.85, 16, 12), 1.05, 0.9, 1.35)
    b.put('1f7a6d', body, 0, 0.95, -0.25)
    for sx in (-1, 1):
        for z in (0.35, -0.75):
            b.cyl('17685c', 0.2, 0.26, 0.85, sx * 0.62, 0.42, z, seg=10)
            b.box('17685c', 0.42, 0.16, 0.55, sx * 0.62, 0.08, z + 0.12)
    for i, x in enumerate((-0.55, 0, 0.55)):
        top_y = 2.05 + (0.35 if i == 1 else 0)
        b.cyl('249e8c', 0.2, 0.3, 1.35, x, 1.55, 0.35, seg=10, rz=-x * 0.55, rx=-0.18)
        head = G.scale(G.sphere(0.36, 14, 10), 0.9, 0.78, 1.3)
        b.put('2db39e', head, x * 1.35, top_y, 0.58)
        for sx in (-1, 1):
            b.sph('ffe44d', 0.065, x * 1.35 + sx * 0.17, top_y + 0.1, 0.92)
            b.cone('ffffff', 0.045, 0.2, x * 1.35 + sx * 0.13, top_y - 0.2, 0.95, seg=6, rx=3.14)
        b.cone('17685c', 0.13, 0.42, x * 1.35, top_y + 0.36, 0.42, seg=6, rx=-0.35)
    b.cone('17685c', 0.32, 1.5, 0, 0.75, -1.55, seg=10, rx=1.25)
    return b.m


def build_lich():
    b = B()
    W = humanoid(b, dict(skin='e8e6d8', shirt='1c2a4a', pants='121c33',
                         hair='d4a017', eye='40e0ff', wide=1.0, scale=1.15,
                         sleeve='1c2a4a', shoes='0d1424'))
    b.cyl('1c2a4a', 0.34, 0.66, 1.15, 0, 0.58, 0, seg=12)
    b.at_head('d4a017', G.cylinder(0.34, 0.38, 0.28, 8), 0, 0.34, 0)
    for x in (-0.22, 0, 0.22):
        b.at_head('40e0ff', G.cone(0.07, 0.34, 6), x, 0.62, 0)
    b.at_armR('3a2a1a', G.cylinder(0.04, 0.04, 2.0, 6), W, 0, -0.2, 0.16)
    b.at_armR('40e0ff', G.sphere(0.2, 14, 10), W, 0, 0.88, 0.16)
    b.sph('40e0ff', 0.13, 0, 1.3, 0.25)
    for sx in (-1, 1):
        b.box('2a3f6e', 0.34, 0.18, 0.4, sx * (0.31 + 0.11), 1.58, 0)
    return b.m


def build_fenix():
    b = B()
    body = G.scale(G.sphere(0.62, 16, 12), 0.9, 1.0, 1.3)
    b.put('e65a1e', body, 0, 1.05, -0.1)
    b.sph('f58a2a', 0.4, 0, 1.62, 0.55)
    b.cone('ffd23f', 0.16, 0.48, 0, 1.55, 0.98, seg=8, rx=1.57)
    for sx in (-1, 1):
        b.sph('111111', 0.065, sx * 0.2, 1.72, 0.86)
        for i in range(3):
            b.box('c73e12' if i % 2 == 0 else 'f58a2a', 1.05 - i * 0.16, 0.07, 0.42,
                  sx * (0.78 + i * 0.12), 1.35 + i * 0.18, -0.22 - i * 0.08,
                  rz=sx * (0.45 - i * 0.12), ry=-sx * 0.22)
        b.cyl('8a5a1a', 0.055, 0.07, 0.62, sx * 0.24, 0.31, 0.12, seg=6)
        b.box('ffd23f', 0.28, 0.08, 0.42, sx * 0.24, 0.04, 0.22)
    for i, x in enumerate((-0.24, 0, 0.24)):
        b.cone('ffd23f', 0.11, 0.55, x, 2.05, 0.42, seg=6, rx=-0.35, rz=-x * 1.2)
        b.cone('c73e12', 0.16, 1.05, x, 0.72, -1.05, seg=8, rx=1.05, rz=-x * 0.8)
    b.sph('ffd23f', 0.18, 0, 1.18, 0.42)
    return b.m


def build_tita():
    b = B()
    W = humanoid(b, dict(skin='7a6a58', shirt='5c4f42', pants='443a30',
                         hair='4a7a3a', eye='ffd23f', wide=1.85, scale=1.55,
                         sleeve='6b5c4c', shoes='332a22'))
    for sx in (-1, 1):
        b.sph('6b5c4c', 0.34, sx * (0.31 * 1.85 + 0.11), 0.72, 0.08)
        b.box('4a7a3a', 0.52, 0.22, 0.58, sx * (0.31 * 1.85 + 0.11), 1.62, 0)
        b.cone('8a7a68', 0.18, 0.62, sx * 0.34, 1.35, -0.3, seg=6, rx=-0.45)
    b.at_head('4a7a3a', G.box(0.48, 0.18, 0.48), 0, 0.28, 0)
    b.sph('ffd23f', 0.2, 0, 1.32, 0.28)
    b.box('332a22', 0.78, 0.18, 0.46, 0, 0.92, 0)
    return b.m


BUILDERS = {
    'slime': build_slime,
    'goblin': build_goblin,
    'knight': build_knight,
    'morcego': build_morcego,
    'lobo': build_lobo,
    'orc': build_orc,
    'golem': build_golem,
    'colosso': lambda: build_colosso(),
    'dragao': lambda: build_colosso(skin='7a5a50', shirt='4a2a26',
                                    pants='33201c', hair='241812',
                                    eye='ff6a00', pauldron='5a5a62',
                                    crown='3a3a46', spike='8a8a90',
                                    plate='5a5a62', core='ff6a00',
                                    wings=True),
    'rainha': lambda: build_aranha(abdomen_color='4a2a6a', leg_color='2a1a3a',
                                   eye='c04aff', skin='2a1a3a',
                                   shirt='4a2a6a', abdomen_r=0.5),
    'reitroll': lambda: build_troll(crown=True),
    'esqueleto': build_esqueleto,
    'bruxa': build_bruxa,
    'aranha': lambda: build_aranha(),
    'troll': lambda: build_troll(),
    'javali': build_javali,
    'serpente': build_serpente,
    'minotauro': build_minotauro,
    'necromante': build_necromante,
    'golemgelo': build_golemgelo,
    'vampiro': build_vampiro,
    'hidra': build_hidra,
    'lich': build_lich,
    'fenix': build_fenix,
    'tita': build_tita,
}


def normalize(mesh, h):
    """Escala uniforme p/ a altura h; origem no chão, centrado em x/z."""
    mn, mx = mesh.bbox()
    height = mx[1] - mn[1]
    k = h / height
    mesh.transform(lambda t: G.scale(t, k, k, k))
    mn, mx = mesh.bbox()
    cx = (mn[0] + mx[0]) / 2.0
    cz = (mn[2] + mx[2]) / 2.0
    mesh.transform(lambda t: G.xlate(t, -cx, -mn[1], -cz))
    return mesh


def main():
    all_colors = set()
    for tipo, (name, h) in MONSTERS.items():
        mesh = BUILDERS[tipo]()
        normalize(mesh, h)
        all_colors |= set(mesh.colors())
        mesh.write_obj(os.path.join(HERE, tipo + '.obj'), tipo, 'monsters.mtl')
        mn, mx = mesh.bbox()
        print('%-10s %5d triângulos  altura %.2f  largura %.2f  (%s)' % (
            tipo, mesh.tris_total(), mx[1] - mn[1], mx[0] - mn[0], name))
    dummy = G.Mesh()
    dummy.groups = {c: [] for c in all_colors}
    dummy.write_mtl(os.path.join(HERE, 'monsters.mtl'))
    print('monsters.mtl: %d cores' % len(all_colors))
    print('OK')


if __name__ == '__main__':
    main()
