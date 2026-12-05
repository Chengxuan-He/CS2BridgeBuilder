"""Offline source-topology coordinate solve, shared by all requested widths."""
import numpy as np
from scipy.optimize import minimize, LinearConstraint, Bounds


def solve(raw, closed, faces, ids, direction):
    # The generated geometry consumes binary32 coefficients. Solve against that
    # exact direction, so equivalent double-precision quaternion evaluation order
    # cannot change the active constraints of a thin authored knee face.
    direction=np.asarray(direction,dtype=np.float32).astype(float)
    # Exact source vertices can have separate UV/normal copies. Keep position
    # copies coincident; no new geometry or topology is introduced.
    unique, inverse=np.unique(raw[ids],axis=0,return_inverse=True)
    index={int(v):int(g) for v,g in zip(ids,inverse)}
    group_faces=np.array([[index[int(v)] for v in face] for face in faces])
    closed_unique=np.zeros_like(unique)
    closed_unique[inverse]=closed[ids]
    axis=closed_unique[:,0]+.001152*closed_unique[:,2]
    target=np.clip(axis/5.1,-1,1)
    lower=np.full(len(unique),-1.0);upper=np.ones(len(unique))
    lower[axis>=5.09]=upper[axis>=5.09]=1
    lower[axis<=-5.09]=upper[axis<=-5.09]=-1
    lower[abs(axis)<.01]=upper[abs(axis)<.01]=0
    constraints=[]
    for f in group_faces:
        e1,e2=unique[f[1:]]-unique[f[0]]
        normal=np.cross(e1,e2);area=np.dot(normal,normal)
        if area<1e-16:continue
        c1=np.dot(normal,np.cross(direction,e2))/area
        c2=np.dot(normal,np.cross(e1,direction))/area
        row=np.zeros(len(unique));row[f]+=np.array([-c1-c2,c1,c2])
        constraints.append(row)
    matrix=np.array(constraints)
    # Fixed native road width is 10 m. A derivative in [0, 1/5] keeps the
    # projected orientation positive for every positive selected width.
    result=minimize(lambda x:np.sum((x-target)**2),np.clip(target,lower,upper),
        jac=lambda x:2*(x-target),method='SLSQP',bounds=Bounds(lower,upper),
        constraints=[LinearConstraint(matrix,np.full(len(matrix),-1e-9),np.full(len(matrix),.199999))],
        options={'maxiter':1000,'ftol':1e-11})
    # SLSQP can report a line-search stop at an already feasible coordinate set.
    # Feasibility, not its optimization status, is the construction requirement.
    values=matrix@result.x
    if (np.any(result.x<lower-1e-8) or np.any(result.x>upper+1e-8)
            or np.any(values < -1.1e-8) or np.any(values > .19999901)):
        raise RuntimeError(result.message)
    return result.x[inverse],{'variables':len(unique),'triangles':len(matrix),
        'minimumDerivative':float((matrix@result.x).min()),'maximumDerivative':float((matrix@result.x).max()),
        'squaredSourceCoordinateDifference':float(result.fun)}
