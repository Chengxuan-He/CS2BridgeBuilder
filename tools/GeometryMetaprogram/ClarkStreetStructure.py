"""Build Clark Street's source-owned width/removal recipe for every native LOD.

This producer writes isolated numerical recipes and audit evidence. Runtime uses
only the emitted memberships, never source-coordinate or UV classification.
"""
import argparse
import hashlib
import json
from pathlib import Path
import numpy as np
from scipy.spatial import cKDTree
from ClarkStreet import Numbers
from ClarkStreetDeckIdentification import CHARTS
from ClarkStreetRigidOwners import PARTS


def chart(uv, bounds):
    left,right,bottom,top=bounds
    return ((uv[:,:,0]>=left)&(uv[:,:,0]<=right)&(uv[:,:,1]>=bottom)&(uv[:,:,1]<=top)).all(1)


def near_weights(d,parts):
    v,f=d['positions'],d['faces']
    weight=np.full(len(v),np.nan,dtype=np.float64)
    owner=np.full(len(v),-1,dtype=np.int32)
    half=-float(v[f[2042],0].min())
    known=set()
    for family,ids in PARTS.items():
        for part in ids:
            members=np.unique(f[parts==part]);points=v[members]
            centre=float((points[:,0].min()+points[:,0].max())/2)
            coefficient=centre/half if family=='leaf-longitudinal-stringers' else float(np.sign(centre))
            weight[members]=coefficient;owner[members]=part;known.add(part)
    # Each tapered transverse girder has two end profiles and a centre profile;
    # only its span changes. Its recorded section depths, Z thickness and skin stay.
    for part in range(101,119):
        members=np.unique(f[parts==part]);x=v[members,0].astype(float)
        lo,hi=x.min(),x.max();centre=(lo+hi)/2
        assert np.count_nonzero(parts==part)==22
        weight[members]=(x-centre)/((hi-lo)/2);owner[members]=part;known.add(part)
    # The two measured foundation/platform composites contain rigid left/right
    # architectural halves joined by transverse spans. Remaining structural
    # vertices are outside the road centre; removed road vertices are immaterial.
    for part in (0,6):
        members=np.unique(f[parts==part]);weight[members]=np.sign(v[members,0]);owner[members]=part;known.add(part)
    for part in (119,120):
        members=np.unique(f[parts==part]);weight[members]=v[members,0]/half;owner[members]=part;known.add(part)
    assert known==set(np.unique(parts))
    assert np.isfinite(weight[np.unique(f)]).all()
    weight[np.isnan(weight)]=0
    return weight,owner


def far_weights(near,far,weights,owners):
    lookup={}
    b=near['bone_indices'].ravel();fb=far['bone_indices'].ravel()
    for i,key in enumerate(zip(near['uv0'][:,0],near['uv0'][:,1],b)):
        lookup.setdefault(key,[]).append(i)
    trees={bone:(np.flatnonzero(b==bone),cKDTree(near['positions'][b==bone])) for bone in np.unique(b)}
    result=np.empty(len(far['positions']));mapped=[];unmatched=[];distances=[]
    for i,(position,key) in enumerate(zip(far['positions'],zip(far['uv0'][:,0],far['uv0'][:,1],fb))):
        candidates=lookup.get(key)
        if candidates:
            distance=np.linalg.norm(near['positions'][candidates]-position,axis=1)
            chosen=int(candidates[int(np.argmin(distance))]);error=float(distance.min())
        else:
            ids,tree=trees[key[2]];error,local=tree.query(position);chosen=int(ids[local])
            nearby=ids[tree.query_ball_point(position, .35)]
            # LOD2 has no independent longitudinal stringers (near parts
            # 121..148). They are separate thin meshes, not owners of these
            # three simplified platform/curb boundary points.
            nearby=nearby[~np.isin(owners[nearby],np.arange(121,149))]
            coefficients=np.unique(weights[nearby])
            assert len(coefficients)==1 and len(nearby)>0, 'Ambiguous simplified hinge ownership'
            unmatched.append({'farVertex':i,'nearVertex':chosen,'distance':float(error),'position':position.tolist(),'uv':list(map(float,key[:2])),
                              'localCandidates':nearby.tolist(),'verifiedCommonWeight':float(coefficients[0])})
        result[i]=weights[chosen];mapped.append(chosen);distances.append(error)
    return result,{'nearVertexForFar':mapped,'exactUvAndBoneMatches':len(result)-len(unmatched),
                   'unmatchedUv':unmatched,'maximumNearestDistance':max(distances),
                   'ownerCounts':{str(int(p)):int(c) for p,c in zip(*np.unique(owners[mapped],return_counts=True))}}


def removal(d,parts,lod):
    v,f=d['positions'],d['faces'];uv=d['uv0'].astype(float)[f]
    bones=d['bone_indices'].ravel()[f]
    normals=np.cross(v[f[:,1]]-v[f[:,0]],v[f[:,2]]-v[f[:,0]])
    upper=normals[:,1]>.9*np.linalg.norm(normals,axis=1)
    removed=np.zeros(len(f),bool)
    # Atlas membership alone includes underside and terminal/side closure faces.
    # Within the independently identified native road charts only upper surfaces
    # are replaced; the native slab and all structural closures remain.
    for bounds in CHARTS.values():removed|=chart(uv,bounds)&upper
    # Fixed paving's unique native atlas island includes rounded lookout bays.
    # Replace only the inner selected-road strip, retaining the actual outer bays.
    paving=chart(uv,(.70947265625,.99462890625,.1209716796875,.28466796875))
    paving&=np.isin(parts,(0,6) if lod<2 else (0,1))
    paving&=upper
    boundary=9.39990234375
    edges=[];edge_lookup={};fragments=[]
    def edge(a,b,t):
        if a>b:a,b,t=b,a,1-t
        key=(int(a),int(b),float(np.float32(t)))
        if key not in edge_lookup:edge_lookup[key]=len(edges);edges.append(key)
        return len(v)+edge_lookup[key]
    for face in np.flatnonzero(paving):
        tri=f[face];points=v[tri]
        assert points[:,0].min()*points[:,0].max()>0
        side=float(np.sign(points[0,0]));dist=side*points[:,0]-boundary
        if dist.min()>=0:continue
        removed[face]=True
        if dist.max()<=0:continue
        polygon=[]
        for at in range(3):
            nxt=(at+1)%3;a,b=int(tri[at]),int(tri[nxt]);da,db=float(dist[at]),float(dist[nxt])
            if da>=0:polygon.append(a)
            if da*db<0:polygon.append(edge(a,b,da/(da-db)))
        out=[]
        for j in range(1,len(polygon)-1):out.extend((polygon[0],polygon[j],polygon[j+1]))
        if out:fragments.append((int(face),out))
    return removed,edges,fragments


def frames(d,weights,removed,edges,fragments):
    copies=[];gradients=[]
    v,f=d['positions'],d['faces']
    for face in np.flatnonzero(~removed):
        tri=f[face];w=weights[tri]
        if np.ptp(w)<1e-10:continue
        basis=(v[tri[1:]]-v[tri[0]]).astype(float)
        gradient=np.linalg.lstsq(basis,w[1:]-w[0],rcond=None)[0]
        assert np.max(abs(basis@gradient-(w[1:]-w[0])))<1e-6
        ids=[]
        for vertex in tri:
            ids.append(len(v)+len(edges)+len(copies));copies.append(int(vertex));gradients.append(gradient.tolist())
        removed[face]=True;fragments.append((int(face),ids))
    return copies,gradients


def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('decoded',type=Path);p.add_argument('output',type=Path)
    a=p.parse_args();a.output.mkdir(parents=True,exist_ok=True)
    paths=sorted(a.decoded.glob('*.skin.npz'),key=lambda path:path.name.casefold());assert len(paths)==3
    data=[np.load(path) for path in paths]
    parts=[np.load(path.with_suffix('.parts.npy')) for path in paths]
    rows=[];correspondence=None
    for lod,d in enumerate(data):
        if lod<2:w,owner=near_weights(d,parts[lod])
        else:w,correspondence=far_weights(data[0],d,rows[0]['weights'],rows[0]['owners'])
        remove,edges,fragments=removal(d,parts[lod],lod)
        copies,gradients=frames(d,w,remove,edges,fragments)
        skins=[];bones=d['bone_indices'].ravel()
        for ordinal,(x,y,t) in enumerate(edges):
            if bones[x]!=bones[y]:
                assert bones[x]==0 or bones[y]==0
                skins.extend([ordinal,x if bones[x]==0 else y])
        rows.append({'weights':w,'owners':owner if lod<2 else None,'removed':np.flatnonzero(remove),'edges':edges,'fragments':fragments,
                     'copies':copies,'gradients':gradients,'skins':skins})
    n=Numbers();n.ints.extend([0]*45);report=[]
    for lod,(d,row,path) in enumerate(zip(data,rows,paths)):
        header=[len(d['positions']),len(d['faces']),len(n.floats),len(n.ints),len(row['removed'])]
        n.floats.extend(row['weights'].tolist());n.ints.extend(row['removed'].tolist())
        header += [len(n.ints),len(n.floats),len(row['edges'])]
        for x,y,t in row['edges']:n.ints.extend([x,y]);n.floats.append(t)
        header += [len(n.ints),len(row['fragments'])]
        for face,indices in row['fragments']:n.ints.extend([face,len(indices),*indices])
        header += [len(n.ints),len(row['copies']),len(n.floats)]
        n.ints.extend(row['copies']);n.floats.extend(np.asarray(row['gradients']).ravel().tolist())
        header += [len(n.ints),len(row['skins'])//2];n.ints.extend(row['skins'])
        n.ints[lod*15:lod*15+15]=header
        report.append({'lod':lod,'source':path.name,'sha256':hashlib.sha256(path.read_bytes()).hexdigest(),
                       'vertices':len(row['weights']),'removedFaces':len(row['removed']),
                       'boundaryVertices':len(row['edges']),'retainedFragments':len(row['fragments']),
                       'frameCopies':len(row['copies']),'exactSkinOverrides':row['skins']})
    n.write(a.output/'Types_ClarkStreet_Structure.bin')
    (a.output/'structure-identification.json').write_text(json.dumps({'levels':report,'farCorrespondence':correspondence},indent=2))
    print(json.dumps(report));print(json.dumps(correspondence['unmatchedUv']))


if __name__=='__main__':main()
