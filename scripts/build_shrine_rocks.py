r"""
Generates a low-poly volcanic basalt rock mound + fractured stone shards
around the planted Singing Blade in Colyphyr Mines (Card 14).

Outputs into SingingBlade/Assets/Models/:
  - SingingBladeShrineRocks.obj  (WotR native axes: Y up, X/Z horizontal, centered at origin)
  - SingingBladeShrineRocks_albedo.png  (1024x1024 dark volcanic basalt + faint amethyst/gold crystal dust)
  - SingingBladeShrineRocks_normal.png  (1024x1024 crisp stone fractures)
  - SingingBladeShrineRocks_masks.png   (1024x1024 R=roughness, G=metallic, B=AO/emissive-friendly)

Run via:
  "C:\Program Files (x86)\Steam\steamapps\common\Blender\blender.exe" --background --python scripts/build_shrine_rocks.py
"""
import math
import os
import random
import bpy
import bmesh
from mathutils import Vector, Matrix, Euler

REPO_ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT_DIR = os.path.join(REPO_ROOT, "SingingBlade", "Assets", "Models")
os.makedirs(OUT_DIR, exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_rock(name, radius_x, radius_y, radius_z, location, rotation_deg, seed, subdiv=2, flatten_bottom=True):
    rng = random.Random(seed)
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=1.0)

    # Displace vertices with multi-frequency angular facets to look like sharp volcanic basalt
    plane_dirs = [Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1))).normalized() for _ in range(7)]
    plane_phases = [rng.uniform(0, math.tau) for _ in range(7)]

    for v in bm.verts:
        p = v.co.copy()
        disp = 1.0
        for d, ph in zip(plane_dirs, plane_phases):
            proj = p.dot(d)
            disp += 0.13 * math.sin(proj * 3.1 + ph)
        disp += rng.uniform(-0.08, 0.08)

        x = p.x * radius_x * disp
        y = p.y * radius_y * disp
        z = p.z * radius_z * disp

        # Slightly pinch top for basaltic crag look, flatten bottom so it sits flush on Colyphyr floor
        if y > 0:
            taper = 1.0 - 0.25 * (y / max(radius_y, 0.01))
            x *= max(0.45, taper)
            z *= max(0.45, taper)
        if flatten_bottom and y < -0.02:
            y = -0.02 + (y + 0.02) * 0.2

        v.co = Vector((x, y, z))

    # Apply local transform
    rot = Euler([math.radians(a) for a in rotation_deg], 'XYZ').to_matrix().to_4x4()
    mat = Matrix.Translation(Vector(location)) @ rot
    bmesh.ops.transform(bm, matrix=mat, verts=bm.verts)

    # Box-projected planar UVs for clean rock texture mapping
    uv_layer = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        n = f.normal
        ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
        for loop in f.loops:
            co = loop.vert.co
            if ay >= ax and ay >= az:
                u, v_uv = co.x * 0.9 + 0.5, co.z * 0.9 + 0.5
            elif ax >= az:
                u, v_uv = co.z * 0.9 + 0.5, co.y * 0.9 + 0.5
            else:
                u, v_uv = co.x * 0.9 + 0.5, co.y * 0.9 + 0.5
            loop[uv_layer].uv = (u, v_uv)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return obj


def build_shrine_rocks():
    clear_scene()
    objs = []

    # Central fractured volcanic stone pedestal where the blade enters the ground (origin = 0,0,0)
    objs.append(make_rock("PedestalCore", 0.34, 0.14, 0.31, (0.0, 0.02, 0.0), (0, 14, 0), seed=101, subdiv=2))
    objs.append(make_rock("PedestalRidgeL", 0.21, 0.17, 0.18, (-0.17, 0.05, 0.06), (8, 35, -14), seed=102, subdiv=2))
    objs.append(make_rock("PedestalRidgeR", 0.19, 0.15, 0.20, (0.16, 0.04, -0.05), (-6, -22, 12), seed=103, subdiv=2))

    # Ring of 6 scattered volcanic basalt shards framing the blade & resting scabbard
    shard_specs = [
        ("Shard1", 0.14, 0.11, 0.12, (-0.34, 0.02, -0.18), (10, 48, -12), 201),
        ("Shard2", 0.13, 0.13, 0.11, (0.04, 0.03, 0.34), (-14, 15, 6), 202),
        ("Shard3", 0.11, 0.09, 0.14, (0.33, 0.01, 0.19), (7, -54, 11), 203),
        ("Shard4", 0.10, 0.07, 0.09, (-0.28, 0.01, 0.29), (-8, 120, -6), 204),
        ("Shard5", 0.09, 0.08, 0.10, (-0.08, 0.01, -0.32), (12, -75, 5), 205),
        ("Shard6", 0.11, 0.07, 0.09, (0.44, 0.01, -0.12), (-5, 32, -9), 206),
        # Tiny pebbles right by the crack
        ("Pebble1", 0.06, 0.04, 0.05, (0.12, 0.01, 0.19), (4, 18, 9), 301),
        ("Pebble2", 0.05, 0.04, 0.06, (-0.18, 0.01, -0.17), (-9, 64, -3), 302),
    ]
    for name, rx, ry, rz, loc, rot, seed in shard_specs:
        objs.append(make_rock(name, rx, ry, rz, loc, rot, seed=seed, subdiv=1))

    # Join all rock shards into a single clean mesh
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    rock_obj = bpy.context.view_layer.objects.active
    rock_obj.name = "SingingBladeShrineRocks"

    # Triangulate for ObjMeshLoader
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.quads_convert_to_tris()
    bpy.ops.object.mode_set(mode='OBJECT')

    # Export OBJ with identity axes (Y=up, Z=forward in Blender 5.3 -> matches ObjMeshLoader directly!)
    obj_path = os.path.join(OUT_DIR, "SingingBladeShrineRocks.obj")
    bpy.ops.wm.obj_export(
        filepath=obj_path,
        export_selected_objects=True,
        export_materials=False,
        export_uv=True,
        export_normals=True,
        export_triangulated_mesh=True,
        forward_axis='Y',
        up_axis='Z',
    )
    print(f"[build_shrine_rocks] Exported {obj_path} ({len(rock_obj.data.vertices)} verts, {len(rock_obj.data.polygons)} tris)")


def generate_rock_textures():
    """Generates procedural 512x512 volcanic basalt PBR maps (albedo, normal, masks) via Blender's Image API."""
    size = 512

    def hash2(ix, iy):
        n = (ix * 374761393 + iy * 668265263) ^ 0x5BF03635
        n = (n ^ (n >> 13)) * 1274126177
        return ((n ^ (n >> 16)) & 0xFFFF) / 65535.0

    def vnoise(x, y, period):
        ix = int(math.floor(x)) % period
        iy = int(math.floor(y)) % period
        fx = x - math.floor(x)
        fy = y - math.floor(y)
        ux = fx * fx * (3.0 - 2.0 * fx)
        uy = fy * fy * (3.0 - 2.0 * fy)
        a = hash2(ix, iy)
        b = hash2((ix + 1) % period, iy)
        c = hash2(ix, (iy + 1) % period)
        d = hash2((ix + 1) % period, (iy + 1) % period)
        return (a * (1 - ux) + b * ux) * (1 - uy) + (c * (1 - ux) + d * ux) * uy

    def fbm(u, v):
        val = 0.0
        amp = 0.5
        freq = 6
        for _ in range(4):
            val += amp * vnoise(u * freq, v * freq, freq)
            freq *= 2
            amp *= 0.5
        return val

    heights = [[0.0] * size for _ in range(size)]
    albedo_px = [0.0] * (size * size * 4)
    normal_px = [0.0] * (size * size * 4)
    masks_px = [0.0] * (size * size * 4)

    for y in range(size):
        v = y / float(size)
        for x in range(size):
            u = x / float(size)
            n = fbm(u, v)
            ridge = 1.0 - abs(vnoise(u * 10.0, v * 10.0, 10) * 2.0 - 1.0)
            crack = max(0.0, (ridge - 0.84) / 0.16)
            h = n * 0.85 - crack * 0.35
            heights[y][x] = h

            # Dark Colyphyr volcanic basalt + subtle violet-starlight mineral dust inside cracks
            base = 0.11 + n * 0.14 - crack * 0.07
            r = base * 1.04 + crack * 0.14
            g = base * 0.96 + crack * 0.06
            b = base * 1.12 + crack * 0.24

            idx = (y * size + x) * 4
            albedo_px[idx + 0] = max(0.0, min(1.0, r))
            albedo_px[idx + 1] = max(0.0, min(1.0, g))
            albedo_px[idx + 2] = max(0.0, min(1.0, b))
            albedo_px[idx + 3] = 1.0

            # Owlcat/Lit _MasksMap: R=roughness, G=metallic, B=emissive/AO (cracks softly metallic/glinting)
            rough = max(0.25, min(0.95, 0.82 - crack * 0.30 + (n - 0.5) * 0.15))
            metal = max(0.0, min(1.0, 0.06 + crack * 0.35))
            ao = max(0.2, min(1.0, 0.85 - crack * 0.45))
            masks_px[idx + 0] = rough
            masks_px[idx + 1] = metal
            masks_px[idx + 2] = ao
            masks_px[idx + 3] = 1.0

    # Derive tangent-space normals from height field
    strength = 4.5
    for y in range(size):
        ym = (y - 1) % size
        yp = (y + 1) % size
        for x in range(size):
            xm = (x - 1) % size
            xp = (x + 1) % size
            dx = (heights[y][xp] - heights[y][xm]) * strength
            dy = (heights[yp][x] - heights[ym][x]) * strength
            nx, ny, nz = -dx, -dy, 1.0
            inv = 1.0 / math.sqrt(nx * nx + ny * ny + nz * nz)
            idx = (y * size + x) * 4
            normal_px[idx + 0] = (nx * inv) * 0.5 + 0.5
            normal_px[idx + 1] = (ny * inv) * 0.5 + 0.5
            normal_px[idx + 2] = (nz * inv) * 0.5 + 0.5
            normal_px[idx + 3] = 1.0

    def save_img(filename, pixels, colorspace='sRGB'):
        img = bpy.data.images.new(filename, width=size, height=size, alpha=True)
        img.colorspace_settings.name = colorspace
        img.pixels.foreach_set(pixels)
        out_path = os.path.join(OUT_DIR, filename)
        img.filepath_raw = out_path
        img.file_format = 'PNG'
        img.save()
        bpy.data.images.remove(img)
        print(f"[build_shrine_rocks] Saved {out_path}")

    save_img("SingingBladeShrineRocks_Albedo.png", albedo_px, 'sRGB')
    save_img("SingingBladeShrineRocks_Normal.png", normal_px, 'Non-Color')
    save_img("SingingBladeShrineRocks_Mask.png", masks_px, 'Non-Color')


if __name__ == "__main__":
    build_shrine_rocks()
    generate_rock_textures()
    print("[build_shrine_rocks] DONE!")
