"""
Renders the hourglass art for Sandflip as separate sprite layers (Blender, Cycles, headless).

    blender -b --factory-startup -P tools/blender/render_hourglass.py -- <output_dir>

Blender units equal Unity world units, so the layers drop into GlassView without rescaling:
glass body 1.5 x 3.4 (profile = SpriteFactory.HourglassHalfWidth), sand interior from -1.5 to +1.5,
caps centred at +/-1.7. Every full-frame layer covers 2 x 4 units at 200 px/unit (400 x 800 px) with
the pivot in the centre; the cap layer covers 2 x 0.7 units (400 x 140 px). The camera looks down by
TILT_DEG, so cap tops read as ellipses; the vertical squash (cos 8 deg) is under 1 % and ignored.

Layers:
  hourglass_glass.png  transparent glass shell: highlights and edges only (drawn over the sand)
  hourglass_posts.png  four brass posts between the caps (drawn over the glass)
  hourglass_mask.png   solid interior silhouette (SpriteMask for the sand)
  hourglass_cap.png    one wooden cap (drawn twice: the bottom one behind the sand and glass, the top one in
                       front; tinted for "wet" glasses). Glass, posts and mask are rendered with the caps as
                       holdouts, so this ordering is correct.
  hourglass_preview.png all layers together, for review only
"""
import math
import os
import sys

import bpy

HEIGHT = 3.4
HALF_WIDTH = 0.75
WALL = 0.035
CAP_Z = HEIGHT / 2
CAP_RADIUS = 0.92
CAP_DEPTH = 0.26
POST_RADIUS = 0.045
POST_RING = 0.84
PIXELS_PER_UNIT = 200
FRAME_W, FRAME_H = 2.0, 4.0
CAP_FRAME_H = 0.7
SAMPLES = 160
TILT_DEG = 8.0  # camera looks slightly down: cap tops show as ellipses, which sells the volume


def profile_half_width(t):
    """Same curve as SpriteFactory.HourglassHalfWidth: t = 0 bottom, 1 top."""
    d = abs(t - 0.5) * 2.0
    return HALF_WIDTH * (0.58 + 0.42 * d ** 1.6) / 0.5 * 0.5


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = SAMPLES
    scene.cycles.use_denoising = True
    scene.render.film_transparent = True
    scene.cycles.film_transparent_glass = True
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.look = "None"
    use_gpu(scene)
    world = bpy.data.worlds.new("World")
    world.use_nodes = True
    # Two worlds in one: reflections see a bright, cool sky (the glass draws a readable rim at grazing
    # angles), while diffuse lighting sees a dim, warm one (wood and brass are not washed out).
    nt = world.node_tree
    dim = nt.nodes["Background"]
    dim.inputs[0].default_value = (0.36, 0.30, 0.38, 1.0)
    dim.inputs[1].default_value = 0.5
    bright = nt.nodes.new("ShaderNodeBackground")
    bright.inputs[0].default_value = (0.88, 0.88, 0.96, 1.0)
    bright.inputs[1].default_value = 1.2
    path = nt.nodes.new("ShaderNodeLightPath")
    mix = nt.nodes.new("ShaderNodeMixShader")
    nt.links.new(path.outputs["Is Glossy Ray"], mix.inputs[0])
    nt.links.new(dim.outputs[0], mix.inputs[1])
    nt.links.new(bright.outputs[0], mix.inputs[2])
    nt.links.new(mix.outputs[0], nt.nodes["World Output"].inputs[0])
    scene.world = world
    return scene


def use_gpu(scene):
    try:
        prefs = bpy.context.preferences.addons["cycles"].preferences
        for backend in ("OPTIX", "CUDA", "HIP", "ONEAPI"):
            try:
                prefs.compute_device_type = backend
                prefs.get_devices()
                if any(d.type == backend for d in prefs.devices):
                    for d in prefs.devices:
                        d.use = d.type == backend
                    scene.cycles.device = "GPU"
                    print(f"[render_hourglass] GPU backend {backend}")
                    return
            except TypeError:
                continue
    except Exception as error:  # CPU fallback is fine, just slower
        print(f"[render_hourglass] GPU unavailable: {error}")
    scene.cycles.device = "CPU"


def material_glass():
    m = bpy.data.materials.new("Glass")
    m.use_nodes = True
    bsdf = m.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (0.92, 0.97, 1.0, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.03
    # A low IOR keeps head-on reflections (the milky haze over the sand) near 1 % per surface, while
    # grazing angles still reflect almost fully, so the rim survives.
    bsdf.inputs["IOR"].default_value = 1.2
    bsdf.inputs["Transmission Weight"].default_value = 1.0
    return m


def material_emission(color=(1, 1, 1, 1)):
    m = bpy.data.materials.new("MaskWhite")
    m.use_nodes = True
    nodes = m.node_tree.nodes
    nodes.clear()
    out = nodes.new("ShaderNodeOutputMaterial")
    em = nodes.new("ShaderNodeEmission")
    em.inputs[0].default_value = color
    m.node_tree.links.new(em.outputs[0], out.inputs[0])
    return m


def material_wood():
    m = bpy.data.materials.new("Wood")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    wave = nt.nodes.new("ShaderNodeTexWave")
    wave.wave_type = "RINGS"
    wave.inputs["Scale"].default_value = 2.5
    wave.inputs["Distortion"].default_value = 6.0
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].color = (0.36, 0.16, 0.06, 1)
    ramp.color_ramp.elements[1].color = (0.78, 0.46, 0.20, 1)
    nt.links.new(wave.outputs["Fac"], ramp.inputs["Fac"])
    nt.links.new(ramp.outputs["Color"], bsdf.inputs["Base Color"])
    # Matte, low specular: the bright "glossy" sky meant for the glass would otherwise grey the wood.
    bsdf.inputs["Roughness"].default_value = 0.75
    bsdf.inputs["Specular IOR Level"].default_value = 0.15
    return m


def material_brass():
    m = bpy.data.materials.new("Brass")
    m.use_nodes = True
    bsdf = m.node_tree.nodes["Principled BSDF"]
    # Metal shows only reflections, and glossy rays see the bright sky: a darker, rougher brass keeps the
    # posts golden instead of white.
    bsdf.inputs["Base Color"].default_value = (0.62, 0.40, 0.14, 1.0)
    bsdf.inputs["Metallic"].default_value = 1.0
    bsdf.inputs["Roughness"].default_value = 0.38
    return m


def revolve(name, radius_offset, material, steps=96, segments=72):
    """Surface of revolution of the hourglass profile, optionally shrunk by radius_offset."""
    verts = []
    for i in range(segments + 1):
        t = i / segments
        z = -HEIGHT / 2 + HEIGHT * t
        verts.append((profile_half_width(t) - radius_offset, 0.0, z))
    edges = [(i, i + 1) for i in range(segments)]
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, edges, [])
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    screw = obj.modifiers.new("Screw", "SCREW")
    screw.axis = "Z"
    screw.steps = steps
    screw.render_steps = steps
    screw.angle = math.tau
    screw.use_merge_vertices = True
    obj.data.materials.append(material)
    return obj


def add_cylinder(name, radius, depth, location, material, bevel=0.03):
    bpy.ops.mesh.primitive_cylinder_add(radius=radius, depth=depth, vertices=96, location=location)
    obj = bpy.context.active_object
    obj.name = name
    mod = obj.modifiers.new("Bevel", "BEVEL")
    mod.width = bevel
    mod.segments = 4
    bpy.ops.object.shade_smooth()
    obj.data.materials.append(material)
    return obj


def add_light(name, kind, location, rotation, energy, size=1.0, size_y=None, color=(1.0, 1.0, 1.0)):
    data = bpy.data.lights.new(name, kind)
    data.energy = energy
    data.color = color
    if kind == "AREA":
        data.shape = "RECTANGLE" if size_y else "SQUARE"
        data.size = size
        if size_y:
            data.size_y = size_y
    obj = bpy.data.objects.new(name, data)
    obj.location = location
    obj.rotation_euler = rotation
    bpy.context.collection.objects.link(obj)
    return obj


def add_camera(ortho_scale):
    data = bpy.data.cameras.new("Cam")
    data.type = "ORTHO"
    data.ortho_scale = ortho_scale
    cam = bpy.data.objects.new("Cam", data)
    cam.rotation_euler = (math.radians(90.0 - TILT_DEG), 0.0, 0.0)
    aim_camera(cam, 0.0)
    bpy.context.collection.objects.link(cam)
    bpy.context.scene.camera = cam
    return cam


def aim_camera(cam, target_z, distance=10.0):
    """Places the tilted camera so its view axis passes through (0, 0, target_z)."""
    tilt = math.radians(TILT_DEG)
    cam.location = (0.0, -distance * math.cos(tilt), target_z + distance * math.sin(tilt))


def render(path, visible, width, height, ortho_scale, camera_z=0.0, holdout=frozenset()):
    """Renders the `visible` meshes; `holdout` meshes punch transparent holes where they are in front."""
    scene = bpy.context.scene
    scene.render.resolution_x = width
    scene.render.resolution_y = height
    scene.render.resolution_percentage = 100
    scene.camera.data.ortho_scale = ortho_scale
    aim_camera(scene.camera, camera_z)
    for obj in scene.objects:
        if obj.type == "MESH":
            obj.hide_render = obj.name not in visible and obj.name not in holdout
            obj.is_holdout = obj.name in holdout
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    print(f"[render_hourglass] wrote {path}")


def main():
    out_dir = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else os.path.join(os.getcwd(), "out")
    os.makedirs(out_dir, exist_ok=True)
    reset_scene()

    glass = revolve("Glass", 0.0, material_glass())
    solid = glass.modifiers.new("Solidify", "SOLIDIFY")
    solid.thickness = WALL
    solid.offset = -1.0
    glass.modifiers.new("Subsurf", "SUBSURF").levels = 1
    bpy.context.view_layer.objects.active = glass
    bpy.ops.object.shade_smooth()

    revolve("Mask", WALL + 0.02, material_emission())
    wood = material_wood()
    add_cylinder("CapTop", CAP_RADIUS, CAP_DEPTH, (0, 0, CAP_Z), wood)
    add_cylinder("CapBottom", CAP_RADIUS, CAP_DEPTH, (0, 0, -CAP_Z), wood)
    add_cylinder("CapSolo", CAP_RADIUS, CAP_DEPTH, (0, 0, 20.0), wood)  # isolated cap for its own layer
    brass = material_brass()
    for k in range(4):
        angle = math.radians(45 + 90 * k)
        add_cylinder(f"Post{k}", POST_RADIUS, HEIGHT - 0.05,
                     (POST_RING * math.cos(angle), POST_RING * math.sin(angle), 0.0), brass, bevel=0.01)

    # Soft key from upper left front, a tall strip for the vertical glass highlight, a warm rim behind.
    add_light("Key", "AREA", (-3.0, -4.0, 4.0), (math.radians(50), 0, math.radians(-35)), 650, size=3.0,
              color=(1.0, 0.88, 0.74))
    add_light("Strip", "AREA", (-2.2, -3.2, 0.0), (math.radians(90), 0, math.radians(-35)), 350, size=0.35, size_y=5.0)
    add_light("Rim", "AREA", (2.5, 3.5, 2.0), (math.radians(-60), 0, math.radians(145)), 500, size=2.0)
    add_camera(FRAME_H)

    w, h = int(FRAME_W * PIXELS_PER_UNIT), int(FRAME_H * PIXELS_PER_UNIT)
    posts = {f"Post{k}" for k in range(4)}
    # The caps are holdouts for the glass, posts and mask: whatever a cap hides is cut away, so in Unity the
    # bottom cap can sit behind the sand and glass (its top face shows through the glass foot) while the
    # top cap sits in front.
    caps = {"CapTop", "CapBottom"}
    render(os.path.join(out_dir, "hourglass_glass.png"), {"Glass"}, w, h, FRAME_H, holdout=caps)
    render(os.path.join(out_dir, "hourglass_posts.png"), posts, w, h, FRAME_H, holdout=caps)
    render(os.path.join(out_dir, "hourglass_mask.png"), {"Mask"}, w, h, FRAME_H, holdout=caps)
    render(os.path.join(out_dir, "hourglass_cap.png"), {"CapSolo"}, w, int(CAP_FRAME_H * PIXELS_PER_UNIT),
           FRAME_W, camera_z=20.0)
    render(os.path.join(out_dir, "hourglass_preview.png"), {"Glass", "CapTop", "CapBottom"} | posts, w, h, FRAME_H)


if __name__ == "__main__":
    main()
