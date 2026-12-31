"""Lossless storage for the temporary RGBA stream created by the QA player.

Lossless RGB stream plus a sparse alpha plane for translucent frames. Verify
all four channels against render.sha256 before accepting. No source removal.
"""
import hashlib,json,subprocess,sys,zlib,base64
from pathlib import Path
from RenderStream import RenderFile

def check(test,desc):
    if not test: raise ValueError(desc)
def digest(path):
    with path.open('rb') as fp: return hashlib.file_digest(fp,'sha256').hexdigest()

class PackedMovie(RenderFile):
    def __init__(self,qa,ff):
        self.file=qa/'render.mkv'
        self.ff=ff
        self.manifest=qa/'render.sha256'
        self.checks=[]
        self.frame_copy=None
        self.meta=json.loads((qa/'render-info.json').read_text('utf-8'))
        self.width,self.height,self.rate,self.count=(int(self.meta[k]) for k in ('width','height','fps','frames'))
        check(self.meta['archive_sha256']==digest(self.file),'archived movie bytes changed')
        check(self.meta['checks_sha256']==digest(self.manifest),'frame digest list changed')
        check(self.width*self.height<6000000 and self.rate in (15,20,30,60),'unexpected dimensions')
        self.expected=self.manifest.read_text('ascii').splitlines()
        check(len(self.expected)==self.count,'frame table length')
    def __len__(self):
        return self.count
    def blocks(self):
        size=self.width*self.height*4
        with subprocess.Popen([str(self.ff),'-v','error','-xerror','-threads','2','-i',str(self.file),'-map','0:v:0','-fps_mode','passthrough','-pix_fmt','rgba','-f','rawvideo','pipe:1'],stdout=subprocess.PIPE) as dec:
            try:
                for n,line in enumerate(self.expected,2):
                    data=dec.stdout.read(size)
                    if str(n) in self.meta.get('alpha',{}):
                        unpack=zlib.decompressobj()
                        channel=unpack.decompress(base64.b64decode(self.meta['alpha'][str(n)],validate=True),size//4+1)
                        check(unpack.eof and not unpack.unused_data and len(channel)==size//4,f'alpha {n}')
                        pixels=bytearray(data)
                        pixels[3::4]=channel
                        data=bytes(pixels)
                    check(len(data)==size and line==f'{hashlib.sha256(data).hexdigest()}  {n:05d}',f'frame {n} mismatch')
                    yield data
                check(not dec.stdout.read(1),'extra frame')
                check(not dec.wait(),'decode error')
            finally: dec.stdout.close()

def verify_native(qa):
    file=qa/'render.kbr'
    src=RenderFile(file)
    expected=(qa/'render.sha256').read_text('ascii').splitlines()
    check(len(src)==len(expected),'frame count')
    partial=0
    for n,data in enumerate(src.blocks(),2):
        check(expected[n-2]==f'{hashlib.sha256(data).hexdigest()}  {n:05d}',f'input mismatch {n}')
        partial+=data[3::4].count(255)!=src.width*src.height
    receipt=f'Verified {len(src)} native RGBA frames. {partial} with nonopaque pixels. {file.stat().st_size} bytes. SHA256 {digest(file)}.\n'
    (qa/'render-check.txt').write_text(receipt,'ascii')
    print(receipt)
    return partial

def pack(qa,ff):
    raw=qa/'render.kbr'
    archive=qa/'render.mkv'
    meta=qa/'render-info.json'
    check(not archive.exists() and not meta.exists(),'archive exists')
    partial=verify_native(qa)
    alpha={}
    render=RenderFile(raw)
    manifest=qa/'render.sha256'
    expected=manifest.read_text('ascii').splitlines()
    check(len(expected)==len(render),'unexpected digest count')
    cmd=[str(ff),'-v','error','-n']+render.input_args()+['-an','-c:v','libx264rgb','-threads','2','-pix_fmt','rgb24','-crf','0','-preset','veryfast','-g','450',str(archive)]
    with subprocess.Popen(cmd,stdin=subprocess.PIPE) as enc:
        try:
            for n,data in enumerate(render.blocks(),2):
                check(expected[n-2]==f'{hashlib.sha256(data).hexdigest()}  {n:05d}',f'input mismatch {n}')
                if partial and data[3::4].count(255)!=render.width*render.height:
                    alpha[str(n)]=base64.b64encode(zlib.compress(data[3::4],6)).decode('ascii')
                enc.stdin.write(data)
        finally: enc.stdin.close()
        check(not enc.wait(),'video encode error')
    check(len(alpha)==partial,'alpha count')
    meta.write_text(json.dumps(dict(alpha=alpha,width=render.width,height=render.height,fps=render.rate,frames=len(render),
        raw_bytes=raw.stat().st_size,archive_bytes=archive.stat().st_size,raw_sha256=digest(raw),
        archive_sha256=digest(archive),checks_sha256=digest(manifest)),indent=2)+'\n','utf-8')

if __name__=='__main__':
    root=Path(__file__).resolve().parent.parent
    ff=next((root.parent/".capture_tools"/"imageio_ffmpeg"/"binaries").glob("ffmpeg*exe"),"ffmpeg")
    qa=Path(sys.argv[2]).resolve()
    check(qa.is_relative_to((root/'QA').resolve()) and qa.name.startswith('film'),'scope')
    check(sys.argv[1] in ('verify','pack','native'),'usage: pack|verify|native QA/KB09/filmXX')
    if sys.argv[1]=='native':
        verify_native(qa);sys.exit(0)
    if sys.argv[1]=='pack' and pack(qa,ff) is False:sys.exit(0)
    read=PackedMovie(qa,ff)
    info=digest(qa/'render-info.json')
    ct=sum(1 for block in read.blocks())
    check(info==digest(qa/'render-info.json'),'metadata changed')
    (qa/'render-info.sha256').write_text(info+'\n','ascii')
    check(ct==len(read),'count')
    receipt=f'Verified {ct} RGBA frames. {read.meta["raw_bytes"]} to {read.meta["archive_bytes"]} bytes. SHA256 {read.meta["archive_sha256"]}.\n'
    (qa/'render-check.txt').write_text(receipt,'ascii')
    print(receipt)
