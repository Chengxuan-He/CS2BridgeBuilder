"""Measured Parisian half-pier cut closure and shared-node coordinates (offline)."""
from collections import Counter, defaultdict
import numpy as np

def cross(a,b): return a[0]*b[1]-a[1]*b[0]

def close_half(mesh, part, origins, displacements, gradients, source_triangles, weights, triangles, source_faces, datum, allowance):
    original_count=len(origins)
    points=np.asarray(origins,dtype=float)
    coefficient=np.asarray(displacements,dtype=float)
    edge_counts=Counter(); representatives={}
    for tri in triangles:
        for ia,ib in zip(tri,tri[1:]+tri[:1]):
            a,b=points[ia],points[ib]
            if max(abs(a[2]),abs(b[2]))>1e-6: continue
            ka,kb=tuple(np.round(a[:2],5)),tuple(np.round(b[:2],5))
            if ka==kb:continue
            representatives.setdefault(ka,ia);representatives.setdefault(kb,ib)
            edge_counts[tuple(sorted((ka,kb)))]+=1
    edges=[edge for edge,count in edge_counts.items() if count%2]
    adj=defaultdict(list)
    for a,b in edges:adj[a].append(b);adj[b].append(a)
    assert all(len(v)==2 for v in adj.values())
    first=min(adj);loop=[first];previous=None;current=first
    while True:
        nxt=next(x for x in adj[current] if x!=previous)
        if nxt==first:break
        loop.append(nxt);previous,current=current,nxt
    assert set(loop)==set(adj), 'Unexpected holes or multiple cut domains'
    polygon=[representatives[k] for k in loop]
    area=sum(cross(points[a,:2],points[b,:2]) for a,b in zip(polygon,polygon[1:]+polygon[:1]))/2
    if area<0:polygon.reverse()
    area=abs(area)
    # Ear clipping retains the actual non-convex cut boundary, never its bounds.
    # Adjacent source triangles subdivide straight boundary segments. Remove only
    # exactly collinear stations with matching displacement, retaining the same cut.
    simplified=polygon.copy();changed=True
    while changed:
        changed=False
        for j,b in enumerate(simplified):
            a,c=simplified[j-1],simplified[(j+1)%len(simplified)]
            pa,pb,pc=points[[a,b,c],:2];ac=pc-pa
            t=np.dot(pb-pa,ac)/np.dot(ac,ac)
            if 0<=t<=1 and np.linalg.norm(pb-pa-t*ac)<1e-8 and abs(coefficient[b]-(coefficient[a]+t*(coefficient[c]-coefficient[a])))<1e-8:
                simplified.pop(j);changed=True;break
    working=simplified.copy();cap=[]
    while len(working)>3:
        ears=[]
        for j,b in enumerate(working):
            a,c=working[j-1],working[(j+1)%len(working)]
            pa,pb,pc=points[[a,b,c],:2]
            if cross(pb-pa,pc-pb)<=1e-10:continue
            inside=False
            for k in working:
                if k in (a,b,c):continue
                pk=points[k,:2]
                if min(cross(pb-pa,pk-pa),cross(pc-pb,pk-pb),cross(pa-pc,pk-pc))>=-1e-10:
                    inside=True;break
            if inside:continue
            quality=cross(pb-pa,pc-pb)/(np.dot(pb-pa,pb-pa)+np.dot(pc-pb,pc-pb)+np.dot(pa-pc,pa-pc))
            ears.append((quality,j,(a,b,c)))
        assert ears, 'Measured cut cannot be triangulated without changing its boundary'
        _,j,tri=max(ears);cap.append(tri);working.pop(j)
    cap.append(tuple(working))
    # The opposite authored wall provides a flat face with the required inward
    # normal and its measured planar UV density. Its material is unchanged.
    source=mesh['positions'].astype(float);faces=mesh['faces'];q=source[faces]
    normal=np.cross(q[:,1]-q[:,0],q[:,2]-q[:,0]);desired=1 if part==1 else -1
    eligible=(np.ptp(q[:,:,2],axis=1)<1e-6)&(q[:,:,2].mean(1)*desired>22.9)&(normal[:,2]*desired>0)
    ids=np.flatnonzero(eligible); assert len(ids)
    donor=int(ids[np.argmax(np.linalg.norm(normal[ids],axis=1))]); donor_vertices=faces[donor]
    inverse=np.linalg.inv(np.vstack((source[donor_vertices,:2].T,np.ones(3))))
    cap_area=0
    for tri in cap:
        if desired<0:tri=tri[::-1]
        p=points[list(tri)].copy();c=coefficient[list(tri)]
        cap_area+=abs(cross(p[1,:2]-p[0,:2],p[2,:2]-p[0,:2]))/2
        g=np.linalg.lstsq(p[1:]-p[0],c[1:]-c[0],rcond=None)[0]
        out=[]
        for point,coef in zip(p,c):
            out.append(len(origins));origins.append(point.copy());displacements.append(coef);gradients.append(g)
            source_triangles.append(donor_vertices);weights.append(inverse@np.array([point[0],point[1]+datum,1.]));
        triangles.append(out);source_faces.append(donor)
    assert abs(cap_area-area)<1e-7
    # Original repeat faces coincide at the one native node; the full pair is one
    # object. Its outer cut planes retain the measured rigid half-pier thickness.
    shift=allowance if part==1 else -allowance
    for point in origins:point[2]+=shift
    return dict(originalVertices=original_count,addedCapTriangles=len(cap),cutArea=area,capArea=cap_area,donorFace=donor,nodeShiftZ=shift,boundaryEdges=len(edges))

