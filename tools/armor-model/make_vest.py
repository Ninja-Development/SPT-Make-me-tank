"""Builds the original Make Me Tank vest and a preview picture. Standard library only.

Usage: python tools/armor-model/make_vest.py
Writes boss_vest.obj, boss_vest.mtl and preview.png to assets/armor/.
Units are metres. Y is up, +Z is the front. y = 0 is the waist.
"""
import math
import os
import struct
import zlib

OUT = os.path.join(os.path.dirname(__file__), "..", "..", "assets", "armor")

COLOURS = {
    "fabric": (38, 40, 43),
    "plate": (92, 97, 104),
    "pouch": (54, 57, 61),
    "trim": (232, 112, 28),
}

parts = []  # (name, material, vertices, faces)


def torso(theta, y, offset):
    """A point on a rounded-box torso. theta 0 is the front, 90 degrees is the right side."""
    s, c = math.sin(theta), math.cos(theta)
    a = 0.175 + 0.015 * max(0.0, y / 0.45) + offset
    b = 0.125 + 0.012 * math.sin(math.pi * min(1.0, max(0.0, y / 0.42))) + offset
    x = a * math.copysign(abs(s) ** 0.7, s)
    z = b * math.copysign(abs(c) ** 0.7, c)
    return (x, y, z)


def solid(name, material, point, nu, nv, thickness):
    """A closed slab. point(u, v, d) with u and v in 0..1 and d the depth outwards."""
    verts, faces = [], []
    for d in (0.0, thickness):
        for j in range(nv + 1):
            for i in range(nu + 1):
                verts.append(point(i / nu, j / nv, d))
    layer = (nu + 1) * (nv + 1)

    def at(i, j, outer):
        return outer * layer + j * (nu + 1) + i

    for j in range(nv):
        for i in range(nu):
            faces.append((at(i, j, 1), at(i + 1, j, 1), at(i + 1, j + 1, 1), at(i, j + 1, 1)))
            faces.append((at(i, j, 0), at(i, j + 1, 0), at(i + 1, j + 1, 0), at(i + 1, j, 0)))
    for i in range(nu):
        faces.append((at(i, 0, 0), at(i + 1, 0, 0), at(i + 1, 0, 1), at(i, 0, 1)))
        faces.append((at(i, nv, 1), at(i + 1, nv, 1), at(i + 1, nv, 0), at(i, nv, 0)))
    for j in range(nv):
        faces.append((at(0, j, 0), at(0, j, 1), at(0, j + 1, 1), at(0, j + 1, 0)))
        faces.append((at(nu, j, 1), at(nu, j, 0), at(nu, j + 1, 0), at(nu, j + 1, 1)))
    parts.append((name, material, verts, faces))


def panel(name, material, deg0, deg1, bottom, top, offset, thickness, nu=24, nv=6):
    """A slab wrapped around the torso. bottom and top may be numbers or functions of u."""
    lo = bottom if callable(bottom) else lambda u: bottom
    hi = top if callable(top) else lambda u: top

    def point(u, v, d):
        theta = math.radians(deg0 + (deg1 - deg0) * u)
        return torso(theta, lo(u) + (hi(u) - lo(u)) * v, offset + d)

    solid(name, material, point, nu, nv, thickness)


def strap(name, material, x0, x1, offset, thickness):
    """Goes from the front of the chest over the shoulder to the back."""
    def point(u, v, d):
        x = x0 + (x1 - x0) * u
        angle = math.pi * v
        reach = 0.128 + offset + d
        return (x, 0.37 + (0.105 + offset + d) * math.sin(angle), reach * math.cos(angle))

    solid(name, material, point, 3, 20, thickness)


def shoulder(name, material, side, drop0, drop1, radius, thickness, depth):
    """A curved pad over the upper arm. side is +1 (right) or -1 (left)."""
    def point(u, v, d):
        angle = math.radians(drop0 + (drop1 - drop0) * v)
        r = radius + d
        x = side * (0.17 + r * math.sin(angle))
        y = 0.385 + r * math.cos(angle)
        z = (u - 0.5) * depth * (1.0 - 0.25 * v)
        if side < 0:
            z = -z  # keeps the faces pointing outwards on the mirrored side
        return (x, y, z)

    solid(name, material, point, 6, 8, thickness)


def chest_top(u):
    return 0.385 - 0.075 * abs(2 * u - 1) ** 3  # cut away towards the arms


# Base vest
panel("front_shell", "fabric", -82, 82, 0.0, chest_top, 0.0, 0.018)
panel("back_shell", "fabric", 98, 262, 0.0, chest_top, 0.0, 0.018)
panel("side_right", "fabric", 80, 100, 0.0, 0.24, 0.002, 0.016, 6)
panel("side_left", "fabric", 260, 280, 0.0, 0.24, 0.002, 0.016, 6)

# Hard plates
panel("front_plate", "plate", -44, 44, 0.165,
      lambda u: 0.36 - 0.045 * abs(2 * u - 1) ** 4, 0.019, 0.022)
panel("back_plate", "plate", 130, 230, 0.07,
      lambda u: 0.37 - 0.045 * abs(2 * u - 1) ** 4, 0.019, 0.022)
panel("side_plate_right", "plate", 68, 112, 0.04, 0.20, 0.02, 0.018, 10)
panel("side_plate_left", "plate", 248, 292, 0.04, 0.20, 0.02, 0.018, 10)

# Waist belt, magazine pouches and admin pouch
panel("belt", "fabric", -180, 180, -0.012, 0.028, 0.019, 0.012, 64, 2)
for n, centre in enumerate((-31, 0, 31)):
    panel("mag_pouch_%d" % n, "pouch", centre - 13, centre + 13, 0.032, 0.145, 0.019, 0.04, 8)
    panel("mag_flap_%d" % n, "fabric", centre - 13.5, centre + 13.5, 0.112, 0.152, 0.06, 0.007, 8, 2)
    panel("mag_tab_%d" % n, "trim", centre - 3, centre + 3, 0.094, 0.122, 0.068, 0.004, 3, 2)
panel("admin_pouch", "pouch", -24, 24, 0.19, 0.27, 0.042, 0.018, 12)

# Orange trim, our own signature look
panel("chest_stripe", "trim", -38, 38, 0.296, 0.312, 0.042, 0.004, 20, 1)
panel("back_stripe_top", "trim", 140, 220, 0.292, 0.312, 0.042, 0.004, 20, 1)
panel("back_stripe_bottom", "trim", 140, 220, 0.262, 0.274, 0.042, 0.004, 20, 1)

# Groin and lower back guards
panel("groin_guard", "fabric", -34, 34, lambda u: -0.17 + 0.07 * abs(2 * u - 1) ** 2, -0.008, 0.0, 0.022)
panel("groin_edge", "trim", -20, 20, lambda u: -0.150 + 0.026 * abs(2 * u - 1) ** 2,
      lambda u: -0.138 + 0.026 * abs(2 * u - 1) ** 2, 0.022, 0.003, 16, 1)
panel("lower_back_guard", "fabric", 140, 220, -0.13, -0.008, 0.0, 0.022)

# Raised collar, open at the front
def collar(u, v, d):
    theta = math.radians(38 + 284 * u)
    height = 0.055 + 0.045 * math.sin(math.pi * u)
    r = 0.078 + 0.022 * (1 - v) + d
    return (r * 1.15 * math.sin(theta), 0.45 + height * v, r * math.cos(theta) - 0.012)


solid("collar", "fabric", collar, 36, 4, 0.016)

for side, label in ((1, "right"), (-1, "left")):
    strap("strap_%s" % label, "fabric", side * 0.072, side * 0.142, 0.0, 0.02)
    strap("strap_trim_%s" % label, "trim", side * 0.102, side * 0.112, 0.021, 0.003)
    shoulder("shoulder_%s" % label, "fabric", side, -26, 100, 0.072, 0.018, 0.17)
    shoulder("shoulder_cap_%s" % label, "plate", side, 8, 78, 0.092, 0.012, 0.12)


def write_obj():
    with open(os.path.join(OUT, "boss_vest.mtl"), "w") as f:
        for name, rgb in COLOURS.items():
            f.write("newmtl %s\nKd %.4f %.4f %.4f\n" % ((name,) + tuple(c / 255 for c in rgb)))
    with open(os.path.join(OUT, "boss_vest.obj"), "w") as f:
        f.write("mtllib boss_vest.mtl\n")
        base = 1
        for name, material, verts, faces in parts:
            f.write("o %s\nusemtl %s\n" % (name, material))
            for v in verts:
                f.write("v %.5f %.5f %.5f\n" % v)
            for face in faces:
                f.write("f %s\n" % " ".join(str(base + i) for i in face))
            base += len(verts)


def render(width=1500, height=640, ss=2):
    w, h = width * ss, height * ss
    pixels = bytearray((196, 199, 203) * (w * h))
    depth = [-1e9] * (w * h)
    scale = 640 * ss  # pixels per metre
    light = (-0.35, 0.55, 0.76)
    for view, turn in enumerate((0, -35, 180)):
        cs, sn = math.cos(math.radians(turn)), math.sin(math.radians(turn))
        cx = w * (2 * view + 1) / 6

        def project(p):
            x, y, z = p
            x, z = x * cs + z * sn, -x * sn + z * cs
            return (cx + x * scale, h / 2 - (y - 0.19) * scale, z)

        for _, material, verts, faces in parts:
            pts = [project(v) for v in verts]
            for face in faces:
                for k in range(1, len(face) - 1):
                    triangle(pts[face[0]], pts[face[k]], pts[face[k + 1]],
                             COLOURS[material], light, scale, w, h, pixels, depth)
    rows = []
    for y in range(height):
        row = bytearray([0])
        for x in range(width):
            for c in range(3):
                total = 0
                for dy in range(ss):
                    for dx in range(ss):
                        total += pixels[((y * ss + dy) * w + x * ss + dx) * 3 + c]
                row.append(total // (ss * ss))
        rows.append(bytes(row))

    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data))

    with open(os.path.join(OUT, "preview.png"), "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 2, 0, 0, 0))
                + chunk(b"IDAT", zlib.compress(b"".join(rows), 9)) + chunk(b"IEND", b""))


def triangle(a, b, c, colour, light, scale, w, h, pixels, depth):
    area = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
    if abs(area) < 1e-9:
        return
    u = ((b[0] - a[0]) / scale, -(b[1] - a[1]) / scale, b[2] - a[2])
    v = ((c[0] - a[0]) / scale, -(c[1] - a[1]) / scale, c[2] - a[2])
    n = (u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0])
    length = math.sqrt(sum(i * i for i in n)) or 1.0
    if n[2] < 0:
        length = -length  # light both sides the same way
    lit = 0.5 + 0.75 * max(0.0, sum(i * j for i, j in zip(n, light)) / length)
    shade = bytes(min(255, int(i * lit)) for i in colour)
    for y in range(max(0, int(min(a[1], b[1], c[1]))), min(h, int(max(a[1], b[1], c[1])) + 1)):
        for x in range(max(0, int(min(a[0], b[0], c[0]))), min(w, int(max(a[0], b[0], c[0])) + 1)):
            px, py = x + 0.5, y + 0.5
            wa = ((b[0] - px) * (c[1] - py) - (c[0] - px) * (b[1] - py)) / area
            wb = ((c[0] - px) * (a[1] - py) - (a[0] - px) * (c[1] - py)) / area
            wc = 1 - wa - wb
            if wa < -1e-6 or wb < -1e-6 or wc < -1e-6:
                continue
            z = wa * a[2] + wb * b[2] + wc * c[2]
            i = y * w + x
            if z > depth[i]:
                depth[i] = z
                pixels[i * 3:i * 3 + 3] = shade


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    write_obj()
    render()
    print("parts: %d, vertices: %d, faces: %d" % (
        len(parts), sum(len(p[2]) for p in parts), sum(len(p[3]) for p in parts)))
