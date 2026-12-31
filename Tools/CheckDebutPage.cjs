// Local-only inspection of the KB18 highlight page and built-in video decoder.
const fs = require("node:fs");
const path = require("node:path");
const {pathToFileURL}=require("node:url");
const {chromium}=require(path.join(process.argv[2],"playwright"));
(async()=>{
 const browser=await chromium.launch({executablePath:process.argv[3],headless:true,args:["--no-first-run","--disable-background-networking","--disable-sync","--disable-extensions","--disable-component-update"]});
 const results=[];
 try{
  const here=path.resolve(__dirname,"../QA/KB18");
  const verifyDir=path.join(here,process.argv[4]);
  if(path.dirname(verifyDir)!==here||fs.existsSync(verifyDir))throw Error("expected unused QA folder");
  fs.mkdirSync(verifyDir);
  const page=await browser.newPage({viewport:{width:1180,height:820}, deviceScaleFactor:1});
  const errors=[];
  page.on("pageerror",e=>errors.push(String(e)));
  page.on("requestfailed",r=>{if(!/ABORTED/.test(r.failure()?.errorText||""))errors.push(r.url())});
  await page.route(/^https?:/,r=>r.abort());
  await page.goto(pathToFileURL(path.join(here,"데뷔전.html")).href,{waitUntil:"load"});
  await page.evaluate(()=>document.fonts.ready);
  const v=page.locator('video'),chapters=page.locator("nav button");
  await page.waitForFunction(()=>document.querySelector("video").readyState>=1);
  const times=JSON.parse(fs.readFileSync(path.join(here,"timings.json"),"utf8").replace(/^\uFEFF/,""));
  for(const [width,height] of [[1180,820],[800,620],[390,844],[320,640]]){
   await page.setViewportSize({width,height});
   const layout=await page.evaluate(()=>{
    const box=document.querySelector("video").getBoundingClientRect();
    const {videoWidth,videoHeight,duration}=document.querySelector("video");
    return {width:document.documentElement.scrollWidth,nav:document.querySelectorAll("nav button").length,overlaps:[...document.querySelectorAll("nav button, .sides button, footer a")].filter(b=>b.scrollWidth>b.clientWidth+1).map(b=>b.innerText),w:box.width,h:box.height,videoWidth,videoHeight,duration};
   });
   if(layout.width>width+1||layout.overlaps.length||layout.nav!==10||layout.videoWidth!==486||layout.videoHeight!==864||Math.abs(layout.w/layout.h-9/16)>.02) throw Error(JSON.stringify(layout));
   results.push({width,height,...layout});
   if(width===1180||width===390)await page.screenshot({path:path.join(verifyDir,"replay-"+width+".jpg"),fullPage:true,type:"jpeg",quality:89});
  }
  await page.setViewportSize({width:1180,height:820});
  for(const [p,choices] of [[0,[1,2,3,4,5,6,7,8,9,0]],[1,[0,1,2,3,4,5,6,7,8,9]]]){
   if(p===1)await page.locator(".sides button").nth(p).click();
   for(const j of choices){
    await chapters.nth(j).click();
    await page.waitForFunction(({file,time})=>{
     const el=document.querySelector("video");return !el.error&&el.currentSrc.endsWith(file)&&el.readyState>=2&&!el.seeking&&!el.paused&&Math.abs(el.currentTime-time)<1.8;
    },{file:times[p].file,time:times[p].at[j]},{timeout:8000});
    await v.evaluate(el=>el.pause());
    const n=await v.evaluate(el=>el.currentTime);
    results.push({player:p,scene:j,time:n});
   }
  }
  if(errors.length)throw Error(JSON.stringify(errors));
  fs.writeFileSync(path.join(verifyDir,"audit.json"),JSON.stringify(results,null,2));
  console.log('PASS layouts=4 chapters=20 media=2 localOnly=1');
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1})
