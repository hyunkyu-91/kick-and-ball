"""Byte-identical, reversible storage for contiguous Unity capture scratch files.

Commands: python Tools/FrameStore.py pack QA/KB06/film
          python Tools/FrameStore.py verify QA/KB06/film
          python Tools/FrameStore.py restore QA/KB06/film
No originals are removed. These functions read only the numbered captures.
"""
import sys, hashlib, struct, zlib, pathlib, re
P=pathlib.Path
here=P(__file__).resolve().parents[1]
MAGIC=b'KBCLIPS1'
META=struct.Struct('<IIII32s')
def check(ok,text):
    if not ok: raise ValueError(text)
def chunk(k,v):
    raw=k+v
    return struct.pack('>I',len(v))+raw+struct.pack('>I',zlib.crc32(raw))
def buffer(f):
    data=f.read_bytes()
    check(data[:8]==bytes.fromhex('89504e470d0a1a0a') and data[12:16]==b'IHDR',str(f))
    start=33
    comp=bytearray()
    while start<len(data)-12:
        n=struct.unpack_from('>I',data,start)[0]
        check(data[start+4:start+8]==b'IDAT' and n<=8192,'unsupported layout')
        comp+=data[start+8:start+8+n]
        start+=n+12
    raw=zlib.decompress(comp)
    check(len(raw)<5000000,'capture too big')
    return data[:33],raw,len(data),hashlib.sha256(data).digest()
def exact(head,raw):
    compressed=zlib.compress(raw,1)
    return head+b''.join(chunk(b'IDAT',compressed[i:i+8192]) for i in range(0,len(compressed),8192))+chunk(b'IEND',b'')
def pack(path,frames):
    batch=sorted(frames.glob('frame*.png'))
    check(len(batch)>15,'missing frames')
    check(not path.exists(),'preserve existing')
    prev=0
    dataSize=0
    with path.open('xb') as out:
        out.write(MAGIC+struct.pack('<I',len(batch)))
        for j,f in enumerate(batch,2):
            check(f.name=='frame%05d.png'%j,'non-contiguous')
            head,data,n,sha=buffer(f)
            value=int.from_bytes(data,'little')
            delta=(prev^value).to_bytes(len(data),'little')
            rec=zlib.compress(delta,3)
            if len(rec)>n: rec=b'\x00'+zlib.compress(data,1)
            out.write(META.pack(j,n,len(data),len(rec),sha))
            out.write(head+rec)
            prev=value;dataSize+=n
    print('Packed',len(batch),dataSize,'=>',path.stat().st_size,flush=True)
def replay(path,frames,restore=False,compare=False):
    prev=0
    if restore:frames.mkdir(exist_ok=True)
    md=[]
    with path.open('rb') as stream:
        check(stream.read(8)==MAGIC,'format')
        count=struct.unpack('<I',stream.read(4))[0]
        check(0<count<100000,'bad length')
        for i in range(2,count+2):
            j,n,buf,packed,sha=META.unpack(stream.read(META.size))
            check(i==j and 0<n<=5500000 and 0<buf<5000000 and 0<packed<5500000,'metadata')
            head=stream.read(33)
            rec=stream.read(packed)
            if not rec[0]:
                raw=zlib.decompress(rec[1:]);prev=int.from_bytes(raw,'little')
            else:
                raw=zlib.decompress(rec)
                prev=prev^int.from_bytes(raw,'little')
                raw=prev.to_bytes(buf,'little')
            check(len(raw)==buf,'size')
            data=exact(head,raw)
            check(n==len(data) and hashlib.sha256(data).digest()==sha,'byte mismatch '+str(j))
            f=frames/('frame%05d.png'%i)
            if compare:check(f.read_bytes()==data,'changed '+str(i))
            if restore and not f.exists():
                with f.open('xb') as out:out.write(data)
            md.append(sha.hex()+'  '+f.name)
        check(not stream.read(1),'trailing data')
    if compare:
        target=path.with_suffix('.sha256')
        with target.open('x',encoding='ascii',newline='\n') as out:out.write('\n'.join(md)+'\n')
    print('All',count,'capture files matched exactly',str(path.name),flush=True)
def main():
    mode,name=sys.argv[1:]
    folder=(here/name).resolve(strict=True)
    check(folder.is_relative_to((here/'QA').resolve()) and re.fullmatch('[A-Za-z0-9_-]+',folder.name),'QA only')
    frames=folder/'frames'
    path=folder/'frames.kbc'
    if mode=='pack':
        pack(path,frames)
        replay(path,frames,compare=True)
    elif mode=='verify':replay(path,frames)
    elif mode=='restore':replay(path,frames,restore=True)
    else: raise ValueError(mode)
if __name__=='__main__':main()
