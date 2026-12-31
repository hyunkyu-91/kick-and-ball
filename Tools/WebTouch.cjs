const {chromium}=require('playwright'),fs=require('node:fs'),path=require('node:path');
const {pathToFileURL}=require('node:url');
const [,,trial,script='run',w='390',h='844',wait='1650',dpr='1']=process.argv;
const W=Number(w),H=Number(h),pause=Number(wait);
if(!/^[A-Za-z][a-zA-Z0-9_-]{1,36}$/.test(trial))throw Error('supply a new test path');
const root=path.resolve(__dirname,'..'),dir=path.join(root,'QA','KB09',trial);
fs.mkdirSync(dir);
const chrome=['C:/Program Files/Google/Chrome/Application/chrome.exe','C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'].find(s=>fs.existsSync(s));
const log=(...a)=>{let line=a.join(' ').slice(0,410);console.log(line);fs.appendFileSync(path.join(dir,'web.log'),line+'\n')};
(async()=>{
 const browser=await chromium.launch({executablePath:chrome, headless:true,args:['--enable-unsafe-swiftshader','--disable-background-timer-throttling','--disable-renderer-backgrounding','--autoplay-policy=no-user-gesture-required']});
 try{
  const context=await browser.newContext({viewport:{width:W,height:H},isMobile:true,hasTouch:true,deviceScaleFactor:Number(dpr),locale:'ko-KR'});
  const page=await context.newPage();
  page.on('console',msg=>{let text=msg.text();if(msg.type()==='error'||/exception|warn|error|failed|Initialize engine|unsupported|graphics device|fallback|audio context|UnityLoader|WASM/i.test(text))log(msg.type(),text.replaceAll(root,'[game]'))});
  page.on('dialog',async d=>{log('dialog',d.message());await d.dismiss()});
  page.on('pageerror',e=>log('error',e.message));
  page.on('request',req=>{if(/^https?:/.test(req.url()))log('network',new URL(req.url()).host)});
  await context.route(/^https?:/,route=>route.abort());
  const client=await context.newCDPSession(page);
  const sleep=ms=>new Promise(r=>setTimeout(r,Math.max(ms,0)));
  const snap=async key=>{await page.screenshot({path:path.join(dir,key+'.png'),timeout:45000});log('snap',key)};
  const open=async first=>{
   if(first)await page.goto(pathToFileURL(path.join(root,'Build','KickAndBall.html')).href,{timeout:100000});
   else await page.reload({timeout:100000});
   try{await page.waitForFunction(()=>!!document.documentElement.dataset.loaded,null,{timeout:115000});}
   catch(e){await snap('timeout');throw e}
   if(await page.evaluate(()=>document.documentElement.dataset.loaded)!=='ok'){await snap('error');throw Error('failed')}
   await sleep(1800);await snap(first?'title':fs.existsSync(path.join(dir,'restoredTitle.png'))?'restoredAgain':'restoredTitle');
  };
  await open(true);
  const {x,y,width,height}=await page.locator('canvas').boundingBox();
  log('box',x,y,width,height,'pixel',await page.evaluate(()=>[game.width,game.height]),'touch',await page.evaluate(()=>navigator.maxTouchPoints));
  if(script==='load')return;
  const s=Math.min(width/540,height/960),cx=x+width/2,cy=y+height/2;
  const pos=(px,py)=>({x:Math.round(cx+(px-270)*s),y:Math.round(cy+(py-480)*s)});
  const top=-Math.min(124,(height/s-960)/2),base=960-top;
  const event=async(type,p)=>client.send('Input.dispatchTouchEvent',{type,touchPoints:p?[{...p,id:0,force:.92,radiusX:6,radiusY:6}]:[]});
  const tap=async(px,py)=>{log('tap',px,py);await event('touchStart',pos(px,py));await sleep(95);await event('touchEnd')};
  const swipe=async(dx,dy,tempo,now,release=pause)=>{
   const target=now+release;let x=224,y=base-124;
   await sleep(target-tempo-Date.now());
   const stream=[event('touchStart',pos(x,y))];
   for(let i=1;i<=7;i++){
    await sleep(target-tempo*(1-i/7)-Date.now());
    stream.push(event('touchMove',pos(x+dx*i/7,y+dy*i/7)));
   }
   stream.push(event('touchEnd'));log('swipe',dx,dy,'end after',Date.now()-now);await Promise.all(stream);
  };
  // Manual QA in an isolated browser. This channel supplies only touch
  // coordinates, event timing, screenshots and a reload. No game variables.
  if(script==='play'){
   log('manual touch ready');
   for(let i=1;i<65;i++){
    const source=path.join(dir,'touch-'+i+'.json'),stop=Date.now()+240000;
    while(!fs.existsSync(source)&&Date.now()<stop)await sleep(150);
    if(!fs.existsSync(source))return;
    const steps=JSON.parse(fs.readFileSync(source,'utf8').replace(/^\uFEFF/,''));
    if(!Array.isArray(steps)||steps.length>32)throw Error('input count');
    for(const [op,...pt] of steps){
     if(op==='quit')return;
     if(op==='reload'){await open(false);continue}
     if(op==='view'&&/^[a-z][A-Za-z0-9]{0,27}$/.test(pt[0])){await snap(pt[0]);continue}
     if(!pt.every(n=>Number.isFinite(n)&&n>=-1400&&n<18000))throw Error('invalid input');
     if(op==='tap'&&pt.length===2)await tap(...pt);
     else if(op==='wait'&&pt.length===1)await sleep(pt[0]);
     else if(op==='roll'&&pt.length===4){
      const [dx,dy,duration,delay]=pt;
      await swipe(dx,dy,duration,Date.now(),delay);
     }else if(op==='kick'&&pt.length===4){
      const [dx,dy,duration,delay]=pt;
      await tap(146,base-126);
      await swipe(dx,dy,duration,Date.now(),delay);
     }else throw Error('invalid operation');
    }
    log('command complete',i);
   }
   return;
  }
  if(script==='mound'){
   await tap(408,base-317);await sleep(1120);await snap('coach');
   await tap(395,403+(base-960)*.32);await sleep(920);await snap('role');
   await tap(232,base-74);await sleep(960);await snap('home');
   await tap(220,base-211);await sleep(1280);await snap('arm');
   await swipe(-67,-180,244,Date.now(),500);await sleep(625);await snap('firstRoll');
   await sleep(4720);await snap('afterRoll');
   await open(false);
   await tap(230,base-206);await sleep(1120);await snap('rejoin');
   await swipe(53,-208,242,Date.now(),600);await sleep(1100);await snap('secondRoll');
   await sleep(5700);await snap('secondReady');
   await tap(487,top+53);await sleep(985);await snap('pause');
   await tap(250,695);await sleep(980);await snap('suspended');
   await tap(255,base-90);await sleep(765);await snap('confirm');
   await tap(255,base-90);await sleep(340);await snap('stillSafe');
   await tap(391,base-206);await sleep(985);await snap('abandon');
   await open(false);await snap('end');
   return;
  }
  if(script==='five'){
   // A real, opaque browser build. Read back only its public screen.
   await tap(395,base-210);await sleep(1110);await snap('ticket');
   await tap(244,base-154);await sleep(870);await snap('first');
   const angle=[0,18.9,-13.2,26.4,-24.6],flight=[1990,1970,1640,1710,1560];
   for(let i=0;i<5;i++){
     const start=Date.now(),due=start+Math.round(flight[i]*pause/1990),motion=190;
     const dir=angle[i]*Math.PI/180;
     const x=270,y=base-(i===0?124:87);
     await event('touchStart',pos(x,y));
     const list=[];
     for(let step=1;step<=9;step++){
       await sleep(due-motion*(1-step/9)-Date.now());
       list.push(event('touchMove',pos(x+Math.sin(dir)*224*step/9,y-Math.cos(dir)*224*step/9)));
     }
     list.push(event('touchEnd'));
     log('pitch',i+1,'offset',Date.now()-due,'expected',due-start);
     await Promise.all(list);
     await sleep(due+815-Date.now());await snap('kick'+(i+1));
     await sleep(due+(i===4?8550:5780)-Date.now());await snap('after'+(i+1));
   }
   await sleep(1000);await snap('end');
   await open(false);await tap(393,base-211);await sleep(1190);await snap('reloadRecord');
   await tap(259,base-56);await sleep(900);
   await tap(155,base-210);await sleep(730);await tap(123,base-90);
   await sleep(980);await snap('opener');
   return;
  }
  if(script==='hold'||script==='course'){
   const cl=script==='course';
   if(cl){
    await tap(399,base-111);await sleep(930);await snap('training');
    await tap(429,base-124);
   }else{
    await tap(138,base-111);await sleep(1030);await tap(210,713);
   }
   await sleep(1310);await snap('ready');
   const x0=cl?176:270,y0=base-124;
   const now=Date.now();
   await event('touchStart',pos(x0,y0));
   const dx=cl?62:7,dy=cl?-94:-225;
   const tEnd=now+pause,duration=cl?165:189;
   await sleep(tEnd-duration-Date.now());
   // Keep dispatch independent of the GPU/compositor acknowledgement per move.
   const stream=[];
   for(let i=1;i<=10;i++){
    await sleep(tEnd-duration*(1-i/10)-Date.now());
    stream.push(event('touchMove',pos(x0+dx*i/10,y0+dy*i/10)));
   }
   stream.push(event('touchEnd'));log('held then flicked',dx,dy,'scheduled release',Date.now()-now);
   await Promise.all(stream);log('all events acknowledged',Date.now()-now);
   for(const t of [230,1150,2280,4100,5700,7450]){
    await sleep(tEnd+t-Date.now());await snap('after'+t);
   }
   return;
  }
  // DOM input timing only, no access to the Unity player or game state.
  const watchMotion=async()=>page.evaluate(()=>{
   const events=[],frames=[],zero=performance.now();
   const relative=a=>Math.round(a-zero);
   const touch=e=>{
    const v=e.changedTouches[0];
    events.push([e.type,relative(e.timeStamp),relative(performance.now()),Math.round(v.clientX),Math.round(v.clientY)]);
   };
   const keys=['touchstart','touchmove','touchend','touchcancel'];
   for(const key of keys)document.addEventListener(key,touch,{capture:true,passive:true});
   let frame;
   const draw=t=>{frames.push(relative(t));frame=requestAnimationFrame(draw)};
   frame=requestAnimationFrame(draw);
   window.takeInputLog=()=>{
    cancelAnimationFrame(frame);
    for(const key of keys)document.removeEventListener(key,touch,{capture:true});
    const gaps=frames.slice(1).map((t,n)=>t-frames[n]).sort((a,b)=>a-b);
    return {events,frames,median:gaps[gaps.length>>1],p95:gaps[Math.floor(gaps.length*.95)],peak:gaps.at(-1)};
   };
  });
  const reportMotion=async key=>{
   const stats=await page.evaluate(()=>window.takeInputLog());
   fs.writeFileSync(path.join(dir,key+'.json'),JSON.stringify(stats));
   log('DOM',stats.events.length,'events',JSON.stringify(stats.events.filter(row=>row[0]!=='touchmove')),'rAF median/95/max',stats.median,stats.p95,stats.peak);
  };
  if(script==='thumb'||script==='curve'){
   await tap(388,base-106);await sleep(1180);await snap('pad');
   const curve=script==='curve';
   const xx=curve?148:211,yy=base-124;
   await watchMotion();
   const zero=Date.now(), due=zero+pause, span=curve?245:192;
   await event('touchStart',pos(xx,yy));
   if(!curve){
    for(let i=1;i<=4;i++){
     await sleep(zero+35*i-Date.now());
     await event('touchMove',pos(xx,yy-29*i));
    }
    await event('touchEnd');log('early release',Date.now()-zero);
    await sleep(zero+460-Date.now());await snap('secondTry');
    await sleep(zero+895-Date.now());await event('touchStart',pos(xx,yy));
   }
   await sleep(zero+1280-Date.now());await snap('grip');
   const seq=[];
   for(let i=1;i<=12;i++){
    const p=i/12;
    await sleep(due-span*(1-p)-Date.now());
    seq.push(event('touchMove',pos(xx+(curve?74*p**3-64*p:3*p),yy-222*p)));
   }
   seq.push(event('touchEnd'));log('release',Date.now()-zero);
   await Promise.all(seq);log('ack',Date.now()-zero);
   for(const t of [280,1340,2340,3500,5240,6430]){
    await sleep(due+t-Date.now());await snap('after'+t);
   }
   await reportMotion('kick-events');
   return;
  }
  if(script==='tour'||script==='beattour'){
   const coach=403+(base-960)*.32;
   await tap(247,base-315);await sleep(830);await snap('interview');
   await tap(110,coach+255);await sleep(620);await snap('role');
   await tap(270,base-74);await sleep(1050);await snap('desk');
   await tap(376,base-74);await sleep(510);await snap('opening');
   await tap(110,base-82);await sleep(1100);await snap('batter');
   await watchMotion();
   const begins=Date.now();
   await tap(153,Math.max(694,base-217)+91);
   const start=script==='beattour'?begins:Date.now();
   log('launch tap latency',Date.now()-begins);
   await swipe(-35,-201,180,start);
   for(const n of [270,1640,3450,6950]){
    await sleep(start+pause+n-Date.now());await snap('kick'+n);
   }
   await reportMotion('kick-events');
   await open(false);
   await tap(260,base-207);await sleep(1080);await snap('resume');
   await tap(474,top+51);await sleep(640);await snap('options');
   await tap(242,695);await sleep(880);await snap('retained');
   await tap(272,base-94);await sleep(510);await snap('abandon');
   await tap(391,base-206);await sleep(1050);await snap('single');
   await tap(247,base-315);await sleep(1010);await snap('retry');
   return;
  }
  if(script==='league') {
   await tap(270,base-207);await sleep(280);await snap('regular');
   await tap(173,base-87);await sleep(1150);await snap('first');
   await tap(265,Math.max(694,base-217)+94);
   const start=Date.now();
   await swipe(0,-232,178,start);
   let i=0;
   for(const due of [120,1140,3090,4940,6830,8500]){
    await sleep(start+pause+due-Date.now());await snap('swing'+ ++i);
   }
   await tap(172,base-85);await sleep(1430);await snap('dugout');
   return;
  }
  if(script==='book'){
   await tap(481,top+56);await sleep(740);await snap('quiet');
  }
  await tap(144,base-111);await sleep(1420);await snap('menu');
  const slot=script==='launch'?3:1;
  await tap(256,435+140*(slot-1));await sleep(1220);await snap('ready');
  if(script==='menu')return;
  await tap(270,Math.max(694,base-217)+92);
  const start=Date.now();
  if(script==='probe'){
    await sleep(1250);await snap('pitch1');log('time1',Date.now()-start);
    await sleep(460);await snap('pitch2');log('time2',Date.now()-start);
    await sleep(380);await snap('pitch3');log('time3',Date.now()-start);
    return;
  }
  if(slot===3)await swipe(21,-237,181,start);
  else await swipe(61,-87,198,start);
  let i=0;
  for(let due of [430,1120,2260,3530,4860,6590,8950]){
   await sleep(start+pause+due-Date.now());await snap('club'+ ++i);
  }
  if(script==='restore'||script==='book'){
   await tap(401,base-110);await sleep(1120);await snap('record');
   if(script==='book'){
    await tap(130,373);await sleep(1250);await tap(381,615);await sleep(1550);
    await snap('worn');
   }
   await open(false);await tap(111,top+55);await sleep(1330);await snap('reopened');
  }
 }finally{await browser.close();}
})().catch(e=>{log('STOP',e.message);process.exitCode=1});
