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
from PIL import Image

GAMMA = 2.2
SS = 2                          # supersampling factor
HEIGHT = 1170                   # output height (a 9:19.5 phone)
INTENSITY = 1.05                # the sun's intensity in GameApp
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
        lit_col = albedo * (light + amb * 0.3)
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


def main(argv):
    if len(argv) != 3:
        print(__doc__)
        return 2
    data = json.load(open(argv[1]))
    out_dir = argv[2]
    names = list(data["scenes"].keys())
    for name in names:
        im = render(data["scenes"][name], data["meshes"])
        path = f"{out_dir}/{name}.png"
        im.save(path)
        print("wrote", path, im.size, "-", data["scenes"][name]["note"])
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
