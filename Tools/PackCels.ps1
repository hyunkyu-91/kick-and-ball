# Offline import. Split hand-drawn cells using their alpha-connected bodies,
# with a gutter to keep unrelated sprites out of adjacent texture mip levels.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -TypeDefinition @'
using System;
public static class Cutout15 {
    public static int[] Align(int[] input, int width, int height, string[] rows, string key) {
        int[] output=new int[1664*1248];
        int[] next=new int[input.Length], group=new int[input.Length];
        int[] sizes=new int[input.Length/2+2];
        int label=0;
        for(int p=0;p<input.Length;p++){
            if(group[p]!=0||((uint)input[p]>>24)<38)continue;
            group[p]=++label;
            next[0]=p;int count=1;
            for(int i=0;i<count;i++){
                int v=next[i], x=v%width, y=v/width;
                for(int j=Math.Max(0,y-1);j<=Math.Min(height-1,y+1);j++)
                for(int k=Math.Max(0,x-1);k<=Math.Min(width-1,x+1);k++){
                    int q=j*width+k;
                    if(group[q]!=0||((uint)input[q]>>24)<38)continue;
                    group[q]=label;next[count++]=q;
                }
            }
            sizes[label]=count;
        }
        int frames=0;
        foreach(var line in rows){
            string[] rec=line.Split(',');
            if(rec[0]!=key)continue;
            int n=int.Parse(rec[2]), l=int.Parse(rec[3]), t=int.Parse(rec[4]),
               w=int.Parse(rec[5]), h=int.Parse(rec[6]), ax=int.Parse(rec[7])+n%4*416, ay=int.Parse(rec[8])+n/4*416;
            var buckets=new int[label+1];
            int best=0;
            for(int y=t;y<t+h;y++)for(int x=l;x<l+w;x++){
                int c=group[y*width+x];
                if(c>0&&++buckets[c]>buckets[best])best=c;
            }
            if(buckets[best]<6000||sizes[best]-buckets[best]>75)throw new Exception(key+" "+n+" split "+buckets[best]+"/"+sizes[best]);
            for(int y=t;y<t+h;y++)for(int x=l;x<l+w;x++){
                int i=y*width+x, c=group[i];
                if(c==best||(c!=0&&sizes[c]<90&&buckets[c]==sizes[c]))
                    output[(ay+y-t)*1664+(ax+x-l)]=input[i];
            }
            frames++;
        }
        if(frames!=12)throw new Exception("Frame count "+frames);
        return output;
    }
}
'@
$project=Split-Path -Path $PSScriptRoot -Parent
$in=Join-Path (Split-Path -Path $project -Parent) 'art/motion/KB15'
$out=Join-Path $project 'Assets/Resources/C15'
$rows=[string[]](Get-Content -LiteralPath (Join-Path $out 'Contact.csv'))
$mode=[System.Drawing.Imaging.PixelFormat]::Format32bppArgb
foreach($r in $rows){
    $parts=$r.Split(',')
    if($parts[2] -ne '0'){continue}
    $img=[Drawing.Bitmap]::new((Join-Path $in $parts[1]))
    $pack=[Drawing.Bitmap]::new(1664,1248,$mode)
    try{
        $data=$img.LockBits([Drawing.Rectangle]::new(0,0,$img.Width,$img.Height),[Drawing.Imaging.ImageLockMode]::ReadOnly,$mode)
        $pixels=[int[]]::new($img.Width*$img.Height)
        [Runtime.InteropServices.Marshal]::Copy($data.Scan0,$pixels,0,$pixels.Length)
        $img.UnlockBits($data)
        $cells=[Cutout15]::Align($pixels,$img.Width,$img.Height,$rows,$parts[0])
        $result=$pack.LockBits([Drawing.Rectangle]::new(0,0,1664,1248),[Drawing.Imaging.ImageLockMode]::WriteOnly,$mode)
        [Runtime.InteropServices.Marshal]::Copy($cells,0,$result.Scan0,$cells.Length)
        $pack.UnlockBits($result)
        $pack.Save((Join-Path $out ($parts[0]+'.png')),[Drawing.Imaging.ImageFormat]::Png)
        "12 OK "+$parts[0]
    }finally{
        $img.Dispose()
        $pack.Dispose()
    }
}
