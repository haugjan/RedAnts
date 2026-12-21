const HOME=[];
const TEAM={name:'',logo:'',players:[]};
const $=id=>document.getElementById(id);
const q=new URLSearchParams(location.search);
const st8={hp:q.get('hp')||'Zoe-Klay',ap:q.get('ap')||'16_finja-helbling'};
const EO='cubic-bezier(.16,.84,.24,1)', CALM='cubic-bezier(.35,0,.25,1)';
let SPEED=1;
const JUBEL_EVERY=1500;
// Die Bühne entsteht aus den Teilen, die der Clip nennt (banner, photo, name, number,
// sponsors, club, sub, powerplay). Die Reihenfolge hier bestimmt, was vor was liegt;
// der Clip wählt nur aus. Ohne Auswahl sind alle Teile dabei.
function stageHome(has){
  const on=(n,html)=>has(n)?html:'';
  return `<div class="zoom"><div class="cam">
  <div class="glow"></div>${on('number','<div class="num"></div>')}${on('photo','<div class="panel"></div>')}<div class="fxb"></div>
  <div class="stripes"><div class="s1"></div><div class="s2"></div><div class="s3"></div></div>
  ${on('banner','<div class="band"><div class="head" data-fit></div><div class="bsub"></div></div>')}
  ${on('photo','<div class="pwrap"><img alt=""></div>')}
  ${on('name','<div class="namebox"><span class="first"></span><span class="last" data-fit></span></div>')}
  ${on('sponsors','<div class="sponsors"></div>')}
  <div class="beat"></div>
  <div class="fx"></div>
  <div class="confetti"></div>
  <div class="flood2"></div>
  <div class="flood"><div class="ftext"></div></div>
</div></div>`;
}
function stageAway(has){
  const on=(n,html)=>has(n)?html:'';
  return `<div class="zoom"><div class="cam">${on('photo','<div class="apanel"><img class="ghost" alt=""></div>')}<div class="fxb"></div>
  ${on('photo','<div class="awrap"><img class="aphoto" alt=""></div>')}
  ${on('club','<div class="tlogo"><img alt=""></div><div class="tname"></div>')}
  ${on('banner','<div class="hl"></div><div class="head" data-fit></div>')}
  ${on('sub','<div class="rule"></div><div class="sub"></div>')}
  ${on('number','<div class="numrow"><span class="num"></span></div>')}
  ${on('name','<div class="first"></div><div class="last" data-fit></div>')}
  ${on('powerplay','<div class="pp"><span>Powerplay</span><small>Red Ants</small></div>')}
  <div class="beat"></div>
  <div class="paper"></div><div class="fx"></div></div></div>`;
}
const ALL_PARTS=()=>true;
const STAGE_HOME=stageHome(ALL_PARTS);
const STAGE_AWAY=stageAway(ALL_PARTS);
const split=t=>[...t].map(c=>`<span class="ch">${c==' '?'&nbsp;':c}</span>`).join('');
function fit(el){
  if(!el.dataset.max) el.dataset.max=parseFloat(getComputedStyle(el).fontSize);
  let s=+el.dataset.max; el.style.fontSize=s+'px';
  while(el.scrollWidth>el.clientWidth+1&&s>14){s-=1;el.style.fontSize=s+'px';}
}
function loadImg(img,src){
  return new Promise(res=>{
    if(!src){img.removeAttribute('src');return res();}
    if(img.getAttribute('src')===src&&img.complete) return res();
    img.onload=img.onerror=()=>res(); img.src=src;
  });
}
const FONTS_READY=Promise.all(["300 120px Poppins","400 44px Poppins","500 30px Poppins","600 54px Poppins","700 24px Poppins","800 48px Poppins","italic 800 40px Poppins","italic 900 120px Poppins"].map(f=>document.fonts.load(f))).catch(()=>{});
async function build(st,v,p){
  await FONTS_READY;
  st.className='stage '+v.side+' '+(v.cls||'');
  const Q=c=>st.querySelector(c);
  const set=(c,text)=>{const e=Q(c); if(e) e.textContent=text;};
  const head=Q('.head');
  if(head){ head.classList.remove('open'); head.textContent=v.head; delete head.dataset.max; head.style.fontSize=''; }
  st.querySelectorAll('.last').forEach(e=>{delete e.dataset.max;e.style.fontSize='';});
  if(v.side==='home'){
    set('.bsub',v.sub||'');
    const ft=Q('.ftext'); ft.style.fontSize=''; ft.innerHTML=split(v.head);
    set('.first',p.first); set('.last',p.last); set('.num',p.num);
    const sp=Q('.sponsors');
    if(sp){
      const s=p.sponsors.slice(0,3);
      sp.className='sponsors n'+Math.max(1,s.length);
      sp.innerHTML=s.map(x=>`<div class="sp"><img src="${x}" alt=""></div>`).join('');
    }
    const img=Q('.pwrap img');
    if(img){ await loadImg(img,p.photo); if(img.offsetWidth) st.style.setProperty('--pw',img.offsetWidth+'px'); }
    const w=ft.scrollWidth; if(w>940) ft.style.fontSize=(230*940/w|0)+'px';
  }else{
    st.classList.toggle('nophoto',!p.photo);
    st.querySelectorAll('.tlogo img,.ghost').forEach(i=>i.src=TEAM.logo);
    set('.tname',TEAM.name); set('.sub',v.sub||'');
    set('.num',p.num); set('.first',p.first); set('.last',p.last);
    const img=Q('.aphoto');
    if(img) await loadImg(img,p.photo);
    st.style.setProperty('--pw',(p.photo&&img&&img.offsetWidth?img.offsetWidth:480)+'px');
  }
  st.querySelectorAll('[data-fit]').forEach(fit);
  if(head){ head.innerHTML=split(head.textContent); head.classList.add('open'); }
  const hl=Q('.hl');
  if(v.side==='away'&&head&&hl){
    const fs=parseFloat(head.style.fontSize), chs=head.querySelectorAll('.ch'), last=chs[chs.length-1];
    hl.style.left=(head.offsetLeft+chs[0].offsetLeft-8)+'px'; hl.style.width=(last.offsetLeft+last.offsetWidth-chs[0].offsetLeft+16)+'px';
    hl.style.top=(head.offsetTop+fs*.62)+'px'; hl.style.height=(fs*.42)+'px';
  }
}
function els(st){
  const g=c=>st.querySelector(c);
  return {st,zoom:g('.zoom'),beat:g('.beat'),cam:g('.cam'),glow:g('.glow'),panel:g('.panel'),band:g('.band'),head:g('.head'),bsub:g('.bsub'),pwrap:g('.pwrap'),
    namebox:g('.namebox'),num:g('.num'),flood:g('.flood'),flood2:g('.flood2'),ftext:g('.ftext'),confetti:g('.confetti'),
    stripes:[...st.querySelectorAll('.stripes div')],letters:[...st.querySelectorAll('.head .ch')],fletters:[...st.querySelectorAll('.ftext .ch')],
    sps:[...st.querySelectorAll('.sp')],
    apanel:g('.apanel'),awrap:g('.awrap'),tlogo:g('.tlogo'),tname:g('.tname'),hl:g('.hl'),rule:g('.rule'),sub:g('.sub'),
    numrow:g('.numrow'),first:g('.away .first'),last:g('.away .last'),pp:g('.pp'),paper:g('.paper'),
    fx:g('.fx'),fxb:g('.fxb'),hfirst:g('.namebox .first'),hlast:g('.namebox .last')};
}
// Ein Clip, der ein Element nicht nennt, hat es auch nicht; Bausteine dürfen es trotzdem ansprechen.
function A(el,kf,d,t,o={}){return el?el.animate(kf,{duration:d*SPEED,delay:t*SPEED,easing:o.e||EO,fill:o.fill||'both'}):null;}
const fade=(el,t,d=1100,e='ease')=>A(el,[{opacity:0},{opacity:1}],d,t,{e});
function rot([x,y],[ox,oy],deg){const a=deg*Math.PI/180,c=Math.cos(a),s=Math.sin(a),dx=x-ox,dy=y-oy;return [ox+dx*c-dy*s,oy+dx*s+dy*c];}
function bandGeo(E){
  const b=E.band,L=b.offsetLeft,T=b.offsetTop,W=b.offsetWidth,H=b.offsetHeight,O=[L,T+H/2];
  const poly=[[L,T],[L+W,T],[L+W,T+H],[L,T+H]].map(pt=>rot(pt,O,-4));
  const h=E.head, c=rot([L+h.offsetLeft+h.offsetWidth/2,T+h.offsetTop+h.offsetHeight/2],O,-4);
  const r=parseFloat(getComputedStyle(h).fontSize)/parseFloat(getComputedStyle(E.ftext).fontSize);
  return {poly,dx:c[0]-512,dy:c[1]-288,r};
}
function kick(E,t,f=1){
  A(E.cam,[{transform:`scale(${1+.03*f})`},{transform:`scale(${1+.03*f}) translate(${-7*f}px,${4*f}px)`,offset:.15},
    {transform:`scale(${1+.024*f}) translate(${6*f}px,${-4*f}px)`,offset:.32},{transform:`scale(${1+.014*f}) translate(${-4*f}px,${2*f}px)`,offset:.5},
    {transform:`scale(${1+.006*f}) translate(${2*f}px,${-1*f}px)`,offset:.72},{transform:'none'}],440,t,{fill:'none',e:'linear'});
}
const numIn=(E,t,d=5200)=>A(E.num,[{opacity:0,transform:'scale(1.18)'},{opacity:.14,transform:'none'}],d,t,{e:'cubic-bezier(.2,.7,.2,1)'});
const fadeIn=(el,t,d=600)=>A(el,[{opacity:0},{opacity:1}],d,t,{e:'ease-out'});
const rise=(el,t,d=620,over=-16)=>A(el,[{transform:'translateY(105%)'},{transform:`translateY(${over}px)`,offset:.7},{transform:'none'}],d,t);
const punch=(el,t)=>A(el,[{opacity:0,transform:'scale(2.6)'},{opacity:1,transform:'scale(.92)',offset:.6},{opacity:1,transform:'none'}],460,t);
const B=x=>`${x} rotate(-4deg)`;
function rng(seed){return()=>{seed|=0;seed=seed+0x6D2B79F5|0;let t=Math.imul(seed^seed>>>15,1|seed);t=t+Math.imul(t^t>>>7,61|t)^t;return((t^t>>>14)>>>0)/4294967296;};}
function wave(E,o={}){
  const t0=o.t0||0, C=o.C||650, Cd=420, S=C+Cd;
  const g=bandGeo(E), W=1024, H=576;
  const start=`polygon(-80px 0px, -80px 0px, -140px ${H}px, -140px ${H}px)`;
  const full=`polygon(-80px 0px, ${W+80}px 0px, ${W+20}px ${H}px, -140px ${H}px)`;
  const end='polygon('+g.poly.map(([x,y])=>`${x.toFixed(1)}px ${y.toFixed(1)}px`).join(', ')+')';
  if(o.double){
    A(E.flood2,[{opacity:1,clipPath:start},{opacity:1,clipPath:full}],300,0,{e:'cubic-bezier(.7,0,.3,1)'});
    A(E.flood2,[{opacity:1},{opacity:0}],1,C-10,{fill:'forwards',e:'linear'});
    kick(E,200,.5);
  }
  A(E.flood,[{opacity:1,clipPath:start},{opacity:1,clipPath:full}],280,t0,{e:'cubic-bezier(.7,0,.3,1)'});
  A(E.flood,[{clipPath:full},{clipPath:end}],Cd,C,{e:'cubic-bezier(.7,0,.2,1)',fill:'forwards'});
  A(E.flood,[{opacity:1},{opacity:0}],140,S,{fill:'forwards',e:'linear'});
  if(o.stomp){
    E.fletters.forEach((l,i)=>{const t=t0+200+i*(o.step||75);
      A(l,[{opacity:0,transform:'translateY(-60px) scale(1.7)'},{opacity:1,transform:'translateY(4px) scale(.95)',offset:.7},{opacity:1,transform:'none'}],240,t,{e:'cubic-bezier(.4,.6,.3,1)'});
      if(i===E.fletters.length-1) kick(E,t+170,.9);});
  }else{
    A(E.ftext,[{opacity:0,transform:'rotate(-4deg) scale(1.5)'},{opacity:1,transform:'rotate(-4deg) scale(.96)',offset:.7},{opacity:1,transform:'rotate(-4deg) scale(1)'}],380,t0+120);
    kick(E,t0+250,.8);
  }
  A(E.ftext,[{transform:'rotate(-4deg) scale(1)'},{transform:`translate(${g.dx}px,${g.dy}px) rotate(-4deg) scale(${g.r})`}],Cd,C,{e:'cubic-bezier(.7,0,.2,1)',fill:'forwards'});
  const skip=o.skip||{};
  if(!skip.banner) A(E.band,[{opacity:0},{opacity:1}],120,S,{e:'linear'});
  if(!skip.photo) A(E.panel,[{clipPath:'inset(100% 0 0 0)'},{clipPath:'inset(0% 0 0 0)'}],520,S-170);
  fadeIn(E.glow,S-170,800);
  if(!skip.number) numIn(E,S-120);
  if(!skip.photo) rise(E.pwrap,S-20,640,-18);
  if(!skip.name) A(E.namebox,[{transform:'translateX(-125%)'},{transform:'translateX(10px)',offset:.75},{transform:'none'}],560,S+320);
  if(!skip.sponsors) E.sps.forEach((x,i)=>A(x,[{opacity:0,transform:'translateX(90px)'},{opacity:1,transform:'translateX(-6px)',offset:.75},{opacity:1,transform:'none'}],520,S+480+i*110));
  return S;
}
function jubel(E,t){
  const U='cubic-bezier(.2,.8,.3,1)', D='cubic-bezier(.6,0,.8,.4)';
  A(E.pwrap,[{transform:'none',easing:U},{transform:'scale(1.07) rotate(-1.2deg)',offset:.22,easing:D},{transform:'none',offset:.45,easing:U},
    {transform:'scale(1.04) rotate(.8deg)',offset:.66,easing:D},{transform:'none'}],820,t,{fill:'none',e:'linear'});
  A(E.band,[{transform:B('translateY(0)'),easing:U},{transform:B('translateY(-12px)'),offset:.22,easing:D},{transform:B('translateY(0)'),offset:.45,easing:U},
    {transform:B('translateY(-7px)'),offset:.66,easing:D},{transform:B('translateY(0)')}],820,t+60,{fill:'none',e:'linear'});
  E.letters.forEach((l,i)=>A(l,[{transform:'none',easing:U},{transform:'translateY(-22px) rotate(-4deg)',offset:.45,easing:D},{transform:'none'}],440,t+120+i*45,{fill:'none',e:'linear'}));
  A(E.num,[{transform:'none',easing:U},{transform:'scale(1.03) rotate(-1deg)',offset:.4,easing:D},{transform:'none'}],420,t+420,{fill:'none',e:'linear'});
}
function stripes(E,t,times=1,every=1500){
  for(let r=0;r<times;r++)
    E.stripes.forEach((s,i)=>A(s,[{opacity:1,transform:B('translateX(-1320px)')},{opacity:1,transform:B('translateX(1320px)')}],760,t+r*every+i*90,{fill:'none',e:'cubic-bezier(.6,.05,.35,1)'}));
}
// Mehrere Schübe hängen sich aneinander, statt sich zu überschreiben: ein Clip darf
// <confetti> mehrmals nennen, und jeder Schub bekommt seine eigenen Schnipsel.
function confetti(E,t,cols,seed=17){
  const R=rng(seed), from=E.confetti.children.length; let h='';
  for(let i=0;i<110;i++) h+=`<i style="left:0;top:0;width:${16+R()*14|0}px;height:${8+R()*7|0}px;background:${cols[i%cols.length]}"></i>`;
  E.confetti.insertAdjacentHTML('beforeend',h);
  [...E.confetti.children].slice(from).forEach((c,i)=>{
    const x0=R()*1080-30, y0=-20-R()*160, sway=(R()-.5)*120, r0=R()*360, rs=(R()<.5?-1:1)*(300+R()*500);
    const d=1700+R()*1000, kf=[];
    for(let k=0;k<=6;k++){const f=k/6;
      kf.push({offset:f,transform:`translate(${(x0+Math.sin(f*Math.PI*2+i)*sway).toFixed(1)}px,${(y0+(640-y0)*f).toFixed(1)}px) rotate(${(r0+rs*f).toFixed(0)}deg) scaleX(${k%2?-.4:1})`});}
    A(c,kf,d,t+R()*450,{e:'cubic-bezier(.3,.25,.7,1)'});
  });
}
// Die langsame Annäherung, die einem Clip Dauer gibt. Sie setzt sich auf das volle
// Bild statt sich hineinzuschieben, denn das Endbild bleibt sekundenlang stehen und
// darf nichts anschneiden. Sie läuft auf .zoom und nicht auf .cam, damit die kurzen
// Rucke von kick() sie nicht überschreiben.
function push(E,t,d,from=1.035){
  A(E.zoom,[{transform:`scale(${from})`},{transform:'scale(1)'}],d,t,{e:'cubic-bezier(.22,.7,.3,1)'});
}
// Der Herzschlag von unten: zwei Schläge pro Takt, wie der Lärm in der Halle.
function pulse(E,t,times=3,every=1200){
  for(let i=0;i<times;i++)
    A(E.beat,[{opacity:0},{opacity:.7,offset:.1},{opacity:.16,offset:.26},{opacity:.5,offset:.4},{opacity:0}],every,t+i*every,{fill:'none',e:'ease-out'});
}
function calmHome(E,o={}){
  const skip=o.skip||{};
  if(!skip.photo) A(E.panel,[{clipPath:'inset(100% 0 0 0)'},{clipPath:'inset(0% 0 0 0)'}],1000,0,{e:CALM});
  fadeIn(E.glow,300,1600);
  if(!skip.number) numIn(E,200,4200);
  if(!skip.photo) A(E.pwrap,[{opacity:0,transform:'scale(.97)'},{opacity:1,transform:'none'}],1500,300,{e:CALM});
  let T;
  if(o.mode==='stall'){
    if(!skip.banner) A(E.band,[{transform:'translateY(4px) rotate(-4deg) translateX(-110%)',background:'#D7262F',easing:EO},
      {transform:'translateY(4px) rotate(-4deg)',background:'#D7262F',offset:.28,easing:'linear'},
      {transform:'translateY(4px) rotate(-4deg)',background:'#D7262F',offset:.42,easing:CALM},
      {transform:'none',background:'#7A0B0F'}],1700,150,{e:'linear'});
    T=900;
  }else{
    if(!skip.banner) A(E.band,[{clipPath:'inset(0 100% 0 0)'},{clipPath:'inset(0 0% 0 0)'}],1000,200,{e:CALM});
    if(o.type){ E.letters.forEach((l,i)=>A(l,[{opacity:0},{opacity:1}],160,500+i*110,{e:'linear'})); T=500+E.letters.length*110; }
    else T=900;
  }
  if(!skip.banner) fade(E.bsub,T+150,900);
  if(!skip.name) A(E.namebox,[{opacity:0,transform:'translateX(-24px)'},{opacity:1,transform:'none'}],1200,T+450,{e:CALM});
  if(!skip.sponsors) E.sps.forEach((x,i)=>fade(x,T+700+i*200,1200));
}
function tafel(E,o=110){
  const step=typeof o==='number'?o:(o.step||110), skip=(typeof o==='object'&&o.skip)||{};
  if(!skip.photo){fade(E.apanel,0,1000,'ease-out');fade(E.awrap,200,1400,'ease-out');}
  if(!skip.club){fade(E.tlogo,0,800);fade(E.tname,100,800);}
  E.letters.forEach((l,i)=>A(l,[{opacity:0},{opacity:1}],160,400+i*step,{e:'linear'}));
  const T=400+E.letters.length*step+150;
  if(!skip.sub){A(E.rule,[{transform:'scaleX(0)'},{transform:'none'}],700,T,{e:CALM});fade(E.sub,T+200,900);}
  if(!skip.number) fade(E.numrow,T+250,900);
  if(!skip.name){fade(E.first,T+400,900);fade(E.last,T+500,1000);}
  return T;
}
function plain(E){
  fade(E.apanel,0);fade(E.tlogo,0);fade(E.tname,0);fade(E.head,150);fade(E.awrap,200);
  fade(E.rule,300);fade(E.sub,300);fade(E.numrow,350);fade(E.first,400);fade(E.last,400);
}
function paper(E,t){
  const R=rng(5), cols=['#E6DAB0','#ffffff','#D6C48C','#E6DAB0','#ffffff'];
  let h=''; for(let i=0;i<34;i++) h+=`<i style="width:${12+R()*8|0}px;height:${7+R()*5|0}px;background:${cols[i%cols.length]}"></i>`;
  E.paper.innerHTML=h;
  [...E.paper.children].forEach((c,i)=>{
    const x0=R()*1040-10, y0=-20-R()*120, sway=(R()-.5)*70, r0=R()*360, rs=(R()<.5?-1:1)*(90+R()*160), d=3800+R()*1600, kf=[];
    for(let k=0;k<=8;k++){const f=k/8;
      kf.push({offset:f,opacity:f>.82?(1-f)/.18:1,transform:`translate(${(x0+Math.sin(f*Math.PI*1.5+i)*sway).toFixed(1)}px,${(y0+(560-y0)*f).toFixed(1)}px) rotate(${(r0+rs*f).toFixed(0)}deg) scaleX(${k%2?-.5:1})`});}
    A(c,kf,d,t+R()*1400,{e:'linear'});
  });
}
function div(parent,css,html,cls){
  const d=document.createElement('div'); if(cls) d.className=cls;
  if(typeof css==='string') d.style.cssText=css; else Object.assign(d.style,css||{});
  if(html!=null) d.innerHTML=html; parent.appendChild(d); return d;
}
function svgEl(parent,w,h,inner,css){
  const d=div(parent,Object.assign({width:w+'px',height:h+'px'},css||{}));
  d.innerHTML=`<svg width="${w}" height="${h}" viewBox="0 0 ${w} ${h}" xmlns="http://www.w3.org/2000/svg">${inner}</svg>`;
  return d;
}
function txt(parent,t,css){
  return div(parent,Object.assign({fontFamily:'var(--font)',fontWeight:900,fontStyle:'italic',textTransform:'uppercase',whiteSpace:'nowrap',lineHeight:1,color:'#E8DEBB'},css||{}),t);
}
const wait=ms=>new Promise(r=>setTimeout(r,ms*SPEED));
const SECTIONS=[], VARS={}, V={};
function section(s){
  const old=SECTIONS.find(x=>x.id===s.id);
  s.vars.forEach(v=>{v.side=s.side;v.sec=s.id;VARS[v.k]=v;V[v.k]=v.fn;});
  if(old){ old.vars.push(...s.vars); } else SECTIONS.push(s);
}
const TABS=[
 {id:'strafe',name:'Strafe',secs:['strafe-heim','strafe-gast']},
 {id:'six',name:'Starting Six',secs:['six-heim','six-gast']},
 {id:'bp',name:'Best Player',secs:['bp-heim','bp-gast']},
];
function stop(st){
  st.getAnimations({subtree:true}).forEach(a=>a.cancel());
  st.querySelectorAll('.confetti,.paper,.fx,.fxb').forEach(x=>x.innerHTML='');
}
// Der Jubel wiederholt sich als geplante Bewegung und nicht als Timer, weil der
// Agent die Zeit anhält und jedes Einzelbild einzeln vorspult: ein Timer liefe
// beim Rendern nie, und der Clip stünde nach dem ersten Wackler still.
function play(st,k,freezeAt){
  stop(st);
  const E=els(st), res=V[k](E)||{};
  if(res.j!=null){
    const times=res.rep?Math.max(1,res.times||3):1, every=res.every||JUBEL_EVERY;
    for(let i=0;i<times;i++) jubel(E,res.j+i*every);
  }
  if(freezeAt!=null) st.getAnimations({subtree:true}).forEach(a=>{a.currentTime=freezeAt;a.pause();});
}
section({id:'strafe-heim',side:'home',title:'Strafe Red Ants',mood:'nicht gut',mc:'bad',
 txt:'Heim-Layout mit Sponsoren, Banderole in Bordeaux mit «2 Minuten», weniger roter Schimmer. Kein Jubel, kein Konfetti.',
 vars:[
  {k:'p1',tag:'bisher',name:'P1 · Bordeaux-Tafel',cls:'pen flat',head:'Strafe',sub:'2 Minuten',txt:'Gerade Banderole schiebt sich ruhig herein, «Strafe» Buchstabe für Buchstabe.',fn(E){ calmHome(E,{type:true}); }},
  {k:'p2',tag:'bisher',name:'P2 · Ausgebremst',cls:'pen flat',head:'Strafe',sub:'2 Minuten',txt:'Kommt rot und schräg wie beim Tor, wird dann gerade und dunkel.',fn(E){ calmHome(E,{mode:'stall'}); }},
  {k:'p3',tag:'bisher',name:'P3 · Schräg, aber leise',cls:'pen',head:'Strafe',sub:'2 Minuten',txt:'Schräg wie das Original, aber Bordeaux und ruhig.',fn(E){ calmHome(E,{}); }},
 ]});
section({id:'strafe-gast',side:'away',title:'Strafe Gegner',mood:'neutral bis gut',mc:'',
 txt:'Gast-Layout in Grau, «Strafe» mit «2 Minuten». Gut für uns: Hier darf unser Rot (Powerplay) kurz auftauchen.',
 vars:[
  {k:'pg1',tag:'bisher',name:'PG1 · Tafel',cls:'',head:'Strafe',sub:'2 Minuten',txt:'Rein informativ, Buchstabe für Buchstabe.',fn(E){ tafel(E); }},
  {k:'pg2',tag:'bisher',name:'PG2 · Tafel + Powerplay',cls:'ppon',head:'Strafe',sub:'2 Minuten',txt:'Danach rote Banderole «Powerplay Red Ants» oben rechts.',fn(E){ const T=tafel(E);
   A(E.pp,[{transform:'translateX(115%) rotate(-4deg)'},{transform:'translateX(-10px) rotate(-4deg)',offset:.75},{transform:'rotate(-4deg)'}],560,T+900);
   A(E.cam,[{transform:'none'},{transform:'translate(-4px,2px)',offset:.2},{transform:'translate(3px,-2px)',offset:.45},{transform:'none'}],360,T+1300,{fill:'none',e:'linear'}); }},
 ]});
const STR={top:'#D3595A',mid:'#A02E2F',seam:'#881F1E',base:'#5A0709',beige:'#E3D8B2',stroke:'#2A0203',field:'#5A0709',bord:'#5A0709',red:'#D3595A',sand:'#E3D8B2',cream:'#E3D8B2',paper:'#ECEAE5',ink:'#1d1818',g1:'#55524E',g2:'#7A7671',g3:'#3A3835',lt:'#DAD8D4'};
(function(){ if(document.getElementById('str-css')) return; const s=document.createElement('style'); s.id='str-css'; s.textContent=`
.stage .str-c{display:flex;align-items:center;justify-content:center}
.stage .str-c > *{position:relative}
.stage .str-flap{border-radius:12px;overflow:hidden}
.stage .str-flap::after{content:"";position:absolute;left:0;right:0;top:50%;height:4px;margin-top:-2px;background:var(--str-split,#ECEAE5)}
.stage .str-flap > div{inset:0;display:flex;align-items:center;justify-content:center;font-family:var(--font);font-weight:800;line-height:1;color:#fff}
`; document.head.appendChild(s); })();
function str_shift(E,ms,f){
  const pre=new Set(E.st.getAnimations({subtree:true})); const r=f();
  E.st.getAnimations({subtree:true}).forEach(a=>{ if(!pre.has(a)){ const t=a.effect.getTiming(); a.effect.updateTiming({delay:t.delay+ms*SPEED}); } });
  return r;
}
const str_home=(E,ms,o={})=>str_shift(E,ms,()=>calmHome(E,o));
const str_gast=(E,ms,step)=>str_shift(E,ms,()=>tafel(E,step))+ms;
function str_on(el,t0,t1){ el.style.opacity=0; A(el,[{opacity:1},{opacity:1}],t1-t0,t0,{fill:'none',e:'linear'}); }
function str_pp(E,T){
  A(E.pp,[{transform:'translateX(115%) rotate(-4deg)'},{transform:'translateX(-10px) rotate(-4deg)',offset:.75},{transform:'rotate(-4deg)'}],560,T);
  A(E.cam,[{transform:'none'},{transform:'translate(-4px,2px)',offset:.2},{transform:'translate(3px,-2px)',offset:.45},{transform:'none'}],360,T+400,{fill:'none',e:'linear'});
}
const str_full=(parent,css)=>div(parent,Object.assign({inset:'0'},css||{}),null,'str-c');
const str_out=(E,t,d=380)=>A(E.fx,[{opacity:1},{opacity:0}],d,t,{fill:'forwards',e:'linear'});
function str_ref(parent,o){
  const W=300,H=430,s=o.s||1,c=o.c,acc=o.acc||'#E6DAB0';
  const d=div(parent,{left:o.x+'px',top:o.y+'px',width:W*s+'px',height:H*s+'px'});
  d.innerHTML=`<svg width="${W*s}" height="${H*s}" viewBox="-50 -60 ${W} ${H}" xmlns="http://www.w3.org/2000/svg">
   <g fill="${c}">
    <path d="M136 38 C160 28 180 46 176 72 C174 90 166 104 158 114 C160 94 156 78 142 66 Z"/>
    <circle cx="143" cy="44" r="7" fill="${acc}"/>
    <circle cx="116" cy="62" r="29"/>
    <path d="M84 108 Q117 96 150 108 L156 176 Q156 214 150 216 L88 216 Q80 214 80 176 Z"/>
    <path d="M104 101 L117 122 L130 101" fill="none" stroke="${o.bg||'#ECEAE5'}" stroke-width="5" stroke-linejoin="round"/>
    <rect x="84" y="206" width="68" height="46" rx="10"/>
    <rect x="90" y="236" width="25" height="126" rx="12"/>
    <rect x="121" y="236" width="25" height="126" rx="12"/>
    <path d="M148 116 L176 156 L156 100" fill="none" stroke="${c}" stroke-width="20" stroke-linecap="round" stroke-linejoin="round"/>
    <circle cx="155" cy="96" r="12"/>
    <rect x="128" y="80" width="24" height="10" rx="4" fill="${acc}"/>
    <g class="str-arm" style="transform-origin:78px 116px"><g transform="translate(-10 0)">
      <rect x="77" y="22" width="22" height="100" rx="11"/>
      <circle cx="88" cy="20" r="14"/>
      <g transform="rotate(-8 83 16)"><rect class="str-f" x="77.5" y="-38" width="11" height="58" rx="5.5" style="transform-origin:83px 14px"/></g>
      <g transform="rotate(8 94 16)"><rect class="str-f" x="88.5" y="-36" width="11" height="56" rx="5.5" style="transform-origin:94px 14px"/></g></g>
    </g>
   </g>
   <g fill="none" stroke="${o.arc||c}" stroke-width="8" stroke-linecap="round">
    <path class="str-arc" d="M196 56 A80 80 0 0 1 196 116"/>
    <path class="str-arc" d="M219 46 A105 105 0 0 1 219 126"/>
    <path class="str-arc" d="M242 37 A130 130 0 0 1 242 135"/>
   </g></svg>`;
  const R={el:d,arm:d.querySelector('.str-arm'),fing:[...d.querySelectorAll('.str-f')],arcs:[...d.querySelectorAll('.str-arc')]};
  R.arcs.forEach(a=>a.style.opacity=0);
  return R;
}
function str_refGo(R,t,o={}){
  const ad=o.armDur||620;
  A(R.arm,[{transform:'rotate(-172deg)'},{transform:'rotate(6deg)',offset:.78},{transform:'rotate(0deg)'}],ad,t,{e:'cubic-bezier(.5,0,.3,1)'});
  R.fing.forEach((f,i)=>A(f,[{transform:'scaleY(0)'},{transform:'scaleY(1.12)',offset:.7},{transform:'scaleY(1)'}],260,t+ad-60+i*110));
  if(o.whistle!==false) for(let n=0;n<(o.pulses||2);n++) R.arcs.forEach((a,i)=>A(a,[{opacity:0},{opacity:1,offset:.25},{opacity:0}],520,(o.wt??Math.max(0,t-420))+n*560+i*90,{fill:'none',e:'linear'}));
}
function str_hand(parent,o){
  const s=o.s||1; return svgEl(parent,260*s,420*s,`<g transform="scale(${s})" fill="${o.c}">
   <rect x="58" y="10" width="52" height="250" rx="26" transform="rotate(-9 84 250)"/>
   <rect x="128" y="22" width="52" height="240" rx="26" transform="rotate(8 154 250)"/>
   <rect x="40" y="200" width="190" height="170" rx="58"/>
   <rect x="30" y="250" width="150" height="56" rx="28" stroke="${o.line}" stroke-width="6"/>
   <path d="M120 222 h70 M120 340 h70" stroke="${o.line}" stroke-width="6" stroke-linecap="round"/></g>`,{left:o.x+'px',top:o.y+'px'});
}
function str_watch(parent,o){
  const s=o.s||1,c=o.c; const d=svgEl(parent,260*s,300*s,`<g transform="scale(${s})">
   <rect x="110" y="0" width="40" height="34" rx="8" fill="${c}"/><rect x="96" y="22" width="68" height="18" rx="9" fill="${c}"/>
   <rect x="196" y="44" width="30" height="16" rx="8" fill="${c}" transform="rotate(40 211 52)"/>
   <circle cx="130" cy="160" r="116" fill="${o.face||'#fff'}" stroke="${c}" stroke-width="20"/>
   <path class="str-wedge" d="M130 160 L130 62 A98 98 0 0 1 ${(130+98*Math.sin(Math.PI/5)).toFixed(1)} ${(160-98*Math.cos(Math.PI/5)).toFixed(1)} Z" fill="${o.acc}" opacity="0"/>
   ${Array.from({length:12},(_,i)=>`<rect x="126" y="54" width="8" height="${i%3?14:24}" rx="4" fill="${c}" transform="rotate(${i*30} 130 160)"/>`).join('')}
   <g class="str-hand" style="transform-origin:130px 160px"><rect x="125" y="74" width="10" height="96" rx="5" fill="${c}"/></g>
   <circle cx="130" cy="160" r="12" fill="${c}"/></g>`,{left:o.x+'px',top:o.y+'px'});
  return {el:d,hand:d.querySelector('.str-hand'),wedge:d.querySelector('.str-wedge')};
}
function str_glass(parent,o){
  const s=o.s||1,c=o.c,sd=o.sand; const d=svgEl(parent,200*s,300*s,`<g transform="scale(${s})">
   <path d="M40 30 H160 C160 100 112 128 104 150 C112 172 160 200 160 270 H40 C40 200 88 172 96 150 C88 128 40 100 40 30 Z" fill="${o.glass||'#fff'}" stroke="${c}" stroke-width="10" stroke-linejoin="round"/>
   <path class="str-top" d="M56 46 H144 C140 96 108 120 100 142 C92 120 60 96 56 46 Z" fill="${sd}" style="transform-origin:100px 142px"/>
   <rect class="str-stream" x="97" y="142" width="6" height="110" fill="${sd}" opacity="0"/>
   <path class="str-bot" d="M100 196 C120 214 140 236 146 256 H54 C60 236 80 214 100 196 Z" fill="${sd}" style="transform-origin:100px 256px"/>
   <rect x="20" y="10" width="160" height="24" rx="10" fill="${c}"/><rect x="20" y="266" width="160" height="24" rx="10" fill="${c}"/></g>`,{left:o.x+'px',top:o.y+'px'});
  return {el:d,top:d.querySelector('.str-top'),bot:d.querySelector('.str-bot'),stream:d.querySelector('.str-stream')};
}
function str_glassGo(G,t){
  A(G.el,[{opacity:0,transform:'rotate(180deg) scale(.8)'},{opacity:1,transform:'rotate(180deg) scale(1)',offset:.3},{opacity:1,transform:'rotate(0deg)'}],900,t,{e:'cubic-bezier(.6,0,.3,1)'});
  A(G.top,[{transform:'scaleY(1)'},{transform:'scaleY(.15)'}],1300,t+850,{e:'linear'});
  A(G.bot,[{transform:'scaleY(0)'},{transform:'scaleY(1)'}],1300,t+850,{e:'linear'});
  A(G.stream,[{opacity:0},{opacity:1,offset:.05},{opacity:1,offset:.9},{opacity:0}],1300,t+850,{e:'linear'});
}
function str_flap(parent,o){
  const box=div(parent,{left:'0',right:'0',top:o.y+'px',height:'200px',display:'flex',justifyContent:'center',gap:'14px'});
  o.seq.forEach((vals,i)=>{
    if(vals===':'){ div(box,{position:'relative',width:'50px',height:'200px',display:'flex',alignItems:'center',justifyContent:'center',font:`800 130px/1 var(--font)`,color:o.bg},':'); return; }
    const c=div(box,{position:'relative',width:'136px',height:'200px',background:o.bg,'--str-split':o.split},null,'str-flap');
    c.style.setProperty('--str-split',o.split);
    vals.forEach((v,j)=>{ const f=div(c,{fontSize:'150px'},v); const t0=o.t+i*120+j*170, last=j===vals.length-1;
      f.style.opacity=0;
      A(f,last?[{opacity:1,transform:'scaleY(.2)'},{opacity:1,transform:'scaleY(1)'}]:[{opacity:1,transform:'scaleY(.2)'},{opacity:1,transform:'scaleY(1)',offset:.7},{opacity:1,transform:'scaleY(1)'}],last?120:170,t0,{fill:last?'forwards':'none',e:'ease-out'}); });
  });
  return box;
}
function str_count(parent,vals,t0,step,css){
  const wrap=str_full(parent); const els=vals.map(v=>txt(wrap,v,Object.assign({position:'absolute',left:'0',right:'0',textAlign:'center',top:'150px'},css)));
  els.forEach((e,i)=>str_on(e,t0+i*step,i===els.length-1?t0+i*step+step*3:t0+(i+1)*step));
  return wrap;
}
section({id:'strafe-heim',side:'home',title:'Strafe Red Ants',mood:'nicht gut',mc:'bad',txt:'',vars:[
 {k:'p4',tag:'neu',name:'P4 · Schiedsrichterin pfeift',cls:'pen flat',head:'Strafe',sub:'2 Minuten',
  txt:'Zuerst erscheint die Schiedsrichterin als Piktogramm in Bordeaux: Pfiff (flache Schallbögen), rechter Arm geht hoch, zwei Finger. Daneben «2 Minuten». Dann baut sich die Grafik ruhig auf.',
  fn(E){ const R=str_ref(E.fx,{x:230,y:40,s:1.08,c:STR.bord,arc:STR.red});
   A(R.el,[{opacity:0,transform:'translateY(24px)'},{opacity:1,transform:'none'}],420,0,{e:CALM});
   str_refGo(R,550,{wt:150});
   const t=txt(E.fx,'2 Minuten',{left:'600px',top:'210px',fontSize:'72px',color:STR.bord,padding:'0 .1em'});
   A(t,[{opacity:0,transform:'translateX(-30px)'},{opacity:1,transform:'none'}],420,1250,{e:CALM});
   str_out(E,2300); str_home(E,2400,{type:true}); }},
 {k:'p5',tag:'neu',name:'P5 · Schiedsrichterin im Hintergrund',cls:'pen flat',head:'Strafe',sub:'2 Minuten',
  txt:'Die Grafik baut sich normal auf, dahinter steht die Schiedsrichterin gross und blass (wie das Gesicht beim Tor) und hebt langsam den Arm mit zwei Fingern. Danach verschwindet sie wieder.',
  fn(E){ const R=str_ref(E.fxb,{x:560,y:-10,s:1.32,c:STR.bord,whistle:false});
   A(R.el,[{opacity:0},{opacity:.2,offset:.15},{opacity:.2,offset:.75},{opacity:0}],5200,0,{e:'linear'});
   str_refGo(R,700,{armDur:1100,whistle:false});
   calmHome(E,{type:true}); }},
 {k:'p6',tag:'mutig',name:'P6 · Zwei Finger',cls:'pen flat',head:'Strafe',sub:'2 Minuten',
  txt:'Eine riesige Hand mit zwei gestreckten Fingern schiebt sich von unten ins Bild, wie die Geste der Schiedsrichterin in Grossaufnahme. Daneben ein grosses «2 Min.». Dann taucht sie wieder ab.',
  fn(E){ const h=str_hand(E.fx,{x:170,y:60,s:1.15,c:STR.bord,line:STR.paper});
   A(h,[{transform:'translateY(560px)'},{transform:'translateY(-14px)',offset:.75},{transform:'none'}],620,0);
   A(h,[{transform:'none'},{transform:'translateY(620px)'}],420,1750,{e:'cubic-bezier(.6,0,.9,.4)',fill:'forwards'});
   const t=txt(E.fx,'2<span style="font-size:.4em;position:static"> Min.</span>',{left:'520px',top:'120px',fontSize:'230px',color:STR.red,padding:'0 .1em'});
   A(t,[{opacity:0,transform:'scale(1.4)'},{opacity:1,transform:'none'}],320,420);
   A(t,[{opacity:1},{opacity:0}],300,1800,{fill:'forwards',e:'linear'});
   str_home(E,2050,{}); }},
 {k:'p7',tag:'neu',name:'P7 · Countdown 2:00',cls:'pen flat',head:'Strafe',sub:'2 Minuten',
  txt:'Ruhig und sachlich: Eine grosse «2:00» tickt ein paar Sekunden herunter (1:59, 1:58 …), dann zieht die Grafik auf. Wie eine Hallenuhr.',
  fn(E){ const w=str_count(E.fx,['2:00','1:59','1:58','1:57'],100,420,{fontSize:'220px',color:STR.bord,padding:'0 .1em'});
   A(w,[{transform:'none',opacity:1},{transform:'translateY(-40px) scale(.8)',opacity:0}],420,1750,{e:CALM,fill:'forwards'});
   str_home(E,1900,{type:true}); }},
 {k:'p8',tag:'neu',name:'P8 · Fallblatt',cls:'pen flat',head:'Strafe',sub:'2 Minuten',
  txt:'Wie die alte Anzeigetafel am Bahnhof: Die Ziffern rattern durch und rasten bei «2:00» ein. Danach kippen die Täfelchen weg und die Grafik erscheint.',
  fn(E){ const b=str_flap(E.fx,{y:180,t:100,bg:STR.ink,split:STR.paper,seq:[['7','4','1','2'],':',['8','3','5','0'],['6','9','2','0']]});
   [...b.children].forEach((c,i)=>A(c,[{transform:'none',opacity:1},{transform:`translateY(500px) rotate(${(i-1.5)*8}deg)`,opacity:0}],520,1800+i*70,{e:'cubic-bezier(.6,0,.9,.5)',fill:'forwards'}));
   str_home(E,2100,{}); }},
 {k:'p9',tag:'neu',name:'P9 · Stoppuhr',cls:'pen flat',head:'Strafe',sub:'2 Minuten',
  txt:'Eine flache Stoppuhr erscheint, der Zeiger dreht eine Runde, dann wird ein Segment rot markiert. Die Uhr rollt nach links weg und die Grafik baut sich auf.',
  fn(E){ const W=str_watch(E.fx,{x:368,y:120,s:1.1,c:STR.bord,acc:STR.red,face:'#fff'});
   A(W.el,[{opacity:0,transform:'scale(.7)'},{opacity:1,transform:'none'}],380,0);
   A(W.hand,[{transform:'rotate(0deg)'},{transform:'rotate(396deg)'}],1000,350,{e:'cubic-bezier(.4,0,.2,1)'});
   A(W.wedge,[{opacity:0},{opacity:1}],200,1300,{e:'linear'});
   A(W.el,[{transform:'none'},{transform:'translateX(-760px) rotate(-220deg)'}],600,2000,{e:'cubic-bezier(.6,0,.9,.6)',fill:'forwards'});
   str_home(E,2250,{}); }},
 {k:'p10',tag:'neu',name:'P10 · Uhr im Hintergrund',cls:'pen flat',head:'Strafe',sub:'2 Minuten',
  txt:'Kein Intro: Während die Grafik aufbaut, füllt sich hinter Spielerin und Sponsoren blass ein grosser Uhren-Kreis in Bordeaux, wie eine ablaufende Zeit, und verblasst wieder.',
  fn(E){ const d=svgEl(E.fxb,520,520,`<circle cx="260" cy="260" r="230" fill="none" stroke="${STR.bord}" stroke-width="40" stroke-dasharray="1446" stroke-dashoffset="1446" class="str-ring" transform="rotate(-90 260 260)"/>
     ${Array.from({length:12},(_,i)=>`<rect x="255" y="12" width="10" height="${i%3?16:30}" rx="5" fill="${STR.bord}" transform="rotate(${i*30} 260 260)"/>`).join('')}`,{left:'500px',top:'30px'});
   A(d,[{opacity:0},{opacity:.22,offset:.1},{opacity:.22,offset:.7},{opacity:0}],5200,0,{e:'linear'});
   A(d.querySelector('.str-ring'),[{strokeDashoffset:1446},{strokeDashoffset:0}],3200,300,{e:'linear'});
   calmHome(E,{type:true}); }},
 {k:'p11',tag:'neu',name:'P11 · Sanduhr',cls:'pen flat',head:'Strafe',sub:'2 Minuten',
  txt:'Eine Sanduhr wird umgedreht, beiger Sand rieselt. Ruhiges Bild für «jetzt läuft die Zeit». Dann blendet sie aus und die Grafik erscheint.',
  fn(E){ const G=str_glass(E.fx,{x:397,y:110,s:1.15,c:STR.bord,sand:'#C9B46F',glass:'#fff'}); str_glassGo(G,0);
   str_out(E,2250,400); str_home(E,2350,{}); }},
 {k:'p12',tag:'mutig',name:'P12 · Boxplay-Mauer',cls:'pen flat',head:'Strafe',sub:'2 Minuten',
  txt:'Motivierend statt traurig: Eine Mauer aus bordeauxroten Steinen baut sich Reihe für Reihe auf, darauf «Boxplay – Mir haltä!». Dann fällt die Mauer weg und die Grafik erscheint.',
  fn(E){ const wall=div(E.fx,{left:'-40px',right:'-40px',top:'200px',height:'376px'}); const r=rng(4);
   for(let row=0;row<6;row++) for(let i=0;i<10;i++){ const b=div(wall,{left:(i*124-(row%2?62:0))+'px',top:(270-row*50)+'px',width:'118px',height:'44px',borderRadius:'4px',background:(row*3+i)%7===2?STR.red:STR.bord});
     A(b,[{transform:'translateY(-420px)',opacity:0},{transform:'translateY(6px)',opacity:1,offset:.8},{transform:'none',opacity:1}],320,row*170+r()*90); }
   const t=txt(wall,'Boxplay',{left:'0',right:'0',textAlign:'center',top:'30px',fontSize:'120px',color:'#E8DEBB',padding:'0 .1em'});
   const t2=txt(wall,'Mir haltä!',{left:'0',right:'0',textAlign:'center',top:'166px',fontSize:'48px',color:STR.sand,padding:'0 .1em'});
   A(t,[{opacity:0,transform:'scale(1.3)'},{opacity:1,transform:'none'}],300,1150); A(t2,[{opacity:0},{opacity:1}],300,1350,{e:'linear'});
   kick(E,1180,.5);
   A(wall,[{transform:'none'},{transform:'translateY(440px)'}],480,2350,{e:'cubic-bezier(.6,0,.9,.5)',fill:'forwards'});
   str_home(E,2500,{}); }},
 {k:'p13',tag:'neu',name:'P13 · Schutzschild',cls:'pen flat',head:'Strafe',sub:'2 Minuten',
  txt:'Ein bordeauxrotes Wappen-Schild stellt sich in die Mitte: «Boxplay · 4 gegen 5». Fokus auf die Verteidigung. Das Schild schrumpft weg, die Grafik erscheint.',
  fn(E){ const d=svgEl(E.fx,300,340,`<path d="M10 10 H290 V150 C290 250 210 300 150 330 C90 300 10 250 10 150 Z" fill="${STR.bord}"/>
     <path d="M30 30 H270 V150 C270 236 200 280 150 306 C100 280 30 236 30 150 Z" fill="none" stroke="${STR.sand}" stroke-width="6"/>`,{left:'362px',top:'100px'});
   txt(d,'Boxplay',{left:'0',right:'0',textAlign:'center',top:'96px',fontSize:'46px',padding:'0 .1em'});
   txt(d,'4 gegen 5',{left:'0',right:'0',textAlign:'center',top:'166px',fontSize:'34px',color:STR.sand,fontStyle:'normal',fontWeight:700,textTransform:'none'});
   A(d,[{opacity:0,transform:'scale(2.2)'},{opacity:1,transform:'scale(.95)',offset:.65},{opacity:1,transform:'none'}],460,100);
   kick(E,380,.6);
   A(d,[{transform:'none',opacity:1},{transform:'translate(-300px,-160px) scale(.2)',opacity:0}],520,1900,{e:'cubic-bezier(.6,0,.4,1)',fill:'forwards'});
   str_home(E,2050,{}); }},
 {k:'p14',tag:'neu',name:'P14 · Pfiff-Wellen',cls:'pen flat',head:'Strafe',sub:'2 Minuten',
  txt:'Sehr dezent und ohne Intro: Während die Banderole hereinkommt, laufen drei flache Schallbögen über das Bild, wie ein Pfiff, der durch die Halle geht.',
  fn(E){ const d=svgEl(E.fx,1024,576,[260,480,700].map((r,i)=>`<path class="str-w" d="M${(-30+r*Math.cos(-.9)).toFixed(1)} ${(110+r*Math.sin(-.9)).toFixed(1)} A${r} ${r} 0 0 1 ${(-30+r*Math.cos(.9)).toFixed(1)} ${(110+r*Math.sin(.9)).toFixed(1)}" fill="none" stroke="${STR.bord}" stroke-width="${14-i*3}" stroke-linecap="round" style="transform-origin:-30px 110px"/>`).join(''),{left:'0',top:'0'});
   [...d.querySelectorAll('.str-w')].forEach((w,i)=>A(w,[{opacity:0,transform:'scale(.6)'},{opacity:.55,transform:'scale(.85)',offset:.3},{opacity:0,transform:'scale(1.15)'}],900,150+i*160,{e:'ease-out'}));
   calmHome(E,{type:true}); }},
 {k:'p15',tag:'mutig',name:'P15 · Ampel auf Rot',cls:'pen flat',head:'Strafe',sub:'2 Minuten',
  txt:'Eine flache Ampel schaltet von Beige auf Rot, daneben «Stopp – 2 Minuten». Augenzwinkernd, aber klar. Dann gleitet sie weg.',
  fn(E){ const d=svgEl(E.fx,170,420,`<rect x="10" y="10" width="150" height="400" rx="40" fill="${STR.ink}"/>
     <circle cx="85" cy="90" r="46" fill="#4a4545"/><circle cx="85" cy="90" r="46" fill="${STR.red}" class="str-L1" opacity="0"/>
     <circle cx="85" cy="210" r="46" fill="#4a4545"/><circle cx="85" cy="210" r="46" fill="${STR.sand}" class="str-L2" opacity="0"/>
     <circle cx="85" cy="330" r="46" fill="#4a4545"/>`,{left:'300px',top:'60px'});
   A(d,[{transform:'translateY(-520px)'},{transform:'none'}],460,0);
   A(d.querySelector('.str-L2'),[{opacity:0},{opacity:1,offset:.1},{opacity:1,offset:.9},{opacity:0}],700,450,{e:'linear'});
   A(d.querySelector('.str-L1'),[{opacity:0},{opacity:1}],120,1150,{e:'linear'});
   const t=txt(E.fx,'Stopp',{left:'510px',top:'150px',fontSize:'110px',color:STR.red,padding:'0 .1em'}), t2=txt(E.fx,'2 Minuten',{left:'516px',top:'270px',fontSize:'56px',color:STR.bord,padding:'0 .1em'});
   A(t,[{opacity:0,transform:'translateX(-30px)'},{opacity:1,transform:'none'}],300,1200); A(t2,[{opacity:0},{opacity:1}],300,1400,{e:'linear'});
   A(E.fx,[{opacity:1,transform:'none'},{opacity:0,transform:'translateY(-30px)'}],400,2300,{fill:'forwards',e:CALM});
   str_home(E,2400,{}); }},
 {k:'p16',tag:'mutig',name:'P16 · Sirene',cls:'pen flat',head:'Strafe',sub:'2 Minuten',
  txt:'Ein flaches Rundumlicht dreht sich: Zwei breite, halbtransparente rote Lichtkegel streichen über das Bild, ohne Leuchten. Dann geht es aus und die Grafik erscheint.',
  fn(E){ const beams=svgEl(E.fx,1400,1400,`<g opacity=".18"><path d="M700 700 L1400 520 L1400 880 Z" fill="${STR.red}"/><path d="M700 700 L0 520 L0 880 Z" fill="${STR.red}"/></g>`,{left:'-188px',top:'-480px'});
   A(beams,[{transform:'rotate(0deg)'},{transform:'rotate(540deg)'}],1900,150,{e:'linear'});
   const lamp=svgEl(E.fx,180,170,`<path d="M30 120 A60 60 0 0 1 150 120 Z" fill="${STR.red}"/><rect x="62" y="70" width="14" height="40" rx="7" fill="#ffffff99"/><rect x="10" y="118" width="160" height="40" rx="10" fill="${STR.ink}"/>`,{left:'422px',top:'140px'});
   A(lamp,[{opacity:0,transform:'translateY(40px)'},{opacity:1,transform:'none'}],300,0);
   str_out(E,2100,350); str_home(E,2200,{}); }},
 {k:'p17',tag:'mutig',name:'P17 · Defense Mode',cls:'pen flat',head:'Strafe',sub:'2 Minuten',
  txt:'Arcade-Stil: Ein Schild aus Pixel-Quadraten baut sich auf, dazu blinkt «Defense Mode – 4 vs 5». Dann zerfallen die Pixel und die Grafik erscheint.',
  fn(E){ const P=['00111111100','01111111110','11122222111','11122222111','11122222111','11112221111','01111211110','00111111100','00011111000','00001110000','00000100000'];
   const box=div(E.fx,{left:'130px',top:'110px',width:'264px',height:'264px'}); const r=rng(9);
   P.forEach((row,y)=>[...row].forEach((v,x)=>{ if(v==='0') return; const p=div(box,{left:x*24+'px',top:y*24+'px',width:'22px',height:'22px',background:v==='2'?STR.sand:STR.bord});
     p.style.opacity=0; A(p,[{opacity:1},{opacity:1}],1900+r()*400-(y*45),y*45+r()*120,{fill:'none',e:'linear'}); }));
   const t=txt(E.fx,'Defense<br>Mode',{left:'450px',top:'130px',fontSize:'96px',fontStyle:'normal',fontWeight:800,letterSpacing:'.04em',color:STR.bord,lineHeight:'1.02'});
   const t2=txt(E.fx,'4 vs 5',{left:'454px',top:'340px',fontSize:'48px',fontStyle:'normal',fontWeight:800,letterSpacing:'.08em',color:STR.red});
   [t,t2].forEach((x,i)=>{ x.style.opacity=0; [[450,800],[950,1300],[1450,2200]].forEach(([a,b])=>A(x,[{opacity:1},{opacity:1}],b-a,a+i*100,{fill:'none',e:'linear'})); });
   str_home(E,2450,{}); }},
 {k:'p18',tag:'neu',name:'P18 · Schiedsrichterin + Uhr',cls:'pen flat',head:'Strafe',sub:'2 Minuten',
  txt:'Links die Schiedsrichterin mit zwei Fingern, rechts tickt «2:00» herunter. Kombination aus Geste und Zeit. Dann die Grafik.',
  fn(E){ const R=str_ref(E.fx,{x:110,y:70,s:.98,c:STR.bord,arc:STR.red});
   A(R.el,[{opacity:0},{opacity:1}],300,0,{e:'linear'}); str_refGo(R,350,{wt:0,pulses:1});
   str_count(E.fx,['2:00','1:59','1:58'],1000,420,{fontSize:'170px',color:STR.bord,left:'380px',right:'0',top:'170px',padding:'0 .1em'});
   str_out(E,2450,350); str_home(E,2550,{type:true}); }},
 {k:'p19',tag:'neu',name:'P19 · Schiedsrichterin übergibt',cls:'pen',head:'Strafe',sub:'2 Minuten',
  txt:'Die Schiedsrichterin steht kurz gross in der Mitte und zeigt «2». Dann schiebt die bordeauxrote Banderole sie aus dem Bild, schräg wie beim Original.',
  fn(E){ const R=str_ref(E.fx,{x:360,y:40,s:1.08,c:STR.bord,arc:STR.red});
   A(R.el,[{opacity:0,transform:'scale(.9)'},{opacity:1,transform:'none'}],300,0); str_refGo(R,380,{wt:60});
   A(R.el,[{transform:'none'},{transform:'translateX(900px)'}],520,1600,{e:'cubic-bezier(.6,0,.4,1)',fill:'forwards'});
   str_home(E,1450,{}); }},
]});
section({id:'strafe-gast',side:'away',title:'Strafe Gegner',mood:'neutral bis gut',mc:'',txt:'',vars:[
 {k:'pg3',tag:'neu',name:'PG3 · Schiedsrichterin pfeift',cls:'',head:'Strafe',sub:'2 Minuten',
  txt:'Die Schiedsrichterin als graues Piktogramm: Pfiff, Arm hoch, zwei Finger, «2 Minuten» in dünner Schrift. Dann die ruhige Tafel.',
  fn(E){ const R=str_ref(E.fx,{x:230,y:40,s:1.08,c:STR.g1,acc:'#fff'});
   A(R.el,[{opacity:0},{opacity:1}],500,0,{e:'linear'}); str_refGo(R,600,{wt:200});
   const t=txt(E.fx,'2 Minuten',{left:'600px',top:'210px',fontSize:'72px',fontStyle:'normal',fontWeight:300,textTransform:'none',color:STR.g1});
   A(t,[{opacity:0},{opacity:1}],500,1300,{e:'linear'});
   str_out(E,2350,450); str_gast(E,2450); }},
 {k:'pg4',tag:'neu',name:'PG4 · Schiedsrichterin + Powerplay',cls:'ppon',head:'Strafe',sub:'2 Minuten',
  txt:'Wie PG3, am Schluss schiebt sich unser rotes «Powerplay Red Ants» herein. Die Geste der Schiedsrichterin wird zur guten Nachricht für uns.',
  fn(E){ const R=str_ref(E.fx,{x:362,y:40,s:1.08,c:STR.g1});
   A(R.el,[{opacity:0},{opacity:1}],500,0,{e:'linear'}); str_refGo(R,600,{wt:200});
   str_out(E,1900,450); const T=str_gast(E,2000); str_pp(E,T+700); }},
 {k:'pg5',tag:'mutig',name:'PG5 · Gitterstäbe',cls:'',head:'Strafe',sub:'2 Minuten',
  txt:'Augenzwinkern: Über der Schrift (nicht über dem Foto) fällt ein graues Gitter herunter, «Strafbank». Nach zwei Sekunden geht es wieder hoch.',
  fn(E){ const T=tafel(E); const g=div(E.fx,{left:'18px',top:'140px',width:'490px',height:'390px'});
   for(let i=0;i<12;i++) div(g,{left:(8+i*42)+'px',top:'0',width:'12px',height:'390px',borderRadius:'6px',background:STR.g1});
   div(g,{left:'0',right:'0',top:'0',height:'16px',borderRadius:'8px',background:STR.g3}); div(g,{left:'0',right:'0',top:'190px',height:'12px',borderRadius:'6px',background:STR.g3});
   A(g,[{transform:'translateY(-560px)'},{transform:'translateY(10px)',offset:.7},{transform:'translateY(-4px)',offset:.85},{transform:'none'}],560,T+300,{e:'cubic-bezier(.5,0,.7,1)'});
   A(E.cam,[{transform:'none'},{transform:'translateY(3px)',offset:.3},{transform:'none'}],220,T+690,{fill:'none',e:'linear'});
   A(g,[{transform:'none'},{transform:'translateY(-600px)'}],620,T+2500,{e:CALM,fill:'forwards'}); }},
 {k:'pg6',tag:'neu',name:'PG6 · Vorhängeschloss',cls:'',head:'Strafe',sub:'2 Minuten',
  txt:'Ein graues Vorhängeschloss schnappt mit einem kleinen Ruck zu, darunter «2 Minuten gesperrt». Dann blendet es aus und die Tafel erscheint.',
  fn(E){ const d=svgEl(E.fx,220,260,`<g class="str-sh" style="transform-origin:110px 120px"><path d="M58 120 V78 A52 52 0 0 1 162 78 V120" fill="none" stroke="${STR.g1}" stroke-width="24"/></g>
     <rect x="20" y="110" width="180" height="140" rx="22" fill="${STR.g1}"/><circle cx="110" cy="166" r="18" fill="${STR.paper}"/><rect x="102" y="170" width="16" height="44" rx="6" fill="${STR.paper}"/>`,{left:'402px',top:'70px'});
   A(d,[{opacity:0},{opacity:1}],300,0,{e:'linear'});
   A(d.querySelector('.str-sh'),[{transform:'translateY(-40px)'},{transform:'translateY(-40px)',offset:.6},{transform:'translateY(4px)',offset:.85},{transform:'none'}],700,100,{e:'cubic-bezier(.6,0,1,.6)'});
   A(E.cam,[{transform:'none'},{transform:'translate(-3px,3px)',offset:.25},{transform:'translate(2px,-1px)',offset:.55},{transform:'none'}],260,620,{fill:'none',e:'linear'});
   const t=txt(E.fx,'2 Minuten gesperrt',{left:'0',right:'0',textAlign:'center',top:'360px',fontSize:'44px',fontStyle:'normal',fontWeight:300,textTransform:'none',color:STR.g1});
   A(t,[{opacity:0},{opacity:1}],400,800,{e:'linear'});
   str_out(E,1900,400); str_gast(E,2000); }},
 {k:'pg7',tag:'neu',name:'PG7 · Powerplay lädt',cls:'ppon',head:'Strafe',sub:'2 Minuten',
  txt:'Nach der Tafel lädt sich oben rechts ein Balken in fünf Schritten rot auf («Powerplay lädt …»). Wenn er voll ist, springt die rote Powerplay-Banderole herein.',
  fn(E){ const T=tafel(E); const box=div(E.fx,{left:'600px',top:'30px',width:'380px',height:'80px'});
   txt(box,'Powerplay lädt …',{left:'0',top:'0',fontSize:'22px',fontStyle:'normal',fontWeight:600,textTransform:'none',color:STR.g2});
   const bar=div(box,{left:'0',top:'34px',width:'372px',height:'36px',border:`3px solid ${STR.g1}`,borderRadius:'6px'});
   for(let i=0;i<5;i++){ const s=div(bar,{left:(4+i*73)+'px',top:'4px',width:'66px',height:'22px',borderRadius:'3px',background:STR.red}); s.style.opacity=0; A(s,[{opacity:1},{opacity:1}],1,T+400+i*260,{fill:'forwards',e:'linear'}); }
   A(box,[{opacity:0},{opacity:1,offset:.12},{opacity:1,offset:.9},{opacity:0}],1900,T+100,{e:'linear'});
   str_pp(E,T+1850); }},
 {k:'pg8',tag:'neu',name:'PG8 · Countdown grau',cls:'',head:'Strafe',sub:'2 Minuten',
  txt:'Eine grosse, dünne «2:00» in Grau tickt ein paar Sekunden herunter. Sachlich, dann die Tafel.',
  fn(E){ str_count(E.fx,['2:00','1:59','1:58','1:57'],200,420,{fontSize:'220px',fontStyle:'normal',fontWeight:300,color:STR.g1});
   str_out(E,1950,400); str_gast(E,2000); }},
 {k:'pg9',tag:'mutig',name:'PG9 · Pause-Taste',cls:'',head:'Strafe',sub:'2 Minuten',
  txt:'Wie bei einem Video, das angehalten wird: Ein grosses Pause-Symbol und «Pause» blinken zweimal. Für die Gegnerin ist jetzt kurz Pause.',
  fn(E){ const w=str_full(E.fx,{gap:'40px'}); div(w,{width:'52px',height:'190px',borderRadius:'10px',background:STR.g1}); div(w,{width:'52px',height:'190px',borderRadius:'10px',background:STR.g1});
   txt(w,'Pause',{fontSize:'110px',fontStyle:'normal',fontWeight:300,textTransform:'none',color:STR.g1,marginLeft:'30px'});
   w.style.opacity=0; [[0,450],[700,1150],[1400,1900]].forEach(([a,b])=>A(w,[{opacity:1},{opacity:1}],b-a,a,{fill:'none',e:'linear'}));
   str_gast(E,2000); }},
 {k:'pg10',tag:'mutig',name:'PG10 · Eingefroren',cls:'',head:'Strafe',sub:'2 Minuten',
  txt:'Ein flacher Eisblock fällt auf das Wort «Strafe» und friert es ein (Facetten, kurzes Zittern). Dann bekommt er Risse und schmilzt weg. Weiss/Grau, kein Glitzer.',
  fn(E){ const T=tafel(E); const b=div(E.fx,{left:'20px',top:'150px',width:'470px',height:'164px',borderRadius:'10px',background:'#ffffff8c',border:'3px solid #ffffffe6'});
   b.innerHTML=`<svg width="470" height="164" style="position:absolute;left:0;top:0"><g fill="none" stroke="#fff" stroke-width="3" opacity=".9"><path d="M20 30 L90 18 L150 60"/><path d="M300 20 L380 40 L440 24"/><path d="M60 140 L130 120 L170 146"/></g>
     <g class="str-crack" fill="none" stroke="${STR.g2}" stroke-width="3" opacity="0"><path d="M230 0 L214 52 L246 84 L222 130 L236 164"/><path d="M246 84 L300 100 L330 90"/></g></svg>`;
   txt(b,'Freeze',{right:'14px',bottom:'8px',fontSize:'20px',fontStyle:'normal',fontWeight:600,letterSpacing:'.2em',color:STR.g2});
   A(b,[{opacity:0,transform:'translateY(-300px)'},{opacity:1,transform:'translateY(6px)',offset:.8},{opacity:1,transform:'none'}],460,T+200,{e:'cubic-bezier(.5,0,.8,.5)'});
   A(b,[{transform:'none'},{transform:'translateX(-4px)',offset:.2},{transform:'translateX(4px)',offset:.4},{transform:'translateX(-3px)',offset:.6},{transform:'translateX(2px)',offset:.8},{transform:'none'}],320,T+1100,{fill:'none',e:'linear'});
   A(b.querySelector('.str-crack'),[{opacity:0},{opacity:1}],120,T+1700,{e:'linear'});
   A(E.fx,[{opacity:1,transform:'none'},{opacity:0,transform:'translateY(24px)'}],600,T+2100,{fill:'forwards',e:CALM}); }},
 {k:'pg11',tag:'neu',name:'PG11 · Stopp-Schild',cls:'',head:'Strafe',sub:'2 Minuten',
  txt:'Ein graues Stopp-Schild ploppt in die Mitte und kippt wieder weg. Kein Rot, denn Rot gehört uns.',
  fn(E){ const d=svgEl(E.fx,260,260,`<polygon points="76,4 184,4 256,76 256,184 184,256 76,256 4,184 4,76" fill="${STR.g1}"/><polygon points="82,18 178,18 242,82 242,178 178,242 82,242 18,178 18,82" fill="none" stroke="#fff" stroke-width="6"/>`,{left:'382px',top:'150px'});
   txt(d,'Stopp',{left:'0',right:'0',textAlign:'center',top:'98px',fontSize:'62px',padding:'0 .1em'});
   A(d,[{opacity:0,transform:'scale(0) rotate(-30deg)'},{opacity:1,transform:'scale(1.1) rotate(4deg)',offset:.7},{opacity:1,transform:'none'}],460,100);
   A(d,[{transform:'none'},{transform:'scaleX(0)'}],300,1450,{e:'cubic-bezier(.6,0,1,.6)',fill:'forwards'}); str_gast(E,1650); }},
 {k:'pg12',tag:'mutig',name:'PG12 · Stempel',cls:'',head:'Strafe',sub:'2 Minuten',
  txt:'Neben «2 Minuten» knallt ein runder grauer Stempel «2′ Min» auf die Tafel, nie aufs Foto. Er bleibt kurz stehen und blendet aus.',
  fn(E){ const T=tafel(E); const s=div(E.fx,{left:'318px',top:'270px',width:'160px',height:'160px',borderRadius:'50%',border:`7px solid ${STR.g1}`,display:'flex',flexDirection:'column',alignItems:'center',justifyContent:'center'});
   txt(s,'2′',{position:'relative',fontSize:'76px',fontStyle:'normal',fontWeight:800,color:STR.g1}); txt(s,'Min',{position:'relative',fontSize:'24px',fontStyle:'normal',fontWeight:700,letterSpacing:'.12em',color:STR.g1,marginTop:'4px'});
   A(s,[{opacity:0,transform:'rotate(-12deg) scale(1.9)'},{opacity:.92,transform:'rotate(-12deg) scale(.96)',offset:.8},{opacity:.92,transform:'rotate(-12deg)'}],240,T+500,{e:'cubic-bezier(.6,0,1,.6)'});
   A(E.cam,[{transform:'none'},{transform:'translate(2px,4px)',offset:.25},{transform:'translate(-1px,-1px)',offset:.6},{transform:'none'}],240,T+700,{fill:'none',e:'linear'});
   str_out(E,T+2700,600); }},
 {k:'pg13',tag:'mutig',name:'PG13 · Strafzettel',cls:'',head:'Strafe',sub:'2 Minuten',
  txt:'Wie ein Bussenzettel wird ein Strafzettel «ausgedruckt» («Busse: 2 Minuten · Bitte Platz nehmen»), dann abgerissen. Er fällt weg und die Tafel erscheint.',
  fn(E){ const num=E.st.querySelector('.num').textContent; div(E.fx,{left:'342px',top:'34px',width:'340px',height:'14px',borderRadius:'7px',background:STR.g3});
   const p=div(E.fx,{left:'362px',top:'44px',width:'300px',height:'330px',background:'#fff',boxShadow:'0 8px 18px -10px #0005',borderBottom:`4px dashed ${STR.lt}`});
   const L=(t,top,fs,w,c)=>txt(p,t,{left:'26px',right:'26px',top:top+'px',fontSize:fs+'px',fontStyle:'normal',fontWeight:w,textTransform:'none',color:c||STR.g3,whiteSpace:'normal',lineHeight:'1.2'});
   L('STRAFZETTEL',24,30,800); div(p,{left:'26px',right:'26px',top:'72px',borderTop:`3px dashed ${STR.lt}`});
   L(num?`Spielerin #${num}`:'Spielerin',94,24,500,STR.g2); L('Busse:',136,24,500,STR.g2); L('2 Minuten',166,44,800); L('Bitte auf der Strafbank Platz nehmen.',236,22,500,STR.g2);
   A(p,[{clipPath:'inset(0 0 100% 0)'},{clipPath:'inset(0 0 0% 0)'}],1100,150,{e:'steps(11,end)'});
   A(p,[{transform:'none'},{transform:'translate(-12px,8px) rotate(-3deg)',offset:.15},{transform:'translate(60px,560px) rotate(14deg)'}],700,2100,{e:'cubic-bezier(.5,0,.9,.6)',fill:'forwards'});
   str_out(E,2650,250); str_gast(E,2500); }},
 {k:'pg14',tag:'mutig',name:'PG14 · «Pfiiiff!»',cls:'',head:'Strafe',sub:'2 Minuten',
  txt:'Comic-Sprechblase «Pfiiiff!» in Grau ploppt auf, wackelt kurz und schrumpft wieder. Dann die Tafel.',
  fn(E){ const d=svgEl(E.fx,480,300,`<path d="M240 20 C380 20 460 70 460 130 C460 190 380 236 260 238 L200 292 L210 236 C100 228 20 186 20 130 C20 70 100 20 240 20 Z" fill="#fff" stroke="${STR.g1}" stroke-width="7" stroke-linejoin="round"/>`,{left:'272px',top:'110px'});
   txt(d,'Pfiiiff!',{left:'0',right:'0',textAlign:'center',top:'78px',fontSize:'92px',color:STR.g1,textTransform:'none',padding:'0 .1em'});
   A(d,[{opacity:0,transform:'scale(.3) rotate(-8deg)'},{opacity:1,transform:'scale(1.08) rotate(2deg)',offset:.65},{opacity:1,transform:'none'}],380,80);
   A(d,[{transform:'none'},{transform:'rotate(-3deg)',offset:.33},{transform:'rotate(3deg)',offset:.66},{transform:'none'}],420,600,{fill:'none',e:'linear'});
   A(d,[{opacity:1,transform:'none'},{opacity:0,transform:'scale(.4)'}],320,1350,{fill:'forwards',e:'cubic-bezier(.6,0,1,.6)'}); str_gast(E,1550); }},
 {k:'pg15',tag:'neu',name:'PG15 · Sanduhr grau',cls:'',head:'Strafe',sub:'2 Minuten',
  txt:'Eine graue Sanduhr wird umgedreht, der Sand rieselt. Die Zeit läuft, für die Gegnerin. Dann die Tafel.',
  fn(E){ const G=str_glass(E.fx,{x:397,y:110,s:1.15,c:STR.g1,sand:'#A9A59F',glass:'#fff'}); str_glassGo(G,0);
   str_out(E,2250,400); str_gast(E,2350); }},
 {k:'pg16',tag:'neu',name:'PG16 · Fallblatt + Powerplay',cls:'ppon',head:'Strafe',sub:'2 Minuten',
  txt:'Graue Fallblatt-Ziffern rattern auf «2:00», kippen weg, dann die Tafel und zum Schluss unser «Powerplay Red Ants».',
  fn(E){ const b=str_flap(E.fx,{y:180,t:100,bg:STR.g1,split:STR.lt,seq:[['7','4','1','2'],':',['8','3','5','0'],['6','9','2','0']]});
   [...b.children].forEach((c,i)=>A(c,[{transform:'none',opacity:1},{transform:`translateY(500px) rotate(${(i-1.5)*8}deg)`,opacity:0}],520,1800+i*70,{e:'cubic-bezier(.6,0,.9,.5)',fill:'forwards'}));
   const T=str_gast(E,2100); str_pp(E,T+700); }},
 {k:'pg17',tag:'neu',name:'PG17 · Schiedsrichterin im Hintergrund',cls:'',head:'Strafe',sub:'2 Minuten',
  txt:'Ohne Intro: Hinter der Schrift steht blass die Schiedsrichterin und hebt langsam den Arm mit zwei Fingern, während die Tafel aufbaut. Danach verschwindet sie.',
  fn(E){ const R=str_ref(E.fxb,{x:220,y:-10,s:1.32,c:STR.g1,whistle:false});
   A(R.el,[{opacity:0},{opacity:.13,offset:.15},{opacity:.13,offset:.75},{opacity:0}],5200,0,{e:'linear'});
   str_refGo(R,600,{armDur:1100,whistle:false}); tafel(E); }},
]});
section({id:'six-heim',side:'home',title:'Starting Six Red Ants',mood:'sehr gut',mc:'good',
 txt:'Eine Spielerin pro Grafik, sechs hintereinander («▶ Abfolge»). Feiern, aber Konfetti bleibt für Tor und Best Player.',
 vars:[
  {k:'ss1',tag:'bisher',seq:true,name:'SS1 · Welle + Jubel',cls:'',head:'Starting Six',txt:'Rote Welle, danach einmal Jubel.',fn(E){ const S=wave(E); return {j:S+1150}; }},
  {k:'ss2',tag:'bisher',seq:true,name:'SS2 · Fahnen',cls:'',head:'Starting Six',txt:'Wie SS1 plus Fahnenstreifen.',fn(E){ const S=wave(E); stripes(E,S-60); return {j:S+1150}; }},
  {k:'ss3',tag:'bisher',seq:true,name:'SS3 · Kurz & knackig',cls:'',head:'Starting Six',txt:'Ohne Welle, in rund 1 s fertig.',fn(E){
   A(E.panel,[{clipPath:'inset(100% 0 0 0)'},{clipPath:'inset(0% 0 0 0)'}],420,0);
   fadeIn(E.glow,0,500); numIn(E,0,3000);
   A(E.band,[{clipPath:'inset(0 100% 0 0)'},{clipPath:'inset(0 0% 0 0)'}],380,120,{e:'cubic-bezier(.7,0,.2,1)'});
   E.letters.forEach((l,i)=>A(l,[{opacity:0,transform:'translateX(-30px)'},{opacity:1,transform:'none'}],260,200+i*25));
   rise(E.pwrap,200,600,-18); kick(E,560,.6);
   A(E.namebox,[{transform:'translateX(-125%)'},{transform:'translateX(10px)',offset:.75},{transform:'none'}],520,560);
   E.sps.forEach((x,i)=>A(x,[{opacity:0,transform:'translateX(90px)'},{opacity:1,transform:'none'}],460,700+i*90));
   return {j:1500}; }},
 ]});
section({id:'six-gast',side:'away',title:'Starting Six Gegner',mood:'neutral',mc:'',
 txt:'Gast-Layout, rein informativ, schnell genug für sechs Grafiken hintereinander.',
 vars:[
  {k:'sn1',tag:'bisher',name:'SN1 · Tafel',cls:'',head:'Starting Six',txt:'Buchstabe für Buchstabe.',fn(E){ tafel(E,85); }},
  {k:'sn2',tag:'bisher',name:'SN2 · Einblenden',cls:'',head:'Starting Six',txt:'Alles blendet weich ein.',fn(E){ plain(E); }},
 ]});
(function(){const s=document.createElement('style');s.textContent=`
.six-tile{overflow:hidden;border-radius:4px}
.six-tile .col{left:0;top:0;width:100%}
.six-tile .col div{position:relative;display:flex;align-items:center;justify-content:center;font-family:var(--font);font-weight:800;line-height:1}
.six-tile::after{content:"";position:absolute;left:0;right:0;top:50%;height:2px;background:#0000004d}
.six-corner{width:44px;height:44px;border:0 solid var(--red)}
.six-row{font-family:var(--font);font-size:26px;line-height:1;white-space:nowrap;color:#7A7671;font-weight:500}
.six-row.me{color:#3A3835;font-weight:700}
`;document.head.appendChild(s);})();
const SIX_SH_IN='inset(-60px 100% -60px -60px)', SIX_SH_OUT='inset(-60px -60px -60px -60px)';
const six_name=E=>(E.hlast||E.last).textContent.toUpperCase();
const six_numt=E=>E.num.textContent;
function six_home(E,t,skip={}){
  if(!skip.photo) A(E.panel,[{clipPath:'inset(100% 0 0 0)'},{clipPath:'inset(0% 0 0 0)'}],450,t);
  fadeIn(E.glow,t,600); if(!skip.number) numIn(E,t,3000);
  if(!skip.banner) A(E.band,[{clipPath:SIX_SH_IN},{clipPath:SIX_SH_OUT}],380,t+100,{e:'cubic-bezier(.7,0,.2,1)'});
  if(!skip.photo) rise(E.pwrap,t+150,600,-18);
  if(!skip.name) A(E.namebox,[{transform:'translateX(-125%)'},{transform:'translateX(10px)',offset:.75},{transform:'none'}],520,t+500);
  if(!skip.sponsors) E.sps.forEach((x,i)=>A(x,[{opacity:0,transform:'translateX(90px)'},{opacity:1,transform:'none'}],460,t+650+i*90));
}
function six_plainAt(E,t,d=1100){
  [E.apanel,E.tlogo,E.tname].forEach(x=>fade(x,t,d)); fade(E.head,t+150,d); fade(E.awrap,t+200,d);
  fade(E.rule,t+300,d); fade(E.numrow,t+350,d); fade(E.first,t+400,d); fade(E.last,t+400,d);
}
const six_type=(el,t,d,n)=>A(el,[{clipPath:'inset(-10px 100% -10px -10px)'},{clipPath:'inset(-10px -10px -10px -10px)'}],d,t,{e:`steps(${n},end)`});
function six_flap(parent,text,cx,y,o={}){
  const w=o.w||44,h=o.h||60,fs=o.fs||40,gap=o.gap||5,R=rng(o.seed||3),CH='ABCDEFGHIKLMNOPRSTUVWZ0123456789';
  const chars=[...text], W=chars.length*(w+gap)-gap, x0=cx-W/2;
  chars.forEach((c,i)=>{
    const N=(o.n||7)+i, tile=div(parent,{left:(x0+i*(w+gap))+'px',top:y+'px',width:w+'px',height:h+'px',background:o.bg||'#1d1818'},null,'six-tile');
    const col=div(tile,{},null,'col'), cell=ch=>`<div style="height:${h}px;font-size:${fs}px;color:${o.fg||'#fff'}">${ch}</div>`;
    let html=''; for(let k=0;k<N;k++) html+=cell(c===' '?'':CH[R()*CH.length|0]);
    col.innerHTML=html+cell(c===' '?'':c);
    A(col,[{transform:'translateY(0)'},{transform:`translateY(${-N*h}px)`}],(o.d||500)+i*(o.step||70),o.t||0,{e:`steps(${N},end)`});
  });
  return {W,x0};
}
section({id:'six-heim',side:'home',title:'Starting Six Red Ants',mood:'sehr gut',mc:'good',txt:'',vars:[
 {k:'ss4',tag:'neu',seq:true,name:'SS4 · Fallblatt',cls:'',head:'Starting Six',
  txt:'Wie am Flughafen: Nummer und Nachname rattern auf einer Fallblatt-Anzeige durch und rasten mit einem Ruck ein. Danach klappt die Anzeige weg und die Grafik baut sich auf.',
  fn(E){
   const box=div(E.fx,{left:0,top:0,width:'1024px',height:'576px',background:'#ECEAE5'});
   const t2=six_name(E), n=Math.max(t2.length,4), w=Math.min(84,Math.floor(940/n)-6);
   six_flap(box,'#'+six_numt(E),512,90,{w:104,h:140,fs:96,gap:8,bg:'#7A0B0F',d:420,step:90,seed:4});
   six_flap(box,t2,512,262,{w,h:Math.round(w*1.35),fs:Math.round(w*.72),bg:'#1d1818',d:520,step:55,seed:9});
   const done=520+t2.length*55;
   kick(E,done,.6);
   A(box,[{transform:'none',opacity:1},{transform:'translateY(-40px)',opacity:0}],320,done+260,{e:'cubic-bezier(.6,0,.8,.4)',fill:'forwards'});
   six_home(E,done+300);
  }},
 {k:'ss5',tag:'neu',seq:true,name:'SS5 · Rückennummer',cls:'',head:'Starting Six',
  txt:'Die Rückennummer knallt riesig in die Bildmitte und schrumpft dann an ihren Platz oben rechts. Die Nummer ist der Star.',
  fn(E){
   A(E.num,[{opacity:0,transform:'translate(-300px,160px) scale(3.6)'},{opacity:1,transform:'translate(-300px,160px) scale(3)',offset:.25},
     {opacity:1,transform:'translate(-300px,160px) scale(3)',offset:.5},{opacity:1,transform:'none'}],1100,0,{e:'cubic-bezier(.7,0,.2,1)'});
   kick(E,280,.7); kick(E,1100,.5);
   six_home(E,900,{number:true});
  }},
 {k:'ss6',tag:'mutig',seq:true,name:'SS6 · Ballschuss',cls:'',head:'Starting Six',
  txt:'Ein weisser Unihockeyball schiesst von links durchs Bild und zieht die Banderole hinter sich her. Beim Aufprall am rechten Rand ruckelt die Kamera.',
  fn(E){
   let holes=''; [[0,0],[-11,-9],[11,-9],[-11,9],[11,9],[0,-16],[0,16],[-17,0],[17,0]].forEach(([x,y])=>holes+=`<circle cx="${30+x}" cy="${30+y}" r="3.6" fill="#B9B6B1"/>`);
   const ball=svgEl(E.fx,60,60,`<circle cx="30" cy="30" r="27" fill="#fff" stroke="#1d1818" stroke-width="2.5"/>${holes}`,{left:'0px',top:'0px'}); six_big(ball,1.5);
   const y=x=>78-(x+30)*0.07;
   A(ball,[{transform:`translate(-80px,${y(-80)}px) rotate(0deg)`},{transform:`translate(960px,${y(960)}px) rotate(900deg)`,offset:.8},
     {transform:`translate(900px,${y(900)-40}px) rotate(1000deg)`,offset:.9},{transform:`translate(1100px,-120px) rotate(1100deg)`}],700,200,{e:'cubic-bezier(.3,0,.6,1)',fill:'forwards'});
   A(E.band,[{clipPath:SIX_SH_IN},{clipPath:SIX_SH_OUT}],560,200,{e:'cubic-bezier(.3,0,.6,1)'});
   kick(E,760,.8);
   six_home(E,300,{banner:true});
  }},
 {k:'ss7',tag:'neu',seq:true,name:'SS7 · Stock-Swoosh',cls:'',head:'Starting Six',
  txt:'Ein Unihockeystock schwingt einmal quer durchs Bild und hinterlässt einen beigen Schwung, aus dem die Grafik kommt.',
  fn(E){
   const sw=svgEl(E.fx,1024,576,`<path d="M-40 430 Q 420 -40 1080 150" fill="none" stroke="#E6DAB0" stroke-width="46" stroke-linecap="round" pathLength="100" stroke-dasharray="100 100"/>`,{left:0,top:0});
   A(sw.querySelector('path'),[{strokeDashoffset:100},{strokeDashoffset:0}],380,120,{e:'cubic-bezier(.5,0,.3,1)'});
   A(sw,[{opacity:1},{opacity:0}],400,700,{fill:'forwards'});
   const stick=svgEl(E.fx,60,520,`<rect x="22" y="0" width="16" height="440" rx="7" fill="#1d1818"/><rect x="22" y="0" width="16" height="120" rx="7" fill="#D7262F"/><path d="M14 430 h34 q10 0 10 12 v40 q0 16 -16 16 h-50 q-12 0 -12 -12 v-10 q0 -10 10 -10 h24 z" fill="#7A0B0F"/>`,{left:'480px',top:'-470px',transformOrigin:'30px 0px'});
   A(stick,[{transform:'rotate(70deg)'},{transform:'rotate(-70deg)',offset:.85},{transform:'rotate(-78deg)',opacity:0}],520,60,{e:'cubic-bezier(.5,0,.4,1)',fill:'forwards'});
   six_home(E,350);
  }},
 {k:'ss8',tag:'neu',seq:true,name:'SS8 · Spielertunnel',cls:'',head:'Starting Six',
  txt:'Rahmen in Bordeaux, Rot und Beige fliegen wie ein Tunnel auf die Kamera zu. Die Spielerin läuft durch den Tunnel ein.',
  fn(E){
   ['#7A0B0F','#D7262F','#E6DAB0','#7A0B0F','#D7262F','#E6DAB0'].forEach((c,i)=>{const f=div(E.fx,{left:'312px',top:'188px',width:'400px',height:'200px',border:`22px solid ${c}`,borderRadius:'6px'});
     A(f,[{transform:'scale(.1)',opacity:1},{transform:'scale(1)',opacity:1,offset:.45},{transform:'scale(3.2)',opacity:0}],900,i*110,{e:'cubic-bezier(.5,0,.9,.6)',fill:'forwards'});});
   six_home(E,600);
  }},
 {k:'ss9',tag:'neu',seq:true,name:'SS9 · Scheinwerfer',cls:'',head:'Starting Six',
  txt:'Zwei flache, halbtransparente Lichtkegel schwenken von oben und kreuzen sich auf der Spielerin, wie beim Einlauf in der Halle. Danach gehen sie aus.',
  fn(E){
   const cone=(x,col,from,to,t)=>{const c=div(E.fxb,{left:(x-180)+'px',top:'-40px',width:'360px',height:'720px',background:col,clipPath:'polygon(46% 0,54% 0,100% 100%,0 100%)',transformOrigin:'50% 0'});
     A(c,[{transform:`rotate(${from}deg)`,opacity:0},{opacity:1,offset:.15},{transform:`rotate(${to}deg)`,opacity:1,offset:.7},{transform:`rotate(${to}deg)`,opacity:0}],1900,t,{fill:'forwards',e:'cubic-bezier(.4,0,.3,1)'});};
   cone(60,'#E6DAB0aa',-40,10,0); cone(560,'#ffffffaa',40,24,120);
   six_home(E,200);
  }},
 {k:'ss10',tag:'mutig',seq:true,name:'SS10 · Comic-Panels',cls:'',head:'Starting Six',
  txt:'Drei schräge Comic-Felder knallen nacheinander ins Bild: «Starting», «Six», Nummer. Dann reissen sie auseinander und geben die Grafik frei.',
  fn(E){
   const bg=div(E.fx,{inset:0,background:'#fff'});
   const P=[['polygon(0 0,40% 0,34% 100%,0 100%)','#D7262F','Starting','#fff',62,'40px','230px','translateX(-110%)'],
            ['polygon(41% 0,74% 0,68% 100%,35% 100%)','#7A0B0F','Six','#fff',150,'420px','190px','translateY(-110%)'],
            ['polygon(75% 0,100% 0,100% 100%,69% 100%)','#E6DAB0','#'+six_numt(E),'#7A0B0F',96,'780px','220px','translateX(110%)']];
   P.forEach(([cp,c,t,fc,fs,l,tp,out],i)=>{
     const p=div(E.fx,{inset:0,background:c,clipPath:cp});
     txt(p,t,{left:l,top:tp,fontSize:fs+'px',color:fc,transform:'rotate(-4deg)'});
     A(p,[{transform:'scale(.5)',opacity:0},{transform:'scale(1.06)',opacity:1,offset:.7},{transform:'none',opacity:1}],320,i*160,{e:'cubic-bezier(.3,.7,.4,1)'});
     A(p,[{transform:'none'},{transform:out}],380,1050+i*40,{fill:'forwards',e:'cubic-bezier(.6,0,.8,.4)'});
     kick(E,i*160+200,.4);
   });
   A(bg,[{opacity:1},{opacity:0}],300,1100,{fill:'forwards'});
   six_home(E,1000);
  }},
 {k:'ss11',tag:'mutig',seq:true,name:'SS11 · Spielerin gewählt',cls:'',head:'Starting Six',
  txt:'Wie die Figurenauswahl in einem Videospiel: Ein roter Auswahlrahmen springt durchs Bild und rastet auf der Spielerin ein, mit dem Schild «Bereit!».',
  fn(E){
   six_home(E,0);
   const pw=E.pwrap.offsetWidth||460;
   const box=div(E.fx,{left:'560px',top:'190px',width:'420px',height:'340px'});
   [[1,1,'Top','Left'],[0,1,'Top','Right'],[1,0,'Bottom','Left'],[0,0,'Bottom','Right']].forEach(([l,t,b1,b2])=>{
     const c=div(box,{[l?'left':'right']:'-6px',[t?'top':'bottom']:'-6px'},null,'six-corner');c.style['border'+b1+'Width']='9px';c.style['border'+b2+'Width']='9px';});
   A(box,[{left:'560px',top:'190px',width:'420px',height:'340px',opacity:0},{opacity:1,offset:.05},
     {left:'560px',top:'190px',width:'420px',height:'340px',offset:.3},{left:'640px',top:'20px',width:'340px',height:'160px',offset:.5},
     {left:'640px',top:'20px',width:'340px',height:'160px',offset:.6},{left:'20px',top:'130px',width:(pw-40)+'px',height:'390px',opacity:1}],1300,300,{e:'cubic-bezier(.7,0,.2,1)'});
   const tag=txt(E.fx,'Bereit!',{left:(pw-70)+'px',top:'140px',fontSize:'34px',background:'#D7262F',padding:'8px 16px 8px 12px'});
   A(tag,[{opacity:0,transform:'rotate(-4deg) scale(2)'},{opacity:1,transform:'rotate(-4deg) scale(1)'}],260,1620,{e:'cubic-bezier(.3,.7,.4,1)'});
   kick(E,1640,.5);
   [box,tag].forEach(x=>A(x,[{opacity:1},{opacity:0}],300,2500,{fill:'forwards'}));
  }},
 {k:'ss12',tag:'neu',seq:true,name:'SS12 · Taktiktafel',cls:'',head:'Starting Six',
  txt:'Ein Unihockeyfeld wird wie auf der Taktiktafel gezeichnet, ein roter Punkt mit der Nummer markiert die Spielerin. Dann wird aus der Tafel die Grafik.',
  fn(E){
   const r=svgEl(E.fxb,900,460,`<g fill="none" stroke="#7A0B0F" stroke-width="5" stroke-dasharray="100 100">
     <rect x="10" y="10" width="880" height="440" rx="90" pathLength="100"/><line x1="450" y1="10" x2="450" y2="450" pathLength="100"/>
     <circle cx="450" cy="230" r="60" pathLength="100"/><rect x="10" y="170" width="90" height="120" pathLength="100"/><rect x="800" y="170" width="90" height="120" pathLength="100"/></g>`,{left:'62px',top:'40px'});
   r.querySelectorAll('rect,line,circle').forEach((p,i)=>A(p,[{strokeDashoffset:100},{strokeDashoffset:0}],600,i*80,{e:'cubic-bezier(.5,0,.3,1)'}));
   const dot=div(E.fx,{left:'640px',top:'180px',width:'58px',height:'58px',borderRadius:'50%',background:'#D7262F',border:'6px solid #fff',boxSizing:'border-box'});
   txt(dot,six_numt(E),{left:'0',top:'0',width:'46px',height:'46px',display:'flex',alignItems:'center',justifyContent:'center',fontSize:'20px',fontStyle:'normal',fontWeight:800});
   A(dot,[{transform:'scale(0)'},{transform:'scale(1.3)',offset:.6},{transform:'scale(1)'}],360,550,{e:'cubic-bezier(.3,.7,.4,1)'});
   A(dot,[{transform:'none',opacity:1},{transform:'translate(-500px,140px) scale(.6)',opacity:0}],600,1150,{fill:'forwards',e:'cubic-bezier(.6,0,.4,1)'});
   A(r,[{opacity:.55},{opacity:.55,offset:.6},{opacity:0}],1700,0,{fill:'forwards'});
   six_home(E,1000);
  }},
 {k:'ss13',tag:'neu',seq:true,name:'SS13 · Sammelbild',cls:'',head:'Starting Six',
  txt:'Ein weisser Sammelbild-Rahmen wird schräg auf die Spielerin «geklebt», rastet gerade ein und verschwindet dann wieder.',
  fn(E){
   six_home(E,0);
   const pw=E.pwrap.offsetWidth||460;
   const card=div(E.fx,{left:'14px',top:'108px',width:(pw-28)+'px',height:'500px',border:'16px solid #fff',borderBottomWidth:'90px',outline:'4px solid #E6DAB0',outlineOffset:'-20px',boxShadow:'0 14px 30px -12px #7A0B0F99'});
   A(card,[{transform:'translateY(-120px) rotate(9deg) scale(1.15)',opacity:0},{transform:'rotate(-2deg)',opacity:1,offset:.7},{transform:'none',opacity:1}],520,250,{e:'cubic-bezier(.3,.7,.4,1)'});
   kick(E,640,.5);
   A(card,[{opacity:1},{opacity:0}],400,1900,{fill:'forwards'});
  }},
 {k:'ss14',tag:'mutig',seq:true,name:'SS14 · Eintrittskarte',cls:'',head:'Starting Six',
  txt:'Ein beiges Ticket «Starting Six» mit Nummer und Name gleitet herein, wird an der Perforation abgerissen und gibt die Grafik frei.',
  fn(E){
   const wrap=div(E.fx,{left:'162px',top:'150px',width:'700px',height:'230px'});
   const half=(cp,content)=>{const h=div(wrap,{inset:0,background:'#E6DAB0',clipPath:cp,borderRadius:'14px'});h.innerHTML=content;return h;};
   const L=half('polygon(0 0,70% 0,70% 100%,0 100%)',`<div style="left:34px;top:30px;font:italic 900 64px/1 var(--font);color:#7A0B0F;text-transform:uppercase;white-space:nowrap">Starting Six</div>
     <div style="left:36px;top:120px;font:700 30px/1.15 var(--font);color:#1d1818;text-transform:uppercase;white-space:nowrap;max-width:420px;overflow:hidden">${E.hfirst.textContent} ${E.hlast.textContent}</div>
     <div style="left:36px;top:170px;font:600 20px/1 var(--font);color:#7A0B0F;letter-spacing:.1em">RED ANTS · HEIMSPIEL</div>`);
   const R=half('polygon(70% 0,100% 0,100% 100%,70% 100%)',`<div style="left:490px;top:60px;width:210px;text-align:center;font:italic 900 96px/1 var(--font);color:#D7262F">${six_numt(E)}</div>
     <div style="left:488px;top:10px;bottom:10px;width:0;border-left:4px dashed #7A0B0F"></div>`);
   A(wrap,[{transform:'translateX(900px) rotate(6deg)'},{transform:'translateX(-14px) rotate(-1deg)',offset:.75},{transform:'none'}],560,0,{e:'cubic-bezier(.3,.7,.4,1)'});
   A(R,[{transform:'none'},{transform:'translate(14px,-8px) rotate(4deg)',offset:.3},{transform:'translate(560px,-260px) rotate(30deg)'}],520,1100,{fill:'forwards',e:'cubic-bezier(.6,0,.8,.4)'});
   A(L,[{transform:'none'},{transform:'translate(-760px,120px) rotate(-14deg)'}],520,1280,{fill:'forwards',e:'cubic-bezier(.6,0,.8,.4)'});
   kick(E,1150,.4);
   six_home(E,1200);
  }},
 {k:'ss15',tag:'mutig',seq:true,name:'SS15 · Vorhang auf',cls:'',head:'Starting Six',
  txt:'Ein roter Bühnenvorhang mit Falten geht in der Mitte auf, dahinter steht die Spielerin. Wie die Vorstellung vor einer Show.',
  fn(E){
   const pleat='repeating-linear-gradient(90deg,#D7262F 0 34px,#B81F28 34px 52px,#D7262F 52px 70px,#9E1A22 70px 82px)';
   const l=div(E.fx,{left:0,top:0,width:'520px',height:'576px',background:pleat,borderRight:'8px solid #7A0B0F'});
   const r=div(E.fx,{left:'504px',top:0,width:'520px',height:'576px',background:pleat,borderLeft:'8px solid #7A0B0F'});
   const top=div(E.fx,{left:0,top:0,width:'1024px',height:'60px',background:'#7A0B0F',borderBottom:'8px solid #E6DAB0'});
   A(l,[{transform:'none'},{transform:'none',offset:.25},{transform:'translateX(-105%) skewX(-8deg)'}],950,0,{fill:'forwards',e:'cubic-bezier(.6,0,.3,1)'});
   A(r,[{transform:'none'},{transform:'none',offset:.25},{transform:'translateX(105%) skewX(8deg)'}],950,0,{fill:'forwards',e:'cubic-bezier(.6,0,.3,1)'});
   A(top,[{transform:'none'},{transform:'none',offset:.5},{transform:'translateY(-110%)'}],1100,0,{fill:'forwards',e:'cubic-bezier(.6,0,.3,1)'});
   six_home(E,250);
  }},
 {k:'ss16',tag:'neu',seq:true,name:'SS16 · Stempel «Bereit»',cls:'',head:'Starting Six',
  txt:'Die Grafik steht schnell, dann knallt ein roter Stempel «Bereit» schräg aufs Bild und verblasst wieder.',
  fn(E){
   six_home(E,0);
   const s=txt(E.fx,'Bereit',{left:'300px',top:'290px',fontSize:'70px',color:'#D7262F',border:'7px solid #D7262F',borderRadius:'10px',padding:'10px 22px 12px 18px',background:'#ffffffb3'});
   A(s,[{opacity:0,transform:'rotate(-12deg) scale(3)'},{opacity:1,transform:'rotate(-12deg) scale(.95)',offset:.75},{opacity:1,transform:'rotate(-12deg) scale(1)'}],300,1000,{e:'cubic-bezier(.5,0,.6,1)'});
   kick(E,1200,.7);
   A(s,[{opacity:1},{opacity:0}],400,2500,{fill:'forwards'});
  }},
 {k:'ss17',tag:'neu',seq:true,name:'SS17 · Hallensprecher',cls:'',head:'Starting Six',
  txt:'Ein flaches Megafon in Bordeaux ruft die Spielerin aus. Drei Schallbögen gehen raus, dann fliegt das Megafon weg und die Grafik kommt.',
  fn(E){
   const m=svgEl(E.fx,220,170,`<path d="M20 60 L20 110 L60 110 L170 160 L170 10 L60 60 Z" fill="#7A0B0F"/><rect x="60" y="110" width="26" height="50" rx="8" fill="#1d1818"/><rect x="164" y="6" width="22" height="158" rx="8" fill="#D7262F"/>`,{left:'150px',top:'150px'}); six_big(m,1.6);
   A(m,[{transform:'scale(0) rotate(-20deg)'},{transform:'scale(1.1) rotate(4deg)',offset:.7},{transform:'none'}],320,0,{e:'cubic-bezier(.3,.7,.4,1)'});
   for(let i=0;i<3;i++){const a=svgEl(E.fx,120,240,`<path d="M10 20 Q 110 120 10 220" fill="none" stroke="#D7262F" stroke-width="16" stroke-linecap="round"/>`,{left:'520px',top:'150px',transformOrigin:'0 50%'}); six_big(a,1.3);
     A(a,[{transform:'translateX(0) scale(.5)',opacity:1},{transform:'translateX(260px) scale(1.5)',opacity:0}],600,250+i*170,{fill:'forwards',e:'ease-out'});}
   A(m,[{transform:'none',opacity:1},{transform:'translate(-500px,-300px) rotate(-30deg) scale(.4)',opacity:0}],380,950,{fill:'forwards',e:'cubic-bezier(.6,0,.8,.4)'});
   six_home(E,900);
  }},
 {k:'ss18',tag:'mutig',seq:true,name:'SS18 · Trikot',cls:'',head:'Starting Six',
  txt:'Ein flaches rotes Trikot mit Name und Nummer auf dem Rücken springt in die Mitte, dreht sich flach weg und die Spielerin steht da.',
  fn(E){
   const nm=six_name(E), fs=Math.min(40,Math.floor(150/(nm.length*.72)*2.4)/2.4|0);
   const j=svgEl(E.fx,300,330,`<path d="M70 0 L112 0 Q150 26 188 0 L230 0 L300 66 L256 116 L236 98 L236 330 L64 330 L64 98 L44 116 L0 66 Z" fill="#D7262F"/>
     <path d="M112 0 Q150 26 188 0" fill="none" stroke="#7A0B0F" stroke-width="10"/><path d="M0 66 L44 116 L64 98 L64 70 Z M300 66 L256 116 L236 98 L236 70 Z" fill="#7A0B0F"/>
     <text x="150" y="${74+fs}" text-anchor="middle" font-family="Poppins" font-weight="800" font-size="${fs}" fill="#fff"${nm.length>8?' textLength="160" lengthAdjust="spacingAndGlyphs"':''}>${nm}</text>
     <text x="150" y="285" text-anchor="middle" font-family="Poppins" font-style="italic" font-weight="900" font-size="140" fill="#fff">${six_numt(E)}</text>`,{left:'302px',top:'60px'}); six_big(j,1.4);
   A(j,[{transform:'translateY(500px) rotate(-8deg)'},{transform:'translateY(-14px) rotate(2deg)',offset:.7},{transform:'none'}],480,0,{e:'cubic-bezier(.3,.7,.4,1)'});
   A(j,[{transform:'none'},{transform:'scaleX(0) scaleY(1.04)'}],240,1000,{fill:'forwards',e:'cubic-bezier(.6,0,.8,.4)'});
   kick(E,450,.4);
   six_home(E,1000);
  }},
 {k:'ss19',tag:'neu',seq:true,name:'SS19 · Banner fallen',cls:'',head:'Starting Six',
  txt:'Fünf Vereinsbanner rollen von der Hallendecke ab, wie vor dem Spiel, und rollen sich nach einem Moment wieder ein.',
  fn(E){
   ['#7A0B0F','#D7262F','#E6DAB0','#D7262F','#7A0B0F'].forEach((c,i)=>{const b=div(E.fx,{left:(40+i*196)+'px',top:'0',width:'140px',height:'430px',background:c,clipPath:'polygon(0 0,100% 0,100% 100%,50% 86%,0 100%)',transformOrigin:'50% 0'});
     div(b,{left:'18px',right:'18px',top:'20px',height:'10px',background:c==='#E6DAB0'?'#7A0B0F':'#E6DAB0'});
     A(b,[{transform:'scaleY(0)'},{transform:'scaleY(1.04)',offset:.8},{transform:'scaleY(1)'}],460,i*70,{e:'cubic-bezier(.3,.7,.4,1)'});
     A(b,[{transform:'scaleY(1)'},{transform:'scaleY(0)'}],380,1150+i*50,{fill:'forwards',e:'cubic-bezier(.6,0,.8,.4)'});});
   six_home(E,950);
  }},
 {k:'ss20',tag:'mutig',seq:true,name:'SS20 · Puzzle',cls:'',head:'Starting Six',
  txt:'Das Foto der Spielerin setzt sich aus neun Teilen zusammen, die von allen Seiten hereinfliegen und einrasten.',
  fn(E){
   const img=E.pwrap.querySelector('img'), pw=img.offsetWidth||460, ph=460, R=rng(21), T=1150;
   for(let r=0;r<3;r++)for(let c=0;c<3;c++){
     const w=Math.ceil(pw/3), h=Math.ceil(ph/3), x=c*w, y=116+r*h;
     const t=div(E.fx,{left:x+'px',top:y+'px',width:w+'px',height:h+'px',backgroundImage:`url("${img.src}")`,backgroundSize:`${pw}px ${ph}px`,backgroundPosition:`${-x}px ${-r*h}px`,backgroundRepeat:'no-repeat'});
     const dx=(R()-.5)*1400, dy=(R()-.5)*900, rr=(R()-.5)*120;
     A(t,[{transform:`translate(${dx}px,${dy}px) rotate(${rr}deg)`},{transform:'none'}],520,200+(r*3+c)*60,{e:'cubic-bezier(.3,.7,.4,1)'});
     A(t,[{opacity:1},{opacity:0}],1,T,{fill:'forwards',e:'linear'});
   }
   A(E.pwrap,[{opacity:0},{opacity:1}],1,T,{e:'linear'});
   kick(E,T-80,.5);
   six_home(E,250,{photo:true});
  }},
]});
section({id:'six-gast',side:'away',title:'Starting Six Gegner',mood:'neutral',mc:'',txt:'',vars:[
 {k:'sn3',tag:'neu',name:'SN3 · Teletext',cls:'',head:'Starting Six',
  txt:'Wie eine Teletext-Seite: Zeilen erscheinen schlagartig nacheinander, «Starting Six» baut sich Zeichen für Zeichen auf, ein Block-Cursor blinkt kurz.',
  fn(E){
   const on=(el,t)=>A(el,[{opacity:0},{opacity:1}],1,t,{e:'linear'});
   on(E.apanel,0); on(E.tlogo,150); on(E.tname,300);
   E.letters.forEach((l,i)=>on(l,500+i*70));
   const last=E.letters[E.letters.length-1], T=500+E.letters.length*70, fs=parseFloat(E.head.style.fontSize)||100;
   const cur=div(E.fx,{left:(E.head.offsetLeft+last.offsetLeft+last.offsetWidth+8)+'px',top:(E.head.offsetTop+fs*.3)+'px',width:(fs*.4)+'px',height:(fs*.75)+'px',background:'#7A7671'});
   A(cur,[{opacity:0},{opacity:1,offset:.01},{opacity:1,offset:.2},{opacity:0,offset:.21},{opacity:0,offset:.4},{opacity:1,offset:.41},{opacity:1,offset:.6},{opacity:0,offset:.61},{opacity:0}],1600,T,{e:'linear',fill:'both'});
   on(E.rule,T+100); on(E.numrow,T+300); on(E.first,T+500); on(E.last,T+700); on(E.awrap,T+900);
  }},
 {k:'sn4',tag:'neu',name:'SN4 · Schreibmaschine',cls:'',head:'Starting Six',
  txt:'Alles wird wie mit der Schreibmaschine getippt: Zeichen für Zeichen, ohne Wucht, auch Nummer und Name.',
  fn(E){
   fade(E.apanel,0,1000,'ease-out'); fade(E.awrap,200,1400,'ease-out');
   six_type(E.tname,0,700,22); fade(E.tlogo,0,800);
   E.letters.forEach((l,i)=>A(l,[{opacity:0,transform:'translateY(-4px)'},{opacity:1,transform:'none'}],80,500+i*95,{e:'linear'}));
   const T=500+E.letters.length*95+150, n=E.last.textContent.length;
   A(E.rule,[{transform:'scaleX(0)'},{transform:'none'}],300,T,{e:'steps(6,end)'});
   six_type(E.numrow,T+300,300,3); six_type(E.first,T+600,500,8); six_type(E.last,T+1100,n*80,n);
  }},
 {k:'sn5',tag:'neu',name:'SN5 · Laufschrift',cls:'',head:'Starting Six',
  txt:'Ein dunkelgraues Laufband mit «Starting Six», Nummer und Name zieht durchs Bild, klappt dann zusammen und die Grafik blendet ein.',
  fn(E){
   const s=`STARTING SIX  ·  ${E.num.textContent?'#'+E.num.textContent+' ':''}${E.first.textContent} ${E.last.textContent}  ·  `;
   const band=div(E.fx,{left:0,top:'240px',width:'1024px',height:'64px',background:'#3A3835',overflow:'hidden'});
   const tx=txt(band,s.repeat(3),{left:0,top:'15px',fontSize:'32px',fontStyle:'normal',fontWeight:600,color:'#ECEAE5'});
   A(band,[{transform:'scaleY(0)'},{transform:'none'}],300,0,{e:CALM});
   A(tx,[{transform:'translateX(1024px)'},{transform:'translateX(-900px)'}],2300,0,{e:'linear'});
   A(band,[{transform:'none'},{transform:'scaleY(0)'}],300,2000,{fill:'forwards',e:CALM});
   six_plainAt(E,1900);
  }},
 {k:'sn6',tag:'neu',name:'SN6 · Fallblatt leise',cls:'',head:'Starting Six',
  txt:'Eine graue Fallblatt-Anzeige blättert Nummer und Name langsam und ohne Ruck ein, dann löst sie sich auf.',
  fn(E){
   const box=div(E.fx,{inset:0,background:'#E4E3E0'});
   const t2=E.last.textContent.toUpperCase(), n=Math.max(t2.length,4), w=Math.min(76,Math.floor(940/n)-6);
   if(E.num.textContent) six_flap(box,'#'+E.num.textContent,512,100,{w:90,h:120,fs:80,gap:8,bg:'#55524E',fg:'#ECEAE5',d:900,step:160,seed:6,n:5});
   six_flap(box,t2,512,262,{w,h:Math.round(w*1.35),fs:Math.round(w*.7),bg:'#55524E',fg:'#ECEAE5',d:1000,step:110,seed:8,n:5});
   const done=1000+t2.length*110;
   A(box,[{opacity:1},{opacity:0}],900,done+300,{fill:'forwards',e:CALM});
   six_plainAt(E,done+300);
  }},
 {k:'sn7',tag:'neu',name:'SN7 · Abspann',cls:'',head:'Starting Six',
  txt:'Wie ein Filmabspann: Alle Zeilen gleiten langsam und gleichmässig von unten an ihren Platz.',
  fn(E){
   fade(E.apanel,0,1200,'ease-out'); fade(E.awrap,300,1600,'ease-out');
   [E.tlogo,E.tname,E.head,E.rule,E.numrow,E.first,E.last].forEach((el,i)=>A(el,[{opacity:0,transform:'translateY(60px)'},{opacity:1,transform:'none'}],1600,i*180,{e:'cubic-bezier(.25,.1,.25,1)'}));
  }},
 {k:'sn8',tag:'neu',name:'SN8 · Aufstellungsliste',cls:'',head:'Starting Six',
  txt:'Zuerst erscheint eine nüchterne Liste mit sechs Gegnerinnen, die aktuelle Zeile ist hervorgehoben. Dann blendet die Liste aus und die Grafik ein.',
  fn(E){
   const P=TEAM.players, cur=Math.max(0,P.findIndex(p=>p.last===E.last.textContent&&p.first===E.first.textContent)), i0=Math.max(0,cur-2);
   const hd=txt(E.fx,'Starting Six',{left:'40px',top:'64px',fontSize:'28px',fontStyle:'normal',fontWeight:600,color:'#55524E',letterSpacing:'.06em'});
   fade(hd,0,500);
   for(let k=0;k<6;k++){const p=P[(i0+k)%P.length], me=(i0+k)%P.length===cur;
     const r=div(E.fx,{left:'40px',top:(118+k*58)+'px',width:'470px',padding:'10px 12px',background:me?'#DAD8D4':'transparent',borderBottom:'1px solid #C4C1BC'},`${p.num?'#'+p.num:'–'}&nbsp;&nbsp;&nbsp;${p.first} ${p.last}`,'six-row'+(me?' me':''));
     A(r,[{opacity:0,transform:'translateX(-12px)'},{opacity:1,transform:'none'}],400,200+k*140,{e:CALM});}
   [...E.fx.children].forEach(x=>A(x,[{opacity:1},{opacity:0}],500,1900,{fill:'forwards'}));
   six_plainAt(E,2100);
  }},
 {k:'sn9',tag:'neu',name:'SN9 · Karteikarte',cls:'',head:'Starting Six',
  txt:'Eine graue Karteikarte mit Reiter «Starting Six» und Name gleitet herein, wird kurz gezeigt und wieder abgelegt.',
  fn(E){
   const card=div(E.fx,{left:'300px',top:'140px',width:'430px',height:'270px',background:'#F4F3F1',border:'1px solid #B9B6B1',
     backgroundImage:'repeating-linear-gradient(180deg,transparent 0 47px,#C9C6C1 47px 48px)',boxShadow:'0 10px 24px -14px #0006'});
   const tab=div(E.fx,{left:'300px',top:'102px',width:'230px',height:'39px',background:'#DAD8D4',border:'1px solid #B9B6B1',borderBottom:'0',borderRadius:'8px 8px 0 0'});
   txt(tab,'Starting Six',{left:'16px',top:'9px',fontSize:'20px',fontStyle:'normal',fontWeight:600,color:'#55524E',textTransform:'none'});
   txt(card,(E.num.textContent?'#'+E.num.textContent+'  ':'')+E.first.textContent,{left:'26px',top:'62px',fontSize:'26px',fontStyle:'normal',fontWeight:500,color:'#7A7671'});
   txt(card,E.last.textContent,{left:'26px',top:'104px',fontSize:'40px',fontStyle:'normal',fontWeight:600,color:'#3A3835',maxWidth:'380px',overflow:'hidden'});
   txt(card,TEAM.name,{left:'26px',top:'204px',fontSize:'18px',fontStyle:'normal',fontWeight:600,color:'#7A7671',letterSpacing:'.06em'});
   [card,tab].forEach(x=>{A(x,[{transform:'translateX(-700px) rotate(-3deg)'},{transform:'none'}],800,0,{e:CALM});
     A(x,[{transform:'none',opacity:1},{transform:'translateY(60px) rotate(2deg)',opacity:0}],700,1900,{fill:'forwards',e:CALM});});
   six_plainAt(E,1900);
  }},
 {k:'sn10',tag:'neu',name:'SN10 · Brise',cls:'',head:'Starting Six',
  txt:'Während die Tafel aufgebaut wird, weht eine ruhige Brise ein paar graue Blätter quer durchs Bild.',
  fn(E){
   tafel(E,85); const R=rng(13);
   for(let i=0;i<10;i++){
     const c=['#9A968F','#B9B6B1','#7A7671'][i%3], s=.8+R()*.8;
     const l=svgEl(E.fx,40,24,`<path d="M2 12 Q20 -6 38 12 Q20 30 2 12 Z" fill="${c}"/><path d="M4 12 L36 12" stroke="#ECEAE5" stroke-width="1.5"/>`,{left:0,top:0});
     const y0=40+R()*420, d=3000+R()*1400, kf=[];
     for(let k=0;k<=8;k++){const f=k/8; kf.push({offset:f,transform:`translate(${(-60+f*1140).toFixed(0)}px,${(y0+Math.sin(f*Math.PI*2+i)*40+f*60).toFixed(0)}px) rotate(${(f*360*(i%2?1:-1)+i*30).toFixed(0)}deg) scale(${s.toFixed(2)})`});}
     A(l,kf,d,R()*1200,{e:'linear',fill:'both'});
     A(l,[{opacity:1},{opacity:0}],1,4800,{fill:'forwards',e:'linear'});
   }
  }},
 {k:'sn11',tag:'neu',name:'SN11 · Schneegestöber',cls:'',head:'Starting Six',
  txt:'Ein leichtes, flaches Schneegestöber in Grau und Weiss, kühl und ruhig. Die Grafik blendet schlicht ein, nach rund 5 s ist der Schnee weg.',
  fn(E){
   six_plainAt(E,200,1300); const R=rng(31);
   for(let i=0;i<80;i++){
     const sz=5+R()*7, c=i%3?'#ffffff':'#B9B6B1';
     const f=div(E.fx,{left:0,top:0,width:sz+'px',height:sz+'px',borderRadius:'50%',background:c,boxShadow:c==='#ffffff'?'0 0 0 1px #0000001f':'none'});
     const x0=R()*1100-40, d=2600+R()*1800, sway=(R()-.5)*60, kf=[];
     for(let k=0;k<=6;k++){const q=k/6; kf.push({offset:q,transform:`translate(${(x0+Math.sin(q*Math.PI*2+i)*sway-q*60).toFixed(0)}px,${(-20+q*600).toFixed(0)}px)`});}
     A(f,kf,d,R()*2000,{e:'linear',fill:'both'});
   }
  }},
 {k:'sn12',tag:'neu',name:'SN12 · Notizblock',cls:'',head:'Starting Six',
  txt:'Tafel-Aufbau, dazu wird «Starting Six» mit einem grauen Bleistiftstrich unterstrichen, der danach wieder verschwindet.',
  fn(E){
   const T=tafel(E,85), fs=parseFloat(E.head.style.fontSize)||100, last=E.letters[E.letters.length-1];
   const w=last.offsetLeft+last.offsetWidth, y=E.head.offsetTop+fs*1.08;
   const s=svgEl(E.fx,w+20,40,`<path d="M4 22 C ${w*.2} 10, ${w*.4} 32, ${w*.6} 18 S ${w*.9} 12, ${w+10} 24" fill="none" stroke="#7A7671" stroke-width="5" stroke-linecap="round" pathLength="100" stroke-dasharray="100 100"/>`,{left:E.head.offsetLeft+'px',top:y+'px'});
   A(s.querySelector('path'),[{strokeDashoffset:100},{strokeDashoffset:0}],900,T-300,{e:'cubic-bezier(.4,0,.3,1)'});
   A(s,[{opacity:1},{opacity:0}],700,T+1600,{fill:'forwards'});
  }},
 {k:'sn13',tag:'neu',name:'SN13 · Formular',cls:'',head:'Starting Six',
  txt:'Dünne graue Linien zeichnen ein Formular, die Angaben werden darauf eingetragen. Danach verschwinden die Linien.',
  fn(E){
   fade(E.apanel,0,1000,'ease-out'); fade(E.awrap,300,1400,'ease-out'); fade(E.tlogo,0,800); fade(E.tname,0,800);
   [300,410,446,516].forEach((y,i)=>{const l=div(E.fx,{left:'40px',top:y+'px',width:'440px',height:'2px',background:'#B9B6B1',transformOrigin:'0 50%'});
     A(l,[{transform:'scaleX(0)'},{transform:'none'}],700,200+i*120,{e:CALM}); A(l,[{opacity:1},{opacity:0}],700,3600,{fill:'forwards'});});
   six_type(E.head,700,1100,12);
   A(E.rule,[{transform:'scaleX(0)'},{transform:'none'}],500,1900,{e:CALM});
   six_type(E.numrow,2100,400,3); six_type(E.first,2400,600,8); six_type(E.last,2900,700,10);
  }},
]});
function six_big(el,f){const s=el.querySelector('svg');['width','height'].forEach(a=>s.setAttribute(a,+s.getAttribute(a)*f));el.style.width=s.getAttribute('width')+'px';el.style.height=s.getAttribute('height')+'px';return el;}
section({id:'bp-heim',side:'home',title:'Best Player Red Ants',mood:'sehr gut, feiern',mc:'good',
 txt:'Gefeiert wie ein Tor, aber in Beige/Gold, damit man es nicht mit einem Tor verwechselt.',
 vars:[
  {k:'bp1',tag:'bisher',name:'BP1 · Gold-Konfetti',cls:'bp',head:'Best Player',txt:'Beige Welle und Konfetti, die Schwester von B4.',fn(E){ const S=wave(E); confetti(E,S-80,['#E6DAB0','#ffffff','#E6DAB0','#7A0B0F','#E6DAB0','#ffffff','#D7262F']); return {j:S+1350,rep:true}; }},
  {k:'bp2',tag:'bisher',name:'BP2 · Doppelwelle Gold',cls:'bp',head:'Best Player',txt:'Bordeaux, dann Beige, Buchstaben stampfen.',fn(E){ const S=wave(E,{double:true,stomp:true,t0:140,C:1050,step:62}); return {j:S+1350,rep:true}; }},
 ]});
section({id:'bp-gast',side:'away',title:'Best Player Gegner',mood:'gut, feiern',mc:'',
 txt:'Respektvoller Applaus: warmer Beige-Akzent, keine Gegnerfarben.',
 vars:[
  {k:'bg1',tag:'bisher',name:'BG1 · Beige-Akzent',cls:'bpg',head:'Best Player',txt:'Leuchtstift-Balken hinter «Best Player».',fn(E){ const T=tafel(E,90); A(E.hl,[{clipPath:'inset(0 100% 0 0)'},{clipPath:'inset(0 0% 0 0)'}],800,T-50,{e:CALM}); }},
  {k:'bg2',tag:'bisher',name:'BG2 · Leiser Applaus',cls:'bpg',head:'Best Player',txt:'Plus ein paar langsame Papierschnipsel.',fn(E){ const T=tafel(E,90); A(E.hl,[{clipPath:'inset(0 100% 0 0)'},{clipPath:'inset(0 0% 0 0)'}],800,T-50,{e:CALM}); paper(E,T+200); }},
 ]});
(function(){
const GO='#B39C5B',SA='#E6DAB0',BD='#7A0B0F',RD='#D7262F',WH='#fff',INK='#1d1818',G2='#D6C48C';
const GR1='#55524E',GR2='#7A7671',GR3='#A9A59F',GR4='#D9D7D3';
const GOLDS=['#E6DAB0','#ffffff','#B39C5B','#7A0B0F','#E6DAB0','#D6C48C','#ffffff'];
const OUT=(el,t,d=450)=>A(el,[{opacity:1},{opacity:0}],d,t,{fill:'forwards',e:'ease-in'});
const IN=(el,t,d=300)=>A(el,[{opacity:0},{opacity:1}],d,t,{e:'ease-out'});
const pop=(el,t,d=560,r=-25)=>A(el,[{opacity:0,transform:`scale(.2) rotate(${r}deg)`},{opacity:1,transform:'scale(1.12) rotate(4deg)',offset:.65},{opacity:1,transform:'none'}],d,t);
const popOut=(el,t,d=380)=>A(el,[{opacity:1,transform:'none'},{opacity:0,transform:'scale(.3) rotate(20deg)'}],d,t,{fill:'forwards',e:'cubic-bezier(.6,0,.8,.4)'});
function starPts(cx,cy,r1,r2,n=5,rot=-90){const p=[];for(let i=0;i<n*2;i++){const r=i%2?r2:r1,a=(rot+i*180/n)*Math.PI/180;p.push((cx+r*Math.cos(a)).toFixed(1)+','+(cy+r*Math.sin(a)).toFixed(1));}return p.join(' ');}
const fb='style="transform-box:fill-box;transform-origin:center"';
const pW=E=>E.pwrap.offsetWidth||440;
const pX=E=>pW(E)/2;
const P=(t0)=>({t0,C:t0+650});
const fin=S=>({j:S+1350,rep:true});
function crown(parent,w=130,css){
  return svgEl(parent,w,w*.7,`<g transform="scale(${w/130})"><polygon points="6,84 6,30 35,54 65,8 95,54 124,30 124,84" fill="${SA}" stroke="${GO}" stroke-width="5" stroke-linejoin="round"/>
   <rect x="6" y="70" width="118" height="15" fill="${GO}"/><circle cx="6" cy="28" r="8" fill="${BD}"/><circle cx="65" cy="8" r="9" fill="${BD}"/><circle cx="124" cy="28" r="8" fill="${BD}"/>
   <circle cx="40" cy="77" r="4" fill="${WH}"/><circle cx="65" cy="77" r="4" fill="${RD}"/><circle cx="90" cy="77" r="4" fill="${WH}"/></g>`,css);
}
function medal(parent,css,silver){
  const c1=silver?GR4:SA,c2=silver?GR3:GO,rib=silver?GR2:BD,rib2=silver?GR3:RD,tc=silver?GR1:BD;
  return svgEl(parent,130,200,`<polygon points="25,0 60,0 75,80 50,90" fill="${rib}"/><polygon points="105,0 70,0 55,80 80,90" fill="${rib}"/>
   <polygon points="38,0 47,0 62,84 55,86" fill="${rib2}"/><polygon points="92,0 83,0 68,84 75,86" fill="${rib2}"/>
   <circle cx="65" cy="135" r="58" fill="${c2}"/><circle cx="65" cy="135" r="46" fill="${c1}"/>
   ${silver?`<polygon points="${starPts(65,135,28,12)}" fill="${SA}" stroke="${GO}" stroke-width="2"/>`:`<text x="62" y="160" text-anchor="middle" font-family="Poppins" font-weight="900" font-style="italic" font-size="72" fill="${tc}">1</text>`}`,css);
}
function rosette(parent,size,css,grey){
  const n=24,p=[];for(let i=0;i<n*2;i++){const r=i%2?50:60,a=i*Math.PI/n;p.push((65+r*Math.cos(a)).toFixed(1)+','+(65+r*Math.sin(a)).toFixed(1));}
  const f=grey?SA:SA, ring=grey?GR3:GO, rib=grey?GR2:BD, tx=grey?GR1:BD;
  return svgEl(parent,size,size*1.45,`<g transform="scale(${size/130})"><polygon points="40,100 20,185 45,170 60,190 65,110" fill="${rib}"/><polygon points="90,100 110,185 85,170 70,190 65,110" fill="${rib}"/>
   <polygon points="${p.join(' ')}" fill="${f}" stroke="${ring}" stroke-width="3"/><circle cx="65" cy="65" r="38" fill="${WH}" stroke="${ring}" stroke-width="3"/>
   ${grey?`<polygon points="${starPts(65,66,22,9)}" fill="${GO}"/>`:`<text x="63" y="88" text-anchor="middle" font-family="Poppins" font-weight="900" font-style="italic" font-size="62" fill="${tx}">1</text>`}</g>`,css);
}
const H=[
 {k:'bp3',tag:'mutig',name:'BP3 · Krone',txt:'Nach der Welle fällt eine flache Krone von oben und landet schräg auf dem Namensschild. Sie wackelt kurz, bleibt ein paar Sekunden und hebt dann wieder ab.',
  fn(E){ const S=wave(E), nb=E.namebox, x=nb.offsetLeft+Math.min(nb.offsetWidth,300)/2-85, y=nb.offsetTop-108;
   const c=crown(E.fx,170,{left:x+'px',top:y+'px',transformOrigin:'50% 100%'});
   A(c,[{transform:'translateY(-620px) rotate(-30deg)'},{transform:'translateY(0) rotate(-14deg)',offset:.62,easing:'cubic-bezier(.2,.8,.3,1)'},{transform:'translateY(-26px) rotate(-4deg)',offset:.78,easing:'cubic-bezier(.6,0,.8,.4)'},{transform:'rotate(-10deg)'}],900,S+650,{e:'linear'});
   A(c,[{transform:'rotate(-10deg)'},{transform:'rotate(-4deg)'},{transform:'rotate(-12deg)'},{transform:'rotate(-8deg)'}],700,S+1600,{fill:'none',e:'ease-in-out'});
   A(c,[{opacity:1,transform:'rotate(-8deg)'},{opacity:0,transform:'translateY(-260px) rotate(10deg)'}],700,S+4300,{fill:'forwards',e:'cubic-bezier(.6,0,.8,.4)'});
   return {j:S+1600,rep:true}; }},
 {k:'bp4',tag:'neu',name:'BP4 · Lorbeerkranz',txt:'Um die Rückennummer zeichnet sich Blatt für Blatt ein goldener Lorbeerkranz. Nach ein paar Sekunden löst er sich wieder auf.',
  fn(E){ const S=wave(E), n=E.num, cx=n.offsetLeft+n.offsetWidth/2+4, cy=n.offsetTop+n.offsetHeight/2+8, rx=n.offsetWidth/2+34, ry=86;
   let leaves='', stems='';
   [-1,1].forEach(s=>{ let d='';
     for(let i=0;i<=8;i++){ const a=(90+s*(18+i*18))*Math.PI/180, x=cx+rx*Math.cos(a), y=cy+ry*Math.sin(a), tang=Math.atan2(ry*Math.cos(a),-rx*Math.sin(a))*180/Math.PI;
       d+=(i?' L':'M')+x.toFixed(1)+' '+y.toFixed(1);
       [-1,1].forEach(o=>{ leaves+=`<ellipse class="lf" cx="${(x+o*9*Math.cos(a)).toFixed(1)}" cy="${(y+o*9*Math.sin(a)).toFixed(1)}" rx="17" ry="7" fill="${o<0?GO:SA}" transform="rotate(${(tang+o*28+(s<0?180:0)).toFixed(0)} ${(x+o*9*Math.cos(a)).toFixed(1)} ${(y+o*9*Math.sin(a)).toFixed(1)})" data-i="${i}"/>`; }); }
     stems+=`<path d="${d}" fill="none" stroke="${GO}" stroke-width="5" stroke-linecap="round" pathLength="1" stroke-dasharray="1" stroke-dashoffset="1" class="st"/>`; });
   const sv=svgEl(E.fx,1024,576,stems+leaves,{left:0,top:0});
   sv.querySelectorAll('.st').forEach(p=>A(p,[{strokeDashoffset:1},{strokeDashoffset:0}],900,S+500,{e:CALM}));
   sv.querySelectorAll('.lf').forEach(l=>A(l,[{opacity:0},{opacity:1}],200,S+520+ +l.dataset.i*95,{e:'ease-out'}));
   OUT(sv,S+4600,600); return fin(S); }},
 {k:'bp5',tag:'neu',name:'BP5 · Medaille',txt:'Eine goldene Medaille am Bordeaux-Band fliegt herein und bleibt auf dem Trikot hängen, wie bei einer Siegerehrung. Nach rund 3 s schwingt sie wieder weg.',
  fn(E){ const S=wave(E), x=pX(E)-65;
   const m=medal(E.fx,{left:x+'px',top:'310px',transformOrigin:'50% 0'});
   A(m,[{opacity:0,transform:'translate(520px,-380px) rotate(60deg) scale(.6)'},{opacity:1,transform:'translate(0,0) rotate(-14deg) scale(1.05)',offset:.6},{opacity:1,transform:'rotate(8deg)',offset:.78},{opacity:1,transform:'rotate(-4deg)',offset:.9},{opacity:1,transform:'none'}],1100,S+500,{e:'cubic-bezier(.3,.7,.3,1)'});
   A(m,[{opacity:1,transform:'none'},{opacity:0,transform:'translate(-120px,-420px) rotate(-50deg) scale(.6)'}],600,S+4200,{fill:'forwards',e:'cubic-bezier(.6,0,.8,.4)'});
   return {j:S+1700,rep:true}; }},
 {k:'bp6',tag:'mutig',name:'BP6 · Siegertreppchen',txt:'Vorspann: Ein Podest mit 2, 1 und 3 wächst aus dem Boden, auf der «1» landet ein Stern. Dann spült die beige Welle alles weg und die Grafik baut sich auf.',
  fn(E){ const B0=531, cols=[[300,150,'2',G2],[430,220,'1',SA],[560,110,'3','#E9E4D6']];
   cols.forEach(([x,h,t,c],i)=>{ const d=div(E.fx,{left:x+'px',top:(B0-h)+'px',width:'130px',height:h+'px',background:c,borderTop:`8px solid ${GO}`,display:'flex',justifyContent:'center',paddingTop:'10px'},
       `<span style="position:relative;font:italic 900 ${t==='1'?78:58}px/1 var(--font);color:${BD}">${t}</span>`);
     A(d,[{transform:'translateY(110%)'},{transform:'translateY(-8px)',offset:.75},{transform:'none'}],520,80+[1,0,2][i]*150);
     OUT(d,1900,200); });
   const st=svgEl(E.fx,90,90,`<polygon points="${starPts(45,45,44,19)}" fill="${BD}"/>`,{left:'450px',top:(B0-220-110)+'px'});
   A(st,[{opacity:0,transform:'translateY(-400px) rotate(-180deg)'},{opacity:1,transform:'translateY(0) rotate(0)',offset:.7},{opacity:1,transform:'scale(1.25)',offset:.85},{opacity:1,transform:'none'}],700,650,{e:'cubic-bezier(.3,.7,.3,1)'});
   OUT(st,1900,200);
   const S=wave(E,P(1500)); return fin(S); }},
 {k:'bp7',tag:'mutig',name:'BP7 · Strahlenkranz',txt:'Hinter der Spielerin dreht sich ein flacher Comic-Strahlenkranz in Beige, wie bei einer Heldin. Er verblasst nach rund 4 s.',
  fn(E){ const S=wave(E), cx=pX(E), cy=360, n=28; let p='';
   for(let i=0;i<n;i+=2){ const a1=i/n*Math.PI*2,a2=(i+1)/n*Math.PI*2; p+=`<polygon points="0,0 ${(900*Math.cos(a1)).toFixed(0)},${(900*Math.sin(a1)).toFixed(0)} ${(900*Math.cos(a2)).toFixed(0)},${(900*Math.sin(a2)).toFixed(0)}" fill="${SA}"/>`; }
   const r=svgEl(E.fxb,1,1,`<g>${p}</g>`,{left:cx+'px',top:cy+'px'});
   A(r,[{opacity:0,transform:'scale(.2) rotate(-20deg)'},{opacity:.75,transform:'scale(1) rotate(0deg)',offset:.12},{opacity:.75,transform:'rotate(25deg)',offset:.85},{opacity:0,transform:'rotate(30deg)'}],5200,S-200,{e:'linear'});
   return fin(S); }},
 {k:'bp8',tag:'neu',name:'BP8 · Sternstempel',txt:'Ein grosser Bordeaux-Stern mit «Nº 1» wird rechts wie ein Stempel auf die Grafik geknallt, mit kleinem Kamera-Ruck. Er bleibt kurz und verschwindet dann.',
  fn(E){ const S=wave(E);
   const s=svgEl(E.fx,240,240,`<polygon points="${starPts(120,120,118,58)}" fill="${BD}"/><polygon points="${starPts(120,120,98,48)}" fill="none" stroke="${SA}" stroke-width="4"/>
     <text x="120" y="140" text-anchor="middle" font-family="Poppins" font-weight="900" font-style="italic" font-size="56" fill="${WH}">Nº1</text>`,{left:'660px',top:'210px'});
   A(s,[{opacity:0,transform:'scale(3) rotate(-40deg)'},{opacity:1,transform:'scale(.92) rotate(-8deg)',offset:.7},{opacity:1,transform:'rotate(-10deg)'}],420,S+300,{e:'cubic-bezier(.5,0,.7,.4)'});
   kick(E,S+600,.7);
   popOut(s,S+3000,420); return {j:S+1500,rep:true}; }},
 {k:'bp9',tag:'neu',name:'BP9 · Sternschnuppe',txt:'Zwei flache, goldene Sternschnuppen ziehen quer über die Grafik, eine grosse und eine kleine. Danach ist der Himmel wieder leer.',
  fn(E){ const S=wave(E);
   const one=(t,sc,y0,y1,dur)=>{ const g=svgEl(E.fx,360,60,`<defs><linearGradient id="bpxg${t}" x1="0" x2="1"><stop offset="0" stop-color="${SA}" stop-opacity="0"/><stop offset="1" stop-color="${SA}"/></linearGradient></defs>
       <polygon points="0,30 300,14 300,46" fill="url(#bpxg${t})"/><polygon points="${starPts(318,30,30,13)}" fill="${SA}" stroke="${GO}" stroke-width="3"/>`,{left:0,top:0,transformOrigin:'318px 30px'});
     const ang=Math.atan2(y1-y0,1500)*180/Math.PI;
     A(g,[{opacity:1,transform:`translate(-400px,${y0}px) rotate(${ang}deg) scale(${sc})`},{opacity:1,transform:`translate(1100px,${y1}px) rotate(${ang}deg) scale(${sc})`}],dur,t,{e:'cubic-bezier(.4,0,.7,1)',fill:'both'});
     A(g,[{opacity:1},{opacity:0}],1,t+dur,{fill:'forwards',e:'linear'}); };
   one(S+250,1,-40,300,1000); one(S+1500,.6,40,240,800);
   return fin(S); }},
 {k:'bp10',tag:'mutig',name:'BP10 · Roter Teppich',txt:'Vorspann: Ein roter Teppich mit beigen Kanten rollt quer durchs Bild aus. Dann kommt die beige Welle und die Grafik baut sich auf.',
  fn(E){ const c=div(E.fx,{left:0,top:'360px',width:'1024px',height:'150px',background:RD,borderTop:`10px solid ${SA}`,borderBottom:`10px solid ${SA}`});
   A(c,[{clipPath:'inset(0 100% 0 0)'},{clipPath:'inset(0 0% 0 0)'}],900,150,{e:'cubic-bezier(.3,.1,.3,1)'});
   const roll=div(E.fx,{left:'-20px',top:'350px',width:'44px',height:'170px',background:BD,borderRadius:'22px',borderTop:`10px solid ${SA}`,borderBottom:`10px solid ${SA}`});
   A(roll,[{transform:'translateX(0)'},{transform:'translateX(1080px)'}],900,150,{e:'cubic-bezier(.3,.1,.3,1)'});
   const t=txt(E.fx,'Best Player',{left:'0',width:'1024px',textAlign:'center',top:'394px',fontSize:'64px',color:WH,letterSpacing:'-.01em'});
   A(t,[{opacity:0,transform:'translateY(20px)'},{opacity:1,transform:'none'}],360,800);
   [c,roll,t].forEach(x=>OUT(x,1700,150));
   const S=wave(E,P(1500)); return fin(S); }},
 {k:'bp11',tag:'neu',name:'BP11 · Zielerfassung',txt:'Vier goldene Ecken fahren von den Bildrändern auf die Spielerin zu, eine Scanlinie läuft über das Foto und ein Schild «Ziel erfasst» erscheint. Wie im Videospiel, aber flach.',
  fn(E){ const S=wave(E), w=pW(E), x0=24, x1=w-24, y0=130, y1=500, L=46, T=7;
   const corners=[[x0,y0,'tl'],[x1,y0,'tr'],[x0,y1,'bl'],[x1,y1,'br']];
   corners.forEach(([x,y,k],i)=>{ const d=div(E.fx,{left:(k[1]==='l'?x:x-L)+'px',top:(k[0]==='t'?y:y-L)+'px',width:L+'px',height:L+'px',
       borderTop:k[0]==='t'?`${T}px solid ${SA}`:'none',borderBottom:k[0]==='b'?`${T}px solid ${SA}`:'none',borderLeft:k[1]==='l'?`${T}px solid ${SA}`:'none',borderRight:k[1]==='r'?`${T}px solid ${SA}`:'none'});
     const fx=k[1]==='l'?-x:1024-x, fy=k[0]==='t'?-y:576-y;
     A(d,[{opacity:0,transform:`translate(${fx}px,${fy}px)`},{opacity:1,transform:'translate(0,0)',offset:.8},{opacity:1,transform:'scale(1)'}],560,S+300+i*40,{e:'cubic-bezier(.2,.8,.3,1)'});
     A(d,[{transform:'none'},{transform:`translate(${k[1]==='l'?-8:8}px,${k[0]==='t'?-8:8}px)`},{transform:'none'}],260,S+1500,{fill:'none',e:'ease-in-out'});
     OUT(d,S+3600,300); });
   const ln=div(E.fx,{left:x0+'px',top:y0+'px',width:(x1-x0)+'px',height:'4px',background:SA});
   A(ln,[{opacity:1,transform:'translateY(0)'},{opacity:1,transform:`translateY(${y1-y0}px)`,offset:.5},{opacity:1,transform:'translateY(0)'}],1100,S+850,{e:'ease-in-out',fill:'none'});
   A(ln,[{opacity:0},{opacity:0}],1,0,{fill:'both'}); A(ln,[{opacity:1},{opacity:1}],1100,S+850,{fill:'none'});
   const lab=txt(E.fx,'Ziel erfasst ✓',{left:(x1+14)+'px',top:'206px',fontSize:'24px',fontStyle:'normal',fontWeight:800,color:BD,background:SA,padding:'6px 12px'});
   A(lab,[{opacity:0,clipPath:'inset(0 100% 0 0)'},{opacity:1,clipPath:'inset(0 0% 0 0)'}],380,S+1950,{e:CALM});
   OUT(lab,S+3600,300); return {j:S+2400,rep:true}; }},
 {k:'bp12',tag:'mutig',name:'BP12 · Blitzlicht',txt:'Wie auf dem roten Teppich: Nach dem Aufbau blitzen mehrere Fotokameras kurz hintereinander, dazu Sucher-Ecken um die Spielerin. Danach Jubel.',
  fn(E){ const S=wave(E), fl=div(E.fx,{inset:0,background:WH});
   A(fl,[{opacity:0},{opacity:0}],1,0,{fill:'both'});
   [[S+250,.85],[S+620,.6],[S+800,.75],[S+1350,.55],[S+1520,.8]].forEach(([t,o])=>A(fl,[{opacity:0},{opacity:o,offset:.15},{opacity:0}],230,t,{fill:'none',e:'ease-out'}));
   const w=pW(E); [[30,140],[w-30,140]].forEach(([x,y],i)=>{ const d=div(E.fx,{left:(i?x-54:x)+'px',top:y+'px',width:'54px',height:'54px',borderTop:`5px solid ${WH}`,[i?'borderRight':'borderLeft']:`5px solid ${WH}`});
     A(d,[{opacity:0},{opacity:1}],150,S+200,{}); OUT(d,S+2000,300); });
   return {j:S+2100,rep:true}; }},
 {k:'bp13',tag:'mutig',name:'BP13 · High Score',txt:'Rechts klappt eine Bordeaux-Tafel «High Score» auf, die Zahlen rattern wie an einem Spielautomaten auf 1 000 000. Dann klappt sie weg und gibt die Sponsoren frei.',
  fn(E){ const S=wave(E);
   const b=div(E.fx,{left:'572px',top:'214px',width:'420px',height:'150px',background:BD,borderRadius:'10px',border:`4px solid ${SA}`,padding:'12px 22px'});
   txt(b,'High Score',{left:'24px',top:'14px',fontSize:'28px',color:SA,fontStyle:'normal',letterSpacing:'.08em',position:'absolute'});
   const digits='1000000'; const cw=50, top=58;
   [...digits].forEach((d,i)=>{ const col=div(b,{left:(24+i*cw+(i>0?10:0)+(i>3?10:0))+'px',top:top+'px',width:cw+'px',height:'70px',overflow:'hidden'});
     const strip=div(col,{left:0,top:0,width:cw+'px',display:'flex',flexDirection:'column'},Array.from({length:20},(_,k)=>`<span style="position:relative;display:block;height:70px;font:italic 900 64px/70px var(--font);color:${WH};text-align:center">${k%10}</span>`).join(''));
     A(strip,[{transform:'translateY(0)'},{transform:`translateY(${-(10+ +d)*70}px)`}],900+i*170,S+500,{e:'cubic-bezier(.2,.7,.2,1)'}); });
   A(b,[{transform:'scaleY(0)',opacity:0},{transform:'scaleY(1)',opacity:1}],320,S+250,{e:EO});
   A(b,[{transform:'none',opacity:1},{transform:'translateX(480px)',opacity:1}],450,S+3800,{fill:'forwards',e:'cubic-bezier(.6,0,.8,.4)'});
   return {j:S+2300,rep:true}; }},
 {k:'bp14',tag:'mutig',name:'BP14 · Münzwurf',txt:'Vorspann: Eine goldene Münze mit «1» wird hochgeworfen, dreht sich in der Luft und landet in der Mitte. Dann die beige Welle.',
  fn(E){ const c=svgEl(E.fx,170,170,`<circle cx="85" cy="85" r="82" fill="${GO}"/><circle cx="85" cy="85" r="66" fill="${SA}"/><circle cx="85" cy="85" r="66" fill="none" stroke="${G2}" stroke-width="4" stroke-dasharray="6 8"/>
     <text x="80" y="118" text-anchor="middle" font-family="Poppins" font-weight="900" font-style="italic" font-size="96" fill="${BD}">1</text>`,{left:'427px',top:'0px'});
   const kf=[]; for(let i=0;i<=16;i++){const f=i/16, y=620-1600*f+1300*f*f, sx=Math.cos(f*Math.PI*6); kf.push({offset:f,transform:`translateY(${(y-85).toFixed(0)}px) scaleX(${(Math.abs(sx)<.08?.08*Math.sign(sx||1):sx).toFixed(2)})`});}
   A(c,kf,1100,100,{e:'linear'});
   A(c,[{transform:'translateY(235px) scaleX(1)'},{transform:'translateY(225px) scaleX(1) rotate(-6deg)'},{transform:'translateY(235px) scaleX(1) rotate(3deg)'},{transform:'translateY(235px) scaleX(1)'}],380,1200,{fill:'forwards',e:'ease-out'});
   OUT(c,1850,150);
   const S=wave(E,P(1650)); return fin(S); }},
 {k:'bp15',tag:'neu',name:'BP15 · Goldfahnen',txt:'Wie die Fahnen beim Tor, aber in Beige, Gold und Weiss, und zweimal: einmal beim Einrasten der Banderole, einmal zum Jubel zurück.',
  fn(E){ const S=wave(E);
   const mk=(t,dir)=>[[250,46,SA],[318,14,GO],[346,26,WH]].forEach(([y,h,c],i)=>{ const d=div(E.fxb,{left:'-60px',top:y+'px',width:'1240px',height:h+'px',background:c,transformOrigin:'0 50%'});
     A(d,[{opacity:1,transform:`rotate(-4deg) translateX(${-1320*dir}px)`},{opacity:1,transform:`rotate(-4deg) translateX(${1320*dir}px)`}],760,t+i*90,{fill:'both',e:'cubic-bezier(.6,.05,.35,1)'});
     A(d,[{opacity:1},{opacity:0}],1,t+i*90+760,{fill:'forwards',e:'linear'}); });
   mk(S-60,1); mk(S+1250,-1); return fin(S); }},
 {k:'bp16',tag:'mutig',name:'BP16 · Konfetti-Kanonen',txt:'Links und rechts fahren zwei Konfetti-Kanonen hoch und schiessen goldenes Konfetti in hohem Bogen über das Bild. Danach verschwinden sie wieder.',
  fn(E){ const S=wave(E), R=rng(23);
   [[60,1],[964,-1]].forEach(([x,s],ci)=>{ const can=div(E.fx,{left:(x-30)+'px',top:'420px',width:'60px',height:'130px',background:BD,borderRadius:'10px 10px 4px 4px',borderTop:`12px solid ${SA}`,transformOrigin:'50% 100%'});
     A(can,[{transform:`translateY(200px) rotate(${s*22}deg)`},{transform:`translateY(0) rotate(${s*22}deg)`}],400,S-150,{});
     A(can,[{transform:`rotate(${s*22}deg)`},{transform:`translateY(18px) rotate(${s*22}deg)`,offset:.2},{transform:`rotate(${s*22}deg)`}],420,S+250,{fill:'none'});
     A(can,[{transform:`rotate(${s*22}deg)`},{transform:`translateY(220px) rotate(${s*22}deg)`}],400,S+1700,{fill:'forwards',e:'cubic-bezier(.6,0,.8,.4)'});
     for(let i=0;i<55;i++){ const p=div(E.fx,{left:0,top:0,width:(12+R()*12|0)+'px',height:(7+R()*6|0)+'px',background:GOLDS[i%GOLDS.length]});
       const vy=1650+R()*450, g=vy+250+R()*150, vx=(120+R()*520)*s, x0=x+s*40, y0=440, r0=R()*360, rs=(R()<.5?-1:1)*(400+R()*600), d=1700+R()*700, kf=[];
       for(let k=0;k<=12;k++){const f=k/12; kf.push({offset:f,transform:`translate(${(x0+vx*f).toFixed(0)}px,${(y0-vy*f+g*f*f).toFixed(0)}px) rotate(${(r0+rs*f).toFixed(0)}deg) scaleX(${k%2?-.4:1})`});}
       A(p,kf,d,S+260+R()*120,{e:'linear'}); } });
   return {j:S+1500,rep:true}; }},
 {k:'bp17',tag:'neu',name:'BP17 · Tickerband',txt:'Ein beiges Laufband «Best Player ★ Best Player ★ …» zieht schräg durchs Bild, wie eine Bandenwerbung. Nach rund 3 s wischt es wieder weg.',
  fn(E){ const S=wave(E);
   const band=div(E.fx,{left:'-120px',top:'398px',width:'1300px',height:'52px',background:SA,transform:'rotate(-4deg)',overflow:'hidden',boxShadow:'0 8px 18px -10px #7A0B0F'});
   const inner=txt(band,('Best Player ★ ').repeat(14),{left:0,top:'9px',fontSize:'32px',color:BD});
   A(inner,[{transform:'translateX(0)'},{transform:'translateX(-1100px)'}],4400,S+300,{e:'linear'});
   A(band,[{clipPath:'inset(0 100% 0 0)'},{clipPath:'inset(0 0% 0 0)'}],420,S+300,{e:CALM});
   A(band,[{clipPath:'inset(0 0% 0 0)'},{clipPath:'inset(0 0% 0 100%)'}],420,S+3600,{fill:'forwards',e:CALM});
   return fin(S); }},
 {k:'bp18',tag:'neu',name:'BP18 · Rosette',txt:'Eine beige Rosette mit «1» und Bordeaux-Bändern ploppt auf die Schulter der Spielerin, wie ein Preis an der Viehschau. Nach rund 3 s ploppt sie wieder weg.',
  fn(E){ const S=wave(E), x=Math.min(pW(E)-150,pX(E)+60);
   const r=rosette(E.fx,120,{left:x+'px',top:'300px',transformOrigin:'50% 30%'});
   pop(r,S+500,600,-40);
   A(r,[{transform:'none'},{transform:'rotate(-8deg)'},{transform:'rotate(5deg)'},{transform:'none'}],800,S+1600,{fill:'none',e:'ease-in-out'});
   popOut(r,S+4000,400); return {j:S+1600,rep:true}; }},
 {k:'bp19',tag:'mutig',name:'BP19 · Ballons',txt:'Flache Ballons in Beige, Bordeaux, Rot und Weiss steigen von unten durchs Bild auf, mit Schnur und leichtem Schaukeln. Nach rund 4 s sind sie oben raus.',
  fn(E){ const S=wave(E), R=rng(41), cols=[SA,BD,WH,RD,SA,G2];
   for(let i=0;i<12;i++){ const c=cols[i%cols.length], w=54+R()*18, x=40+i*80+R()*40, b=svgEl(E.fx,w,w*1.3+90,`<path d="M${w/2} ${w*1.25} q -10 30 6 55 t -4 34" stroke="${GR2}" stroke-width="2" fill="none"/>
       <ellipse cx="${w/2}" cy="${w*.62}" rx="${w/2}" ry="${w*.62}" fill="${c}" stroke="${c===WH?'#d4cfc6':'none'}" stroke-width="2"/><polygon points="${w/2-6},${w*1.27} ${w/2+6},${w*1.27} ${w/2},${w*1.2}" fill="${c}"/>
       <ellipse cx="${w*.34}" cy="${w*.38}" rx="${w*.09}" ry="${w*.16}" fill="#ffffff" opacity=".45"/>`,{left:x+'px',top:'0'});
     const d=3200+R()*1400, sw=(R()-.5)*60, kf=[]; for(let k=0;k<=8;k++){const f=k/8; kf.push({offset:f,transform:`translate(${(Math.sin(f*Math.PI*2+i)*sw).toFixed(0)}px,${(640-(840)*f).toFixed(0)}px) rotate(${(Math.sin(f*Math.PI*2+i)*8).toFixed(1)}deg)`});}
     A(b,kf,d,S+100+R()*900,{e:'linear'}); }
   return fin(S); }},
 {k:'bp20',tag:'mutig',name:'BP20 · Ritterschlag',txt:'Ein Unihockeystock schwingt von oben herein und tippt zweimal auf die Banderole, wie ein Ritterschlag. Dann schwingt er wieder raus und es wird gejubelt.',
  fn(E){ const S=wave(E);
   const st=div(E.fx,{left:'780px',top:'-90px',width:'470px',height:'12px',background:INK,borderRadius:'6px',transformOrigin:'0 50%'},
     `<div style="right:-14px;top:-12px;width:74px;height:34px;background:${WH};border:4px solid ${INK};border-radius:8px 14px 14px 8px;transform:rotate(14deg)"></div><div style="left:0;top:-2px;width:80px;height:16px;background:${BD};border-radius:6px"></div>`);
   const a=(x)=>`rotate(${x}deg)`;
   A(st,[{transform:a(215)},{transform:a(163),offset:.32,easing:'cubic-bezier(.6,0,.9,.5)'},{transform:a(178),offset:.5,easing:'cubic-bezier(.2,.8,.3,1)'},{transform:a(163),offset:.66,easing:'cubic-bezier(.6,0,.9,.5)'},{transform:a(176),offset:.8},{transform:a(220)}],1500,S+400,{e:'linear'});
   [S+880,S+1390].forEach(t=>{ A(E.band,[{transform:B('translateY(0)')},{transform:B('translateY(9px)'),offset:.3},{transform:B('translateY(0)')}],260,t,{fill:'none',e:'ease-out'}); kick(E,t,.35); });
   return {j:S+2000,rep:true}; }},
];
H.forEach(v=>{v.cls='bp';v.head='Best Player';});
section({id:'bp-heim',side:'home',title:'Best Player Red Ants',mood:'sehr gut, feiern',vars:H});
const base=E=>{ const T=tafel(E,90); A(E.hl,[{clipPath:'inset(0 100% 0 0)'},{clipPath:'inset(0 0% 0 0)'}],800,T-50,{e:CALM}); return T; };
const px0=E=>1024-(E.apanel.offsetWidth||480);
const G=[
 {k:'bg3',tag:'neu',name:'BG3 · Spot',txt:'Ein kühler, flacher Lichtkegel fällt von oben auf die Spielerin, wie ein Scheinwerfer. Kein Leuchten, nur eine helle Fläche, die nach rund 4 s wieder ausgeht.',
  fn(E){ const T=base(E), cx=px0(E)+(E.apanel.offsetWidth||480)/2;
   const s=svgEl(E.fxb,1024,576,`<polygon points="${cx-50},0 ${cx+50},0 ${cx+260},560 ${cx-260},560" fill="#ffffff" opacity=".42"/><ellipse cx="${cx}" cy="560" rx="270" ry="34" fill="#ffffff" opacity=".5"/>`,{left:0,top:0});
   A(s,[{opacity:0},{opacity:1,offset:.15},{opacity:1,offset:.85},{opacity:0}],4200,T-300,{e:'linear'}); }},
 {k:'bg4',tag:'neu',name:'BG4 · Händedruck',txt:'Neben dem Namen erscheint ein schlichtes Händedruck-Piktogramm in Grau mit beigen Manschetten und schüttelt zweimal: «Gut gespielt». Dann blendet es aus.',
  fn(E){ const T=base(E);
   const h=svgEl(E.fx,220,120,`<polygon points="0,120 0,86 66,50 82,78" fill="${GR1}"/><polygon points="60,54 74,47 90,73 76,80" fill="${SA}"/>
     <polygon points="220,120 220,86 154,50 138,78" fill="${GR2}"/><polygon points="160,54 146,47 130,73 144,80" fill="${SA}"/>
     <rect x="80" y="42" width="72" height="30" rx="14" fill="${GR2}"/><rect x="104" y="30" width="32" height="13" rx="6.5" fill="${GR2}"/>
     <rect x="74" y="52" width="66" height="34" rx="15" fill="${GR1}"/>
     <path d="M96 58 v22 M110 58 v22 M124 58 v22" stroke="${GR2}" stroke-width="3" stroke-linecap="round"/>`,{left:'262px',top:'318px'});
   A(h,[{opacity:0,clipPath:'inset(0 50% 0 50%)'},{opacity:1,clipPath:'inset(0 0% 0 0%)'}],600,T+700,{e:CALM});
   A(h,[{transform:'none'},{transform:'translateY(-8px)'},{transform:'translateY(6px)'},{transform:'translateY(-6px)'},{transform:'none'}],800,T+1400,{fill:'none',e:'ease-in-out'});
   OUT(h,T+3800,500); }},
 {k:'bg5',tag:'mutig',name:'BG5 · Hut ab',txt:'Über dem Foto senkt sich ein grauer Zylinder mit beigem Band, lüpft sich kurz zum Gruss und schwebt wieder davon. Augenzwinkernd, aber respektvoll.',
  fn(E){ const T=base(E), cx=px0(E)+(E.apanel.offsetWidth||480)/2;
   const h=svgEl(E.fx,150,110,`<rect x="35" y="0" width="80" height="84" rx="6" fill="${GR1}"/><rect x="35" y="58" width="80" height="16" fill="${SA}"/><rect x="0" y="82" width="150" height="16" rx="8" fill="${GR1}"/>`,{left:(cx-75)+'px',top:'14px',transformOrigin:'50% 100%'});
   A(h,[{opacity:0,transform:'translateY(-140px)'},{opacity:1,transform:'none'}],700,T+300,{e:CALM});
   A(h,[{transform:'none'},{transform:'translate(14px,-34px) rotate(16deg)',offset:.4},{transform:'translate(14px,-34px) rotate(16deg)',offset:.6},{transform:'none'}],1100,T+1200,{fill:'none',e:'ease-in-out'});
   A(h,[{opacity:1,transform:'none'},{opacity:0,transform:'translateY(-160px)'}],700,T+3400,{fill:'forwards',e:'ease-in'}); }},
 {k:'bg6',tag:'neu',name:'BG6 · Applaus',txt:'Zwei schlichte Hände-Piktogramme klatschen dreimal, mit kleinen Bewegungsstrichen. Ruhig und freundlich, danach blenden sie aus.',
  fn(E){ const T=base(E);
   const wrap=div(E.fx,{left:'280px',top:'330px',width:'170px',height:'100px'});
   const hand=(x,flip)=>svgEl(wrap,56,86,`<rect x="4" y="22" width="48" height="60" rx="20" fill="${flip?GR1:GR2}"/><rect x="${flip?36:6}" y="2" width="14" height="40" rx="7" fill="${flip?GR1:GR2}"/><rect x="0" y="66" width="56" height="20" fill="${SA}"/>`,{left:x+'px',top:'8px',transformOrigin:'50% 100%'});
   const l=hand(44,0), r=hand(76,1);
   const lines=svgEl(wrap,170,100,`<path d="M58 4 l-8 -10 M85 0 v-12 M112 4 l8 -10" stroke="${GO}" stroke-width="5" stroke-linecap="round"/>`,{left:0,top:'2px'});
   IN(wrap,T+500,400);
   for(let i=0;i<3;i++){ const t=T+900+i*420;
     A(l,[{transform:'translateX(-18px) rotate(-14deg)'},{transform:'none',offset:.5},{transform:'translateX(-18px) rotate(-14deg)'}],400,t,{e:'ease-in-out'});
     A(r,[{transform:'translateX(18px) rotate(14deg)'},{transform:'none',offset:.5},{transform:'translateX(18px) rotate(14deg)'}],400,t,{e:'ease-in-out'});
     A(lines,[{opacity:0},{opacity:1,offset:.5},{opacity:0}],400,t,{e:'linear'}); }
   OUT(wrap,T+3200,500); }},
 {k:'bg7',tag:'neu',name:'BG7 · Daumen hoch',txt:'Oben links auf der Fotofläche ploppt ein beiger Kreis mit grauem Daumen-hoch auf, nickt einmal und verschwindet wieder.',
  fn(E){ const T=base(E);
   const d=svgEl(E.fx,96,96,`<circle cx="48" cy="48" r="46" fill="${SA}"/><rect x="26" y="44" width="40" height="34" rx="8" fill="${GR1}"/><rect x="40" y="18" width="14" height="36" rx="7" fill="${GR1}" transform="rotate(-12 47 36)"/><rect x="16" y="46" width="10" height="30" rx="3" fill="${GR2}"/>`,{left:(px0(E)+28)+'px',top:'24px',transformOrigin:'50% 80%'});
   pop(d,T+400,560,-30);
   A(d,[{transform:'none'},{transform:'rotate(-14deg)'},{transform:'none'}],500,T+1300,{fill:'none',e:'ease-in-out'});
   popOut(d,T+3500,380); }},
 {k:'bg8',tag:'neu',name:'BG8 · Kleine Rosette',txt:'Neben dem Namen ploppt eine kleine beige Rosette mit grauen Bändern und Stern auf, eine leise Auszeichnung. Nach rund 3 s ist sie weg.',
  fn(E){ const T=base(E);
   const r=rosette(E.fx,84,{left:'300px',top:'338px',transformOrigin:'50% 30%'},true);
   pop(r,T+500,600,-30);
   A(r,[{transform:'none'},{transform:'rotate(-6deg)'},{transform:'rotate(4deg)'},{transform:'none'}],900,T+1300,{fill:'none',e:'ease-in-out'});
   popOut(r,T+3600,380); }},
 {k:'bg9',tag:'neu',name:'BG9 · Datenblatt',txt:'Hinter Nummer, Vorname und Name zeichnet sich nacheinander je ein beiges Häkchen, wie auf einer Checkliste. Sachlich und anerkennend. Danach verschwinden sie.',
  fn(E){ const T=base(E), st=E.st, sc=st.getBoundingClientRect().width/1024||1, sr=st.getBoundingClientRect();
   const endX=el=>{const r=document.createRange(); r.selectNodeContents(el); const b=r.getBoundingClientRect(); return Math.min(500,(b.right-sr.left)/sc);};
   const rows=[[E.numrow,382],[E.first,436],[E.last,486]];
   rows.forEach(([el,y],i)=>{ const x=endX(el)+16;
     const c=svgEl(E.fx,40,34,`<path d="M4 18 L15 29 L36 5" fill="none" stroke="${GO}" stroke-width="7" stroke-linecap="round" stroke-linejoin="round" pathLength="1" stroke-dasharray="1" stroke-dashoffset="1" class="ck"/>`,{left:x+'px',top:(y-20)+'px'});
     A(c.querySelector('.ck'),[{strokeDashoffset:1},{strokeDashoffset:0}],380,T+900+i*380,{e:CALM});
     OUT(c,T+3800,500); }); }},
 {k:'bg10',tag:'mutig',name:'BG10 · Fair-Play-Stempel',txt:'Oben rechts wird ein runder, grauer «Fair Play»-Stempel aufgedrückt, leicht schräg. Augenzwinkernd anerkennend, nach rund 3 s blendet er aus.',
  fn(E){ const T=base(E);
   const s=svgEl(E.fx,150,150,`<circle cx="75" cy="75" r="70" fill="#ffffff" fill-opacity=".55" stroke="${GR1}" stroke-width="5"/><circle cx="75" cy="75" r="58" fill="none" stroke="${GR1}" stroke-width="2"/>
     <text x="75" y="70" text-anchor="middle" font-family="Poppins" font-weight="800" font-size="28" fill="${GR1}">FAIR</text><text x="75" y="100" text-anchor="middle" font-family="Poppins" font-weight="800" font-size="28" fill="${GR1}">PLAY</text>
     <polygon points="${starPts(75,30,9,4)}" fill="${GO}"/><polygon points="${starPts(75,122,9,4)}" fill="${GO}"/>`,{left:'850px',top:'14px'});
   A(s,[{opacity:0,transform:'scale(1.8) rotate(-30deg)'},{opacity:1,transform:'scale(.94) rotate(-12deg)',offset:.7},{opacity:1,transform:'rotate(-12deg)'}],380,T+700,{e:'cubic-bezier(.5,0,.7,.4)'});
   OUT(s,T+3900,500); }},
 {k:'bg11',tag:'neu',name:'BG11 · Silbermedaille',txt:'Eine silbergraue Medaille mit beigem Stern schwingt von oben an den linken Rand der Fotofläche und pendelt aus. Ehrung, aber nicht unser Gold.',
  fn(E){ const T=base(E);
   const m=medal(E.fx,{left:(px0(E)+20)+'px',top:'0px',transformOrigin:'50% 0'},true);
   A(m,[{transform:'translateY(-230px) rotate(0)'},{transform:'translateY(0) rotate(14deg)',offset:.45},{transform:'rotate(-9deg)',offset:.65},{transform:'rotate(5deg)',offset:.82},{transform:'none'}],1600,T+300,{e:'ease-out'});
   A(m,[{transform:'none'},{transform:'translateY(-240px)'}],600,T+3800,{fill:'forwards',e:'ease-in'}); }},
 {k:'bg12',tag:'neu',name:'BG12 · Beige-Rahmen',txt:'Um das Foto zeichnet sich langsam ein feiner beiger Rahmen, wie bei einem Ehrenporträt. Nach rund 3 s löst er sich wieder auf.',
  fn(E){ const T=base(E), x=px0(E)+18, w=1024-x-18;
   const f=svgEl(E.fx,1024,576,`<rect x="${x}" y="18" width="${w}" height="494" fill="none" stroke="${SA}" stroke-width="6" pathLength="1" stroke-dasharray="1" stroke-dashoffset="1" class="fr"/>
     <rect x="${x+10}" y="28" width="${w-20}" height="474" fill="none" stroke="${GO}" stroke-width="2" pathLength="1" stroke-dasharray="1" stroke-dashoffset="1" class="fr"/>`,{left:0,top:0});
   f.querySelectorAll('.fr').forEach((r,i)=>A(r,[{strokeDashoffset:1},{strokeDashoffset:0}],1400,T+200+i*300,{e:CALM}));
   OUT(f,T+3900,700); }},
 {k:'bg13',tag:'neu',name:'BG13 · Ein Stern',txt:'Neben dem Vereinsnamen zeichnet sich ein einzelner Stern als Umriss und füllt sich dann beige. Die leiseste Form von Applaus. Danach blendet er aus.',
  fn(E){ const T=base(E);
   const s=svgEl(E.fx,70,70,`<polygon points="${starPts(35,36,32,14)}" fill="${SA}" class="sf"/><polygon points="${starPts(35,36,32,14)}" fill="none" stroke="${GO}" stroke-width="4" stroke-linejoin="round" pathLength="1" stroke-dasharray="1" stroke-dashoffset="1" class="so"/>`,{left:'432px',top:'86px'});
   A(s.querySelector('.so'),[{strokeDashoffset:1},{strokeDashoffset:0}],900,T+300,{e:CALM});
   A(s.querySelector('.sf'),[{opacity:0},{opacity:1}],500,T+1100,{e:'ease-out'});
   A(s,[{transform:'none'},{transform:'scale(1.15) rotate(10deg)'},{transform:'none'}],600,T+1500,{fill:'none',e:'ease-in-out'});
   OUT(s,T+3800,600); }},
];
G.forEach(v=>{v.cls='bpg';v.head='Best Player';});
section({id:'bp-gast',side:'away',title:'Best Player Gegner',mood:'gut, feiern',vars:G});
})();
