"""Build editable Blender mesh objects for the entire ItemDefinition registry.
Run from repo root: blender -b --factory-startup -t 2 --python-exit-code 1 -P tools/Art/forge.py
The .blend is the editable art source. Re-export edits with export_items.py, not this builder.
"""
import bpy,bmesh,re,math,sys,random
from pathlib import Path
from mathutils import Matrix,Vector
from math import sin,cos,pi,radians
root=Path.cwd()
sys.path.insert(0,str(root/'tools'/'Art'))
from export_items import export,registry
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
mats={}
def dye(c,f):
    return ''.join('%02x'%max(0,min(255,round(int(c[i:i+2],16)*f))) for i in (0,2,4))
def material(c):
    if c not in mats:
        mat=bpy.data.materials.new('Swatch '+c)
        mat.diffuse_color=(*[(int(c[i:i+2],16)/255)**2.2 for i in (0,2,4)],1)
        mat.roughness=.68
        mats[c]=mat
    return mats[c]
class Form:
    def __init__(self):
        self.verts=[];self.faces=[];self.colors=[]
    def ring(self,c,x,y,z,w,h,d,levels,r=0,t=0,q=0,bevel=.36):
        # Profile extruded along Y. Rotations: Z (silhouette), X (pitch), Y (yaw).
        M=Matrix.Rotation(radians(q),3,'Y')@Matrix.Rotation(radians(r),3,'Z')@Matrix.Rotation(radians(t),3,'X')
        def face(ids,color):
            self.faces.append(tuple(ids)); self.colors.append(color)
        a=1-bevel
        corners=[(-a,-1),(a,-1),(1,-a),(1,a),(a,1),(-a,1),(-1,a),(-1,-a)] if bevel else [(-1,-1),(1,-1),(1,1),(-1,1)]
        n=len(corners); start=len(self.verts)
        for j,(hfrac,scale) in enumerate(levels):
            for u,v in corners:
                p=M@Vector((u*w*scale*.5,hfrac*h,v*d*scale*.5))+Vector((x,y,z))
                self.verts.append((p.x,-p.z,p.y))
            if j==0: face(range(start,start+n),c)
            else:
                i=start+(j-1)*n
                for a0 in range(n):
                    a1=(a0+1)%n
                    face((i+a0,i+a0+n,i+a1+n,i+a1),c)
        top=len(self.verts)-1
        face(range(top,top-n,-1),c)
    def box(self,c,x,y,z,w,h,d,r=0,t=0,q=0,bevel=0,taper=1,base=1):
        self.ring(c,x,y,z,w,h,d,[(-.5,base),(.5,taper)],r,t,q,bevel)
    def puff(self,c,x,y,z,w,h,d,r=0,t=0,q=0):
        self.ring(c,x,y,z,w,h,d,[(-.5,.52),(-.26,.94),(.14,1),(.39,.78),(.5,.4)],r,t,q,.52)
    def finish(self,id,k):
        m=bpy.data.meshes.new(k)
        m.from_pydata(self.verts,[],self.faces)
        colors=list(dict.fromkeys(self.colors))
        for col in colors:m.materials.append(material(col))
        for poly,c in zip(m.polygons,self.colors):poly.material_index=colors.index(c)
        bm=bmesh.new();bm.from_mesh(m)
        bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
        assert all(e.is_manifold for e in bm.edges),k
        bm.to_mesh(m);bm.free();m.update()
        obj=bpy.data.objects.new(f'{id:03d}  {k}',m);scene.collection.objects.link(obj)
        obj['voxel_id']=id;obj['item_key']=k
        # xyz is in Blender object space. Radius is the clear opening for the fingers.
        if k.endswith('Bucket'):
            obj['grip']=[0.,2.06,10.52,.94]
            obj['grip_axis']='X'
        elif re.fullmatch(r'(Wood|Stone|Iron|Gold|Diamond)(Axe|Shovel|Sword|Hoe|Pickaxe)',k):
            obj['grip']=[0.,0.,-5.28 if k.endswith('Sword') else -5.1,1.18]
            obj['grip_axis']='Z'
        elif k=='Bow':
            obj['grip']=[3.,0.,0.,1.25]
            obj['grip_axis']='Z'
        elif k in ['Stick','Torch','BlazeRod']:
            obj['grip']=[0.,0.,-3.63 if k=='BlazeRod' else -3.3,1.42]
            obj['grip_axis']='Z'
        # A catalogue grid; translations are never part of the game mesh.
        obj.location=((len(scene.objects)-1)%12*24,0,-((len(scene.objects)-1)//12)*24)
        return obj
umber='7c4533';cedar='b76e3f';honey='e0a35b';bark='543638'
ink='273246';pearl='fff1cf';gold='f3b849';sky='6cdfd4';ever='246e62'
def sculpture(k):
    m=Form(); B=m.box; P=m.puff
    tier={'Wood':'ce8042','Stone':'86959d','Iron':'c5dce1','Gold':'ffc13c','Diamond':'36d3d6','Leather':'ae5930'}
    tool=re.fullmatch(r'(Wood|Iron|Diamond|Gold|Stone)(Axe|Shovel|Sword|Hoe|Pickaxe)',k)
    armor=re.fullmatch(r'(Diamond|Iron|Leather)(Helmet|Chestplate|Boots|Leggings)',k)
    def gem(c,x,y,z,w,h,d):
        m.ring(c,x,y,z,w,h,d,[(-.5,.09),(.12,1),(.29,.99),(.5,.54)],bevel=.49)
    def leaf(x,y,z,ang,c='79ae49',size=1):
        B(c,x,y,z,2.6*size,5*size,1.7*size,ang,4,-6,.22,.12)
    def clasp(x,y,z,c=gold):
        B(c,x,y,z,2.1,2.1,.7,45);B(ink,x,y,z+.39,.98,.98,.22,45)
    if tool:
        metal=tier[tool[1]];shape=tool[2];pale=dye(metal,1.2);dark=dye(metal,.63)
        # The sword's wood stops inside the guard; a full length shaft
        # overlaps the steel blade at equal depth.
        B(cedar,0,-5.04 if shape=='Sword' else -1.45,0,1.9,5.23 if shape=='Sword' else 12.4,1.75 if shape=='Sword' else 1.9,bevel=.28)
        B(umber,0,-5.3,0,2.2,3.7,2.2,bevel=.22)
        for y in [-7.12,-3.6,3.04]:B(dark,0,y,0,2.35,.66,2.35,bevel=.21)
        if shape=='Pickaxe':
            B(metal,0,5,0,9,2.65,2.8,bevel=.17)
            for s in [-1,1]:
                B(metal,4.7*s,4.14,0,4.1,2.2,2.5,-s*32)
                B(pale,6.46*s,2.48,0,1.56,3,1.8,23*s,base=.11)
            B(dark,0,5,0,2.8,3.05,3.21,bevel=.1);clasp(0,5,1.58,honey)
        if shape=='Axe':
            B(dark,-1.26,4.85,0,6.3,2.96,3,bevel=.16)
            B(metal,3.4,4.7,0,5.4,4.2,2.65,5,bevel=.16,base=.77)
            B(pale,5.8,4.05,0,1.9,6.4,1.5,-5,bevel=.26,taper=.62)
            clasp(.3,4.8,1.45)
        if shape=='Shovel':
            B(metal,0,5.06,0,6.6,4.7,2,bevel=.27)
            B(pale,0,8,0,6.4,1.9,1.7,bevel=.15,taper=.35)
            B(dark,0,4,1.03,1.55,5.7,.7,taper=.37)
        if shape=='Hoe':
            B(metal,1.6,5.02,0,9.4,2.35,2.3,bevel=.22)
            B(dark,0,5,0,2.8,3.7,3,bevel=.23);B(pale,5.2,3.16,0,2,4.1,3.2,19,bevel=.2,base=.61)
        if shape=='Sword':
            B(metal,0,1.9,0,3.4,10,1.9,bevel=.38)
            B(pale,0,7.4,0,3.4,2.35,1.8,bevel=.38,taper=.08)
            B(pale,-.56,2,1,1,9,.25,4,taper=.24)
            B(dark,0,-2.45,0,8,1.6,2.7,bevel=.25)
            for s in [-1,1]:B(metal,3.75*s,-1.77,0,1.6,2.7,2.45,-s*29)
            clasp(0,-2.5,1.51,sky)
    elif armor:
        c=tier[armor[1]]; dark=dye(c,.56);light=dye(c,1.22)
        if armor[2]=='Helmet':
            B(c,0,2,0,12,5,10,bevel=.3,taper=.82);B(light,0,.41,0,12.72,1.68,10.7,bevel=.3)
            B(dark,0,-1,-3.3,11,6.4,3.6,bevel=.15)
            for s in [-1,1]:B(c,s*4.93,-1.67,1,2.04,6.5,8,bevel=.15,base=.81)
            clasp(0,.75,5.42)
        if armor[2]=='Chestplate':
            B(c,0,-.8,0,10,11,6.9,bevel=.21,base=.83);B(dark,0,-5.55,0,9.3,1.24,6.8,bevel=.15)
            for s in [-1,1]:
                B(light,5.85*s,3.8,0,4.46,4.85,8.15,10*s,bevel=.25,taper=.79)
                B(dark,1.56*s,3.75,3.52,1.55,4,.69,-s*47)
            clasp(0,.38,3.40)
        if armor[2] in ('Leggings','Boots'):
            boots=armor[2]=='Boots'
            if not boots:
                B(c,0,4,0,11.1,4.45,5.6,bevel=.18);B(dark,0,5.83,0,11.5,1.72,6.1);clasp(0,5.8,3.1)
            for s in [-1,1]:
                x=s*(3.16 if boots else 2.9)
                B(c,x,-.3,0,5.08,9.7 if not boots else 7,5.25,bevel=.22,taper=1.04)
                if boots:
                    B(dark,x,-4.3,1.46,5.5,1.63,9.2,bevel=.2)
                    B(c,x,-2.8,2.2,5.4,2.93,7,bevel=.24,taper=.86)
                    B(light,x,2.6,0,5.67,1.8,6.5,bevel=.22)
                else:B(light,x,-1.3,2.46,4.41,3.1,1.34,bevel=.15,base=.71)
    elif k in ['Apple','GoldenApple','Potato','BakedPotato','Egg','EnderPearl','EyeOfEnder','ChorusFruit','EndSlime']:
        if 'Apple'in k:
            c='ed4b3f' if k=='Apple' else 'ffc333'
            for s in [-1,1]:P(c if s>0 else dye(c,.92),s*2.03,-.8,0,8,10.9,10.2,-s*10)
            B(umber,.2,5,0,1.31,4,1.5,-12);leaf(2.45,6,0,-61)
            B(pearl,-2.7,1.1,4.9,1.7,1.57,.41,8)
        elif k=='Egg':m.ring('fff0c6',0,0,0,9.9,13,9.9,[(-.5,.5),(-.31,.95),(-.1,1),(.23,.81),(.45,.48),(.5,.21)],bevel=.55)
        elif 'Potato'in k:
            P('dc994e' if k=='Potato' else 'a86036',0,0,0,13,8.5,9,12)
            if k=='BakedPotato':
                B('ffdb8a',0,3.46,0,8.3,2.36,4,11,bevel=.25);B('ffef99',-.7,4.8,1,3.1,1.3,2.5,12)
            else:
                for x,y in [(-2.7,1),(.6,-.7),(3.1,1.2)]:B('9d5d32',x,y,4.41,1,.98,.5)
        elif k=='EndSlime':
            B('27b99e',0,0,0,12,9.6,11,bevel=.39,taper=.83)
            for s in [-1,1]:B('f9e490',s*2.5,.67,5.26,2.1,2.2,.8)
            B('123f50',0,-1.7,5.20,3,.84,.66)
        elif k=='ChorusFruit':
            for x,y,z in [(-2,-2,1),(1,-3,-2),(2,1,2),(-1,3,-1)]:P('b965bc',x,y,z,7,8,7)
            leaf(1,6,0,-46,'91caae');leaf(-1,6,0,55,'77b59d')
        else:
            P('278987',0,0,0,11.5,12,11.5);P('8cffe5',-1.86,1.78,5.63,2.51,2.4,.73)
            if k=='EyeOfEnder':
                B(gold,0,0,5.25,8.7,1.5,8,t=90,bevel=.46)
                B('153047',0,0,6.1,2.64,5.3,1.1,bevel=.32)
    elif k in ['Diamond','NetherQuartz','EnderCrystal','Coal','Charcoal','Flint','FlintAndSteel']:
        if k in ['Diamond','EnderCrystal']:
            gem('51e4db' if k=='Diamond' else 'cd74f5',0,0,0,12,11,12)
            B('d8ffff',-1.74,2.05,5.92,1.52,1.51,.59,45)
            if k=='EnderCrystal':
                for a in (0,90):B(gold,0,.4,0,14.7,.78,1.2,a)
        elif k=='NetherQuartz':
            for s in [-1,1,0]:gem('fff0df',s*3.5,1 if s==0 else -1,abs(s),4.7,13 if s==0 else 8,5)
        else:
            c={'Coal':'333a4d','Charcoal':'493139'}.get(k,'7e89a3')
            for x,y,z,w,r in [(-2,-1,0,7.8,13),(2.4,1,1,6.7,-21),(.4,3.42,0,5,12)]:
                B(dye(c,1.16 if y>0 else .92),x,y,z,w,w*.82,w*.9,r,bevel=.42,taper=.66)
            if k=='FlintAndSteel':
                B('c7d7e3',-3.9,1.4,3.67,2.3,10.1,1.74,-29)
                B('e5ecdf',-1.2,5.8,3.67,5.1,2,1.74,-10)
    elif 'Ingot'in k:
        c='f5b43d' if k=='GoldIngot' else 'bdd0dc'
        B(c,0,0,0,14,5.7,7.9,bevel=.11,taper=.76);B(dye(c,1.3),0,2.94,0,7.6,.34,1.38)
    elif k=='Porridge':
        B(cedar,0,-1,0,11,6,10.6,base=.71,bevel=.48)
        B(honey,0,2.2,0,11.8,1.25,11.4,bevel=.49)
        B('f4bd70',0,2.9,0,9.91,.48,9.6,bevel=.51)
        B(honey,3.18,4.28,0,1.19,6.76,1.3,-31)
    elif k in ('Bucket','WaterBucket','LavaBucket'):
        # One hollow shell. Profile returns down the inner wall to a raised floor.
        start=len(m.colors)
        levels=[(-5.7,.69),(-5.48,.735),(-4.98,.735),(-4.9,.707),
                (3.1,.972),(3.17,1.054),(3.97,1.054),(4.19,1.023),
                (4.19,.873),(3.86,.87),(-4.55,.608)]
        m.ring('8899ad',0,0,0,11.4,1,11.4,levels,bevel=.55)
        for j,color in enumerate(['658097','455875','c3d4da','879cb1','657c96',
                                  'cbdde0','e6eff0','f1f6f2','677e90','44586e']):
            m.colors[start+1+j*8:start+9+j*8]=[color]*8
        m.colors[-1]='32455d'
        if k!='Bucket':
            water=k=='WaterBucket'
            liquid='28aee7' if water else 'fc5724'
            light='96efff' if water else 'ffd442'
            B(liquid,0,2.74,0,9.77,.71,9.77,bevel=.55,taper=1.01,base=.98)
            for x,z,w in [(-2,1,2.7),(-1,2,1.6),(2.1,-1,1.72)]:
                B(light,x,3.092,z,w,.046,.45,q=14)
            if not water:B('ffac23',1.7,3.092,1.72,2.9,.071,.86,q=44)
        # Axle studs, rigid arched bail and a central wood grip. All bars stay
        # outside the rolled lip until well above the mouth, even on a full pail.
        def bar(a,b,c):
            a=Vector(a); b=Vector(b); dx,dy,dz=b-a
            roll=math.degrees(math.atan2(-dx,dy))
            pitch=math.degrees(math.atan2(dz,math.hypot(dx,dy)))
            B(c,*((a+b)/2),.93,(b-a).length+.42,.98,roll,pitch,bevel=.30)
        for s in [-1,1]:
            B('4b627d',s*5.41,2,0,2.62,1.15,2.55,90,bevel=.56)
            B(ink,s*6.1,2,0,1.5,2.53,1.54,90,bevel=.58)
            B(gold,s*7.16,2,0,1.17,.52,1.17,90,bevel=.51)
            bar((s*6.75,2,0),(s*6.75,7.22,-1.27),'34465b')
            bar((s*6.75,7.22,-1.27),(s*3.41,10.52,-2.06),'34465b')
        bar((-3.41,10.52,-2.06),(3.41,10.52,-2.06),'35485d')
        B(cedar,0,10.52,-2.06,1.76,5.41,1.84,90,bevel=.45)
        for s in [-1,1]:B(gold,s*2.51,10.52,-2.06,1.88,.46,1.95,90,bevel=.45)
    elif k.startswith(('Cooked','Raw')) or k=='RottenFlesh':
        c='a1ae59' if k=='RottenFlesh' else ('dc6360' if k.startswith('Raw') else 'b86636')
        x=1 if k.endswith('Chicken') else (-1 if k.endswith('Mutton') else 0)
        P(c,-x*1.52,.4,0,9.7 if x else 13,8,7,21 if x else 13)
        if x:
            B(pearl,x*4.3,-2.3,0,1.9,8,2.42,x*56);P(pearl,x*7,-4,0,3.4,3.1,3.1)
        if k.endswith('Beef'):
            B('ffcc9e',-2,.6,3.57,1,5,.4,-26);B('f8ceae',2,1.1,3.58,.85,4.6,.4,-29)
        elif k.endswith('Pork'):
            B('ffd59d',0,3.1,2.58,9,1.57,2.24,13,bevel=.25)
            P(pearl,3,.12,3,2.5,2.6,1)
        elif k=='RottenFlesh':B('61723d',1.9,.76,3.32,4,2.56,1.55,-16)
    elif k=='Bread':
        P('d69245',0,0,0,15,7.26,8.36,4)
        for i in [-1,0,1]:B('ffdc88',3.46*i,2.9+.2*i,1.22,1.28,1.8,4.25,-21,20,-15,.3)
    elif k=='Carrot':
        B('f5762a',0,-1.76,0,5.6,11.81,5.6,-17,bevel=.41,base=.17)
        for i in [-1,0,1]:leaf(1.38+i,4.85,i*1.2,-32*i-10,'7fb445' if i else '47865b')
        for i in [0,1]:B('ffd267',.4-i,-.07-i*2.62,2.08-i*.57,2.1,.7,.61,-16)
    elif k in ['Stick','Torch','BlazeRod']:
        B('ff9439' if k=='BlazeRod' else cedar,0,0,0,2.6,15,2.4,bevel=.29)
        for i in [-1,1]:B(gold if k=='BlazeRod' else umber,0,5.41*i,0,2.8,1.37,2.8,bevel=.24)
        if k=='Torch':
            B('6d413a',0,5.42,0,4,3.42,4,bevel=.18)
            B('ff8a27',0,8,0,4.21,5,4.21,-8,bevel=.45,taper=.19)
            B('fff585',-.4,8,1.27,2.1,4.6,1.7,9,bevel=.25,taper=.13)
        if k=='BlazeRod':
            for i in [-1,1]:
                B('ffe779',i*2.12,3.32+.62*i,0,.85,4.6,.85)
                B(gold,i*1.38,2.82+1.02*i,0,1.8,.74,.78)
    elif k in ['Feather','Arrow','Bone','Wheat']:
        B(honey if k in ['Arrow','Wheat'] else pearl,0,0,0,1.61,14.4,1.52,bevel=.22)
        if k=='Bone':
            for s in [-1,1]:
                for i in [-1,1]:P(pearl,i*1.19,s*5.88,0,3.35,3.7,3.2)
        if k=='Arrow':
            B('a9c3d0',0,6,0,4.84,5.64,3.6,bevel=.29,taper=.08)
        if k!='Bone':
            for i in range({'Arrow':1,'Feather':5,'Wheat':4}[k]):
                for s in [-1,1]:
                    if k=='Wheat':
                        P('ffdf67' if s>0 else 'e7ad42',s*1.41,-1+i*2.22+s*.38,0,2.29,3.8,2,-s*32)
                    else:
                        B('cbe7e7' if s>0 else pearl,s*1.42,(-5.13 if k=='Arrow' else -2.87+i*2.05)+s*.35,0,2.4,4.8,1.53,s*34 if k=='Arrow' else -s*33,bevel=.25,taper=.31)
            if k=='Wheat':leaf(-2.2,-3.16,0,45);leaf(2.1,-4.56,0,-48,'a6bf43')
    elif k in ['Gunpowder','WheatSeeds','BoneMeal','Sawdust','GlowstoneDust','BlazePowder']:
        c={'Gunpowder':'475064','WheatSeeds':'a1b950','BoneMeal':'f1ead6','Sawdust':'d69c51','GlowstoneDust':'fadc55','BlazePowder':'ff7531'}[k]
        for i in range(7):
            a=i*2.4
            P(dye(c,.83+.085*(i%4)),3.05*cos(a) if i<5 else (i-5.6)*2,(-1 if i<5 else 2)+.52*sin(a),2.68*sin(a) if i<5 else 0,4,5 if k=='WheatSeeds' else 4,3.9,i*24)
        if k=='WheatSeeds':leaf(0,4,0,-21)
    elif k in ['Leather','String','MusicDisc']:
        if k=='Leather':
            B(cedar,0,0,0,9,11,2.31,bevel=.25)
            for i in [-1,1]:
                for s in [-1,1]:B(umber,4.32*i,4.68*s,0,3,5,2.12,-i*s*29)
            B(honey,-1,1,1.15,4,4,.74,11)
        elif k=='String':
            for i in range(4):B('f7efdf' if i%2 else 'ced5d6',0,2.24*i-3.36,0,10,2.41,10,bevel=.56)
            B('99a3ad',0,0,4.92,1.69,9.8,1.12,-33,bevel=.28)
        else:
            for z,c,w,h in [(0,ink,14,2.23),(1.17,'445467',10,.3),(1.34,'192637',8,.42),(1.61,'f07142',6,.66),(1.96,'ffd760',2,.27)]:
                B(c,0,0,z,w,h,w,t=90,bevel=.57)
    elif k=='Bow':
        B(umber,3,0,0,2.1,6.1,2.45,bevel=.35)
        for s in [-1,1]:B(pearl,-3.8,s*3.99,0,.44,8.06,.52)
        for s in [-1,1]:
            B(cedar,1.52,s*4.56,0,1.8,6.53,1.8,s*37)
            B(honey,-1.56,s*7.12,0,1.42,4.98,1.52,s*63)
            B(gold,3,s*2.21,0,2.42,.93,2.53)
    elif k=='Shield':
        B('a7b7bf',0,1.8,0,12,10,2.9,bevel=.15)
        B('a7b7bf',0,-5,0,12,4.2,2.9,bevel=.15,base=.21)
        for i in range(-2,3):B(cedar if i%2 else umber,i*2,.61+abs(i)*.67,1.5,1.95,11-abs(i)*1.37,1)
        clasp(0,1,2.33);B(bark,0,1,-2,2,5,2)
    elif k.endswith(('Totem','Artifact')) or k=='VoidKey':
        base,accent=next((v for a,v in {'Desert':('c37d36','fbe471'),'Swamp':('367859','98ee88'),'Nether':('863d48','ff7839'),'Void':('58407d','cf87ff')}.items() if k.startswith(a)),('d77d30',sky))
        if k.endswith('Totem'):
            B(base,0,-2.6,0,5.1,8,4.3,bevel=.23,base=.66)
            B(gold,0,2.51,0,8.21,6.4,5.63,bevel=.27)
            B(base,0,5.13,0,8.9,2,6.2,bevel=.23)
            for s in [-1,1]:
                B(base,s*4.84,-1.7,0,5.8,2.5,3.17,s*34)
                B(ink,s*1.91,2.51,2.95,2,2.12,.62);B(accent,s*1.84,2.51,3.28,1.4,1.4,.31)
            clasp(0,-2.52,2.1,accent)
        elif k=='VoidKey':
            B(base,0,-1,0,2.4,13,2.62,bevel=.21)
            for i in [-4,-6.6]:B(gold,1.36,i,0,4.78,1.69,2.4)
            B(base,0,4.4,0,6.32,6.32,3,45);clasp(0,4.4,1.62,accent)
        else:
            gem(accent,0,1,0,9.8,12.53,9.8)
            B(base,0,-4.51,0,9.42,3.8,8.51,bevel=.35,base=.6)
            for s in [-1,1]:B(base,s*4.98,-.85,0,2.42,10,3,-s*21,bevel=.29,taper=.26)
            clasp(0,-4.41,4,gold)
    elif k in ['RedFlower','YellowFlower','OakSapling']:
        tree=k=='OakSapling'
        B(umber if tree else ever,0,-1.73,0,1.61,10,1.62)
        for s in [-1,1]:leaf(2.16*s,-2-s,-s,-s*54)
        if tree:
            for s in [-1,1,0]:B('638f3f' if s else '9cbd4d',s*2.85,2+3*(not s),s,5.3,5.3,5.36,bevel=.26)
        else:
            for i in range(6):
                a=i*pi/3
                P('ff5450' if k=='RedFlower' else 'ffd240',2.65*cos(a),3+2.65*sin(a),.4,3.94,3.84,2.72)
            P('feb341' if k=='RedFlower' else '9f5636',0,3,1.73,3.6,3.6,2.21)
    elif k=='Glass':
        for s in [-1,1]:
            for i in [-1,1]:
                for x,y,z in [(0,s,i),(s,0,i),(s,i,0)]:B('aee2e9',x*5.5,y*5.5,z*5.5,1.18 if x else 12,1.18 if y else 12,1.18 if z else 12)
        B('e3ffff',2.5,2.5,5.51,1,6,1,45)
    elif k=='Rail':
        for i in [-1,0,1]:B(umber,0,-.5,i*5,13,1.62,2.71)
        for s in [-1,1]:B('b8c1bf',s*4,.76,0,1.65,1.76,14)
    elif k=='Bed':
        B(cedar,0,-1,0,14,2.4,9)
        for x in [-5.5,5.5]:
            for z in [-3.4,3.4]:B(umber,x,-2.8,z,2.2,2,2.2)
        B('e14841',2.1,1,0,10.53,3.3,9.51,bevel=.14)
        B(pearl,-5.11,1.5,0,4.6,3.7,9.5,bevel=.16,taper=.84)
    elif k=='Door':
        B(cedar,0,-3,0,9,10,2.47)
        for s in [-1,1]:B(umber,s*3.77,4.9,0,1.43,5.89,2.51)
        B(honey,0,7.2,0,8.9,1.72,2.67);B(honey,0,1.6,0,9.3,1.67,2.65)
        B(umber,0,-3.12,1.31,5.37,5.8,.55);B(gold,3.22,-.41,1.56,1.61,1.63,1.08)
    elif k in ('Workbench','Chest','Jukebox','Furnace','TNT','EndPortalFrame'):
        h=9 if k=='Chest' else 12
        c={'Furnace':'748191','Jukebox':'944836','EndPortalFrame':ever,'TNT':'d34230'}.get(k,cedar)
        B(c,0,0,0,12,h,12,bevel=.09)
        for i in [-1,1]:B(dye(c,.69),0,i*(h/2-.5),0,12.36,1.21,12.36)
        if k=='Chest':
            B(umber,0,1,0,12.67,.85,12.67);B(gold,0,.46,6.42,2.2,3.51,1.21);clasp(0,1,7.1)
        elif k=='Furnace':
            B(ink,0,0,6,9,6,1);B('ef7a31',0,-1.87,6.55,6.1,1.21,.47)
            for i in [-1,0,1]:B('b7c1c5',i*2.6,1,6.6,.96,4,.91)
        elif k=='TNT':
            B(pearl,0,0,0,12.6,4,12.6);B(ink,0,0,6.36,1.3,3.56,.3);B(ink,0,1.27,6.36,4.3,1,.34);B(bark,-.61,7,0,1.37,3,1.41,21)
        elif k=='EndPortalFrame':
            B('d1cb97',0,4.7,0,12.91,3.1,12.91)
            B(ink,0,6.43,0,8,.91,8,bevel=.38);clasp(0,.82,6,sky)
        elif k=='Jukebox':
            B(ink,0,6.1,0,8,1,1.41)
            for i in [-1,1]:
                B(bark,2.94*i,0,6,4.6,1.19,4.6,t=90,bevel=.54)
                B(honey,2.94*i,0,6.6,2.32,1,2.32,t=90,bevel=.54)
        else:
            B(honey,0,6.2,0,13,1.52,13)
            for i in [-1,1]:
                B(umber,i*2,7,0,.62,.26,11);B(umber,0,7,i*2,11,.23,.62)
                B(bark,i*4.7,0,6,1.22,10,1.12)
    else:
        palette={'Dirt':'865538','Stone':'8091a1','Log':'885235','Plank':'c8884a','Sand':'ead08e','Gravel':'887f82','Cobblestone':'657284','Obsidian':'332c4c','WhiteWool':'eeeadd','Netherrack':'8d3942','SoulSand':'684335','Glowstone':'ffd96c','NetherBrick':'582934','MossyCobblestone':'617061','ChiseledSandstone':'d9ae64','EndStone':'dbd39e','WoodSlab':'bd7842','StoneSlab':'8091a1','SmoothStoneSlab':'a7b0b5'}
        ore={'CoalOre':'293344','GoldOre':'ffcc56','IronOre':'f1b386','DiamondOre':'49e8db','NetherQuartzOre':'fff2db'}
        c=('9a3741' if k=='NetherQuartzOre' else '728193') if k in ore else palette[k]
        h=6 if k.endswith('Slab') else 12
        B(c,0,0,0,12,h,12,bevel=.064)
        if k in ore:
            for x,y in [(-3,2),(1,1),(2,-3)]:
                B(ore[k],x,y,6,2.62,2.86,1.02,16*x);B(ore[k],-x,6,y,2.2,1.22,2.22,q=19*x)
        elif k in ['Log','Plank','WoodSlab']:
            if k=='Log':
                B(honey,0,6,0,10,.41,10,bevel=.22)
                for i in [7,4]:B(umber if i==7 else honey,0,6.4-0.035*i,0,i,.32,i,bevel=.23)
            for i in ([-1,1] if h==12 else [0]):
                B(dye(c,.68),0,0 if k=='Log' else i*2,6,11.81,.73,.41,90 if k=='Log' else 0)
                if k=='Log':m.verts[-8:]=[(x+i*2,y,z) for x,y,z in m.verts[-8:]]
        elif k=='ChiseledSandstone':
            for i in [7,4,1.6]:B(dye(c,.71 if i!=4 else 1.2),0,0,6.56-i*.07,i,i,.31,45)
        else:
            for i in range(6):
                col='87aa53' if k=='MossyCobblestone' and i%2 else dye(c,.78 if i%3 else 1.16)
                x=-3.1+6.1*(i%2);y=(i//2-1)*.306*h
                B(col,x,y,6,5.65 if k in ['NetherBrick','Cobblestone','MossyCobblestone'] else 2.2+i%3,.21*h,.4,bevel=.16)
    return m

for id,k in registry().items():
    sculpture(k).finish(id,k)
bpy.context.view_layer.update()
scene.unit_settings.system='NONE'
bpy.context.preferences.filepaths.save_version=0
(root/'art').mkdir(exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=str(root/'art'/'Voxalith-Items.blend'),compress=True)
export()
