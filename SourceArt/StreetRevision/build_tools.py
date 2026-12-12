"""Project-owned, metre-scale tool meshes; Blender background authoring, no paid services."""
import bpy, bmesh, math, sys
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'Assets/JustOneMorePeel/Art/Tools'
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
bpy.context.scene.unit_settings.system='METRIC'
M={}
bpy.context.preferences.filepaths.save_version = 0
requested = set(sys.argv[sys.argv.index('--') + 1:]) if '--' in sys.argv else set()
for name,color,metal,rough in [('Grip',(.055,.16,.15,1),0,.8),('Steel',(.48,.5,.46,1),.7,.4),('Edge',(.67,.68,.62,1),.8,.28),('Enamel',(.64,.56,.36,1),.15,.65),('Rubber',(.033,.041,.037,1),0,.9)]:
    m=bpy.data.materials.new(name);m.diffuse_color=color;m.use_nodes=True
    bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=color;bs.inputs['Metallic'].default_value=metal;bs.inputs['Roughness'].default_value=rough;M[name]=m
def mesh(name,verts,faces,mat,bevel=0):
    data=bpy.data.meshes.new(name);data.from_pydata(verts,[],faces);data.update()
    bm=bmesh.new();bm.from_mesh(data);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(data);bm.free()
    ob=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(ob);ob.data.materials.append(M[mat])
    if bevel:
        mod=ob.modifiers.new('Soft manufactured edges','BEVEL');mod.width=bevel;mod.segments=3
        bpy.context.view_layer.objects.active=ob;bpy.ops.object.modifier_apply(modifier=mod.name)
        mod=ob.modifiers.new('Weighted normals','WEIGHTED_NORMAL');mod.keep_sharp=True
        bpy.ops.object.modifier_apply(modifier=mod.name)
    return ob
def plate(name,outline,depth,mat,z=0,bevel=.001):
    n=len(outline);v=[(x,y,z+d) for d in [-depth/2,depth/2] for x,y in outline]
    f=[tuple(reversed(range(n))),tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
    return mesh(name,v,f,mat,bevel)
def lathe(name,profiles,mat,center=(0,0,0),segments=32):
    v=[]
    for y,rx,rz in profiles:
        for i in range(segments):
            a=i*math.tau/segments;v.append((center[0]+math.cos(a)*rx,center[1]+y,center[2]+math.sin(a)*rz))
    f=[tuple(reversed(range(segments))),tuple((len(profiles)-1)*segments+i for i in range(segments))]
    for j in range(len(profiles)-1):
        for i in range(segments):
            a=j*segments+i;b=j*segments+(i+1)%segments;f.append((a,b,b+segments,a+segments))
    ob=mesh(name,v,f,mat)
    for p in ob.data.polygons:p.use_smooth=len(p.vertices)==4
    return ob
def export(name):
    objects=list(bpy.context.scene.objects)
    for ob in objects:ob.select_set(True)
    if requested and name not in requested:
        bpy.ops.object.delete(use_global=False)
        return
    bpy.ops.wm.save_as_mainfile(filepath=str(Path(__file__).resolve().parent/(name+'.blend')),copy=True)
    bpy.ops.export_scene.fbx(filepath=str(OUT/(name+'.fbx')),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False)
    bpy.ops.object.delete(use_global=False)
# Expired plastic membership card: rounded physical outline and mapped printed face.
m=bpy.data.materials.new('CardPlastic');m.diffuse_color=(.75,.73,.63,1);M['CardPlastic']=m
outline=[]
for cx,cy,start in [(.039,.053,0),(-.039,.053,90),(-.039,.007,180),(.039,.007,270)]:
    if start==0:
        # Import reflects X. The clipped upper left corner in Unity meets the paper.
        outline.extend([(.043,.049),(.035,.057)])
        continue
    for step in range(9):
        a=math.radians(start+step*90/8);outline.append((cx+.004*math.cos(a),cy+.004*math.sin(a)))
ob=plate('Expired plastic card',outline,.0008,'CardPlastic',bevel=.0002)
uv=ob.data.uv_layers.new(name='Printed card')
for polygon in ob.data.polygons:
    for loop in polygon.loop_indices:
        v=ob.data.vertices[ob.data.loops[loop].vertex_index].co
        u=(v.x+.043)/.086
        front=polygon.normal.z<0
        uv.data[loop].uv=((1-u)*.5 if front else .5+u*.5,(v.y-.003)/.054)
export('Card')
# Forged filling knife: flared blade, ground edge, neck, moulded contoured grip, metal rivets.
def blade_section(name, stations, material):
    verts=[]; faces=[]
    # A raised tang feathers out into spring steel; both faces taper into the working edge.
    for i,(y,width,side,spine) in enumerate(stations):
        for x,z in [(-width,-side),(0,-spine),(width,-side),(width,side),(0,spine),(-width,side)]:
            verts.append((x,y,z))
        if i:
            for j in range(6):
                a=(i-1)*6+j; b=(i-1)*6+(j+1)%6
                faces.append((a,b,b+6,a+6))
    faces.extend([tuple(range(5,-1,-1)),tuple(range(len(verts)-6,len(verts)))])
    return mesh(name,verts,faces,material)
grind=(.188,.071,.0009,.0011)
blade_section('Forged blade',[(.010,.011,.002,.0038),(.039,.014,.0019,.0042),
    (.075,.028,.0016,.0038),(.157,.066,.0011,.0018),(.174,.071,.0011,.0015),grind],'Steel')
blade_section('Ground cutting bevel',[grind,(.198,.070,.00018,.00022)],'Edge')
# 32 x 26 mm oval under the fingers, with stops either side of the grip.
lathe('Contoured rubber handle',[(-.154,.011,.009),(-.153,.016,.012),(-.149,.019,.014),
    (-.144,.020,.015),(-.135,.019,.014),(-.114,.016,.013),(-.023,.016,.013),
    (-.017,.018,.014),(-.012,.019,.015),(-.005,.018,.014),(.001,.016,.012)],'Grip')
lathe('Steel ferrule',[(-.002,.016,.013),(.001,.017,.013),(.010,.016,.012),
    (.014,.015,.010),(.019,.012,.006)],'Steel')
for y in [-.142,-.011]:
    ob=lathe('Flush handle rivet',[(-.001,.003,.003),(.0005,.003,.003)],'Steel')
    ob.rotation_euler[0]=math.pi/2;ob.location=(0,y,-.0148)
for i in range(4):
    y=-.132+i*.005
    lathe('Moulded grip rib',[(y,.0192-i*.0007,.0146-i*.00022),
        (y+.0018,.019-i*.0007,.0145-i*.00022)],'Rubber')
export('Scraper')
# The lighter shoulder leaves the nozzle stem visible. A rolled base and an
# asymmetric filler cap distinguish the enamel tank from the rubber return.
lathe('Oval enamel reservoir',[(-.147,.024,.018),(-.145,.035,.025),(-.138,.040,.030),
    (-.129,.042,.032),(-.116,.044,.033),(-.052,.048,.036),(.008,.048,.036),
    (.030,.046,.035),(.052,.042,.032),(.070,.035,.028),(.086,.023,.022),
    (.096,.019,.018),(.101,.016,.016)],'Enamel',center=(0,0,-.026))
lathe('Reservoir seam',[(.008,.048,.036),(.009,.049,.037),(.013,.049,.037),
    (.014,.048,.036)],'Rubber',center=(0,0,-.026))
# 28 x 30 mm oval straight through the four fingers. Both returns curve
# outside the knuckles, clearing the thumb and the trigger.
grip_path=[(-.123,-.019,.021,.014),(-.134,.011,.018,.013),(-.139,.040,.017,.012),
    (-.138,.063,.017,.012),(-.134,.077,.017,.013),(-.127,.085,.016,.014),
    (-.119,.088,.015,.015),(-.112,.089,.014,.015),(-.016,.089,.014,.015),
    (-.002,.088,.015,.015),(.011,.084,.016,.015),(.022,.077,.017,.014),
    (.030,.065,.018,.014),(.035,.048,.019,.014),(.038,.026,.020,.015),
    (.040,-.008,.022,.017)]
verts=[]; faces=[]; sides=24
for i,(y,z,rx,r) in enumerate(grip_path):
    prev=grip_path[max(0,i-1)]; following=grip_path[min(i+1,len(grip_path)-1)]
    dy=following[0]-prev[0]; dz=following[1]-prev[1]; length=math.hypot(dy,dz)
    for j in range(sides):
        angle=math.tau*j/sides; offset=r*math.sin(angle)/length
        verts.append((rx*math.cos(angle),y-dz*offset,z+dy*offset))
        if i:
            a=(i-1)*sides+j; b=(i-1)*sides+(j+1)%sides
            faces.append((a,b,b+sides,a+sides))
faces.extend([tuple(reversed(range(sides))),tuple(range(len(verts)-sides,len(verts)))])
handle=mesh('Swept rear handle',verts,faces,'Grip')
for p in handle.data.polygons:p.use_smooth=len(p.vertices)==4
lathe('Filler cap',[(.062,.011,.011),(.068,.013,.013),(.077,.013,.013),
    (.079,.011,.011)],'Rubber',center=(.012,0,-.048))
lathe('Nozzle neck',[(.085,.014,.014),(.104,.015,.015),(.110,.011,.011),
    (.167,.011,.011),(.170,.014,.014),(.184,.014,.014)],'Steel',center=(0,0,-.015))
lathe('Broad steam shoe',[(.179,.020,.012),(.184,.039,.017),(.193,.058,.019),
    (.198,.061,.020),(.205,.061,.020),(.211,.057,.018)],'Steel',center=(0,0,-.015))
for x in [-.044,-.022,0,.022,.044]:
    lathe('Steam port',[(.211,.003,.003),(.212,.003,.003)],'Rubber',center=(x,0,-.015),segments=12)
plate('Brass trigger',[(-.002,-.042),(.007,-.042),(.012,-.035),(.011,-.019),
    (.008,-.012),(-.002,-.012)],.014,'Edge',z=.072,bevel=.002)
export('Steamer')
print('TOOLS_EXPORTED:', ', '.join(sorted(requested)) if requested else 'Card, Scraper, Steamer')
