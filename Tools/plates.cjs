// One-time print plates. The approved concept supplies the exact badge & ball construction.
const fs=require('fs'),path=require('path'), {createCanvas,loadImage,GlobalFonts}=require('@napi-rs/canvas')
process.chdir(__dirname+'/../Assets/Resources')
GlobalFonts.registerFromPath('ScoreType.ttf','Display')
const concept=fs.readFileSync('../../../art/concepts/KickAndBall01/assets/scenes.cjs','utf8')
const lib=concept.slice(concept.indexOf("const navy"),concept.indexOf("function shadow"))
const ink='#061932',wh='#fffef3',mi='#10efc6',am='#ffda36'
const {start, get,crest,poly,grad,line,ellipse,circ,rh,rr,roundball,type}=new Function("createCanvas",lib+";return {start,get:()=>[c,g],crest,poly,grad,line,ellipse,circ,rh,rr,roundball,type}")(createCanvas)
let c,g
function make(name,w,h,draw,z=2){
 start(w*z,h*z);[c,g]=get();g.scale(z,z);draw();fs.writeFileSync(name+'.png',c.toBuffer('image/png'))
}
function txt(s,x,y,h,col=wh,italic=.08,stroke='',sw=2,font='Impact'){type(s,x,y,h,col,font,'center',italic,stroke,sw)}
function block(p,col){poly(p.map((y,i)=>[i%2?0:y,y]).filter((_,i)=>i%2==0).map(([x],i)=>[x,p[i*2+1]]),col)}
function curve(s,col,stroke='',sw=1){
 const p=new (require('@napi-rs/canvas').Path2D)(s);g.fillStyle=col;g.fill(p);if(stroke){g.lineWidth=sw;g.strokeStyle=stroke;g.stroke(p)}
}
make('Mint',80,72,()=>crest(47,38,1.15))
make('Bolt',80,72,()=>crest(46,38,1.15,true))
make('Ball',72,72,()=>roundball(36,36,36,2),1)
make('Spot',90,90,()=>circ(45,45,44,'#ffffff'))
make('Ring',110,110,()=>{g.strokeStyle='#fff';g.lineWidth=3.2;g.beginPath();g.arc(55,55,52,0,Math.PI*2);g.stroke()})
make('Base',32,32,()=>rh(16,16,16,'#ffffff'))
make('Rise',120,36,()=>{block([2,34,60,2,118,34,60,21],wh)})
make('Shadow',120,50,()=>{let gr=g.createRadialGradient(60,25,0,60,25,59);gr.addColorStop(0,'#1c0c2bdd');gr.addColorStop(.68,'#241133b0');gr.addColorStop(1,'#1e001200');g.save();g.translate(60,25);g.scale(1,.403);g.translate(-60,-25);ellipse(60,25,59,59,gr);g.restore()})
make('Fade',8,256,()=>rr(0,0,8,256,grad(0,256,[0,'#fff0'],[.44,'#ffffff40'],[1,'#ffffff'])))
make('Score',316,127,()=>{
 block([0,0,296,0,314,17,314,89,300,103,207,103,196,127,0,127], '#001229bb')
 block([0,0,296,0,314,17,314,87,301,100,0,100], '#ceeaff')
 block([0,1,295,1,313,18,313,87,300,99,0,99],grad(0,99,[0,'#153c68'],[.5,'#09274d'],[.51,'#082043'],[1,'#061631']))
 block([0,98,210,98,199,124,0,124],ink)
 rr(0,0,5,49,mi);rr(0,51,5,48,'#ff4651');line(18,49,197,49,'#33527c',1);line(207,9,207,89,'#577499',1)
 crest(38,27,.59);crest(38,76,.59,true)
 ;['민트 윙스','레드 볼츠'].forEach((s,i)=>txt(s,107,34+i*48,22,i?wh:mi,0,'',0,'Display'))
 ;[15,90,150].forEach((x,i)=>txt('BSO'[i],x,118.5,17,wh,.02))
})
function strip(w,h,col){block([0,0,w,0,w-h*.37,h,0,h],col)}
make('Tag',252,62,()=>{strip(252,62,ink);strip(62,62,mi);txt('07',26,47,42,ink);crest(215,33,.67)})
make('Tape',384,80,()=>{block([16,0,384,0,364,80,0,80],wh)})
for(const [name,txt1,col] of [['Perfect','PERFECT!',am],['Good','GOOD!',mi],['Homer','HOME RUN!',am],['Foul','FOUL','#faf2c9'],['Out','OUT!','#ff5358'],['Hit','HIT!',mi],['Double','DOUBLE!',mi],['Triple','TRIPLE!',am],['K','STRIKE OUT','#ff5358'],['Walk','WALK',mi],['Strike','STRIKE','#ff5358'],['Pass','BALL','#ffffff'],['Win','VICTORY',am],['Loss','DEFEAT',wh],['Tie','DRAW',mi]]){
 make(name,530,174,()=>{
 g.translate(263,85);g.rotate(-.083)
 const size=Math.min(114,907/txt1.length);g.font=size+'px Impact';let ww=g.measureText(txt1).width*.52;
 block([-ww-20,38,ww+28,15,ww-8,52,-ww-36,53],ink)
 block([-ww-16,56,ww+20,39,ww-7,57,-ww*.7,61],mi)
 txt(txt1,-2,42,size,ink,.16,ink,14);txt(txt1,0,34,size,wh,.16,ink,10)
 txt(txt1,0,34,size,grad(-57,35,[0,wh],[.45,col],[.48,col],[1,col===am?'#ff9627':col]),.16,wh,1.25)
 })
}
make('Logo',500,200,()=>{
 g.translate(256,107);g.rotate(-.093)
 block([-213,34,225,13,198,58,-170,65],mi)
 block([-220,-31,-141,-28,-152,18,-196,15],ink)
 for(let i=0;i<3;i++)rr(-241+6*i,-40+i*11,61,6,mi)
 for(let j of [12,4,0]){
 let outline=j==12?ink:j==4?'#fffbd9':''
 txt('KICK',-103,j+27,111,j?ink:grad(-54,28,[0,'#fff'],[.6,wh],[.62,'#bbf7ff'],[1,'#76c0e6']),.18,outline,j?j==12?21:6:0)
 txt('BALL',105,j+27,109,j?ink:grad(-54,28,[0,'#fff76e'],[.6,'#ffcf1a'],[.62,'#ffbc12'],[1,'#ff891c']),.18,outline,j?j==12?21:6:0)
 }
 txt('&',0,19,72,mi,.2,ink,9)
 block([-121,43,135,43,117,74,-135,74],ink)
 txt('킥  앤  볼',0,66,22,wh,.08,'',0,'Display')
},2)
make('Flash',360,360,()=>{
 g.translate(180,180)
 const gg=g.createRadialGradient(0,0,0,0,0,162)
 gg.addColorStop(0,'#fffeddff');gg.addColorStop(.38,'#ffe123ad');gg.addColorStop(1,'#ff8e0000');circ(0,0,163,gg)
 for(let i=0;i<19;i++){g.rotate(.3306);let u=52+(i*65)%119;block([0,-9,u,0,0,8],am);block([0,-5,u*.8,0,0,5],wh);rh(u+6,0,4,wh)}
 circ(0,0,36,wh)
})
make('Boot',128,240,()=>{
 // Player's right instep seen from above. The ankle continues behind the lower edge.
 g.lineJoin='round'
 curve('M31 56 Q22 33 31 18 Q48 -6 73 9 Q95 26 90 79 L107 132 L127 240 L43 240 L47 162 Z','#111933','#080d27',5)
 curve('M39 81 L65 113 L85 100 Q108 133 115 240 L58 240 L57 167 Z','#253a68')
 curve('M94 134 L100 157 L48 165 L46 148 Z',mi,ink,2)
 curve('M104 168 L106 180 L47 190 L45 177 Z','#02abaf',ink,3)
 curve('M30 40 Q24 9 52 6 C93 2 92 42 90 68 L99 108 Q81 140 46 134 L37 83 Z','#06af9f',ink,4)
 curve('M28 35 C28 -3 81 0 86 36 L82 69 L86 107 L46 120 L34 73 Z','#ccddf0',ink,2)
 curve('M30 38 C29 9 56 6 67 14 Q39 24 39 55 L54 78 L43 82 Z',wh)
 curve('M27 44 L44 68 L47 58 L52 73 L37 95 Z',mi,ink,1.4)
 curve('M82 46 L72 69 L76 75 L70 81 L90 96 Z',mi,ink,2)
 curve('M45 46 L68 44 L86 112 L55 119 Z','#485079',ink,2)
 for(let i=0;i<6;i++){let x=40+i*2.4,y=51+i*10;line(x,y,x+32,y-5,ink,8);line(x,y,x+32,y-5,wh,5)}
 curve('M64 124 L77 113 L87 118 L88 131 L68 133 Z','#0a827a')
},1)
;(async()=>{
 const hero=await loadImage('Hodu.png')
 make('Icon',512,512,()=>{rr(0,0,512,512,'#09ddc0');block([0,370,512,220,512,512,0,512],ink);g.imageSmoothingEnabled=false;g.drawImage(hero,-181,0,926,926)},1)
})()
