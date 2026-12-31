"""Read the private, frame-indexed RGBA movie from the isolated Unity QA player."""
import hashlib, struct, subprocess, zlib
class RenderFile:
    def __init__(self,file):
        self.file=file
        self.chunks=[]
        self.checks=[]
        self.frame_copy=None
        with file.open('rb') as stream:
            magic,self.width,self.height,self.rate=struct.unpack('<4I',stream.read(16))
            assert magic==0x5242364B and self.width*self.height<6000000 and self.rate in (15,20,30,60)
            size=file.stat().st_size
            while stream.tell()<size:
                key,length=struct.unpack('<II',stream.read(8))
                assert key==len(self.chunks)+2 and 0<length<self.width*self.height*5
                self.chunks.append((stream.tell(),length))
                stream.seek(length,1)
            assert stream.tell()==size and len(self.chunks)>1
    def __len__(self):return len(self.chunks)
    def blocks(self):
        prev=0;span=self.width*self.height*4
        with self.file.open('rb') as stream:
            for offset,length in self.chunks:
                stream.seek(offset)
                block=zlib.decompress(stream.read(length),-15)
                assert len(block)==span
                prev^=int.from_bytes(block,'little')
                yield prev.to_bytes(span,'little')
    def input_args(self):
        return ['-f','rawvideo','-pixel_format','rgba','-video_size',f'{self.width}x{self.height}','-framerate',str(self.rate),'-i','pipe:0']
    def viewport(self):
        # Some Windows players reject requested widths below 320 pixels.
        # Only remove the solid side bars outside the 540:960 gameplay area.
        # Keep full height and every frame, without horizontal stretching.
        w=min(self.width,(self.height*9+31)//32*2)
        return 'vflip' if w>=self.width else f'vflip,crop={w}:{self.height}:{(self.width-w)//2}:0'
    def convert(self,ff,mix,options,snap_index=None):
        cmd=[str(ff),'-loglevel','error','-y']+self.input_args()+['-i',str(mix),'-vf',self.viewport()]+options
        with subprocess.Popen(cmd,stdin=subprocess.PIPE) as enc:
            try:
                for i,data in enumerate(self.blocks()):
                    self.checks.append(hashlib.sha256(data).digest())
                    if i==snap_index:self.frame_copy=data
                    enc.stdin.write(data)
            finally:
                enc.stdin.close()
            if enc.wait():raise RuntimeError('raw video encoder failed')
        assert len(self.checks)==len(self)
        ledger=self.file.with_suffix('.sha256')
        lines=''.join(f'{d.hex()}  {i:05d}\n' for i,d in enumerate(self.checks,2))
        if ledger.exists():
            if ledger.read_text('ascii')!=lines:raise ValueError('capture digest mismatch')
        else:ledger.write_text(lines,encoding='ascii')
    def snapshot(self,ff,out):
        assert self.frame_copy
        subprocess.run([str(ff),'-loglevel','error','-y']+self.input_args()+['-vf',self.viewport(),'-frames:v','1',str(out)],input=self.frame_copy,check=True)
