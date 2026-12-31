// Make the Unity player launchable without a server or an external resource.
const fs=require('node:fs'),path=require('node:path');
const root=path.resolve(__dirname,'..'), out=path.join(root,'Build');
const read=f=>fs.readFileSync(path.join(out,'KickWeb','Build','KickWeb.'+f));
const page=fs.readFileSync(path.join(out,'KickWeb','index.html'),'utf8');
const version=page.match(/productVersion:\s*"([\w.]+)"/)[1];
const zlib=require('node:zlib');
const asset=ext=>{
 const input=read(ext),packed=zlib.gzipSync(input,{level:7});
 if(!zlib.gunzipSync(packed).equals(input))throw Error('bundle mismatch '+ext);
 console.log(ext,input.length,'->',packed.length);
 return packed.toString('base64');
};
const loader=read('loader.js').toString().replace(/<\/script/gi,'<\\/script');
const logo=fs.readFileSync(path.join(root,'Assets','Resources','Logo.png')).toString('base64');
const fragment=String.raw`<!doctype html>
<html lang="ko"><head><meta charset="utf-8">
<meta name="viewport" content="initial-scale=1, width=device-width, height=device-height, viewport-fit=cover, user-scalable=no">
<title>킥앤볼 · 민트 윙스</title>
<style>
*{box-sizing:border-box}html,body{margin:0;overflow:hidden;overscroll-behavior:none;background:#030f1e;color:white}
body{height:100vh;height:100dvh;display:grid;place-items:center;touch-action:none;user-select:none;-webkit-user-select:none; font-family:system-ui,'Malgun Gothic',sans-serif;background:repeating-linear-gradient(-56deg,transparent,transparent 32px,#091b3088 33px,#081d30 34px),radial-gradient(ellipse at 50% 35%,#123a60,#020b17 80%)}
main{width:min(100vw,62.5vh);width:min(100vw,62.5dvh);height:min(100vh,231vw);height:min(100dvh,231vw);position:relative;box-shadow:0 0 10vh #020818b3}
canvas{width:100%;height:100%;display:block;background:#031528;touch-action:none;outline:0;-webkit-touch-callout:none}
aside{position:absolute;inset:0;display:flex;flex-direction:column;align-items:center;justify-content:center;background:linear-gradient(150deg,#005fac,#042852 73%);transition:opacity 180ms ease;pointer-events:none}
aside::before{content:"";position:absolute;top:45%;left:0;width:100%;height:7%;background:linear-gradient(#08e9be 0 4%,#032045 4% 92%,#05cfc7 92%);transform:skewY(-9deg)}
img{width:84%;height:auto;z-index:1}section{margin-top:16%;background-color:#011526; width:71%;height:10px; transform:skewX(-12deg)}
i{display:block;width:1%;height:100%;background:#07ebc6;box-shadow:0 0 11px #07ebc680}
b{font-size:clamp(12px,2.1vh,18px);font-weight:700;letter-spacing:.02em;margin-top:13px;line-height:1.6;text-align:center;padding:0 24px}
</style></head><body>
<main><canvas id="game" tabindex="0" aria-label="킥앤볼 경기"></canvas>
<aside id="welcome"><img alt="킥앤볼" src="data:image/png;base64,${logo}"><section><i></i></section><b>경기장을 준비하고 있어요</b></aside></main>
<script>${loader}</script>
<script>
const panel=document.querySelector('aside'),label=document.querySelector('b'),bar=document.querySelector('i');
const el=document.getElementById("game"), files=[];
el.addEventListener('contextmenu',e=>e.preventDefault());
async function unpack(id,mime){
 const node=document.getElementById(id);
 let raw=node.textContent.trim();node.remove();
 const chunks=[];
 for(let n=0;n<raw.length;n+=524288){
   let bin=atob(raw.slice(n,n+524288)), b=new Uint8Array(bin.length);
   for(let i=0;i<bin.length;i++)b[i]=bin.charCodeAt(i);
   chunks.push(b);
 }
 raw='';
 const zipped=new Blob(chunks);
 chunks.length=0;
 const stream=zipped.stream().pipeThrough(new DecompressionStream('gzip'));
 const blob=await new Response(stream,{headers:{'Content-Type':mime}}).blob();
 const url=URL.createObjectURL(blob);
 files.push(url);return url;
}
function fail(reason){
 console.error('KickAndBall startup',reason);document.documentElement.dataset.loaded='failed';
 panel.style.opacity=1;
 label.innerHTML='실행하지 못했습니다.<br>최신 64비트 Chrome 또는 Edge로 열어 주세요.';
}
window.addEventListener('DOMContentLoaded',async()=>{
 try{
  if(!window.WebAssembly||!window.DecompressionStream)throw Error("Please update Chrome or Edge");
  const config={
    companyName:'MintPark',productName:'Kick _ Ball',productVersion:'${version}',
    arguments:[],streamingAssetsUrl:'StreamingAssets',
    devicePixelRatio:Math.min(window.devicePixelRatio||1,1.55),
    autoSyncPersistentDataPath:true,
    dataUrl:await unpack('data','application/octet-stream'),
    frameworkUrl:await unpack('framework','text/javascript'),
    codeUrl:await unpack('wasm','application/wasm')
  };
  const game=await createUnityInstance(el,config,p=>{
    bar.style.width=(Math.round(p*90)+8)+'%';
    if(p>.83)label.textContent='선수들이 입장합니다';
  });
  for(const file of files)URL.revokeObjectURL(file);
  document.documentElement.dataset.loaded='ok';
  bar.style.width='100%';panel.style.opacity='0';el.focus({preventScroll:true});
  setTimeout(()=>panel.remove(),350);
 }catch(e){fail(e)}
});
</script>`; 
const filename=path.join(out,'KickAndBall.html');
fs.writeFileSync(filename,fragment);
for(const [id,ext] of [['framework','framework.js'],['data','data'],['wasm','wasm']])
 fs.appendFileSync(filename,'<script type="application/octet-stream" id="'+id+'">'+asset(ext)+'</script>\n');
fs.appendFileSync(filename,'</body></html>');
console.log('Offline demo '+version+' ('+fs.statSync(filename).size+' bytes)');
