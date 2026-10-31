#!/usr/bin/env python3
"""Software preview of the game's 3D scenes - no Unity needed.

1. Export the real meshes + staged scenes from the C# geometry code:
       LUDO_PREVIEW_DIR=out dotnet test LogicTests/Tests/Ludo.Logic.Tests.csproj --filter PreviewExporter
2. Render them:
       python3 tools/render_preview.py out/preview.json out/

What this IS: the real board/pawn/dice/crown/podium geometry, the real camera framing, the real theme colours, and an
approximation of the two-tone toon shader. What it is NOT: Unity. No shadows, no MSAA, no particles, no UI, no real shader.
Use it to judge layout, proportions, colours and camera framing; not final look or performance.
Needs numpy and Pillow.
"""
import json
import math
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFont

GAMMA = 2.2
SS = 2                          # supersampling factor
HEIGHT = 1170                   # output height (a 9:19.5 phone)
INTENSITY = 0.85                # the sun's intensity in GameApp
RIM = {"board": 0.10, "token": 0.35, "dice": 0.40, "crown": 0.50, "podium": 0.20, "turnframe": 0.0}


def lin(c):
    return np.power(np.clip(np.asarray(c, dtype=np.float64), 0, 1), GAMMA)


def srgb(c):
    return np.power(np.clip(c, 0, 1), 1.0 / GAMMA)


def norm(v):
    v = np.asarray(v, dtype=np.float64)
    n = np.linalg.norm(v, axis=-1, keepdims=True)
    return v / np.maximum(n, 1e-12)


def rot_axis(axis, deg):
    a = norm(axis)
    t = math.radians(deg)
    c, s = math.cos(t), math.sin(t)
    x, y, z = a
    return np.array([[c + x * x * (1 - c), x * y * (1 - c) - z * s, x * z * (1 - c) + y * s],
                     [y * x * (1 - c) + z * s, c + y * y * (1 - c), y * z * (1 - c) - x * s],
                     [z * x * (1 - c) - y * s, z * y * (1 - c) + x * s, c + z * z * (1 - c)]])


def sun_direction_to_light():
    """Unity Euler(52, -28, 0): the light travels along its forward vector; shading uses the opposite."""
    pitch, yaw = math.radians(52), math.radians(-28)
    f = np.array([math.cos(pitch) * math.sin(yaw), -math.sin(pitch), math.cos(pitch) * math.cos(yaw)])
    return -f


def build_triangles(scene, meshes):
    P, N, C, R = [], [], [], []
    for inst in scene["instances"]:
        m = meshes[inst["mesh"]]
        pos = np.array(m["p"], dtype=np.float64).reshape(-1, 3)
        nrm = np.array(m["n"], dtype=np.float64).reshape(-1, 3)
        col = np.array(m["c"], dtype=np.float64).reshape(-1, 3)
        tri = np.array(m["t"], dtype=np.int64).reshape(-1, 3)

        rot = rot_axis([0, 1, 0], inst.get("yaw", 0))
        if "axis" in inst:
            rot = rot @ rot_axis(inst["axis"], inst["axisDeg"])
        p = (pos * inst["scale"]) @ rot.T + np.array(inst["pos"])
        n = nrm @ rot.T
        c = col * np.array(inst["tint"]) if "tint" in inst else col

        key = next((k for k in RIM if inst["mesh"].startswith(k)), "board")
        P.append(p[tri]); N.append(n[tri]); C.append(c[tri]); R.append(np.full(len(tri), RIM[key]))
    return np.concatenate(P), np.concatenate(N), np.concatenate(C), np.concatenate(R)


def render(scene, meshes):
    cam = scene["camera"]
    th = scene["theme"]
    aspect = cam["aspect"]
    H = HEIGHT * SS
    W = int(round(HEIGHT * aspect)) * SS

    tris, nrms, cols, rims = build_triangles(scene, meshes)

    eye = np.array(cam["pos"], dtype=np.float64)
    fwd = norm(np.array(cam["look"]) - eye)
    right = norm(np.cross([0, 1, 0], fwd))          # Unity is left-handed: right = up x forward
    up = np.cross(fwd, right)
    tan_h = math.tan(math.radians(cam["fov"]) / 2)

    rel = tris - eye
    cx, cy, cz = rel @ right, rel @ up, rel @ fwd
    sx = (cx / (cz * tan_h * aspect) * 0.5 + 0.5) * W
    sy = (1 - (cy / (cz * tan_h) * 0.5 + 0.5)) * H

    to_light = sun_direction_to_light()
    light = lin(th["light"]) * INTENSITY
    amb = lin(th["ambient"])
    shade = lin(th["shade"])
    glow = th["glow"]
    amb_term = np.clip(amb * 1.2 + 0.25, 0, 1)

    bg = lin(th["bg"])
    img = np.tile(bg, (H, W, 1))
    zbuf = np.full((H, W), np.inf)

    # world-space back-face culling (front = cross(b-a, c-a) towards the viewer: the convention the geometry tests assert)
    face_n = np.cross(tris[:, 1] - tris[:, 0], tris[:, 2] - tris[:, 0])
    facing = np.einsum("ij,ij->i", face_n, eye - tris[:, 0]) > 0
    visible = facing & (cz.min(axis=1) > 0.5)

    for i in np.nonzero(visible)[0]:
        x, y, z = sx[i], sy[i], cz[i]
        x0, x1 = max(int(math.floor(x.min())), 0), min(int(math.ceil(x.max())), W - 1)
        y0, y1 = max(int(math.floor(y.min())), 0), min(int(math.ceil(y.max())), H - 1)
        if x1 < x0 or y1 < y0:
            continue
        den = (y[1] - y[2]) * (x[0] - x[2]) + (x[2] - x[1]) * (y[0] - y[2])
        if abs(den) < 1e-9:
            continue
        gx, gy = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
        w0 = ((y[1] - y[2]) * (gx - x[2]) + (x[2] - x[1]) * (gy - y[2])) / den
        w1 = ((y[2] - y[0]) * (gx - x[2]) + (x[0] - x[2]) * (gy - y[2])) / den
        w2 = 1 - w0 - w1
        inside = (w0 >= -1e-6) & (w1 >= -1e-6) & (w2 >= -1e-6)
        if not inside.any():
            continue

        # perspective-correct interpolation
        iz = w0 / z[0] + w1 / z[1] + w2 / z[2]
        depth = 1.0 / iz
        sub = zbuf[y0:y1 + 1, x0:x1 + 1]
        mask = inside & (depth < sub)
        if not mask.any():
            continue
        p0, p1, p2 = (w0 / z[0]) / iz, (w1 / z[1]) / iz, (w2 / z[2]) / iz

        n = (p0[..., None] * nrms[i, 0] + p1[..., None] * nrms[i, 1] + p2[..., None] * nrms[i, 2])
        n = norm(n)
        albedo = lin(p0[..., None] * cols[i, 0] + p1[..., None] * cols[i, 1] + p2[..., None] * cols[i, 2])

        ndl = n @ to_light
        t = np.clip((ndl - 0.02) / (0.14 - 0.02), 0, 1)
        band = (t * t * (3 - 2 * t))[..., None]
        shade_col = albedo * shade * amb_term
        lit_col = albedo * (light + amb * 0.2)
        out = shade_col + (lit_col - shade_col) * band
        out = out + (albedo - out) * glow

        # rim light
        p_world = p0[..., None] * tris[i, 0] + p1[..., None] * tris[i, 1] + p2[..., None] * tris[i, 2]
        view = norm(eye - p_world)
        rim = np.power(1 - np.clip(np.einsum("...k,...k->...", n, view), 0, 1), 3)[..., None] * rims[i]
        out = out + rim

        region = img[y0:y1 + 1, x0:x1 + 1]
        region[mask] = out[mask]
        sub[mask] = depth[mask]

    final = (srgb(img) * 255).astype(np.uint8)
    im = Image.fromarray(final)
    return im.resize((W // SS, H // SS), Image.LANCZOS)



SEAT_RGB = [(213, 94, 0), (0, 114, 178), (240, 228, 66), (0, 158, 115)]


def _font(size):
    for path in ("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", "/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf"):
        try:
            return ImageFont.truetype(path, max(8, int(size)))
        except OSError:
            continue
    return ImageFont.load_default()


def draw_hud_mock(im, hud):
    """APPROXIMATE mock of the in-match HUD, positioned with the real computed layout (HudLayout) and drawn with the
    same measurements HudUI uses. It is a preview aid, not a screenshot: fonts, shadows and exact insets differ."""
    W, H = im.size
    u = H / hud["canvas"]                      # pixels per canvas unit
    d = ImageDraw.Draw(im, "RGBA")
    ACCENT = (255, 176, 32)

    def rr(box, fill, radius=22, outline=None, width=0):
        d.rounded_rectangle(box, radius=int(radius * u), fill=fill, outline=outline, width=width)

    # top bar
    rr((24 * u, 24 * u, 214 * u, 130 * u), (74, 62, 172, 255))
    d.text((119 * u, 77 * u), "Pause", fill="white", font=_font(34 * u), anchor="mm")
    rr((W - 214 * u, 24 * u, W - 24 * u, 130 * u), (166, 92, 230, 255))
    d.text((W - 119 * u, 77 * u), "Emote", fill="white", font=_font(34 * u), anchor="mm")
    d.text((W / 2, 77 * u), hud["banner"], fill="white", font=_font(40 * u), anchor="mm")

    for seat, card in enumerate(hud["cards"]):
        if not card["on"]:
            continue
        top = seat >= 2
        left = seat in (0, 3)
        x0, x1 = (0.02, 0.49) if left else (0.51, 0.98)
        lo, hi = (hud["topMin"], hud["topMax"]) if top else (hud["botMin"], hud["botMax"])
        box = (x0 * W, (1 - hi) * H, x1 * W, (1 - lo) * H)
        base = tuple(int(c * 0.82) for c in SEAT_RGB[seat])
        if hud["active"] == seat:
            rr((box[0] - 8 * u, box[1] - 8 * u, box[2] + 8 * u, box[3] + 8 * u), ACCENT + (255,), 26)
        rr((box[0], box[1] + 8 * u, box[2], box[3] + 8 * u), (0, 0, 0, 90), 26)       # drop shadow
        rr(box, base + (255,), 26)
        bx, by, bh = box[0], box[1], box[3] - box[1]
        # avatar: white disc carrying the seat's shape
        cx, cy, r = bx + (16 + 56) * u, by + bh / 2 - 8 * u, 56 * u
        d.ellipse((cx - r, cy - r, cx + r, cy + r), fill="white")
        c, sr = SEAT_RGB[seat], 34 * u
        if seat == 0: d.ellipse((cx - sr, cy - sr, cx + sr, cy + sr), fill=c)
        elif seat == 1: d.rounded_rectangle((cx - sr * .9, cy - sr * .9, cx + sr * .9, cy + sr * .9), radius=int(6 * u), fill=c)
        elif seat == 2: d.polygon([(cx, cy - sr), (cx + sr, cy + sr * .8), (cx - sr, cy + sr * .8)], fill=c)
        else: d.polygon([(cx, cy - sr * 1.1), (cx + sr * 1.1, cy), (cx, cy + sr * 1.1), (cx - sr * 1.1, cy)], fill=c)
        d.text((bx + 142 * u, by + bh * 0.30), card["name"], fill="white", font=_font(36 * u), anchor="lm")
        d.text((bx + 142 * u, by + bh * 0.55), card["sub"], fill=(255, 255, 255, 210), font=_font(26 * u), anchor="lm")
        for i in range(4):
            px = bx + (146 + i * 36 + 13) * u
            py = by + bh - (18 + 13) * u
            filled = i < card["home"]
            d.ellipse((px - 13 * u, py - 13 * u, px + 13 * u, py + 13 * u), fill=(255, 255, 255, 255 if filled else 70))
        # dice button
        dx1, dy = box[2] - 16 * u, by + bh / 2 - 4 * u
        db = (dx1 - 140 * u, dy - 70 * u, dx1, dy + 70 * u)
        rr(db, (255, 255, 255, 255), 28)
        v = card["dice"]
        if v == 0:
            mx, my = (db[0] + db[2]) / 2, (db[1] + db[3]) / 2
            d.ellipse((mx - 30 * u, my - 30 * u, mx + 30 * u, my + 30 * u), outline=ACCENT + (255,), width=max(2, int(5 * u)))
        else:
            layouts = {1: [(.5, .5)], 2: [(.28, .72), (.72, .28)], 3: [(.27, .73), (.5, .5), (.73, .27)], 4: [(.28, .72), (.72, .72), (.28, .28), (.72, .28)],
                       5: [(.27, .73), (.73, .73), (.5, .5), (.27, .27), (.73, .27)], 6: [(.28, .74), (.72, .74), (.28, .5), (.72, .5), (.28, .26), (.72, .26)]}
            for fx, fy in layouts[v]:
                px, py = db[0] + fx * (db[2] - db[0]), db[1] + (1 - fy) * (db[3] - db[1])
                d.ellipse((px - 12 * u, py - 12 * u, px + 12 * u, py + 12 * u), fill=(40, 36, 64, 255))
    d.text((W / 2, H - 14), "APPROXIMATE HUD MOCK over the real 3D render", fill=(255, 255, 255, 150), font=_font(18), anchor="mm")
    return im


def main(argv):
    if len(argv) != 3:
        print(__doc__)
        return 2
    data = json.load(open(argv[1]))
    out_dir = argv[2]
    names = list(data["scenes"].keys())
    for name in names:
        scene = data["scenes"][name]
        im = render(scene, data["meshes"])
        path = f"{out_dir}/{name}.png"
        im.save(path)
        if "hud" in scene:
            draw_hud_mock(im.convert("RGBA"), scene["hud"]).convert("RGB").save(f"{out_dir}/{name}_hud.png")
        print("wrote", path, im.size, "-", data["scenes"][name]["note"])
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
