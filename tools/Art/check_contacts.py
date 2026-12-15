"""Check touching submeshes in the open Blender catalogue; boots come in pairs."""
import bpy,bmesh
from mathutils.bvhtree import BVHTree
from mathutils import Vector
count=0
for o in bpy.context.scene.objects:
    if o.type!='MESH' or 'voxel_id' not in o:continue
    count+=1
    bm=bmesh.new();bm.from_mesh(o.data);bm.verts.ensure_lookup_table()
    todo=set(bm.verts);parts=[]
    while todo:
        todo2=[todo.pop()];island=set(todo2)
        while todo2:
            v=todo2.pop()
            for e in v.link_edges:
                n=e.other_vert(v)
                if n in todo:
                    todo.remove(n);island.add(n);todo2.append(n)
        faces=list({face for v in island for face in v.link_faces})
        verts=list(island);ix={v:i for i,v in enumerate(verts)}
        bvh=BVHTree.FromPolygons([v.co for v in verts],[[ix[v] for v in f.verts] for f in faces],epsilon=.027)
        parts.append((bvh,sum([v.co for v in verts],Vector((0,0,0)))/len(verts),len(faces)))
    groups=[set([i]) for i in range(len(parts))]
    for i,(a,center,nf) in enumerate(parts):
        for j in range(i):
            b=parts[j][0]
            if a.overlap(b):
                g=groups[i]|groups[j]
                for k in g:groups[k]=g
    groups=sorted(set(tuple(sorted(q)) for q in groups),key=len,reverse=True)
    if len(groups)!=(2 if o['item_key'].endswith('Boots') else 1):
        print('LOOSE',o['item_key'],[[tuple(round(f,1) for f in (parts[i][1].x,parts[i][1].z,-parts[i][1].y)) for i in g] for g in groups[1:]])
        raise ValueError('Unexpected disconnected parts in '+o['item_key'])
    bm.free()
print(f'Checked touching components on {count} models (pairs of boots count as two solids).')
