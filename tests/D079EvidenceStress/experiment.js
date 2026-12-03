// D079 frozen stress test based on D078; no threshold fitting.
function experiment(){
  // Fixed prospective scenario, no D067 outcomes or private data used.
  const factors=[.5,.7,.8,.9,1.1,1.2,1.3,1.5], scopes=["concrete","rebar","selected_price"];
  function rng(seed){let x=seed>>>0;return ()=>{x=(Math.imul(1664525,x)+1013904223)>>>0;return x/4294967296}}
  function build(seed,n,split,stress=false){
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
      const scenario=stress?i%7:0;
      const oldPlan=takeoff(g);
      // Approved revision changes explicit geometry before independent final takeoff.
      const revised=stress&&[1,2,5].includes(scenario)?{...g,c:g.c+u(.04,.08),d:g.d+u(.05,.12),t:g.t+u(.02,.05),beamBars:g.beamBars+2,colBars:g.colBars+2,spacing:g.spacing-.02}:g;
      const plan=takeoff(revised);
      // Freeze plan separately; final quantities use independent synthetic as-built changes,
      // not quantities reverse engineered from test scores. Tolerances are assumptions, not construction standards.
      const v=revised;
      const actual={...v,sx:v.sx+u(-.03,.03),sy:v.sy+u(-.03,.03),h:v.h+u(-.04,.04),c:v.c+u(-.015,.015),b:v.b+u(-.012,.012),d:v.d+u(-.018,.018),t:v.t+u(-.008,.008),spacing:v.spacing+u(-.006,.006)};
      const rate=u(.92,1.08)*(stress&&scenario===6?u(1.15,1.25):1),final=takeoff(actual,rate);
      const evidence=scenario===3?null:[2,5].includes(scenario)?oldPlan.y:scenario===4?plan.y.map(y=>y*.8):plan.y;
      const status=scenario===2?["stale","stale","stale"]:scenario===3?["missing","missing","missing"]:scenario===4?["scope_mismatch","scope_mismatch","scope_mismatch"]:scenario===6?["current","current","price_basis_mismatch"]:["current","current","current"];
      out.push({id:`${split}-${use}-${i}`,use,g,revised,actual,rate,area:plan.area,site:plan.site,f:revised.f,plan:plan.y,y:final.y,scenario,evidence,status});
    }
    return out;
  }
  const train=build(2026120301,120,"train"), test=build(2026120304,420,"stress",true);
  const thresholds={"0:0":{"history":0.1968020714305135,"plan":0.03319843861745395},"0:1":{"history":0.19598027810476013,"plan":0.02156984837159823},"0:2":{"history":0.1792839600016948,"plan":0.07545839720995205},"1:0":{"history":0.23102203584739608,"plan":0.03364419588822771},"1:1":{"history":0.19464580505159654,"plan":0.01931127273354187},"1:2":{"history":0.1892678934944956,"plan":0.07843525320829202}};
  const scenarios=["current","approved_revision_current","known_stale","missing","scope_mismatch","undetected_stale","price_basis_mismatch"];
  if(new Set([...train,...test].map(x=>JSON.stringify([x.use,x.g]))).size!==1080)throw Error("duplicate geometry");
  if(new Set([...train,...test].map(x=>x.id)).size!==1080)throw Error("duplicate id");
  function estimate(x,s){
    const refs=train.filter(z=>z.use===x.use).map(z=>({id:z.id,w:Math.round((45+30*Math.max(0,1-Math.abs(z.area-x.area)/x.area)+10*Math.max(0,1-Math.abs(z.site-x.site)/x.site)+15*Math.max(0,1-.1*Math.abs(z.f-x.f)))*100)/100,v:z.y[s]/z.area*x.area})).sort((a,b)=>b.w-a.w||a.id.localeCompare(b.id)).slice(0,8);
    if(refs.length<5)throw Error("insufficient");
    const a=refs.slice().sort((a,b)=>a.v-b.v),sum=a.reduce((s,z)=>s+z.w,0);
    return [.15,.5,.85].map(p=>{let w=0;for(const z of a){w+=z.w;if(w>=p*sum)return z.v}return a.at(-1).v});
  }
  const score=(y,p)=>Math.abs(Math.log(y/p));

  const methods=["A_history","B_calibrated_history","C_naive_plan","D_gated_plan","E_gated_plus_B_fallback"];
  const counts=()=>({TP:0,FP:0,TN:0,FN:0,AP:0,AN:0,fallbackControls:0,fallbackInjections:0});
  function add(c,positive,red,fallback){if(fallback)c[positive?"fallbackInjections":"fallbackControls"]++;c[red===null?(positive?"AP":"AN"):red?(positive?"TP":"FP"):(positive?"FN":"TN")]++}
  function finish(c){const pos=c.TP+c.FN+c.AP,neg=c.FP+c.TN+c.AN,n=pos+neg;return {...c,recall_all:c.TP/pos,recall_decided:c.TP+c.FN?c.TP/(c.TP+c.FN):null,FPR_all:c.FP/neg,FPR_decided:c.FP+c.TN?c.FP/(c.FP+c.TN):null,FPR_worst:(c.FP+c.AN)/neg,precision:c.TP+c.FP?c.TP/(c.TP+c.FP):null,coverage:1-(c.AP+c.AN)/n,accuracy_all:(c.TP+c.TN)/n}}
  const results=[];
  for(let s=0;s<3;s++){
    const totals=methods.map(counts),groups=methods.map(()=>scenarios.map(counts));
    const directions=methods.map(()=>factors.map(()=>({TP:0,FN:0,AP:0})));
    for(const x of test){
      const [lo,mid,hi]=estimate(x,s),t=thresholds[`${x.use}:${s}`];
      const available=x.evidence!==null,eligible=available&&x.status[s]==="current";
      for(const factor of [1,...factors]){
        const v=x.y[s]*factor,positive=factor!==1;
        const a=v<lo||v>hi,b=score(v,mid)>t.history,c=available?score(v,x.evidence[s])>t.plan:null,d=eligible?c:null,e=eligible?c:b;
        [a,b,c,d,e].forEach((red,j)=>{
          const fallback=j===4&&!eligible;
          add(totals[j],positive,red,fallback);add(groups[j][x.scenario],positive,red,fallback);
          if(positive)directions[j][factors.indexOf(factor)][red===null?"AP":red?"TP":"FN"]++;
        });
      }
    }
    methods.forEach((method,j)=>{
      const c=totals[j];if(c.TP+c.FN+c.AP!==6720||c.FP+c.TN+c.AN!==840)throw Error("count mismatch");
      if(groups[j].some(g=>g.TP+g.FN+g.AP!==960||g.FP+g.TN+g.AN!==120))throw Error("group mismatch");
      for(const key of Object.keys(c))if(groups[j].reduce((sum,g)=>sum+g[key],0)!==c[key])throw Error("group reconciliation");
      if(directions[j].some(g=>g.TP+g.FN+g.AP!==840))throw Error("direction count");
      results.push({scope:scopes[s],method,...finish(c),byScenario:groups[j].map((g,k)=>({scenario:scenarios[k],...finish(g)})),byFactor:directions[j].map((d,k)=>({factor:factors[k],...d}))});
    });
  }
  return {origin:"SYNTHETIC",history_eligible:false,engineering_validated:false,training:240,test:840,thresholds,scenarios,results};
}
console.log(JSON.stringify(experiment(),null,2));
