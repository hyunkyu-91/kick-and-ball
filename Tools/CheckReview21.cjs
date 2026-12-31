// Exercise the local replay page with actual mp4 decoding. No network.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const {pathToFileURL}=require('node:url');
const {chromium}=require(path.join(process.argv[2],'playwright'));
const out=path.resolve(__dirname,'../QA/KB21');
(async()=>{
const browser=await chromium.launch({channel:'msedge',headless:true,chromiumSandbox:true});
try {
 const page=await browser.newPage({viewport:{width:1366,height:820},locale:'ko-KR'});
 const bad=[];
 page.on('pageerror',e=>bad.push(e.message));
 page.on('request',r=>{if(r.url().startsWith('http'))bad.push(r.url());});
 await page.route('http**://**/*',r=>r.abort());
 const report=[];
 await page.goto(pathToFileURL(path.join(out,'경기_다시보기.html')).href);
 await page.evaluate(()=>document.fonts.ready);
 const panels=page.locator('nav button');
 assert.equal(await panels.count(),4);
 // First action on a fresh page can be a chapter near the middle.
 await page.locator('#chapters button').nth(3).click();
 await page.waitForFunction(()=>{const v=document.querySelector('video');return v.readyState>=2&&!v.paused&&!v.seeking&&v.currentTime>=10.5&&v.currentTime<13.5});
 await page.evaluate(()=>{const v=document.querySelector('video');v.pause();v.currentTime=11.4;});
 await page.waitForFunction(()=>{const v=document.querySelector('video');return v.readyState>=2&&!v.seeking&&Math.abs(v.currentTime-11.4)<.05&&document.querySelectorAll('#chapters button')[3].getAttribute('aria-current')==='true'});
 await page.mouse.move(1,1);
 report.push('fresh page direct seek, loaded bases in view');
 for (const [w,h] of [[1366,820],[390,844],[820,390],[1024,660]]){
   await page.setViewportSize({width:w,height:h});
   const dim=await page.evaluate(()=>({w:document.documentElement.scrollWidth,stage:document.querySelector('section').offsetWidth,wide:Array.from(document.querySelectorAll('button')).filter(x=>x.scrollWidth>x.clientWidth+2).map(x=>x.textContent)}));
   assert.ok(dim.w<=w,'Horizontal overflow '+JSON.stringify(dim));assert.deepEqual(dim.wide,[]);
   if(w===1366||w===390)await page.screenshot({path:path.join(out,'watch-'+w+'.jpg'),quality:94,fullPage:true});
   report.push('screen '+w+'x'+h+' width='+dim.w+' buttons=ok');
 }
 await page.setViewportSize({width:1300,height:880});
 for(let i=0;i<4;i++){
   await panels.nth(i).click();
   const rows=page.locator('#chapters button');
   const n=await rows.count();
   assert.ok(n>=8);
   const url=await page.locator('#original').getAttribute('href');
   assert.ok(fs.statSync(path.join(out,url)).size>100000);
   for(let j=0;j<n;j++){
      const t=await page.evaluate(j=>sources[picked][4][j][0],j);
      await rows.nth(j).click();
      await page.waitForFunction(t=>{const v=document.querySelector('video');return !v.seeking&&v.readyState>=2&&v.videoWidth>0&&v.currentTime>=t-.08&&v.currentTime<t+1.5&&!v.paused&&document.querySelector('#error').hidden},t,{timeout:7000});
      await page.evaluate(()=>document.querySelector('video').pause());
      assert.equal(await page.locator('#chapters button[aria-current=true]').count(),1);
      assert.equal(await rows.nth(j).getAttribute('aria-current'),'true');
   }
   const info=await page.evaluate(()=>{const v=document.querySelector('video');return v.videoWidth+'x'+v.videoHeight+' '+v.duration.toFixed(2)+'s'});
   report.push(url+' '+info+' chapters='+n+' play/seek=ok');
 }
 assert.deepEqual(bad,[]);
 report.push('PASS local playback, no page errors or network request');
 fs.writeFileSync(path.join(out,'watch-check.txt'),report.join('\n')+'\n');
 console.log(report.join('\n'));
}finally{await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1});
