"""Run with blender -b -P Tools/Garage/build.py. Units are metres."""
import bpy, bmesh, math, random
from mathutils import Vector, Matrix
from pathlib import Path

root = Path(__file__).resolve().parents[2]
out = root / "Assets/Resources/GarageModels"
refs = root.parent / "image/garage-assets"
refs.mkdir(parents=True, exist_ok=True)
out.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.engine = 'BLENDER_WORKBENCH'
scene.display.shading.color_type = 'VERTEX'
scene.display.shading.light = 'STUDIO'
scene.display.shading.show_cavity = True
scene.display.shading.cavity_type = 'BOTH'
scene.render.resolution_x = 800
scene.render.resolution_y = 720
scene.render.resolution_percentage = 100
scene.render.film_transparent = True
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.object.camera_add()
cam = scene.camera = bpy.context.object
cam.data.type = 'ORTHO'
rng = random.Random(22)
ink, trim, slate, brass = 0x191725, 0xede1c7, 0x393949, 0xd79443
objects = []
def start():
    global bm, color, uv
    bm = bmesh.new()
    color = bm.loops.layers.float_color.new("Tint")
    uv = bm.loops.layers.uv.new("UVMap")

def part(x,y,z,w,d,h,c,angle=0,kind='box',glow=0,bevel=0):
    rot = Matrix.Rotation(math.radians(angle),4,'Y')
    mat = Matrix.Translation((x,y,z)) @ rot @ Matrix.Diagonal((w,d,h,1))
    if kind == 'leaf':
        vs = bmesh.ops.create_icosphere(bm,subdivisions=2,radius=.5,matrix=mat)['verts']
    elif kind == 'knob':
        vs = bmesh.ops.create_cone(bm,cap_ends=True,segments=16,radius1=.5,radius2=.5,depth=1,
            matrix=mat @ Matrix.Rotation(math.pi/2,4,'X'))['verts']
    else:
        vs = bmesh.ops.create_cube(bm,size=1,matrix=mat)['verts']
    tint = tuple((((c >> shift)&255)/255)**2.2 for shift in (16,8,0)) + (glow,)
    for f in {f for v in vs for f in v.link_faces}:
        for l in f.loops: l[color] = tint
    if bevel:
        edges = list({e for v in vs for e in v.link_edges})
        bmesh.ops.bevel(bm,geom=edges,offset=bevel,segments=2,affect='EDGES')

    return vs

def finish(name):
    mesh = bpy.data.meshes.new(name)
    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()
    mesh.color_attributes.active_color_index = 0
    mesh.color_attributes.render_color_index = 0
    obj = bpy.data.objects.new(name, mesh)
    scene.collection.objects.link(obj)
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active=obj
    bpy.ops.export_scene.fbx(filepath=str(out/(name+".fbx")),use_selection=True,
        object_types={'MESH'},colors_type='LINEAR',bake_anim=False,apply_unit_scale=True,
        bake_space_transform=True,axis_forward='-Z',axis_up='Y')
    objects.append(obj)
    bpy.context.view_layer.update()
    center=sum((Vector(v) for v in obj.bound_box),Vector())/8
    cam.location=center+Vector((.48,-1,.38)).normalized()*22
    cam.rotation_euler=(center-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.ortho_scale=max(obj.dimensions.x+.43*obj.dimensions.y,obj.dimensions.z+.36*obj.dimensions.y)*1.35
    scene.render.filepath=str(refs/(name+".png"))
    bpy.ops.render.render(write_still=True)
    obj.hide_render=True

def window(x,y,z,w,h,lit):
    part(x,y,z,w+.16,.1,h+.16,trim)
    glass=part(x,y-.06,z,w,.05,h,0xffad54 if lit else 0x344264,glow=.61 if lit else .27)
    for v in glass:
        for loop in v.link_loops:
            loop[uv].uv=((v.co.x-x)/w+.5,(v.co.z-z)/h+.5)
    part(x,y-.1,z,.045,.04,h,slate)
    part(x,y-.1,z+.1,w,.04,.045,slate)
    part(x,y-.12,z-h/2-.08,w+.31,.28,.09,trim)

def gable(x,y,z,w,depth,c):
    for j in range(12):
        part(x,y,z+(j+.5)*w*.024,w*(1-j/12),depth,w*.024,c)
    for sign in (-1,1):
        for offset,d,thick,col in [(0,depth+.48,.18,slate),(-depth/2-.26,.1,.14,trim)]:
            part(x+sign*w*.25,y+offset,z+w*.15,w*.64,d,thick,col,sign*30)
    part(x,y-depth/2-.05,z+w*.112,.46,.12,.46,ink,kind='knob')
    for j in range(-2,3): part(x,y-depth/2-.13,z+w*.112+j*.06,.31,.04,.025,trim)

for idx,wall in enumerate([0x9e5141,0x688299,0xa17b59]):
    start()
    high = idx != 2
    h=4.9 if high else 2.85
    part(0,2,h/2,7.2,4,h,wall)
    part(0,2,h+.04,7.65,4.55,.22,slate)
    part(-2.78,2,h+.5,.65,.74,1.72,0x9b544b)
    part(-2.78,2,h+1.39,.78,.82,.15,trim)
    if high:
        part(0,-.05,2.66,7.31,.18,.12,trim)
        for j in range(13):
            part(0,-.055,2.78+j*.165,7.18,.1,.15,wall if j%2 else wall+0x090909)
        for j in range(4): window(-2.72+j*1.81,-.16,3.79,1.04,1.24,(j+idx)%3!=1)
    gable(-1.63 if idx!=1 else 1.63,2,h+.12,4.17,4.8,wall)
    gable(1.95 if idx!=1 else -1.95,2,h+.12,3.04,4.55,wall)
    part(1.88,-.42,1.29,3.35,1,2.58,wall)
    gable(1.88,-.4,2.57,3.5,1.36,wall)
    part(1.88,-.95,1.17,3,.12,2.34,trim)
    for j in range(5):
        for k in range(4):
            part(.83+k*.7,-1.03,.25+j*.45,.64,.08,.37,0xb6ada9 if j<4 else slate)
            part(.83+k*.7,-1.08,.25+j*.45,.55,.04,.27,0xd2c6ba if j<4 else 0x555171)
    part(-1.7,-.68,2.42,3.94,1.65,.2,slate)
    for x in [-3.39,-1.74,-.08]:
        part(x,-1.27,1.25,.14,.14,2.39,trim)
        part(x,-1.27,.52,.33,.33,.88,wall)
    part(-.92,-.1,1.21,.98,.19,2,0x283347 if idx!=1 else 0x761e24)
    window(-.92,-.23,1.6,.49,.62,True)
    window(-2.59,-.16,1.39,1.31,1.35,True)
    for j in range(3):part(-1.72,-.67-j*.23,.15-j*.05,3.8,1.59,.1,0xaaa1a0)
    for j in range(5):part(-3.25+j*.39,-1.81,.35,.78,.72,.8,0x395146,kind='leaf')
    finish(['Brick','Blue','Bungalow'][idx])

import sys, ast, os
sys.path.insert(0,os.getenv("SAPLING_PARENT",str(root.parent/"GarageQA")))
import sapling_tree_gen as sapling
from sapling_tree_gen.generator import TreeGenerator
from sapling_tree_gen.settings import TreeSettings, SettingValues
from sapling_tree_gen.ui.properties import TreeProperties

bpy.utils.register_class(sapling.AddTreeOperator)
values = ast.literal_eval((Path(sapling.__file__).parent/"presets/acer.py").read_text())
values.update(leafDupliObj='', seed=27, scale=5.1, scaleV=0, baseSize=.32, branches=(0,14,6,6),
              segSplits=(.65,.25,0,0),leafShape="hex",leafScale=.47,leaves=14,leafMaterial=False)
defaults=TreeSettings.defaults_from_rna(bpy.ops.curve.tree_add.get_rna_type().properties,TreeProperties.generation_names())
params=TreeSettings(values).migrate().complete(defaults.values)
tree=TreeGenerator(SettingValues(params),bpy.context,[scene.collection]).generate(params)
bpy.context.view_layer.update()
start()
# Bake evaluated geometry only. Independent back faces keep the leaves visible from the stage.
height=tree.root.dimensions.z
for role in ("tree","leaves"):
    mesh=tree.roles[role].evaluated_get(bpy.context.evaluated_depsgraph_get()).data
    foliage=role=='leaves'
    verts=[bm.verts.new((v.co.x*3.85/height,v.co.y*3.85/height,v.co.z*5.55/height)) for v in mesh.vertices]
    for poly in mesh.polygons:
        points=[verts[k] for k in poly.vertices]
        faces=[bm.faces.new(points)]
        if foliage:
            faces.append(bm.faces.new([bm.verts.new(v.co) for v in reversed(points)]))
        c=rng.choice([0x44744d,0x487559,0x274f42,0x8a8b47,0x365c4e]) if foliage else 0x594037
        for f in faces:
            for loop in f.loops:
                loop[color]=tuple((((c>>s)&255)/255)**2.2 for s in (16,8,0))+(0,)
for ob in list(tree.roles.values()):
    bpy.data.objects.remove(ob,do_unlink=True)
bpy.utils.unregister_class(sapling.AddTreeOperator)
finish("Maple")

start()
# Road-worn 4x12 with a separate valve head.
black, chrome, wine = 0x151522, 0xbab7ae, 0x782431
for x in (-.44,.44):
    part(x,0,.055,.14,.46,.11,black,bevel=.02)
    part(x,0,1.205,.11,.36,.055,black,bevel=.01)
part(0,0,.635,1.17,.64,1.09,black,bevel=.043)
part(0,-.323,.635,1.075,.025,.99,trim,bevel=.012)
part(0,-.34,.635,1.043,.018,.96,0x605559)
for x in (-.253,.253):
    for z in (.403,.867):
        for size,offset,c in [(.457,.354,ink),(.418,.363,0x817673),(.38,.372,0x393340),(.17,.381,0x292631)]:
            part(x,-offset,z,size,.016,size,c,kind='knob')
# Recessed woven steel grille.
for j in range(63):
    part((j-31)*.0164,-.394,.635,.004,.006,.95,0x978784)
for j in range(52):
    part(0,-.398,.17+j*.0182,1.035,.005,.004,0x252330)
for side in (-1,1):
    for z in (.16,1.11):
        part(side*.546,-.305,z,.082,.082,.12,0x706975,bevel=.014)
        part(side*.546,-.352,z,.023,.013,.023,chrome,kind='knob')
    part(side*.586,0,.74,.019,.34,.185,0x554f58,bevel=.008)
    part(side*.599,0,.74,.014,.29,.14,ink)
    part(side*.607,0,.75,.022,.3,.035,chrome)
# Winged diamond badge.
part(0,-.412,.949,.375,.021,.105,black,bevel=.009)
for side in (-1,1):
    for k in range(3):
        part(side*(.123-k*.01),-.427,.978-k*.027,.108-k*.016,.01,.012,trim)
for i,c in enumerate((brass,black,trim)):
    part(0,-.43-i*.008,.95,.118-i*.04,.01,.118-i*.04,c,45)
part(0,0,1.395,1.13,.55,.34,wine,bevel=.038)
part(0,-.28,1.394,1.045,.021,.266,trim,bevel=.009)
part(0,-.295,1.394,1.02,.014,.24,black)
part(0,-.307,1.355,.987,.015,.136,0xc69b5a)
for i in range(21):
    part((i-10)*.044,-.307,1.47,.026,.016,.048,0x4e4544,bevel=.005)
for i in range(8):
    x=-.316+i*.085+(.03 if i>3 else 0)
    part(x,-.329,1.356,.061,.042,.061,black,kind='knob')
    part(x,-.353,1.356,.044,.01,.044,trim,kind='knob')
    part(x,-.36,1.366,.006,.005,.022,ink,i*21-64)
    part(x,-.316,1.303,.037,.006,.009,black)
for z in (1.33,1.385):
    part(-.431,-.324,z,.044,.026,.044,black,kind='knob')
part(.377,-.329,1.35,.052,.04,.078,black)
part(.377,-.355,1.36,.033,.02,.041,chrome)
part(.446,-.332,1.36,.045,.031,.045,0xff4422,kind='knob',glow=1)
part(0,0,1.643,.38,.067,.045,black,bevel=.014)
for side in (-1,1):
    part(side*.204,0,1.605,.05,.067,.112,black,side*32)
    part(side*.24,0,1.57,.102,.093,.04,chrome,bevel=.009)
finish('Amp')

start()
red=0xa51b2e
for x in [-.59,.59]:
    for y in [-.28,.28]:
        part(x,y,.09,.17,.08,.17,ink,kind='knob')
        part(x,y-.05,.09,.085,.025,.085,trim,kind='knob')
part(0,0,.65,1.46,.8,.99,red,bevel=.04)
part(0,0,1.15,1.5,.85,.072,0xb68960,bevel=.013)
for i in range(6):
    z=.25+.156*i
    part(0,-.41,z,1.34,.04,.145,0x641a2b)
    part(0,-.438,z,1.31,.03,.124,0xcf2a31)
    part(0,-.471,z+.039,1.25,.036,.027,0xbcbec7)
    part(-.49,-.463,z-.02,.18,.01,.043,trim)
for j in range(3):
    x=-.54+.18*j
    for z,w,h,c in [(1.33,.135,.29,[brass,slate,red][j]),(1.48,.14,.028,trim),(1.51,.073,.05,ink)]:
        part(x,0,z,w,w,h,c,bevel=.01)
part(.32,0,1.28,.55,.39,.18,slate,bevel=.022)
part(.32,0,1.39,.56,.4,.066,red,bevel=.015)
finish('ToolChest')

start()
for x in (-.51,.51):
    for y in (-.32,.32):
        part(x,y,1.36,.05,.05,2.72,slate)
        for i in range(26):part(x,y-.029,.07+i*.1,.017,.009,.037,ink)
for j in range(4):
    z=.12+j*.78
    part(0,0,z,1.1,.71,.067,0x89939d)
    if j==0:
        for k in range(3):
            part(0,0,z+.14+k*.23,.76,.67,.205,ink,bevel=.062)
    else:
        for k in range(2):
            x=k*.48-.24
            c=[0xb28252,0x2f4f68,0x96775a][(j+k)%3]
            part(x,0,z+.241,.453,.64,.416,c,bevel=.015)
            part(x,0,z+.47,.47,.66,.069,c+0x191919)
            part(x,-.324,z+.27,.23,.019,.115,trim)
            part(x,-.34,z+.27,.16,.01,.022,ink)
finish('Storage')
for i,obj in enumerate(objects):
    obj.hide_render=False
    obj.location=(i%3*10,i//3*8,0)
bpy.ops.wm.save_as_mainfile(filepath=str(refs/'Garage.blend'))

