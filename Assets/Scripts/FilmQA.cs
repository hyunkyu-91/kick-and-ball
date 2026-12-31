#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using UnityEngine;
using System.IO;
using System.IO.Compression;
using System.Collections;
namespace KickAndBall {
public sealed partial class Game {
    // Offline capture only. Record actual rendered pixels after GUI rendering.
    // XOR plus lossless deflate keeps idle/board frames very small. The file
    // index is checked by the reader before it constructs the audio timeline.
    bool packedMovie;
    BinaryWriter feed;
    IEnumerator RecordPixels(){
        var tick=new WaitForEndOfFrame();
        int width=0,height=0,expected=2;
        Texture2D screen=null;
        byte[] data=null;
        int[] previous=null;
        var packet=new MemoryStream();
        while(true){
            yield return tick;
            if(frame<2)continue;
            if(expected==2){
                width=Screen.width;height=Screen.height;
                screen=new Texture2D(width,height,TextureFormat.RGBA32,false);
                data=new byte[width*height*4];
                previous=new int[width*height];
                feed=new BinaryWriter(new FileStream(Path.Combine(qaDir,"render.kbr"),FileMode.CreateNew,FileAccess.Write,FileShare.Read));
                feed.Write(0x5242364B);feed.Write(width);feed.Write(height);
                feed.Write(Time.captureFramerate);
            }
            if(Screen.width!=width||Screen.height!=height||frame!=expected){
                Debug.LogError("KB06 non-contiguous recorder "+frame+" vs "+expected);
                Application.Quit(9);yield break;
            }
            screen.ReadPixels(new Rect(0,0,width,height),0,0,false);
            var pix=screen.GetRawTextureData<int>();
            for(int i=0;i<previous.Length;i++){
                int c=pix[i],p=c^previous[i];
                previous[i]=c;
                int k=i*4;
                data[k]=(byte)p;data[k+1]=(byte)(p>>8);data[k+2]=(byte)(p>>16);data[k+3]=(byte)(p>>24);
            }
            packet.SetLength(0);
            using(var zip=new DeflateStream(packet,System.IO.Compression.CompressionLevel.Fastest,true))zip.Write(data,0,data.Length);
            feed.Write(frame);feed.Write((int)packet.Length);feed.Write(packet.GetBuffer(),0,(int)packet.Length);
            expected++;
        }
    }
    void CloseRecorder(){
        if(feed==null)return;
        feed.Flush();feed.Dispose();feed=null;
    }
}
}
#endif
