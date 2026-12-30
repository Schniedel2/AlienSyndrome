"""Create editable Blockbench barrels and a grenade-pistol rig."""

import json
import math
import uuid
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
MODEL_DIR = ROOT / "Content" / "Models"


def uid():
    return str(uuid.uuid4())


class Mesh:
    def __init__(self, name, color):
        self.name = name
        self.color = color
        self.vertices = {}
        self.vertex_ids = {}
        self.faces = {}

    def face(self, points, uvs):
        ids = []
        for point in points:
            key = tuple(round(float(value), 5) for value in point)
            if key not in self.vertex_ids:
                vertex_id = f"v{len(self.vertices)}"
                self.vertex_ids[key] = vertex_id
                self.vertices[vertex_id] = list(key)
            ids.append(self.vertex_ids[key])
        face_id = uid()
        self.faces[face_id] = {
            "vertices": ids,
            "uv": {vertex_id: [round(float(u), 4), round(float(v), 4)]
                   for vertex_id, (u, v) in zip(ids, uvs)},
            "texture": None,
        }

    def element(self):
        return {
            "name": self.name,
            "type": "mesh",
            "uuid": uid(),
            "origin": [0, 0, 0],
            "rotation": [0, 0, 0],
            "color": self.color,
            "vertices": self.vertices,
            "faces": self.faces,
            "render_order": "default",
            "locked": False,
            "allow_mirror_modeling": True,
            "autouv": 0,
        }


def cylinder_side(mesh, radius, y0, y1, segments=32, x=0, z=0, u0=0, u1=128):
    for segment in range(segments):
        a0 = math.tau * segment / segments
        a1 = math.tau * (segment + 1) / segments
        p0 = (x + math.cos(a0) * radius, y0, z + math.sin(a0) * radius)
        p1 = (x + math.cos(a0) * radius, y1, z + math.sin(a0) * radius)
        p2 = (x + math.cos(a1) * radius, y1, z + math.sin(a1) * radius)
        p3 = (x + math.cos(a1) * radius, y0, z + math.sin(a1) * radius)
        ua = u0 + (u1 - u0) * segment / segments
        ub = u0 + (u1 - u0) * (segment + 1) / segments
        mesh.face([p0, p1, p2, p3], [(ua, 128 - y0 * 4), (ua, 128 - y1 * 4),
                                   (ub, 128 - y1 * 4), (ub, 128 - y0 * 4)])


def disk(mesh, radius, y, segments=32, x=0, z=0, color_uv=(64, 64)):
    center = (x, y, z)
    for segment in range(segments):
        a0 = math.tau * segment / segments
        a1 = math.tau * (segment + 1) / segments
        p0 = (x + math.cos(a0) * radius, y, z + math.sin(a0) * radius)
        p1 = (x + math.cos(a1) * radius, y, z + math.sin(a1) * radius)
        uv0 = (color_uv[0] + math.cos(a0) * 12, color_uv[1] + math.sin(a0) * 12)
        uv1 = (color_uv[0] + math.cos(a1) * 12, color_uv[1] + math.sin(a1) * 12)
        mesh.face([center, p1, p0], [color_uv, uv1, uv0])


def add_vertical_cylinder(mesh, x, z, radius, y0, height, segments=16):
    cylinder_side(mesh, radius, y0, y0 + height, segments, x, z, 0, 64)
    disk(mesh, radius, y0 + height, segments, x, z, (32 + x, 32 + z))


def barrel_meshes(kind):
    if kind == "Explosive":
        body_color, warning_color, dark_color, cap_color = 0, 1, 2, 3
    elif kind == "Acid":
        body_color, warning_color, dark_color, cap_color = 0, 1, 2, 3
    else:
        body_color, warning_color, dark_color, cap_color = 0, 1, 2, 3

    parts = []
    shell = Mesh("barrel_shell_32_unit_height", body_color)
    levels = [(0, 10.5), (1, 12.7), (3, 15.2), (6, 16), (26, 16),
              (29, 15.2), (31, 12.7), (32, 10.5)]
    segments = 32
    for ring in range(len(levels) - 1):
        y0, r0 = levels[ring]
        y1, r1 = levels[ring + 1]
        for segment in range(segments):
            a0 = math.tau * segment / segments
            a1 = math.tau * (segment + 1) / segments
            p0 = (math.cos(a0) * r0, y0, math.sin(a0) * r0)
            p1 = (math.cos(a0) * r1, y1, math.sin(a0) * r1)
            p2 = (math.cos(a1) * r1, y1, math.sin(a1) * r1)
            p3 = (math.cos(a1) * r0, y0, math.sin(a1) * r0)
            ua = 128 * segment / segments
            ub = 128 * (segment + 1) / segments
            shell.face([p0, p1, p2, p3], [(ua, 128 - y0 * 4), (ua, 128 - y1 * 4),
                                         (ub, 128 - y1 * 4), (ub, 128 - y0 * 4)])
    parts.append(("barrel_shell", "barrel", shell))

    for name, y0, y1 in [("lower_steel_hoop", 3.4, 5.1), ("upper_steel_hoop", 26.9, 28.6)]:
        hoop = Mesh(name, 6)
        cylinder_side(hoop, 16.45, y0, y1, 32, u0=0, u1=128)
        parts.append((name, "barrel", hoop))

    bright = Mesh("hazard_paint_panels", warning_color)
    dark = Mesh("alternating_hazard_panels", dark_color)
    for segment in range(32):
        a0 = math.tau * segment / 32
        a1 = math.tau * (segment + 1) / 32
        radius = 16.2
        p0 = (math.cos(a0) * radius, 11, math.sin(a0) * radius)
        p1 = (math.cos(a0) * radius, 21, math.sin(a0) * radius)
        p2 = (math.cos(a1) * radius, 21, math.sin(a1) * radius)
        p3 = (math.cos(a1) * radius, 11, math.sin(a1) * radius)
        uv = [(segment * 4, 84), (segment * 4, 44), ((segment + 1) * 4, 44), ((segment + 1) * 4, 84)]
        choose_dark = segment % (4 if kind == "Explosive" else 8) < (2 if kind == "Explosive" else 1)
        (dark if choose_dark else bright).face([p0, p1, p2, p3], uv)
    parts.extend([("warning_paint", "barrel", bright), ("warning_hazard_marks", "barrel", dark)])

    lid = Mesh("recessed_top_lid", cap_color)
    disk(lid, 10.4, 32, 32, color_uv=(64, 64))
    parts.append(("top_lid", "barrel", lid))
    rim = Mesh("top_rim", 6)
    cylinder_side(rim, 11.4, 30.8, 32, 32, u0=0, u1=128)
    parts.append(("top_rim", "barrel", rim))

    valve = Mesh("fill_port_and_pressure_valve", 6)
    add_vertical_cylinder(valve, -4.4, -2.8, 2.6, 32, 1.45)
    add_vertical_cylinder(valve, 4.5, 2.3, 1.65, 32, 1.0)
    if kind == "Gas":
        add_vertical_cylinder(valve, 1.5, -4.7, 1.2, 32, 2.8)
        add_vertical_cylinder(valve, 1.5, -4.7, 2.1, 34, .7)
    parts.append(("service_ports", "barrel", valve))
    return parts


def ellipsoid(name, color, center, radii, rings=8, segments=20):
    mesh = Mesh(name, color)
    cx, cy, cz = center
    rx, ry, rz = radii
    latitudes = [-math.pi / 2 + math.pi * (ring + 1) / (rings + 1) for ring in range(rings)]

    def point(lat, lon):
        return (cx + rx * math.cos(lat) * math.cos(lon),
                cy + ry * math.sin(lat),
                cz + rz * math.cos(lat) * math.sin(lon))

    bottom = (cx, cy - ry, cz)
    top = (cx, cy + ry, cz)
    for segment in range(segments):
        lon0 = math.tau * segment / segments
        lon1 = math.tau * (segment + 1) / segments
        p0, p1 = point(latitudes[0], lon0), point(latitudes[0], lon1)
        mesh.face([bottom, p0, p1], [(64, 128), (segment * 128 / segments, 112),
                                    ((segment + 1) * 128 / segments, 112)])
        for ring in range(rings - 1):
            lat0, lat1 = latitudes[ring], latitudes[ring + 1]
            p0 = point(lat0, lon0)
            p1 = point(lat1, lon0)
            p2 = point(lat1, lon1)
            p3 = point(lat0, lon1)
            mesh.face([p0, p1, p2, p3],
                      [(segment * 128 / segments, (ring + 1) * 128 / (rings + 1)),
                       (segment * 128 / segments, (ring + 2) * 128 / (rings + 1)),
                       ((segment + 1) * 128 / segments, (ring + 2) * 128 / (rings + 1)),
                       ((segment + 1) * 128 / segments, (ring + 1) * 128 / (rings + 1))])
        p0, p1 = point(latitudes[-1], lon0), point(latitudes[-1], lon1)
        mesh.face([top, p1, p0], [(64, 0), ((segment + 1) * 128 / segments, 16),
                                  (segment * 128 / segments, 16)])
    return mesh


def assemble_model(name, identifier, parts, bones, description, locators=()):
    elements, groups, root_children = [], [], []
    bone_children = {bone: [] for bone in bones}
    for part_name, bone, mesh in parts:
        element = mesh.element()
        elements.append(element)
        group_id = uid()
        groups.append({"uuid": group_id, "name": part_name, "origin": [0, 0, 0], "rotation": [0, 0, 0],
                       "color": mesh.color, "children": [element["uuid"]], "export": True,
                       "locked": False, "reset": False, "shade": True, "mirror_uv": False,
                       "visibility": True, "autouv": 0, "isOpen": True})
        bone_children[bone].append(group_id)
    for name_, position in locators:
        locator_id = uid()
        groups.append({"uuid": locator_id, "name": name_, "origin": list(position), "rotation": [0, 0, 0],
                       "color": 5, "children": [], "export": True, "locked": False, "reset": False,
                       "shade": False, "mirror_uv": False, "visibility": True, "autouv": 0, "isOpen": False})
        bone_children[bones[-1]].append(locator_id)
    for bone in bones:
        bone_id = uid()
        groups.append({"uuid": bone_id, "name": bone, "origin": [0, 0, 0], "rotation": [0, 0, 0],
                       "color": 0, "children": bone_children[bone], "export": True,
                       "locked": False, "reset": False, "shade": True, "mirror_uv": False,
                       "visibility": True, "autouv": 0, "isOpen": True})
        root_children.append(bone_id)
    root_id = uid()
    groups.append({"uuid": root_id, "name": "root", "origin": [0, 0, 0], "rotation": [0, 0, 0],
                   "color": 0, "children": root_children, "export": True, "locked": False,
                   "reset": False, "shade": True, "mirror_uv": False, "visibility": True,
                   "autouv": 0, "isOpen": True})
    return {
        "meta": {"format_version": "5.0", "model_format": "free", "box_uv": False},
        "name": name,
        "model_identifier": identifier,
        "visible_box": [40, 40, 40],
        "resolution": {"width": 128, "height": 128},
        "elements": elements,
        "groups": groups,
        "outliner": [{"uuid": root_id, "isOpen": True, "children": root_children}],
        "textures": [],
        "animations": [],
        "variable_placeholders": "",
        "timeline_setups": [],
        "unhandled_root_fields": {},
        "description": description,
    }


def save(name, identifier, parts, bones, description, locators=()):
    path = MODEL_DIR / f"{name}.bbmodel"
    path.write_text(json.dumps(assemble_model(name, identifier, parts, bones, description, locators),
                               indent=2), encoding="utf-8")
    print(path)


def create_barrels():
    for kind in ("Explosive", "Acid", "Gas"):
        save(f"Barrel_{kind}_01", f"voidrelay:barrel_{kind.lower()}", barrel_meshes(kind), ["barrel"],
             f"Editable UV-mapped free-form Blockbench cylinder. Diameter 32 units, height 32 units, ground at Y=0. Separate shell, hazard paint, steel hoops, lid and service port meshes. Raise or lower the top rings to change barrel height.",
             [("hit_center", (0, 15, 0)), ("fx_vent", (0, 32, 0)), ("mount_fixture", (0, 33, 0))])


def create_grenade_pistol():
    parts = [
        ("receiver_shell", "receiver", ellipsoid("receiver_shell", 0, (0, 0, -4.5), (3.9, 2.35, 5.4))),
        ("muzzle_shroud", "barrel", ellipsoid("muzzle_shroud", 2, (0, .05, -9.2), (2.25, 1.75, 2.6))),
        ("muzzle_crown", "barrel", ellipsoid("muzzle_crown", 1, (0, .05, -11.3), (2.5, 1.8, 1.0))),
        ("chamber_cover", "receiver", ellipsoid("chamber_cover", 1, (0, 1.55, -4.4), (2.6, .82, 3.1))),
        ("round_chamber", "receiver", ellipsoid("round_chamber", 3, (0, -1.9, -5.4), (2.5, 2.0, 2.7))),
        ("grip_frame", "grip", ellipsoid("grip_frame", 2, (0, -3.0, -.15), (2.35, 3.5, 2.2))),
        ("grip_base", "grip", ellipsoid("grip_base", 0, (0, -6.1, .15), (2.65, .85, 2.45))),
        ("left_chamber_cap", "receiver", ellipsoid("left_chamber_cap", 5, (-2.7, -.6, -5.2), (.68, 1.2, 1.35))),
        ("right_chamber_cap", "receiver", ellipsoid("right_chamber_cap", 5, (2.7, -.6, -5.2), (.68, 1.2, 1.35))),
        ("amber_charge_indicator", "receiver", ellipsoid("amber_charge_indicator", 4, (0, 2.18, -3.2), (.82, .25, 1.0))),
        ("sight_block", "receiver", ellipsoid("sight_block", 6, (0, 2.1, -6.6), (.86, .65, 1.05))),
        ("sight_lens", "receiver", ellipsoid("sight_lens", 4, (0, 2.55, -6.8), (.5, .18, .56))),
        ("trigger_guard", "grip", ellipsoid("trigger_guard", 6, (0, -1.75, -2.8), (1.25, .4, 1.25))),
        ("underbarrel_lug", "barrel", ellipsoid("underbarrel_lug", 1, (0, -2.0, -8.1), (1.25, .78, 2.1))),
    ]
    save("Weapon_GrenadePistol_01", "voidrelay:weapon_grenadepistol", parts,
         ["receiver", "barrel", "grip"],
         "Editable UV-mapped one-hand grenade pistol. Ground-independent held weapon coordinates match the shared marine hand mount; forward is -Z. Includes mount, muzzle and addon locators.",
         [("mount_hand", (0, 0, 0)), ("muzzle_weapon", (0, .05, -12.55)),
          ("mount_scope", (0, 2.8, -5.8)), ("mount_underbarrel", (0, -2.5, -7.4)),
          ("mount_left_rail", (-4.3, .2, -4.8)), ("mount_right_rail", (4.3, .2, -4.8))])


if __name__ == "__main__":
    MODEL_DIR.mkdir(parents=True, exist_ok=True)
    create_barrels()
    create_grenade_pistol()
