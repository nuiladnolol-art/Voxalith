"""Validate and export plain mesh data. No drivers, executable content or external paths in VXM2."""
import bpy,bmesh,re,math,struct
from pathlib import Path
ROOT=Path.cwd()
def registry():
    data=(ROOT/'src/Voxalith.Game/GameData.cs').read_text(encoding='utf-8-sig')
    keys=re.findall(r'public static readonly ItemDefinition (\w+)Item = Item\((\d+),',data)
    items={int(id):key for key,id in keys}
    if not keys or len(keys)!=len(items):raise ValueError('Missing or duplicate ItemDefinition')
    return items

def export():
    expected=registry()
    models={}
    for obj in bpy.context.scene.objects:
        if 'voxel_id' not in obj:continue
        i=obj['voxel_id']
        if i in models or expected.get(i)!=obj['item_key'] or obj.type!='MESH' or obj.modifiers:
            raise ValueError(f'Invalid or duplicate item {obj.name}. Apply modifiers first.')
        models[i]=obj
    if models.keys()!=expected.keys():raise ValueError(f'Missing models: {expected.keys()-models.keys()}')
    blob=bytearray(struct.pack('<4sH',b'VXM2',len(models)))
    total=0
    for i,obj in sorted(models.items()):
        mesh=obj.data
        bm=bmesh.new();bm.from_mesh(mesh)
        if not all(e.is_manifold for e in bm.edges):raise ValueError(f'Open surface in {obj.name}')
        bm.free()
        mesh.calc_loop_triangles()
        tri=mesh.loop_triangles
        mat=obj.matrix_world.to_3x3()
        if mat.determinant()<=0:raise ValueError('Apply mirror and recalculate normals')
        points=[mat@v.co for v in mesh.vertices]
        if not (4<=len(points)<=4096 and 4<=len(tri)<=4096):raise ValueError(obj.name)
        x,y,z=zip(*points)
        xyz=[x,z,[-v for v in y]]
        sizes=[max(a)-min(a) for a in xyz]
        if min(sizes)<max(sizes)*.035 or not min(sizes)>0:raise ValueError(f'Flat {obj.name}')
        blob+=struct.pack('<HHH',i,len(points),len(tri))
        axis={'X':1,'Z':2}.get(obj.get('grip_axis'),0)
        grip=[0,0,0,0]
        if axis:
            from mathutils import Vector
            u,v,w,radius=obj['grip']
            if obj.rotation_euler.to_matrix().to_quaternion().angle>.0001:
                raise ValueError(f'Apply rotations and update grip for {obj.name}')
            pos=mat @ Vector((u,v,w))
            grip=[round((pos0-(max(a)+min(a))*.5)*30000/max(sizes)) for pos0,a in zip((pos.x,pos.z,-pos.y),xyz)]
            grip.append(round(radius*max(obj.scale)*30000/max(sizes)))
            if any(abs(x)>15000 for x in grip) or not 300<=grip[-1]<=4500:raise ValueError(obj.name)
        blob+=struct.pack('<Bhhhh',axis,*grip)
        quant=[[round((v-(max(a)+min(a))*.5)*30000/max(sizes)) for v in a] for a in xyz]
        for p in zip(*quant):blob+=struct.pack('<hhh',*p)
        for t in tri:
            color=mesh.materials[t.material_index].diffuse_color
            rgb=[round(255*max(0,min(v,1))**(1/2.2)) for v in color[:3]]
            if t.area<=0:raise ValueError(obj.name)
            blob+=struct.pack('<HHHBBB',*t.vertices,*rgb)
        total+=len(tri)
    path=ROOT/'assets/models/items.vxm'
    tmp=path.with_suffix('.vxm.tmp')
    tmp.write_bytes(blob);tmp.replace(path)
    print(f'VXM2: {len(models)} complete items, {total} triangles, {len(blob)} bytes')
if __name__=='__main__':export()
