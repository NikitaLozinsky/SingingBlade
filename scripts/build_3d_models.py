import math
import os
import sys
import bpy
import bmesh
import numpy as np
from mathutils import Vector, Euler

REPO_ROOT = r"C:\Users\decop\RiderProjects\SingingBlade"
REF_A = os.path.join(REPO_ROOT, "tasks", "references", "singing-blade-concept.jpg")
REF_B = os.path.join(REPO_ROOT, "tasks", "references", "singing-blade-concept-harp.jpg")
OUT_MODELS = os.path.join(REPO_ROOT, "SingingBlade", "Assets", "Models")
OUT_ASSETS = os.path.join(REPO_ROOT, "SingingBlade", "Assets")
PREVIEW_DIR = r"C:\Users\decop\.gemini\antigravity\brain\5576be98-5c69-4978-9994-4ecbf11907a1\scratch"

os.makedirs(OUT_MODELS, exist_ok=True)
os.makedirs(PREVIEW_DIR, exist_ok=True)


def load_image_rgb(path):
    img = bpy.data.images.load(path, check_existing=True)
    w, h = img.size
    arr = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)[:, :, :3]
    # Flip vertically so row 0 is TOP of image (standard image coordinates)
    arr = arr[::-1, :, :].copy()
    return arr, w, h


def fit_bg_model(rgb):
    """Fit a smooth 2D quadratic background vignette to border pixels."""
    h, w, _ = rgb.shape
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    xn = (xx / w) * 2.0 - 1.0
    yn = (yy / h) * 2.0 - 1.0

    # Sample border strips (avoiding any object near edges)
    border = np.zeros((h, w), dtype=bool)
    border[:14, :] = True
    border[-14:, :] = True
    border[:, :14] = True
    border[:, -14:] = True

    bx = xn[border]
    by = yn[border]
    A = np.stack([np.ones_like(bx), bx, by, bx * bx, bx * by, by * by], axis=1)

    bg = np.zeros_like(rgb)
    A_full = np.stack([
        np.ones_like(xn), xn, yn, xn * xn, xn * yn, yn * yn
    ], axis=-1)

    for c in range(3):
        vals = rgb[:, :, c][border]
        coef, _, _, _ = np.linalg.lstsq(A, vals, rcond=None)
        bg[:, :, c] = np.tensordot(A_full, coef, axes=([-1], [0]))
    return bg


def fill_interior_holes(mask):
    """Fill all interior holes (False pixels not connected to the image border)."""
    h, w = mask.shape
    bg_reachable = np.zeros_like(mask)
    stack = []
    for x in range(w):
        if not mask[0, x]:
            bg_reachable[0, x] = True
            stack.append((0, x))
        if not mask[h - 1, x]:
            bg_reachable[h - 1, x] = True
            stack.append((h - 1, x))
    for y in range(h):
        if not mask[y, 0] and not bg_reachable[y, 0]:
            bg_reachable[y, 0] = True
            stack.append((y, 0))
        if not mask[y, w - 1] and not bg_reachable[y, w - 1]:
            bg_reachable[y, w - 1] = True
            stack.append((y, w - 1))
    while stack:
        cy, cx = stack.pop()
        for ny, nx in ((cy - 1, cx), (cy + 1, cx), (cy, cx - 1), (cy, cx + 1)):
            if 0 <= ny < h and 0 <= nx < w and not mask[ny, nx] and not bg_reachable[ny, nx]:
                bg_reachable[ny, nx] = True
                stack.append((ny, nx))
    return ~bg_reachable


def extract_foreground_mask(rgb, roi, thresh=0.075, keep_largest=True, exclude_circle=None, fill_holes=False):
    """Extract clean foreground mask using local background + edge-aware Sobel boost."""
    h, w, _ = rgb.shape
    bg = fit_bg_model(rgb)
    diff = np.linalg.norm(rgb - bg, axis=2)

    # Edge magnitude catches crisp silhouette outlines even where dark leather matches dark backdrop
    lum = 0.299 * rgb[:, :, 0] + 0.587 * rgb[:, :, 1] + 0.114 * rgb[:, :, 2]
    p = np.pad(lum, 1, mode='edge')
    gx = (p[:-2, 2:] + 2 * p[1:-1, 2:] + p[2:, 2:]) - (p[:-2, :-2] + 2 * p[1:-1, :-2] + p[2:, :-2])
    gy = (p[2:, :-2] + 2 * p[2:, 1:-1] + p[2:, 2:]) - (p[:-2, :-2] + 2 * p[:-2, 1:-1] + p[:-2, 2:])
    edge = np.sqrt(gx * gx + gy * gy)

    sat = rgb.max(axis=2) - rgb.min(axis=2)
    # Require either clear color/brightness difference from local bg OR strong texture/edge + color
    score = diff + sat * 0.30 + np.clip(edge * 0.28, 0.0, 0.18)

    x0, y0, x1, y1 = roi
    mask = np.zeros((h, w), dtype=bool)
    mask[y0:y1, x0:x1] = score[y0:y1, x0:x1] > thresh

    if exclude_circle is not None:
        cx, cy, cr = exclude_circle
        yy, xx = np.mgrid[0:h, 0:w]
        mask[((xx - cx) ** 2 + (yy - cy) ** 2) <= cr * cr] = False

    def dilate(m):
        pm = np.pad(m, 1, mode='constant', constant_values=False)
        return (
            pm[1:-1, 1:-1] | pm[:-2, 1:-1] | pm[2:, 1:-1] | pm[1:-1, :-2] | pm[1:-1, 2:] |
            pm[:-2, :-2] | pm[:-2, 2:] | pm[2:, :-2] | pm[2:, 2:]
        )

    def erode(m):
        pm = np.pad(m, 1, mode='constant', constant_values=False)
        return pm[1:-1, 1:-1] & pm[:-2, 1:-1] & pm[2:, 1:-1] & pm[1:-1, :-2] & pm[1:-1, 2:]

    # Close small gaps then open to remove stray background specks
    mask = erode(dilate(dilate(mask)))
    mask = dilate(erode(mask))

    if fill_holes:
        mask = fill_interior_holes(mask)

    if keep_largest:
        ys, xs = np.where(mask)
        if len(ys) == 0:
            return mask
        visited = np.zeros_like(mask)
        best_comp = []
        for sy, sx in zip(ys, xs):
            if visited[sy, sx]:
                continue
            stack = [(int(sy), int(sx))]
            visited[sy, sx] = True
            comp = []
            while stack:
                cy, cx = stack.pop()
                comp.append((cy, cx))
                for ny, nx in ((cy - 1, cx), (cy + 1, cx), (cy, cx - 1), (cy, cx + 1)):
                    if 0 <= ny < h and 0 <= nx < w and mask[ny, nx] and not visited[ny, nx]:
                        visited[ny, nx] = True
                        stack.append((ny, nx))
            if len(comp) > len(best_comp):
                best_comp = comp
        out = np.zeros_like(mask)
        if best_comp:
            cy_arr, cx_arr = zip(*best_comp)
            out[cy_arr, cx_arr] = True
        mask = out

    return mask


def compute_distance_to_edge(mask):
    """Fast iterative chamfer-like distance transform (in pixels) from False pixels."""
    h, w = mask.shape
    dist = np.where(mask, 1e6, 0.0).astype(np.float32)
    # Forward pass
    for y in range(1, h):
        row = dist[y]
        prev = dist[y - 1]
        row[1:] = np.minimum(row[1:], prev[1:] + 1.0)
        row[1:] = np.minimum(row[1:], prev[:-1] + 1.414)
        row[:-1] = np.minimum(row[:-1], prev[1:] + 1.414)
        for x in range(1, w):
            if row[x] > row[x - 1] + 1.0:
                row[x] = row[x - 1] + 1.0
    # Backward pass
    for y in range(h - 2, -1, -1):
        row = dist[y]
        nxt = dist[y + 1]
        row[:-1] = np.minimum(row[:-1], nxt[:-1] + 1.0)
        row[:-1] = np.minimum(row[:-1], nxt[1:] + 1.414)
        row[1:] = np.minimum(row[1:], nxt[:-1] + 1.414)
        for x in range(w - 2, -1, -1):
            if row[x] > row[x + 1] + 1.0:
                row[x] = row[x + 1] + 1.0
    return dist


def dilate_rgb(rgb, mask, iterations=12):
    """Pad colors outward from foreground mask so mipmaps never bleed dark background."""
    out = rgb.copy()
    cur = mask.copy()
    for _ in range(iterations):
        p_m = np.pad(cur, 1, mode='constant', constant_values=False)
        p_c = np.pad(out, ((1, 1), (1, 1), (0, 0)), mode='edge')
        acc = np.zeros_like(out)
        cnt = np.zeros(cur.shape, dtype=np.float32)
        for dy, dx in ((-1, 0), (1, 0), (0, -1), (0, 1), (-1, -1), (-1, 1), (1, -1), (1, 1)):
            s_m = p_m[1 + dy:1 + dy + cur.shape[0], 1 + dx:1 + dx + cur.shape[1]]
            s_c = p_c[1 + dy:1 + dy + cur.shape[0], 1 + dx:1 + dx + cur.shape[1]]
            acc += s_c * s_m[:, :, None]
            cnt += s_m.astype(np.float32)
        fill = (~cur) & (cnt > 0)
        out[fill] = acc[fill] / cnt[fill, None]
        cur = cur | fill
    return out


def save_png(arr_rgba, path):
    """Save float32 RGBA (0..1, top-down) array to PNG using Blender's image saver."""
    h, w, c = arr_rgba.shape
    if c == 3:
        rgba = np.concatenate([arr_rgba, np.ones((h, w, 1), dtype=np.float32)], axis=2)
    else:
        rgba = arr_rgba
    # Flip vertically back to Blender bottom-up
    rgba = np.clip(rgba[::-1, :, :], 0.0, 1.0)
    img = bpy.data.images.new(name=os.path.basename(path), width=w, height=h, alpha=(c == 4))
    img.pixels.foreach_set(rgba.ravel())
    img.filepath_raw = path
    img.file_format = 'PNG'
    img.save()
    bpy.data.images.remove(img)


def generate_pbr_maps(rgb_crop, mask_crop, out_prefix, is_scabbard=False):
    """Generate 1024x1024 Albedo, Normal, and Owlcat Mask maps from cropped RGB & mask."""
    h, w, _ = rgb_crop.shape
    padded = dilate_rgb(rgb_crop, mask_crop, iterations=18)

    # Resize to 1024x1024 via nearest/bilinear in numpy
    target = 1024
    ys = np.linspace(0, h - 1, target)
    xs = np.linspace(0, w - 1, target)
    y0 = np.floor(ys).astype(np.int32)
    x0 = np.floor(xs).astype(np.int32)
    y1 = np.minimum(y0 + 1, h - 1)
    x1 = np.minimum(x0 + 1, w - 1)
    wy = (ys - y0)[:, None, None]
    wx = (xs - x0)[None, :, None]

    albedo = (
        padded[y0[:, None], x0[None, :]] * (1 - wy) * (1 - wx) +
        padded[y0[:, None], x1[None, :]] * (1 - wy) * wx +
        padded[y1[:, None], x0[None, :]] * wy * (1 - wx) +
        padded[y1[:, None], x1[None, :]] * wy * wx
    ).astype(np.float32)

    # Preserve rich dark tones (crimson grip, dark indigo Damascus, midnight scabbard)
    albedo_out = np.clip(np.power(np.clip(albedo, 0.0, 1.0), 1.04) * 1.04, 0.0, 1.0)
    save_png(albedo_out, out_prefix + "_Albedo.png")

    # Tangent-space Normal Map from luminance heightfield (Sobel)
    lum = 0.299 * albedo[:, :, 0] + 0.587 * albedo[:, :, 1] + 0.114 * albedo[:, :, 2]
    p = np.pad(lum, 1, mode='edge')
    gx = (
        (p[:-2, 2:] + 2 * p[1:-1, 2:] + p[2:, 2:]) -
        (p[:-2, :-2] + 2 * p[1:-1, :-2] + p[2:, :-2])
    )
    gy = (
        (p[2:, :-2] + 2 * p[2:, 1:-1] + p[2:, 2:]) -
        (p[:-2, :-2] + 2 * p[:-2, 1:-1] + p[:-2, 2:])
    )
    strength = 2.6 if not is_scabbard else 2.2
    nx = -gx * strength
    ny = gy * strength
    nz = np.ones_like(nx)
    nlen = np.sqrt(nx * nx + ny * ny + nz * nz) + 1e-6
    normal_rgb = np.stack([
        (nx / nlen) * 0.5 + 0.5,
        (ny / nlen) * 0.5 + 0.5,
        (nz / nlen) * 0.5 + 0.5,
    ], axis=-1)
    save_png(normal_rgb, out_prefix + "_Normal.png")

    # Owlcat/Lit _MasksMap: R = Roughness, G = Metallic, B = 0, A = AO
    r_c, g_c, b_c = albedo[:, :, 0], albedo[:, :, 1], albedo[:, :, 2]
    max_c = np.maximum(np.maximum(r_c, g_c), b_c)
    min_c = np.minimum(np.minimum(r_c, g_c), b_c)
    sat = (max_c - min_c) / (max_c + 1e-5)

    # Detect warm gold metal (high R & G, lower B)
    is_gold = (r_c > 0.30) & (g_c > 0.22) & ((r_c - b_c) > 0.10) & (g_c > b_c * 1.15)
    # Detect purple amethyst gems (R & B > G)
    is_gem = (b_c > 0.28) & (r_c > 0.22) & (b_c > g_c * 1.25)
    # Detect crimson/fox-red leather (R >> G, R >> B)
    is_red_leather = (r_c > 0.20) & (r_c > g_c * 1.45) & (r_c > b_c * 1.55) & (~is_gold)

    if is_scabbard:
        roughness = np.full((target, target), 0.72, dtype=np.float32)
        metallic = np.full((target, target), 0.08, dtype=np.float32)
        # Silver stitched constellations: bright neutral spots on dark leather
        is_silver_stitch = (lum > 0.42) & (sat < 0.25)
        roughness[is_silver_stitch] = 0.32
        metallic[is_silver_stitch] = 0.75
        roughness[is_gold] = 0.28
        metallic[is_gold] = 0.88
        roughness[is_red_leather] = 0.78
        metallic[is_red_leather] = 0.02
    else:
        # Dark forged Damascus steel default
        roughness = np.clip(0.46 - lum * 0.28, 0.18, 0.52)
        metallic = np.clip(0.78 + lum * 0.18, 0.70, 0.96)
        roughness[is_gold] = 0.24
        metallic[is_gold] = 0.92
        roughness[is_gem] = 0.10
        metallic[is_gem] = 0.20
        roughness[is_red_leather] = 0.75
        metallic[is_red_leather] = 0.04

    ao = np.clip(0.65 + lum * 0.45, 0.55, 1.0)
    mask_rgba = np.stack([roughness, metallic, np.zeros_like(roughness), ao], axis=-1)
    save_png(mask_rgba, out_prefix + "_Mask.png")


def build_volumetric_mesh_from_mask(
    name,
    mask,
    dist_px,
    bbox,
    target_y_min,
    target_y_max,
    grip_x_frac,
    grip_y_frac,
    is_scabbard=False,
    grid_nx=170,
    grid_ny=70,
    add_harp_strings=False,
):
    """
    Build a smooth, symmetric volumetric 3D mesh in NATIVE WotR Unity coordinates:
      +Y = length (pommel -> tip), X = width (curve toward -X), Z = thickness.
    Note: ObjMeshLoader inverts X when loading OBJ into Unity (OBJ right-handed -> Unity left-handed),
    so we export OBJ with X already negated so after ObjMeshLoader's -X flip, Unity receives exact WotR X!
    Wait: Blender's OBJ exporter with forward_axis='NEGATIVE_Z', up_axis='Y' writes (x, y, z) directly!
    Let's verify: in Blender object space (X_b, Y_b, Z_b), if we export with axis_forward='-Z', axis_up='Y'
    (identity in standard OBJ!), Blender writes v = (X_b, Y_b, Z_b). Then ObjMeshLoader reads (-X_b, Y_b, Z_b).
    So we build in Unity space (ux, uy, uz) and set Blender vertex = (-ux, uy, uz)!
    """
    x0, y0, x1, y1 = bbox
    cw = x1 - x0
    ch = y1 - y0

    # Length scale: map image horizontal span [x0..x1] -> Unity Y [target_y_min..target_y_max]
    total_len = target_y_max - target_y_min
    px_to_m = total_len / float(cw)

    # Grip center in image coords -> Unity X = 0
    cx_img = x0 + cw * grip_x_frac
    cy_img = y0 + ch * grip_y_frac

    # Sample grid over the cropped bounding box
    gx = np.linspace(x0, x1 - 1, grid_nx)
    gy = np.linspace(y0, y1 - 1, grid_ny)

    ix = np.clip(np.round(gx).astype(np.int32), 0, mask.shape[1] - 1)
    iy = np.clip(np.round(gy).astype(np.int32), 0, mask.shape[0] - 1)

    grid_m = mask[iy[:, None], ix[None, :]]  # (grid_ny, grid_nx)
    grid_d = dist_px[iy[:, None], ix[None, :]]

    # Compute volumetric half-thickness Z(gy, gx) in meters
    z_grid = np.zeros((grid_ny, grid_nx), dtype=np.float32)

    for j in range(grid_ny):
        for i in range(grid_nx):
            if not grid_m[j, i]:
                continue
            d_m = grid_d[j, i] * px_to_m
            u_len = (gx[i] - x0) / float(cw)  # 0 at pommel/locket, 1 at tip
            uy = target_y_min + u_len * total_len

            if is_scabbard:
                # Full oval leather scabbard body (slightly wider in Z than blade so blade tucks cleanly inside)
                base_r = 0.0195
                # Raised locket (u < 0.13), fox cuff (0.14..0.24), chape (u > 0.78)
                if u_len < 0.13 or (0.14 <= u_len <= 0.24) or u_len > 0.78:
                    base_r = 0.0225
                # Smooth dome profile from edge distance
                t = min(d_m / 0.022, 1.0)
                z_val = base_r * math.sqrt(max(0.0, 2.0 * t - t * t))
                z_grid[j, i] = max(z_val, 0.0035)
            else:
                # Per-zone sculpted 3D sword thickness
                if u_len < 0.08:
                    # Compass-star pommel
                    t = min(d_m / 0.020, 1.0)
                    z_val = 0.0155 * math.sqrt(max(0.0, 2.0 * t - t * t))
                elif u_len < 0.245:
                    # Ribbed oval grip & knuckle-bow
                    v_dist_from_grip = abs((gy[j] - cy_img) * px_to_m)
                    if v_dist_from_grip < 0.032:
                        # Cylindrical grip
                        t = min(d_m / 0.017, 1.0)
                        z_val = 0.0175 * math.sqrt(max(0.0, 2.0 * t - t * t))
                    else:
                        # Sweeping knuckle-bow bar
                        t = min(d_m / 0.009, 1.0)
                        z_val = 0.0085 * math.sqrt(max(0.0, 2.0 * t - t * t))
                elif u_len < 0.36:
                    # Winged crossguard & central amethyst boss
                    v_dist = abs((gy[j] - cy_img) * px_to_m)
                    if v_dist < 0.035:
                        # Central star gem & crossguard collar
                        t = min(d_m / 0.022, 1.0)
                        z_val = 0.0170 * math.sqrt(max(0.0, 2.0 * t - t * t))
                    else:
                        # Layered golden wings tapering toward tips
                        t = min(d_m / 0.014, 1.0)
                        z_val = 0.0095 * math.sqrt(max(0.0, 2.0 * t - t * t))
                else:
                    # Curved Damascus blade: lenticular/diamond bevel -> sharp edge
                    t = min(d_m / 0.026, 1.0)
                    z_val = 0.0088 * (t ** 0.72)
                z_grid[j, i] = max(z_val, 0.0012)

    # Create BMesh: front surface (+Z), back surface (-Z), and stitched perimeter rim
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")

    front_v = {}
    back_v = {}

    def img_to_unity(px_x, px_y, uz):
        # Image X (left=pommel -> right=tip) => Unity +Y
        u_len = (px_x - x0) / float(cw)
        uy = target_y_min + u_len * total_len
        # Flip blade X orientation 180 deg around +Y (verified from live WotR screenshots):
        # puts knuckle-bow on fingers/front side and curved cutting edge facing forward!
        ux = -(px_y - cy_img) * px_to_m
        # Apply -ux for Blender->OBJ->ObjMeshLoader (-X flip) so Unity receives exact +ux!
        return Vector((-ux, uy, uz))

    def img_to_uv(px_x, px_y):
        u = (px_x - x0) / float(cw)
        # PNG saved top-down -> Blender/Unity V=1 at top, V=0 at bottom
        v = 1.0 - (px_y - y0) / float(ch)
        return (u, v)

    # Identify active cells (at least 3 of 4 corners inside mask)
    active_cells = np.zeros((grid_ny - 1, grid_nx - 1), dtype=bool)
    for j in range(grid_ny - 1):
        for i in range(grid_nx - 1):
            cnt = int(grid_m[j, i]) + int(grid_m[j, i + 1]) + int(grid_m[j + 1, i]) + int(grid_m[j + 1, i + 1])
            if cnt >= 3:
                active_cells[j, i] = True

    def get_verts(j, i):
        key = (j, i)
        if key not in front_v:
            z = float(z_grid[j, i])
            if z < 0.0012:
                z = 0.0012
            vf = bm.verts.new(img_to_unity(gx[i], gy[j], z))
            vb = bm.verts.new(img_to_unity(gx[i], gy[j], -z))
            front_v[key] = vf
            back_v[key] = vb
        return front_v[key], back_v[key]

    uv_cache = {}
    for j in range(grid_ny):
        for i in range(grid_nx):
            uv_cache[(j, i)] = img_to_uv(gx[i], gy[j])

    # Build front and back quad faces
    for j in range(grid_ny - 1):
        for i in range(grid_nx - 1):
            if not active_cells[j, i]:
                continue
            f00, b00 = get_verts(j, i)
            f10, b10 = get_verts(j, i + 1)
            f11, b11 = get_verts(j + 1, i + 1)
            f01, b01 = get_verts(j + 1, i)

            u00 = uv_cache[(j, i)]
            u10 = uv_cache[(j, i + 1)]
            u11 = uv_cache[(j + 1, i + 1)]
            u01 = uv_cache[(j + 1, i)]

            try:
                ff = bm.faces.new((f00, f10, f11, f01))
                ff.smooth = True
                for loop, uv in zip(ff.loops, (u00, u10, u11, u01)):
                    loop[uv_layer].uv = uv
            except ValueError:
                pass

            try:
                fb = bm.faces.new((b00, b01, b11, b10))
                fb.smooth = True
                for loop, uv in zip(fb.loops, (u00, u01, u11, u10)):
                    loop[uv_layer].uv = uv
            except ValueError:
                pass

    # Stitch boundary rim between front and back surfaces
    for j in range(grid_ny - 1):
        for i in range(grid_nx - 1):
            if not active_cells[j, i]:
                continue
            # Check 4 neighbors: top (j-1), bottom (j+1), left (i-1), right (i+1)
            edges_to_stitch = []
            if j == 0 or not active_cells[j - 1, i]:
                edges_to_stitch.append(((j, i), (j, i + 1)))
            if j == grid_ny - 2 or not active_cells[j + 1, i]:
                edges_to_stitch.append(((j + 1, i + 1), (j + 1, i)))
            if i == 0 or not active_cells[j, i - 1]:
                edges_to_stitch.append(((j + 1, i), (j, i)))
            if i == grid_nx - 2 or not active_cells[j, i + 1]:
                edges_to_stitch.append(((j, i + 1), (j + 1, i + 1)))

            for k1, k2 in edges_to_stitch:
                fa, ba = front_v[k1], back_v[k1]
                fb_v, bb = front_v[k2], back_v[k2]
                ua, ub = uv_cache[k1], uv_cache[k2]
                try:
                    rf = bm.faces.new((fa, ba, bb, fb_v))
                    rf.smooth = True
                    for loop, uv in zip(rf.loops, (ua, ua, ub, ub)):
                        loop[uv_layer].uv = uv
                except ValueError:
                    pass

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)

    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)

    # Smooth silhouette & Z relief cleanly before decimation
    sm = obj.modifiers.new("Smooth", 'SMOOTH')
    sm.factor = 0.55
    sm.iterations = 6

    dec = obj.modifiers.new("Decimate", 'DECIMATE')
    dec.ratio = 0.40 if not is_scabbard else 0.34

    bpy.context.view_layer.objects.active = obj
    for mod in list(obj.modifiers):
        bpy.ops.object.modifier_apply(modifier=mod.name)

    # For Variant B (Harp Scimitar): add 5 crisp physical 3D golden strings AFTER Smooth/Decimate
    # so their endpoints stay pinned tightly inside the guard and resonance head!
    if add_harp_strings:
        bm_s = bmesh.new()
        bm_s.from_mesh(obj.data)
        uv_s = bm_s.loops.layers.uv.verify()

        # Anchor points in normalized (u_len, v_img_frac) embedded cleanly into guard & resonance head
        string_pairs = [
            ((0.305, 0.430), (0.805, 0.145)),
            ((0.310, 0.455), (0.790, 0.195)),
            ((0.315, 0.480), (0.775, 0.245)),
            ((0.320, 0.505), (0.760, 0.295)),
            ((0.325, 0.530), (0.745, 0.345)),
        ]
        # Sample bright warm antique-gold on the golden crossguard frame
        gold_uv = (0.29, 0.48)
        r_str = 0.0023
        segs = 6
        for (u1, v1), (u2, v2) in string_pairs:
            p1 = img_to_unity(x0 + u1 * cw, y0 + v1 * ch, 0.0)
            p2 = img_to_unity(x0 + u2 * cw, y0 + v2 * ch, 0.0)
            axis = (p2 - p1).normalized()
            up_ref = Vector((0, 0, 1)) if abs(axis.z) < 0.9 else Vector((1, 0, 0))
            side1 = axis.cross(up_ref).normalized()
            side2 = axis.cross(side1).normalized()
            ring1 = []
            ring2 = []
            for s in range(segs):
                ang = 2.0 * math.pi * s / segs
                off = (side1 * math.cos(ang) + side2 * math.sin(ang)) * r_str
                ring1.append(bm_s.verts.new(p1 + off))
                ring2.append(bm_s.verts.new(p2 + off))
            for s in range(segs):
                sn = (s + 1) % segs
                try:
                    sf = bm_s.faces.new((ring1[s], ring1[sn], ring2[sn], ring2[s]))
                    sf.smooth = True
                    for loop in sf.loops:
                        loop[uv_s].uv = gold_uv
                except ValueError:
                    pass

        bmesh.ops.recalc_face_normals(bm_s, faces=bm_s.faces)
        bm_s.to_mesh(obj.data)
        bm_s.free()

    return obj


def export_obj(obj, out_path):
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    # forward='Y', up='Z' is the TRUE identity transform in Blender's OBJ exporter
    # (writes raw Blender (X, Y, Z) without swapping Y and Z!).
    bpy.ops.wm.obj_export(
        filepath=out_path,
        export_selected_objects=True,
        export_uv=True,
        export_normals=True,
        export_materials=False,
        export_triangulated_mesh=True,
        forward_axis='Y',
        up_axis='Z',
    )


def build_inventory_icon(rgb_src, mask_src, bbox_src, out_path, focus_u=0.27, focus_v=0.50, zoom_scale=1.08):
    """
    Compose a 512x512 RGBA32 transparent PNG inventory icon matching EXACT vanilla WotR style:
    - Pommel/hilt in TOP-RIGHT corner, blade sweeping boldly to BOTTOM-LEFT corner (~135 deg)
    - Tight, bold macro zoom on the ornate hilt, crimson grip, knuckle-bow, amethyst wings,
      and upper engraved Damascus blade (with strings for Variant B!)
    """
    x0, y0, x1, y1 = bbox_src
    c_rgb = rgb_src[y0:y1, x0:x1].copy()
    c_a = mask_src[y0:y1, x0:x1].astype(np.float32)

    p = np.pad(c_a, 1, mode='constant', constant_values=0.0)
    soft_a = (c_a * 0.65 + (p[:-2, 1:-1] + p[2:, 1:-1] + p[1:-1, :-2] + p[1:-1, 2:]) * 0.0875)
    soft_a = np.where(c_a > 0.5, np.maximum(soft_a, 0.90), soft_a * 0.45)

    c_rgb = np.clip(np.power(np.clip(c_rgb, 0.0, 1.0), 0.92) * 1.18, 0.0, 1.0)
    sw_rgba = np.concatenate([c_rgb, soft_a[:, :, None]], axis=2)

    size = 512
    canvas = np.zeros((size, size, 4), dtype=np.float32)

    sh, sw, _ = sw_rgba.shape
    sw_rgba = sw_rgba[::-1, :, :].copy()

    angle_deg = 135.0
    rad = math.radians(angle_deg)
    ca, sa = math.cos(rad), math.sin(rad)

    focus_sx = sw * focus_u
    focus_sy = sh * focus_v
    center_x = size * 0.52
    center_y = size * 0.48

    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    dx = (xx - center_x) / zoom_scale
    dy = (yy - center_y) / zoom_scale
    sx = dx * ca + dy * sa + focus_sx
    sy = -dx * sa + dy * ca + focus_sy

    valid = (sx >= 0) & (sx < sw - 1) & (sy >= 0) & (sy < sh - 1)
    ix = np.clip(sx[valid].astype(np.int32), 0, sw - 2)
    iy = np.clip(sy[valid].astype(np.int32), 0, sh - 2)
    fx = (sx[valid] - ix)[:, None]
    fy = (sy[valid] - iy)[:, None]
    samp = (
        sw_rgba[iy, ix] * (1 - fx) * (1 - fy) +
        sw_rgba[iy, ix + 1] * fx * (1 - fy) +
        sw_rgba[iy + 1, ix] * (1 - fx) * fy +
        sw_rgba[iy + 1, ix + 1] * fx * fy
    )
    canvas[valid] = samp

    # Subtle 3px dark drop-shadow behind silhouette so gold/steel pops crisply against WotR's parchment slot
    alpha = canvas[:, :, 3]
    sh_alpha = np.zeros_like(alpha)
    sh_alpha[4:, 4:] = alpha[:-4, :-4] * 0.42
    for _ in range(3):
        ps = np.pad(sh_alpha, 1, mode='constant', constant_values=0.0)
        sh_alpha = (ps[1:-1, 1:-1] + ps[:-2, 1:-1] + ps[2:, 1:-1] + ps[1:-1, :-2] + ps[1:-1, 2:]) * 0.2
    out_a = alpha + sh_alpha * (1.0 - alpha)
    out_rgb = (canvas[:, :, :3] * alpha[:, :, None]) / np.maximum(out_a[:, :, None], 1e-5)
    canvas = np.concatenate([np.clip(out_rgb, 0.0, 1.0), np.clip(out_a, 0.0, 1.0)[:, :, None]], axis=2)

    save_png(canvas, out_path)


def render_preview(objs_with_mats, out_png):
    """Render a clean studio preview of the 3D objects using Cycles CPU / Eevee in Blender."""
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE'
    scene.render.resolution_x = 1200
    scene.render.resolution_y = 750
    scene.render.film_transparent = False
    if scene.world is None:
        scene.world = bpy.data.worlds.new("World")
    scene.world.use_nodes = True
    bg_node = scene.world.node_tree.nodes.get("Background")
    if bg_node:
        bg_node.inputs[0].default_value = (0.04, 0.045, 0.055, 1.0)
        bg_node.inputs[1].default_value = 0.8

    # Position objects side by side for inspection (rotated into horizontal view)
    for idx, (obj, albedo_path, normal_path, mask_path, offset) in enumerate(objs_with_mats):
        mat = bpy.data.materials.new(name=f"PreviewMat_{idx}")
        mat.use_nodes = True
        nt = mat.node_tree
        nt.nodes.clear()
        out = nt.nodes.new("ShaderNodeOutputMaterial")
        bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
        nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

        tex_a = nt.nodes.new("ShaderNodeTexImage")
        tex_a.image = bpy.data.images.load(albedo_path)
        nt.links.new(tex_a.outputs["Color"], bsdf.inputs["Base Color"])

        tex_m = nt.nodes.new("ShaderNodeTexImage")
        tex_m.image = bpy.data.images.load(mask_path)
        tex_m.image.colorspace_settings.name = 'Non-Color'
        sep = nt.nodes.new("ShaderNodeSeparateColor")
        nt.links.new(tex_m.outputs["Color"], sep.inputs["Color"])
        nt.links.new(sep.outputs["Red"], bsdf.inputs["Roughness"])
        nt.links.new(sep.outputs["Green"], bsdf.inputs["Metallic"])

        tex_n = nt.nodes.new("ShaderNodeTexImage")
        tex_n.image = bpy.data.images.load(normal_path)
        tex_n.image.colorspace_settings.name = 'Non-Color'
        nmap = nt.nodes.new("ShaderNodeNormalMap")
        nmap.inputs["Strength"].default_value = 0.8
        nt.links.new(tex_n.outputs["Color"], nmap.inputs["Color"])
        nt.links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])

        obj.data.materials.clear()
        obj.data.materials.append(mat)
        obj.location = offset
        obj.rotation_euler = Euler((0.0, 0.0, -math.pi / 2.0), 'XYZ')

    # Add 3-point lighting
    for lname, loc, energy, size in [
        ("Key", (0.4, -0.4, 1.3), 180, 1.2),
        ("Fill", (-0.6, 0.6, 0.9), 70, 1.5),
        ("Rim", (0.5, 0.8, -0.6), 120, 1.0),
    ]:
        ldata = bpy.data.lights.new(lname, type='AREA')
        ldata.energy = energy
        ldata.size = size
        lobj = bpy.data.objects.new(lname, ldata)
        lobj.location = loc
        direction = Vector((0.38, -0.05, 0.0)) - Vector(loc)
        lobj.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
        scene.collection.objects.link(lobj)

    cam_data = bpy.data.cameras.new("Cam")
    cam_data.lens = 48
    cam = bpy.data.objects.new("Cam", cam_data)
    cam.location = (0.38, -0.35, 1.35)
    cam.rotation_euler = (Vector((0.38, -0.02, 0.0)) - Vector(cam.location)).to_track_quat('-Z', 'Y').to_euler()
    scene.collection.objects.link(cam)
    scene.camera = cam

    scene.render.filepath = out_png
    bpy.ops.render.render(write_still=True)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)

    rgb_a, wa, ha = load_image_rgb(REF_A)
    rgb_b, wb, hb = load_image_rgb(REF_B)

    # Extract clean foreground masks:
    # IMG1 (1024x573): sword in upper half, scabbard in lower-left, inset circle around (845, 425, r=148)
    mask_sw_a = extract_foreground_mask(rgb_a, roi=(20, 40, 1005, 360), thresh=0.095, exclude_circle=(845, 425, 148), fill_holes=False)
    # Clip any faint studio backdrop halo below/above blade body (keep knuckle-bow intact on x < 340)
    yy_a, xx_a = np.mgrid[0:ha, 0:wa]
    # Clean clip under Sword A blade: follow the actual curved scimitar belly (with generous clearance so belly is NEVER shaved!)
    t_a = np.clip((xx_a - 330.0) / 650.0, 0.0, 1.0)
    lower_blade_a = 285.0 - t_a * 110.0 + 32.0 * np.sin(t_a * math.pi)
    mask_sw_a[(xx_a > 370) & (yy_a > lower_blade_a)] = False

    mask_sc = extract_foreground_mask(rgb_a, roi=(45, 315, 745, 550), thresh=0.080, exclude_circle=(845, 425, 148), fill_holes=True)

    # IMG2 (1024x529): harp sword in upper half, inset circle around (848, 392, r=142)
    # Keep an intact mask of Variant B (WITH the original painted golden strings) for the Harp inventory icon!
    mask_sw_b_icon = extract_foreground_mask(rgb_b, roi=(15, 20, 1005, 330), thresh=0.075, exclude_circle=(848, 392, 142), fill_holes=False)
    mask_sw_b = extract_foreground_mask(rgb_b, roi=(15, 20, 1005, 330), thresh=0.095, exclude_circle=(848, 392, 142), fill_holes=False)
    # Clear the open string-window between the guard and resonance head so ONLY our 5 crisp 3D cylindrical strings occupy that space!
    yy_b, xx_b = np.mgrid[0:hb, 0:wb]
    win_top = 92.0 + (xx_b - 335.0) * ((38.0 - 92.0) / (780.0 - 335.0))
    win_bot = 160.0 + (xx_b - 335.0) * ((132.0 - 160.0) / (735.0 - 335.0)) - 22.0 * np.sin(np.clip((xx_b - 335.0) / 400.0, 0.0, 1.0) * np.pi)
    # Right diagonal edge along the inner contour of the resonance head: from (785, 45) down to (730, 155)
    right_diag_x = 785.0 - (yy_b - 45.0) * ((785.0 - 725.0) / (155.0 - 45.0))
    in_string_window = (xx_b >= 338) & (xx_b <= right_diag_x) & (yy_b >= win_top) & (yy_b <= win_bot)
    mask_sw_b[in_string_window] = False

    def get_bbox(m, pad=4):
        ys, xs = np.where(m)
        return (
            max(0, int(xs.min()) - pad),
            max(0, int(ys.min()) - pad),
            min(m.shape[1], int(xs.max()) + pad + 1),
            min(m.shape[0], int(ys.max()) + pad + 1),
        )

    bbox_a = get_bbox(mask_sw_a)
    bbox_b = get_bbox(mask_sw_b)
    bbox_sc = get_bbox(mask_sc)

    print("BBOX A:", bbox_a, "BBOX B:", bbox_b, "BBOX SC:", bbox_sc)

    # Generate PBR textures (1024x1024)
    generate_pbr_maps(
        rgb_a[bbox_a[1]:bbox_a[3], bbox_a[0]:bbox_a[2]],
        mask_sw_a[bbox_a[1]:bbox_a[3], bbox_a[0]:bbox_a[2]],
        os.path.join(OUT_MODELS, "SingingBladeWeaponA"),
        is_scabbard=False,
    )
    generate_pbr_maps(
        rgb_b[bbox_b[1]:bbox_b[3], bbox_b[0]:bbox_b[2]],
        mask_sw_b[bbox_b[1]:bbox_b[3], bbox_b[0]:bbox_b[2]],
        os.path.join(OUT_MODELS, "SingingBladeWeaponB"),
        is_scabbard=False,
    )
    generate_pbr_maps(
        rgb_a[bbox_sc[1]:bbox_sc[3], bbox_sc[0]:bbox_sc[2]],
        mask_sc[bbox_sc[1]:bbox_sc[3], bbox_sc[0]:bbox_sc[2]],
        os.path.join(OUT_MODELS, "SingingBladeSheath"),
        is_scabbard=True,
    )

    # Build 3D volumetric meshes in NATIVE WotR coordinates (Faith Bearer spec!)
    dist_a = compute_distance_to_edge(mask_sw_a)
    dist_b = compute_distance_to_edge(mask_sw_b)
    dist_sc = compute_distance_to_edge(mask_sc)

    # Native WotR coordinates (verified with forward='Y', up='Z'):
    # Crossguard sits at Y ~= +0.095, right hand grips middle/upper crimson grip cleanly below guard,
    # left hand (IK_LeftHand tuned in ModModels.cs) grips lower crimson grip!
    obj_a = build_volumetric_mesh_from_mask(
        "SingingBladeWeaponA", mask_sw_a, dist_a, bbox_a,
        target_y_min=-0.195, target_y_max=0.875,
        grip_x_frac=0.16, grip_y_frac=0.41,
        is_scabbard=False, grid_nx=175, grid_ny=75,
        add_harp_strings=False,
    )
    obj_b = build_volumetric_mesh_from_mask(
        "SingingBladeWeaponB", mask_sw_b, dist_b, bbox_b,
        target_y_min=-0.195, target_y_max=0.875,
        grip_x_frac=0.16, grip_y_frac=0.44,
        is_scabbard=False, grid_nx=175, grid_ny=75,
        add_harp_strings=True,
    )
    # Hilt-only BeltModel (for sheathed state on belt via WeaponVisualParameters.BeltModel):
    # masks out everything beyond the crossguard (blade & strings) so NOTHING can ever poke
    # out of the starry scabbard for either Variant A or Variant B!
    mask_belt_hilt = mask_sw_a.copy()
    cut_x_hilt = int(bbox_a[0] + (bbox_a[2] - bbox_a[0]) * 0.295)
    mask_belt_hilt[:, cut_x_hilt:] = False
    dist_hilt = compute_distance_to_edge(mask_belt_hilt)
    obj_belt = build_volumetric_mesh_from_mask(
        "SingingBladeBeltHilt", mask_belt_hilt, dist_hilt, bbox_a,
        target_y_min=-0.195, target_y_max=0.875,
        grip_x_frac=0.16, grip_y_frac=0.41,
        is_scabbard=False, grid_nx=175, grid_ny=75,
        add_harp_strings=False,
    )

    obj_sc = build_volumetric_mesh_from_mask(
        "SingingBladeSheath", mask_sc, dist_sc, bbox_sc,
        target_y_min=0.095, target_y_max=0.880,
        grip_x_frac=0.10, grip_y_frac=0.58,
        is_scabbard=True, grid_nx=140, grid_ny=55,
        add_harp_strings=False,
    )

    # Align scabbard mouth directly to the crossguard center (Y in [0.09..0.14]) & blade curve
    blade_pts = np.array([[v.co.x, v.co.y] for v in obj_a.data.vertices if 0.14 <= v.co.y <= 0.80])
    scab_pts = np.array([[v.co.x, v.co.y] for v in obj_sc.data.vertices if 0.14 <= v.co.y <= 0.80])
    if len(blade_pts) > 10 and len(scab_pts) > 10:
        b_slope, _ = np.polyfit(blade_pts[:, 1], blade_pts[:, 0], 1)
        s_slope, _ = np.polyfit(scab_pts[:, 1], scab_pts[:, 0], 1)
        d_angle = math.atan(b_slope) - math.atan(s_slope)
        ca, sa = math.cos(d_angle), math.sin(d_angle)
        pivot_y = 0.45
        for v in obj_sc.data.vertices:
            dy = v.co.y - pivot_y
            nx = v.co.x * ca + dy * sa
            ny = -v.co.x * sa + dy * ca + pivot_y
            v.co.x = nx * 1.15
            v.co.y = ny
        obj_sc.data.update()

        # Align scabbard mouth center (Y in [0.095..0.18]) directly to blade base X center
        blade_base_xs = [v.co.x for v in obj_a.data.vertices if 0.11 <= v.co.y <= 0.22]
        scab_mouth_xs = [v.co.x for v in obj_sc.data.vertices if 0.095 <= v.co.y <= 0.22]
        dx_align = float((sum(blade_base_xs) / len(blade_base_xs)) - (sum(scab_mouth_xs) / len(scab_mouth_xs)))
        for v in obj_sc.data.vertices:
            v.co.x += dx_align
        obj_sc.data.update()
        print(f"SCABBARD_ALIGNED: d_angle={math.degrees(d_angle):.2f}deg, dx={dx_align:.4f}m")

    print(f"MESH A: verts={len(obj_a.data.vertices)}, polys={len(obj_a.data.polygons)}")
    print(f"MESH B: verts={len(obj_b.data.vertices)}, polys={len(obj_b.data.polygons)}")
    print(f"MESH BELT: verts={len(obj_belt.data.vertices)}, polys={len(obj_belt.data.polygons)}")
    print(f"MESH SC: verts={len(obj_sc.data.vertices)}, polys={len(obj_sc.data.polygons)}")

    export_obj(obj_a, os.path.join(OUT_MODELS, "SingingBladeWeaponA.obj"))
    export_obj(obj_b, os.path.join(OUT_MODELS, "SingingBladeWeaponB.obj"))
    export_obj(obj_belt, os.path.join(OUT_MODELS, "SingingBladeBeltHilt.obj"))
    export_obj(obj_sc, os.path.join(OUT_MODELS, "SingingBladeSheath.obj"))

    # Build BOTH matching transparent RGBA32 WotR inventory icons (Classic + Harp)!
    build_inventory_icon(
        rgb_a, mask_sw_a, bbox_a,
        os.path.join(OUT_ASSETS, "SingingBladeItem.png"),
        focus_u=0.27, focus_v=0.50, zoom_scale=1.08,
    )
    build_inventory_icon(
        rgb_b, mask_sw_b_icon, bbox_b,
        os.path.join(OUT_ASSETS, "SingingBladeItemHarp.png"),
        focus_u=0.31, focus_v=0.52, zoom_scale=0.98,
    )

    # Render studio 3D preview: Variant A, Variant B, AND sheathed (BeltHilt + Sheath overlaid at exact same offset!)
    render_preview([
        (obj_a, os.path.join(OUT_MODELS, "SingingBladeWeaponA_Albedo.png"),
         os.path.join(OUT_MODELS, "SingingBladeWeaponA_Normal.png"),
         os.path.join(OUT_MODELS, "SingingBladeWeaponA_Mask.png"),
         Vector((0.0, 0.25, 0.0))),
        (obj_b, os.path.join(OUT_MODELS, "SingingBladeWeaponB_Albedo.png"),
         os.path.join(OUT_MODELS, "SingingBladeWeaponB_Normal.png"),
         os.path.join(OUT_MODELS, "SingingBladeWeaponB_Mask.png"),
         Vector((0.0, -0.01, 0.0))),
        (obj_belt, os.path.join(OUT_MODELS, "SingingBladeWeaponA_Albedo.png"),
         os.path.join(OUT_MODELS, "SingingBladeWeaponA_Normal.png"),
         os.path.join(OUT_MODELS, "SingingBladeWeaponA_Mask.png"),
         Vector((0.0, -0.28, 0.0))),
        (obj_sc, os.path.join(OUT_MODELS, "SingingBladeSheath_Albedo.png"),
         os.path.join(OUT_MODELS, "SingingBladeSheath_Normal.png"),
         os.path.join(OUT_MODELS, "SingingBladeSheath_Mask.png"),
         Vector((0.0, -0.28, 0.0))),
    ], os.path.join(PREVIEW_DIR, "blender_3d_preview.png"))

    print("ALL_3D_ASSETS_BUILT_OK")


if __name__ == "__main__":
    main()
