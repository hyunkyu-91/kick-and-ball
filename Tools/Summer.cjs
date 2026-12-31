const {createCanvas,loadImage,GlobalFonts}=require('@napi-rs/canvas'),fs=require('fs'),path=require('path');
process.chdir(path.join(__dirname,'../Assets/Resources'));
GlobalFonts.registerFromPath('ScoreType.ttf','Score')
const ink='#133251',white='#fffdf1',sky='#3574b5',gold='#ffbf36',green='#13a89c'
function make(name,w,h,fn){
 const c=createCanvas(w*3,h*3),g=c.getContext('2d');g.scale(3,3);fn(g);fs.writeFileSync(name+'.png',c.toBuffer('image/png'))
}
function rr(g,x,y,w,h,r,c){g.fillStyle=c;g.beginPath();g.roundRect(x,y,w,h,r);g.fill()}
function stroke(g,p,w,c){g.lineWidth=w;g.strokeStyle=c;g.beginPath();for(let i=0;i<p.length;i+=2){if(i)g.lineTo(p[i],p[i+1]);else g.moveTo(p[i],p[i+1])}g.stroke()}
function circ(g,x,y,r,c){g.beginPath();g.fillStyle=c;g.arc(x,y,r,0,Math.PI*2);g.fill()}
function dot(g,x,y,r,c){g.fillStyle=c;g.beginPath();for(let i=0;i<8;i++){let a=i*Math.PI/4,b=i%2?r*.33:r;g.lineTo(x+b*Math.cos(a),y+b*Math.sin(a))}g.closePath();g.fill()}
function shade(g,y,h,a,b){let grad=g.createLinearGradient(0,y,0,y+h);grad.addColorStop(0,a);grad.addColorStop(1,b);return grad}
function title(g){
 g.translate(29,49);g.scale(.972,.91);g.transform(1,-.054,-.145,1,0,0);
 g.lineCap='square';g.lineJoin='round';
 const chars=[
 [[20,13,78,13,78,60],[20,37,67,37],[119,10,119,61],[25,84,119,84,119,117]],
 [[236,9,236,71],[271,9,271,71],[238,38,265,38],[172,83,172,115,273,115]],
 [[321,8,321,46,411,46,411,8],[326,25,407,25],[366,61,366,72],[310,74,423,74],[322,91,410,91,410,105,322,105,322,119,413,119]]
 ];
 function glyphs(w,dy,colors){
  g.save();g.translate(0,dy);
  chars.forEach((a,n)=>{for(let i=0;i<a.length;i++){const size=n==2?(i===5?9:i===1||i===2||i===3?11:i===4?10:13):18;
   stroke(g,a[i],size+w,colors[n]||colors[0])}});
  if(w>0)circ(g,181,36,32+w*.5,colors[0]);g.restore();
 }
 for(let i=9;i>=0;i-=3)glyphs(24,i,[white]);
 glyphs(18,9,[ink]);glyphs(18,5,[ink]);glyphs(17,0,[ink]);
 glyphs(6,3,['#1f638c','#ce6739','#0c796f']);
 glyphs(1.8,1,[white,'#ffbd2d','#46e1c0']);
 glyphs(0,0,[shade(g,39,83,'#fffef8','#c1eeff'),shade(g,45,69,'#ffe481','#ffad24'),shade(g,18,114,'#72ffe2','#23c5b6')])
 g.save();g.translate(181,36);g.rotate(-.45);circ(g,0,0,32,ink);circ(g,0,0,28,'#ae3843');circ(g,-1,-3,26,'#ff5b45');
 g.beginPath();g.moveTo(-28,-4);g.bezierCurveTo(-20,-11,-1,-14,11,3);g.bezierCurveTo(19,13,24,11,27,8);g.lineTo(26,14);g.bezierCurveTo(19,21,10,15,4,7);g.bezierCurveTo(-7,-3,-18,-2,-27,3);g.closePath();g.fillStyle=white;g.fill();dot(g,-6,-17,7,white);g.restore()
 g.fillStyle=ink;g.beginPath();g.moveTo(9,139);g.quadraticCurveTo(216,170,428,139);g.quadraticCurveTo(232,196,9,139);g.fill()
 rr(g,121,134,197,32,15,ink);
 g.font='18px Score';g.textAlign='center';g.textBaseline='middle';g.fillStyle=white;g.fillText('K I C K   &   B A L L',220,151);
 dot(g,405,-12,11,white)
}
make('Logo',478,209,title)
make('MatchLine',316,124,g=>{
 rr(g,0,2,316,122,13,'#0f234c70');rr(g,1,0,314,121,13,ink);
 rr(g,3,2,310,116,11,'#fffef3');rr(g,212,2,101,116,11,'#163851');
 g.fillStyle='#163851';g.fillRect(211,2,25,116);
 rr(g,222,29,81,2,1,'#466075');
 rr(g,9,10,7,33,3,green);rr(g,9,52,7,33,3,'#e94846')
 g.fillStyle='#c9d7d9';g.fillRect(22,47,180,1);
 g.fillStyle=ink;g.fillRect(2,92,310,28);
 g.textBaseline='middle';g.font='22px Score';g.fillText('민트 윙스',62,26);g.fillText('레드 볼츠',62,69);
 g.font='16px Score';g.fillStyle=white;[["B",18],["S",96],["O",161]].forEach(([l,x])=>g.fillText(l,x,107));
})


// Paint Korean match calls at import resolution to keep their outlines
// clean on a small phone. No text atlas or rounded widget in the action.
const calls={Perfect:'정타!',Good:'좋아!',Hit:'안타',Double:'2루타',Triple:'3루타',Homer:'홈런!',Out:'아웃',Strike:'스트라이크',K:'삼진',Walk:'볼넷',Pass:'볼',Foul:'파울',Win:'승리',Loss:'패배',Tie:'무승부'};
for(const [key,word] of Object.entries(calls))make(key,362,119,g=>{
 const big=key==='Homer'||key==='Win';
 const cold=['Out','Strike','K','Loss','Foul'].includes(key);
 const neutral=['Pass','Tie'].includes(key);
 const accent=big?'#ffc344':cold?'#ff795f':neutral?'#aad9fc':'#5aefc3';
 const tint=big?'#fd762b':cold?'#c23050':neutral?'#4279a2':'#107d7a';
 const size=word.length>4?49:word.length>3?61:big?76:69;
 g.translate(181,57);g.transform(1,-.042,-.085,1,0,0);
 g.textAlign='center';g.textBaseline='middle';g.font=size+'px Score';g.lineJoin='round';
 let w=g.measureText(word).width/2;
 function plate(line,dy,color){
  g.strokeStyle=color;g.lineWidth=line;g.strokeText(word,0,dy);
 }
 plate(20,4,white);plate(17,5,ink);plate(16,1,ink);plate(7,2,tint);plate(2,0,ink)
 g.fillStyle=shade(g,-6,38,white,accent);g.fillText(word,0,-1)
 for(let sign of [-1,1]){
  let x=sign*(w+26);
  dot(g,x,1,13,ink);dot(g,x,1,9,accent)
  if(big){dot(g,x+10*sign,-21,7,white);dot(g,x+16*sign,-19,4,gold)}
 }
})

// Portrait is cropped from the same full-body title drawing.
;(async()=>{
 const photo=await loadImage('Hodu.png'),ball=await loadImage('Ball.png')
 make('Icon',256,256,g=>{
    g.fillStyle=shade(g,0,270,'#4fa6ef','#b2efed');g.fillRect(0,0,256,256);
    g.fillStyle='#098f85';g.beginPath();g.moveTo(0,206);g.lineTo(256,110);g.lineTo(256,256);g.lineTo(0,256);g.fill()
    stroke(g,[0,186,256,92],8,white);
    g.drawImage(photo,-136,8,533,533)
    g.imageSmoothingEnabled=true
    circ(g,219,220,49,white)
    g.drawImage(ball,176,177,86,86)
 })
})().catch(e=>{console.error(e);process.exitCode=1})
