// node tools/BridgeIcons/CompileSuspension.cjs <base-game Icons directory> [--check]
const fs = require('node:fs'), path = require('node:path'), crypto = require('node:crypto');
const assert = require('node:assert/strict');
const hash = bytes => crypto.createHash('sha256').update(bytes).digest();
const root = path.resolve(__dirname, '../..');
const audit = fs.readFileSync(path.join(root,'docs/archive/audits/bridge-icon-projection.md'),'utf8');
const numbers = path.join(root,'assets/HardcodedNumbers');
const towers = fs.readFileSync(path.join(numbers,'Shared/BridgeTowers_cs.bin'));
const p = 58655/185565, q = Math.tan((Math.atan(29122/44767)+Math.atan(27949/44469))/2);
const A = Math.sqrt(q/(p+q)), B = Math.sqrt(p/(p+q)), C = Math.sqrt(1-p*q);
const nx = B*C, ny = A*B*(p+q), nz = A*C;
const scale = 1.85565/(4*A); // five-lane frame, icon units per metre
const tokens = s => s.match(/[a-z]|-?(?:\d*\.)?\d+/ig);
function verifiedSource(name) {
    const svg = fs.readFileSync(path.join(process.argv[2],name));
    const digest = hash(svg).toString('hex').toUpperCase();
    assert(audit.includes('| '+name+' | `'+digest+'` |'), 'Unreviewed SVG: '+name);
    return svg;
}
// In this template all width gains are parallel, so each projected triangle's
// signed area is affine in illustrated width. A nonzero area at width zero
// and a matching growth sign keep the whole fan unfolded for positive widths.
function checkFan(id,points,gains,width) {
    const vertex=(i,j)=>[points[i]-points[j],points[i+1]-points[j+1]];
    const gain=(i,j)=>[gains[i]-gains[j],gains[i+1]-gains[j+1]];
    const cross=([x,y],[u,v])=>x*v-y*u;
    // Two same-winding triangles cannot wrap around their common apex.
    // Longer fans in the reviewed artwork translate as a rigid unit.
    if(points.length>12) assert(gains.every((g,i)=>g===gains[i%3]),
        'Re-evaluate angular coverage for a deforming long fan on path '+id);
    let winding=0,angle=0;
    for(let i=3;i<points.length-3;i+=3) {
        const a=vertex(i,0), b=vertex(i+3,0);
        const da=gain(i,0), db=gain(i+3,0);
        assert(cross(da,db)===0,'Expected parallel width gains on path '+id);
        const area=cross(a,b), slope=cross(da,b)+cross(a,db);
        if(i===3) winding=Math.sign(area);
        assert(winding*(area-slope*width/2)>0 && winding*slope>=0,
            'Folded or degenerate fan on path '+id);
        angle+=Math.atan2(Math.abs(area),a[0]*b[0]+a[1]*b[1]);
    }
    assert(angle<2*Math.PI,'Overlapping triangle fan on path '+id);
}
function compile(svg) {
    const width = towers.readInt32LE(24+4*39);
    assert.equal(width,24);
    const paths = [...svg.toString().matchAll(/<path d="([^"]+)" transform="translate\(([^)]+)\)" fill="#(\w{6})"/g)];
    assert.equal(paths.length,38);
    const commands=[], paint=[], xyz=[], uv=[], base=[], slope=[], arc=[];
    // Zero-based path ranges. The roadway consists of the deck quad and its
    // four stripe quads. Curved footings and the compound fascia have no
    // single measured front surface and retain their authored paint slots.
    const pavement=11, firstFront=16, firstUnbound=6, lastUnbound=10;
    let roadStart;
    for (const [i,[,d,tr,color]] of paths.entries()) {
        const [tx,ty]=tr.split(' ').map(Number);
        const id=i+1; // original one-based paint order
        const road=i>=pavement && i<firstFront;
        if(i===pavement) roadStart=uv.length/2;
        const t=tokens(d);
        let x=0,y=0,op,index=0;
        const start=commands.length;
        function point(u,v) {
            // One-based FiveLaneSuspension paths. Bases span both sides,
            // end caps stay rigid, and the road owns the four lane stripes.
            let k;
            if (road) k=i===pavement ? [1,1,-1,-1][index] : 0;
            else if(id<=6 || [26,27,29,30].includes(id)) k=-1;
            else if(id===7 || id===8) k=index>=5 && index<=12 ? -1 : 1;
            else if(id===11) k=[-1,1,1,1,-1,-1][index];
            else if(id>=18 && id<=23) k=[1,-1,-1,1][index];
            else k=1;
            assert(Number.isFinite(k));
            u+=tx; v+=ty;
            // Bind source points to the near/far deck plane. Preserve authored UV
            // exactly. Lower the X-only change into contiguous U,V,depth gains.
            const X=k*width/2, Z=((u-32)/scale+A*X)/B;
            const Y=(A*p*X+B*q*Z-(v-32)/scale)/C;
            xyz.push(X,Y,Z); uv.push(u,v);
            base.push(u,v,nx*X+ny*Y+nz*Z);
            slope.push(-scale*A*k,scale*A*p*k,nx*k);
            index++;
        }
        function pair(relative) {
            const a=Number(t.shift()), b=Number(t.shift());
            return [a+(relative?x:0),b+(relative?y:0)];
        }
        while(t.length) {
            if(/[a-z]/i.test(t[0])) op=t.shift();
            const rel=op===op.toLowerCase(), c=op.toUpperCase();
            if(c==='Z') break;
            assert('MLHVSA'.includes(c));
            commands.push(('HV'.includes(c)?'L':c).charCodeAt(0));
            if(c==='A') arc.push(...t.splice(0,5).map(Number));
            if(c==='S') point(...pair(rel));
            if(c==='V') y+=Number(t.shift());
            else if(c==='H') x+=Number(t.shift());
            else [x,y]=pair(rel);
            point(x,y);
        }
        assert.equal(t.length,0);
        assert.equal(op.toUpperCase(),'Z');
        const ops=String.fromCharCode(...commands.slice(start));
        if (road) assert.equal(ops,'MLLL','Road and native marking paths must be quads');
        else if (i<firstUnbound || i>lastUnbound) {
            assert(/^ML{2,}$/.test(ops),'Depth binding needs a polygon on path '+id);
            checkFan(id,base.slice(-3*index),slope.slice(-3*index),width);
        }
        paint.push(parseInt(color,16));
        commands.splice(start,0,commands.length-start);
    }
    assert([...xyz,...uv,...base,...slope,...arc].every(Number.isFinite));
    const ints=[roadStart,uv.length/2,...commands,pavement,firstFront,firstUnbound,lastUnbound];
    const doubles=[width,...xyz,...uv,...base,...slope,...arc];
    const bytes=Buffer.alloc(24+4*(ints.length+paint.length)+8*doubles.length);
    let offset=0;
    for(const n of [ints.length,paint.length,0,0,0,doubles.length,...ints,...paint])
        offset=bytes.writeInt32LE(n,offset);
    for(const n of doubles) offset=bytes.writeDoubleLE(n,offset);
    const data=Buffer.concat([bytes,hash(bytes)]);
    const directory=path.join(numbers,'Suspension');
    const file=path.join(directory,'Types_Suspension_Icon5.bin');
    const obsolete=fs.readdirSync(directory).filter(f=>/^Types_Suspension_Icon\d+\.bin$/i.test(f) &&
        f!==path.basename(file));
    assert.deepEqual(obsolete, [], 'Unexpected Suspension template in active resources');
    if(process.argv.includes('--check')) assert(fs.readFileSync(file).equals(data),file);
    else fs.writeFileSync(file,data);
    console.log('FiveLaneSuspension.svg',paths.length,'paths',uv.length/2,'points',data.length,'bytes');
}
// Input identity checks stay independent of the single compiled template.
for(const alias of ['Two','Three','Four']) verifiedSource(alias+'LaneSuspension.svg');
compile(verifiedSource('FiveLaneSuspension.svg'));
