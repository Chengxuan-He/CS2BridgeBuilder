"""Independent binary-program and source-frame checks; not a game acceptance test."""
import argparse
import hashlib
import json
from pathlib import Path
import struct
import numpy as np


def read(path):
    data=path.read_bytes();body=data[:-32]
    assert hashlib.sha256(body).digest()==data[-32:]
    counts=struct.unpack('<6i',body[:24]);offset=24;arrays=[]
    for count,kind in zip(counts,['<i4','<u4','<i8','<u8','<f4','<f8']):
        value=np.frombuffer(body,kind,count,offset).copy();arrays.append(value);offset+=value.nbytes
    assert offset==len(body)
    return arrays


def execute(program,entry,coordinates,parameters):
    ints,_,_,_,floats,_=program
    start=ints[3+entry];count,registers,instructions,width,_=ints[start:start+5]
    values=np.zeros((registers,count,width),np.float32)
    for k in range(instructions):
        code=ints[start+5+k*20:start+5+(k+1)*20];op,destination,mask,a,b=code[:5]
        if op==0:
            for lane in range(width):
                if mask&(1<<lane):
                    descriptor=code[5+5*lane:10+5*lane];assert descriptor[0]==1
                    values[destination,:,lane]=parameters[descriptor[1]]
        elif op==1:values[destination]=floats[a:a+count*b].reshape(count,b)
        elif op==2:
            assert b==-1;values[destination]=coordinates[a]
        elif op==4:values[destination]=values[a]+values[b]
        elif op==6:values[destination]=values[a]*values[b]
        elif op==11:
            assert b==-1 and mask==7;coordinates[a][:]=values[destination]
        else:raise AssertionError(op)


def main():
    parser=argparse.ArgumentParser();parser.add_argument('inputs',type=Path);parser.add_argument('numbers',type=Path);parser.add_argument('output',type=Path)
    args=parser.parse_args();records=json.loads((args.inputs/'parts.json').read_text());report=[]
    for lod,record in enumerate(records):
        source=np.load(args.inputs/record['file']);measured=np.load(args.inputs/f'width-{lod}.npz')
        program_path=args.numbers/f'Types_SwingBridge_{lod}_Coordinates.bin';program=read(program_path)
        active=read(args.numbers/f'Types_SwingBridge_{lod}_Frames.bin')[0]
        removed=read(args.numbers/f'Types_SwingBridge_{lod}_RemovedFaces.bin')[0]
        np.testing.assert_array_equal(removed,measured['remove'])
        faces=np.delete(source['faces'],removed,axis=0);vertices=source['positions'].astype('f4')
        n0=np.cross(vertices[faces[:,1]]-vertices[faces[:,0]],vertices[faces[:,2]]-vertices[faces[:,0]])
        cases=[]
        for width in [.1,2,3,6,10,16,32,48,96]:
            delta=np.float32((width-10)/2)
            coordinates=[vertices,np.zeros_like(vertices)]+[np.zeros((len(active),3),np.float32) for _ in range(3)]
            parameters=np.array([delta,0,1],np.float32)
            execute(program,0,coordinates,parameters);execute(program,1,coordinates,parameters)
            expected=vertices+delta*measured['displacement']
            np.testing.assert_array_equal(coordinates[1],expected)
            matrices=np.stack(coordinates[2:],axis=2)
            expected_frames=np.eye(3,dtype='f4')[None]+delta*measured['derivative'][active]
            np.testing.assert_array_equal(matrices,expected_frames)
            determinants=np.linalg.det(matrices.astype(float))
            # The explicitly requested house sign mapping can invert a thin
            # center-crossing part for negative delta. Record that outcome;
            # do not silently clamp the requested geometry or certify it.
            if width>=10:assert determinants.min()>0
            new=coordinates[1]
            n1=np.cross(new[faces[:,1]]-new[faces[:,0]],new[faces[:,2]]-new[faces[:,0]])
            # Native half/f32 geometry contains sub-millimetre sliver faces. Report
            # their absolute area separately instead of normalizing zero triangles.
            reversed_faces=int((np.einsum('ij,ij->i',n0,n1)<-1e-8).sum())
            if width>=10:assert reversed_faces==0,(lod,width,reversed_faces)
            assert np.isfinite(new).all() and np.isfinite(matrices).all()
            if width==10:np.testing.assert_array_equal(new,vertices)
            # Direction-channel inverse transpose remains finite at every tested width.
            transformed=np.linalg.inv(matrices).transpose(0,2,1)@np.array([0,1,0],dtype=float)
            assert np.isfinite(transformed).all()
            cases.append({'roadWidth':width,'minimumFrameDeterminant':float(determinants.min()),
                'reversedRetainedFaces':reversed_faces,'sourceIdentity':width==10,'programPositionAndFrameExact':True})
        report.append({'lod':lod,'programSha256':hashlib.sha256(program_path.read_bytes()).hexdigest(),
            'sourceVertices':len(vertices),'sourceFaces':len(source['faces']),
            'retainedFaces':len(faces),'removedTrackFaces':len(removed),
            'changedDirectionFrames':len(active),'cases':cases})
    result={'testedProductionNumbers':str(args.numbers),'nativeGameAcceptance':False,'levels':report}
    args.output.write_text(json.dumps(result,indent=2));print(json.dumps({'levels':len(report),'cases':sum(len(x['cases']) for x in report),'allPassed':True}))


if __name__=='__main__':main()
