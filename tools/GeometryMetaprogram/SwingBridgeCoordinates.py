"""Encode measured swing coordinates and direction Jacobians for shared SIMD execution."""
import argparse
import hashlib
from pathlib import Path
import struct
import numpy as np


def write(path, integers, floats=()):
    body=struct.pack('<6i',len(integers),0,0,0,len(floats),0)
    body+=np.asarray(integers,dtype='<i4').tobytes()+np.asarray(floats,dtype='<f4').tobytes()
    path.write_bytes(body+hashlib.sha256(body).digest())


def instruction(op,dst=0,mask=7,a=0,b=0,lanes=None):
    row=[op,dst,mask,a,b]+[0]*15
    if lanes:
        for i,lane in enumerate(lanes):row[5+5*i:10+5*i]=lane
    return row


def main():
    parser=argparse.ArgumentParser();parser.add_argument('input',type=Path);parser.add_argument('output',type=Path)
    args=parser.parse_args();args.output.mkdir(parents=True,exist_ok=True)
    for lod in range(3):
        measured=np.load(args.input/f'width-{lod}.npz')
        displacement=measured['displacement'];derivative=measured['derivative']
        active=np.flatnonzero(np.any(derivative!=0,axis=(1,2)))
        floats=displacement.ravel().tolist()
        entries=[]
        broadcast=instruction(0,1,lanes=[[1,0,0,0,0]]*3)
        entries.append([len(displacement),5,6,3,1024]+sum([
            instruction(1,0,a=0,b=3),broadcast,instruction(6,2,a=0,b=1),
            instruction(2,3,a=0,b=-1),instruction(4,4,a=3,b=2),instruction(11,4,a=1,b=-1)],[]))
        code=[broadcast]
        for col in range(3):
            offset=len(floats);floats.extend(derivative[active,:,col].ravel().tolist())
            code.extend([instruction(1,0,a=offset,b=3),instruction(6,2,a=0,b=1),
                instruction(0,3,lanes=[[1,2 if row==col else 1,0,0,0] for row in range(3)]),
                instruction(4,4,a=3,b=2),instruction(11,4,a=2+col,b=-1)])
        entries.append([len(active),5,len(code),3,1024]+sum(code,[]))
        words=[0,0,2,5,5+len(entries[0])]+sum(entries,[])
        write(args.output/f'Types_SwingBridge_{lod}_Coordinates.bin',words,floats)
        write(args.output/f'Types_SwingBridge_{lod}_Frames.bin',active)
        write(args.output/f'Types_SwingBridge_{lod}_RemovedFaces.bin',measured['remove'])
        print(lod,'vertices',len(displacement),'direction frames',len(active),'removed faces',len(measured['remove']))


if __name__=='__main__':main()
