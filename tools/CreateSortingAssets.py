"""Original Möwenhappen miniatures. Run with Blender --background --python this_file.
Blender sources and GLB exports are reproducible; no downloaded artwork is used.
"""
import bpy, math, os, json, random
from mathutils import Vector
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, 'Assets', 'Sorting')
SOURCE = os.path.join(ROOT, 'ArtSource', 'Sorting')
os.makedirs(OUT, exist_ok=True); os.makedirs(SOURCE, exist_ok=True)
CELL = .46
random.seed(208)

# width/height are the resting footprint before a quarter turn.
items = [
 (0,'Küstenlimo',0,2,2,0,0,0,'glass','bottle','6faaa1'),
 (1,'Beerenbrause',0,4,1,2,0,1,'glass','bottle','bb777f'),
 (2,'Haferdrink',0,2,2,0,2,0,'paper','carton','e8b96e'),
 (3,'Maisdose',1,2,2,0,0,0,'metal','can','e3b957'),
 (4,'Tomatendose',1,3,2,2,0,1,'metal','can','c77765'),
 (5,'Fischkonserve',1,2,1,0,2,0,'metal','tin','759da6'),
 (6,'Küstenketchup',2,2,2,0,0,0,'plastic','sauce','b76052'),
 (7,'Dillsauce',2,3,1,2,0,1,'glass','jar','87a374'),
 (8,'Senfportion',2,1,2,0,2,1,'paper','sachet','d8b95f'),
 (9,'Muschelnudeln',3,2,3,0,0,1,'paper','box','d4a066'),
 (10,'Abendtee',3,1,3,3,0,0,'paper','box','859d88'),
 (11,'Meersalz',3,1,3,0,2,1,'paper','box','7e9dad'),
 (12,'Servietten',4,3,2,0,0,0,'paper','napkins','e1b5a4'),
 (13,'Papiertüte',4,2,2,0,2,0,'paper','bag','c9a071'),
 (14,'Snackschachtel',4,2,1,2,2,1,'paper','box','8da997'),
 (15,'Grillzange',5,3,1,0,0,1,'metal','tongs','7caca4'),
 (16,'Holzspatel',5,1,3,1,0,0,'wood','spatula','c49b69'),
 (17,'Dosenöffner',5,3,2,2,0,1,'metal','opener','b87b70'),
]
bins=[('Getränke',3,4),('Konserven',4,3),('Saucen',3,3),('Vorräte',4,3),('Verpackung',3,4),('Werkzeuge',4,3)]

def mat(name, color, metal=0, rough=.55):
    m=bpy.data.materials.new(name)
    srgb=[int(color[i:i+2],16)/255 for i in (0,2,4)]
    m.diffuse_color=tuple(v/12.92 if v<=.04045 else ((v+.055)/1.055)**2.4 for v in srgb)+(1,)
    m.use_nodes=True; p=m.node_tree.nodes.get('Principled BSDF'); p.inputs['Base Color'].default_value=m.diffuse_color
    p.inputs['Metallic'].default_value=metal; p.inputs['Roughness'].default_value=rough
    return m
wood=mat('Honigfarbenes Holz','bc895a'); edge=mat('Kanten aus Nussbaum','866345'); cream=mat('Warmes Porzellan','f0e3c6')
ink=mat('Küstentinte','355855'); silver=mat('Gebürstetes Metall','aeb9b2',.55,.38); gold=mat('Messing','bf9860',.6,.35)
paper=mat('Naturpapier','e4c99e'); pale=mat('Papierkanten','f7edd5'); dark=mat('Weiche Schatten','4b655c'); mint=mat('Salbeifilz','91aca2')

def cube(name, loc, size, material, bevel=.04):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc); o=bpy.context.object;o.name=name;o.dimensions=size
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if bevel:
        mod=o.modifiers.new('Handweiche Kanten','BEVEL');mod.width=bevel;mod.segments=3
        o.modifiers.new('Flächennormalen','WEIGHTED_NORMAL')
    o.data.materials.append(material); return o
def cyl(name,loc,radius,depth,material,vertices=48):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices,radius=radius,depth=depth,location=loc)
    o=bpy.context.object;o.name=name;o.data.materials.append(material)
    b=o.modifiers.new('Runde Kante','BEVEL');b.width=.018;b.segments=3;o.modifiers.new('Normalen','WEIGHTED_NORMAL');return o
def uv(name,loc,scale,material):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24,ring_count=12,location=loc);o=bpy.context.object;o.name=name;o.scale=scale;o.data.materials.append(material)
    for p in o.data.polygons:p.use_smooth=True
    return o
def text(label,loc,size,material,rotation=(0,0,0)):
    bpy.ops.object.text_add(location=loc,rotation=rotation);o=bpy.context.object;o.name='Aufdruck '+label;o.data.body=label;o.data.align_x='CENTER';o.data.align_y='CENTER';o.data.size=size;o.data.extrude=.001;o.data.materials.append(material)
    bpy.ops.object.convert(target='MESH');return o
def seagull(x,y,z,s=.15):
    for sign in [-1,1]:
        o=cube('Möwenflügel',(x+sign*s*.65,y,z),(s*1.5,s*.17,.015),ink,.025);o.rotation_euler.z=sign*-.32
def clear():
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
def export(name):
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(SOURCE,name+'.blend'))
    bpy.ops.export_scene.gltf(filepath=os.path.join(OUT,name+'.glb'),export_format='GLB',use_selection=True,export_apply=True,export_cameras=False,export_lights=False)

for id,title,f,w,h,tx,ty,tr,sound,kind,color in items:
    clear(); body=mat(title,color); W=w*CELL-.055; D=h*CELL-.055
    turn_bottle=kind in ('bottle','sauce') and W>D
    if turn_bottle:W,D=D,W
    if kind in ('bottle','sauce'):
        # A stylised flask seen lying flat, with a readable label on its upper face.
        uv('Flaschenkörper',(0,-D*.09,.18),(W*.48,D*.39,.18),body)
        cube('Flaschenhals',(0,D*.29,.15),(W*.37,D*.20,.21),body,.045)
        cube('Deckel',(0,D*.42,.15),(W*.43,D*.12,.24),cream,.025)
        cube('Papieretikett',(0,-D*.09,.347),(W*.67,D*.38,.017),cream,.045)
        seagull(0,-D*.06,.365,min(W,D)*.19)
        text('MÖWE',(0,-D*.21,.369),min(W,D)*.13,ink)
        for x in [-1,1]:cube('Glanzkante',(x*W*.33,-D*.07,.307),(.015,D*.31,.012),pale,.006)
        if turn_bottle:
            from mathutils import Matrix
            turn=Matrix.Rotation(math.pi/2,4,'Z')
            for o in list(bpy.context.scene.objects):o.matrix_world=turn@o.matrix_world
    elif kind in ('can','tin','jar'):
        for name,z,depth,factor,material in [('Dose',.14,.28,1,body),('Bodenfalz',.03,.035,1.02,silver),('Deckelrand',.29,.04,1.02,silver if kind!='jar' else gold),('Deckel innen',.315,.013,.90,cream if kind=='jar' else body)]:
            o=cyl(name,(0,0,z),.5,depth,material);o.scale.x=W*factor;o.scale.y=D*factor
        cube('Ringlasche',(0,D*.20,.34),(W*.24,D*.17,.025),silver,.028)
        text('MÖWEN\nHAPPEN',(0,-D*.12,.33),min(W,D)*.14,ink)
        if kind=='jar':seagull(0,D*.21,.35,W*.15)
    elif kind in ('box','carton','bag','sachet'):
        H=.25 if kind!='sachet' else .055
        cube('Verpackung',(0,0,H/2),(W,D,H),body,.035)
        cube('Etikett',(0,0,H+.009),(W*.75,D*.65,.014),cream,.015)
        for y in [-1,1]:cube('Falznaht',(0,y*D*.45,H+.006),(W*.95,.024,.018),paper,.005)
        seagull(0,D*.09,H+.035,min(W,D)*.18)
        text(title.upper(),(0,-D*.14,H+.04),min(W/len(title)*1.3,.115),ink)
        if kind=='carton':
            cyl('Drehverschluss',(W*.25,D*.26,H+.04),W*.12,.06,cream)
        if kind=='bag':
            for x in [-1,1]:cube('Gefaltete Seite',(x*W*.45,0,H+.01),(.025,D*.9,.015),wood,.008)
        if kind=='sachet':
            for x in range(10):cube('Versiegelung',(-W*.43+x*W*.095,-D*.45,.055),(.012,.048,.01),paper,.002)
    elif kind=='napkins':
        for layer in range(5):cube('Gefaltete Serviette',(0,0,.026+layer*.042),(W,D,.039),pale if layer%2 else body,.018)
        cube('Papierband',(0,0,.228),(W*.27,D*1.01,.02),paper,.015);seagull(0,0,.243,.13)
    else:
        # Tools are assembled along their long axis, then fitted to the declared footprint.
        if kind=='tongs':
            for s in [-1,1]:
                o=cube('Zangenarm',(s*.10,0,.085),(.07,1.1,.085),silver,.03);o.rotation_euler.z=s*-.08
                cube('Silikongriff',(s*.115,-.22,.11),(.14,.44,.10),body,.05)
                cube('Greifbacke',(s*.15,.48,.08),(.16,.22,.10),silver,.04)
            cyl('Gelenk',(0,-.52,.085),.11,.10,silver)
        elif kind=='spatula':
            cube('Holzgriff',(0,-.20,.07),(.15,.75,.10),wood,.055)
            cube('Spatelkopf',(0,.40,.075),(.34,.42,.09),wood,.05)
            for x in [-.085,0,.085]:cube('Schlitz',(x,.40,.124),(.018,.23,.003),edge,.009)
            cyl('Griffloch',(0,-.52,.127),.035,.008,dark)
        else:
            for s in [-1,1]:
                o=cube('Öffnergriff',(s*.17,-.18,.08),(.16,.85,.13),body,.06);o.rotation_euler.z=s*-.16
            cyl('Drehmechanik',(0,.26,.09),.25,.12,silver)
            cube('Drehflügel',(0,.26,.19),(.62,.13,.10),silver,.055)
            cyl('Achse',(0,.26,.25),.07,.04,gold)
        # Fit the entire tool to its grid rectangle, preserving a small air gap.
        obs=list(bpy.context.scene.objects)
        if W>D:
            from mathutils import Matrix
            turn=Matrix.Rotation(math.pi/2,4,'Z')
            for o in obs:o.matrix_world=turn@o.matrix_world
        bpy.context.view_layer.update()
        corners=[o.matrix_world@Vector(c) for o in obs if o.type=='MESH' for c in o.bound_box]
        minx,maxx=min(p.x for p in corners),max(p.x for p in corners);miny,maxy=min(p.y for p in corners),max(p.y for p in corners)
        for o in obs:
            o.location.x*=W/(maxx-minx);o.scale.x*=W/(maxx-minx)
            o.location.y*=D/(maxy-miny);o.scale.y*=D/(maxy-miny)
    export(f'item_{id:02}')

clear()
# Blender XY corresponds to Godot X/-Z. Coordinates are chosen for Godot board positions.
def boxg(name,x,z,y,sx,sz,sy,material,bevel=.04):return cube(name,(x,-z,y),(sx,sz,sy),material,bevel)
boxg('Massive Arbeitsplatte',-.6,0,-.28,14.6,8.7,.40,wood,.14)
for i in range(8):boxg('Holzfuge',-.6,-3.6+i*1.05,-.075,14.3,.012,.004,edge,.003)
boxg('Arbeitsmatte',-4.8,.15,-.04,5.05,7.8,.055,mint,.15)
for z in [-3.6,3.85]:
    for x in range(35):boxg('Leinennaht',-7.05+x*.135,z,-.007,.055,.018,.003,cream,.003)
before_drawer=set(bpy.context.scene.objects)
boxg('Schubladensockel',2.35,0,-.06,6.9,5.5,.30,edge,.12)
boxg('Cremefarbener Einsatz',2.35,0,.105,6.62,5.25,.10,cream,.09)
for x in [-1.08,5.78]:boxg('Seitenwange',x,0,.25,.16,5.5,.43,wood,.055)
for z in [-2.68,2.68]:boxg('Front und Rückwand',2.35,z,.25,6.9,.17,.43,wood,.055)
boxg('Frontschild',2.35,2.78,.27,2.2,.035,.28,cream,.04)
boxg('Messinggriff',2.35,2.97,.27,1.1,.12,.10,gold,.055)
for x in [1.84,2.86]:boxg('Griffhalter',x,2.86,.27,.09,.20,.10,gold,.035)
for f,(name,w,h) in enumerate(bins):
    cx=.05+(f%3)*2.30;cz=-1.27+(f//3)*2.60
    # Match SortingBoard. Each compartment is an individually framed inset.
    W=w*CELL;D=h*CELL
    boxg('Fachboden '+name,cx,cz,.18,W+.09,D+.09,.07,mat('Filz '+name,['9aada0','d4b596','c49b91','b9bea1','a5b4b5','bdafa2'][f]),.025)
    for x in [cx-W/2-.04,cx+W/2+.04]:boxg('Fachteiler',x,cz,.265,.07,D+.16,.20,cream,.02)
    for z in [cz-D/2-.04,cz+D/2+.04]:boxg('Fachteiler',cx,z,.265,W+.16,.07,.20,cream,.02)
    text(name.upper(),(cx,-(cz+D/2+.19),.215),.113,ink)
drawer_objects=set(bpy.context.scene.objects)-before_drawer
drawer=bpy.data.objects.new('Schublade',None);bpy.context.collection.objects.link(drawer)
for o in drawer_objects:o.parent=drawer
text('M Ö W E N H A P P E N',(2.35,3.58,-.06),.28,cream)
text('EIN PLATZ FÜR KLEINE DINGE',(2.35,3.96,-.06),.115,cream)
# A ceramic mug, pencil, little plant and scattered sea treasures frame the puzzle.
plant=mat('Blattgrün','628878'); terra=mat('Terrakotta','ba8169')
cyl('Pflanztopf',(6.15,3.20,.22),.34,.48,terra)
cyl('Erde',(6.15,3.20,.48),.29,.018,edge)
for a in range(7):
    ang=a*2.4;o=uv('Blatt',(6.15+math.sin(ang)*.22,3.2+math.cos(ang)*.22,.71),(.13,.34,.045),plant);o.rotation_euler=(.45,0,-ang)
for a in range(4):
    uv('Kiesel',(-.8+a*.24,-3.8+math.sin(a)*.2,.02),(.10,.075,.045),cream if a%2 else silver)
text('FRISCHE LIEFERUNG',(-4.8,4.03,-.065),.16,cream)
export('coastal_table')

# A native editable Godot resource; the game never requires Blender at runtime.
lines=['[gd_resource type="Resource" script_class="SortingRules" load_steps=39 format=3]', '', '[ext_resource type="Script" path="res://Scripts/Data/SortingRules.cs" id="1"]','[ext_resource type="Script" path="res://Scripts/Data/SortingItemDefinition.cs" id="2"]']
for item in items:lines.append(f'[ext_resource type="PackedScene" path="res://Assets/Sorting/item_{item[0]:02}.glb" id="m{item[0]}"]')
for id,title,f,w,h,tx,ty,tr,sound,kind,color in items:
    lines.extend(['',f'[sub_resource type="Resource" id="Item{id}"]','script = ExtResource("2")',f'Id = {id}',f'Title = "{title}"',f'Family = {f}',f'Footprint = Vector2i({w}, {h})',f'Target = Vector2i({tx}, {ty})',f'TargetRotation = {tr}',f'Model = ExtResource("m{id}")',f'MaterialSound = "{sound}"'])
lines.extend(['','[resource]','script = ExtResource("1")','Items = Array[ExtResource("2")](['+', '.join(f'SubResource("Item{i}")' for i in range(18))+'])','Compartments = PackedStringArray('+', '.join('"'+b[0]+'"' for b in bins)+')','Dimensions = Array[Vector2i](['+', '.join(f'Vector2i({b[1]}, {b[2]})' for b in bins)+'])'])
open(os.path.join(ROOT,'Data','SortingRules.tres'),'w',encoding='utf8').write('\n'.join(lines)+'\n')
json.dump({'Items':[dict(Id=i,Name=n,Family=f,Width=w,Height=h,TargetX=x,TargetY=y,TargetRotation=r,Material=s) for i,n,f,w,h,x,y,r,s,*_ in items], 'Compartments':[dict(Id=i,Name=n,Width=w,Height=h) for i,(n,w,h) in enumerate(bins)]},open(os.path.join(ROOT,'Data','sorting-fixture.json'),'w',encoding='utf8'),ensure_ascii=False,indent=2)
print('SORTING_ASSETS_READY: 18 original miniatures, table, editable sources, GLBs and Godot resources')
