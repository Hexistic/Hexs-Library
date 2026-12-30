// The adult-content check. NSFWJS's MobileNetV2Mid model, run here in the window: pictures never leave the PC.
// Its answers, in order: drawing, hentai, neutral, porn, sexy. If it can't run, the picture is refused.
let judge;
const script=src=>new Promise((ok,no)=>{const s=document.createElement('script');s.src=src;s.onload=ok;s.onerror=()=>no(new Error(src));document.head.append(s)});
async function loadJudge(){
  window.regeneratorRuntime??=null;   // without this TensorFlow falls back to eval, which this page doesn't allow
  await script('/nsfw/tf.js');await script('/nsfw/model.js');
  const m=window.NSFW_MODEL,res=await fetch('/nsfw/weights.bin');if(!res.ok)throw new Error('weights');const weightData=await res.arrayBuffer();
  return tf.loadGraphModel({load:async()=>({modelTopology:m.modelTopology,format:m.format,weightSpecs:m.weightsManifest.flatMap(g=>g.weights),weightData})});
}
// The whole picture, then closer looks at parts of it, so something in one corner isn't missed.
function views(w,h){
  const v=[[0,0,w,h,1]],s=Math.min(w,h);
  if(Math.max(w,h)/s>1.25)for(const k of[0,.5,1])v.push([(w-s)*k,(h-s)*k,s,s]);
  for(const x of[0,w/2])for(const y of[0,h/2])v.push([x,y,w/2,h/2]);
  return v;
}
async function scores(canvas){
  const model=await(judge??=loadJudge().catch(e=>{judge=null;throw e})),c=document.createElement('canvas'),x=c.getContext('2d',{willReadFrequently:true}),out=[];c.width=c.height=224;
  x.imageSmoothingQuality='high';
  for(const [sx,sy,sw,sh,whole]of views(canvas.width,canvas.height)){
    x.drawImage(canvas,sx,sy,sw,sh,0,0,224,224);
    const t=tf.tidy(()=>model.predict(tf.browser.fromPixels(c).toFloat().div(255).expandDims(0))),p=await t.data();t.dispose();
    if(p.length!=5||p.some(v=>!(v>=0&&v<=1.001)))throw new Error('bad answer');
    out.push({whole:!!whole,drawing:p[0],hentai:p[1],neutral:p[2],porn:p[3],sexy:p[4]});
  }
  return out;
}
// '' when fine, otherwise which kind of look caught it: the whole picture or only a part.
function adult(list){
  let part='';
  for(const p of list){const x=p.porn+p.hentai;if(p.whole?x>.5||x+p.sexy>.8:x>.8||x+p.sexy>.95){if(p.whole)return'whole';part='part'}}
  return part;
}
