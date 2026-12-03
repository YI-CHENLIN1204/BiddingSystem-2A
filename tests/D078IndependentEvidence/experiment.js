// D078 frozen independent scenario diagnostic. Node.js: node experiment.js
function experiment(){
  // Fixed prospective scenario, no D067 outcomes or private data used.
  const factors=[.5,.7,.8,.9,1.1,1.2,1.3,1.5], scopes=["concrete","rebar","selected_price"];
  function rng(seed){let x=seed>>>0;return ()=>{x=(Math.imul(1664525,x)+1013904223)>>>0;return x/4294967296}}
  function build(seed,n,split){
    const rand=rng(seed),u=(a,b)=>a+(b-a)*rand(),pick=a=>a[Math.floor(rand()*a.length)],out=[];
    function takeoff(g,rate=1){
      const {nx,ny,sx,sy,f,h,c,b,d,t,spacing,beamBars,colBars}=g;
      const L=nx*sx+c,W=ny*sy+c,X=sx-c,Y=sy-c,nc=(nx+1)*(ny+1),bx=nx*(ny+1),by=ny*(nx+1),drop=d-t;
      const vol=f*(L*W*t+bx*X*b*drop+by*Y*b*drop+nc*c*c*(h-t));
      const form=f*(L*W-nc*c*c-b*(bx*X+by*Y)+2*(L+W)*t+bx*X*(b+2*drop)+by*Y*(b+2*drop)+nc*4*c*(h-t)-2*(bx+by)*b*drop);
      const cover=.045,run=x=>x-2*cover,cut=x=>run(x)+Math.max(0,Math.ceil((run(x)-.6)/(12-.6))-1)*.6;
      const slab=f*2*((Math.ceil(run(W)/spacing)+1)*cut(L)+(Math.ceil(run(L)/spacing)+1)*cut(W));
      const ties=f*((bx*(Math.ceil(X/.15)+1)+by*(Math.ceil(Y/.15)+1))*(2*(b+d-4*cover)+.26)+nc*(Math.ceil((h-t)/.15)+1)*(4*(c-2*cover)+.26));
      const main=f*(beamBars*(bx*X+by*Y)+nc*colBars*h);
      const kg13=(slab+ties)*.994,kg19=main*2.25;
      // D062 fixed public proxy rates; rate is synthetic uniform coherent repricing, not market estimate.
      const price=(vol*3416.5+kg13*26.76965+kg19*27.81802+form*550.5)*rate;
      if(!(vol>0&&form>0&&kg13>0&&kg19>0))throw Error("invalid schedule");
      return {y:[vol,kg13+kg19,price],area:L*W*f,site:(L+6)*(W+6)};
    }
    for(let use=0;use<2;use++)for(let i=0;i<n;i++){
      // Different from D062: unequal spans, 2–5 grid bays, continuous hypothetical sizes, no mirrored sibling.
      const g={nx:pick([2,3,4,5]),ny:pick([2,3,4,5]),sx:u(4.5,7.5),sy:u(4.5,7.5),f:use?pick([1,2,3,4]):pick([3,4,5,6,7,8]),h:use?u(3.6,4.8):u(3,3.6),c:u(.4,.65),b:u(.28,.42),d:u(.48,.75),t:u(.13,.20),spacing:pick([.15,.175,.20]),beamBars:pick([6,8,10]),colBars:pick([8,12,16])};
      const plan=takeoff(g);
      // Freeze plan separately; final quantities use independent synthetic as-built changes,
      // not quantities reverse engineered from test scores. Tolerances are assumptions, not construction standards.
      const actual={...g,sx:g.sx+u(-.03,.03),sy:g.sy+u(-.03,.03),h:g.h+u(-.04,.04),c:g.c+u(-.015,.015),b:g.b+u(-.012,.012),d:g.d+u(-.018,.018),t:g.t+u(-.008,.008),spacing:g.spacing+u(-.006,.006)};
      const rate=u(.92,1.08),final=takeoff(actual,rate);
      out.push({id:`${split}-${use}-${i}`,use,g,actual,rate,area:plan.area,site:plan.site,f:g.f,plan:plan.y,y:final.y});
    }
    return out;
  }
  const train=build(2026120301,120,"train"),cal=build(2026120302,120,"cal"),test=build(2026120303,240,"test");
  const ids=new Set([...train,...cal,...test].map(x=>x.id));if(ids.size!==960)throw Error("split overlap");
  // Same use, RC, same city/year, no basement; equal historical ages. Frozen JS
  // approximation of product Top8 and weighted step quantile, no DB or actual C#.
  function estimate(x,s){
    const refs=train.filter(z=>z.use===x.use).map(z=>({id:z.id,w:Math.round((45+30*Math.max(0,1-Math.abs(z.area-x.area)/x.area)+10*Math.max(0,1-Math.abs(z.site-x.site)/x.site)+15*Math.max(0,1-.1*Math.abs(z.f-x.f)))*100)/100,v:z.y[s]/z.area*x.area})).sort((a,b)=>b.w-a.w||a.id.localeCompare(b.id)).slice(0,8);
    if(refs.length<5)throw Error("insufficient");
    const a=refs.slice().sort((a,b)=>a.v-b.v),sum=a.reduce((s,z)=>s+z.w,0);
    return [.15,.5,.85].map(p=>{let w=0;for(const z of a){w+=z.w;if(w>=p*sum)return z.v}return a.at(-1).v});
  }
  const score=(y,p)=>Math.abs(Math.log(y/p));
  const q=a=>{const b=a.slice().sort((a,b)=>a-b);const k=Math.ceil((b.length+1)*.95);if(k>b.length)throw Error("insufficient cal");return b[k-1]};
  const thresholds={};
  for(let use=0;use<2;use++)for(let s=0;s<3;s++){
    const c=cal.filter(x=>x.use===use);
    thresholds[`${use}:${s}`]={history:q(c.map(x=>score(x.y[s],estimate(x,s)[1]))),plan:q(c.map(x=>score(x.y[s],x.plan[s])))};
  }
  const results=[];
  for(let s=0;s<3;s++)for(const method of ["A_history_P15_P85","B_calibrated_history","C_independent_plan"]){
    let FP=0,TP=0,by=factors.map(f=>({factor:f,tp:0})),byUse=[{fp:0,tp:0},{fp:0,tp:0}],rows=[];
    for(const x of test){
      const [lo,mid,hi]=estimate(x,s),t=thresholds[`${x.use}:${s}`],y=x.y[s];
      const red=v=>method==="A_history_P15_P85"?v<lo||v>hi:method==="B_calibrated_history"?score(v,mid)>t.history:score(v,x.plan[s])>t.plan;
      const fp=+red(y);FP+=fp;byUse[x.use].fp+=fp;
      const calls=factors.map((f,i)=>{const z=+red(y*f);TP+=z;by[i].tp+=z;byUse[x.use].tp+=z;return z});
      rows.push({id:x.id,control:fp,injections:calls});
    }
    const n=test.length,pos=n*factors.length,rec=TP/pos,fpr=FP/n;
    const wilson=(k,n)=>{let p=k/n,z=1.95996398454,d=1+z*z/n,m=(p+z*z/(2*n))/d,h=z*Math.sqrt(p*(1-p)/n+z*z/(4*n*n))/d;return [m-h,m+h]};
    results.push({scope:scopes[s],method,FP,TN:n-FP,TP,FN:pos-TP,FPR:fpr,recall:rec,precision:TP/(TP+FP),precision_at_10pct:.1*rec/(.1*rec+.9*fpr),fpr_wilson_conditional:wilson(FP,n),by,byUse});
  }
  return {origin:"SYNTHETIC",history_eligible:false,engineering_validated:false,split:{train:train.length,cal:cal.length,test:test.length},thresholds,results};
}
console.log(JSON.stringify(experiment(), null, 2));
