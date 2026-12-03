# D079 — evidence robustness stress, synthetic only
Frozen source fb0a480f8b726375ad13871a1c7cff328c4a5d02 before first evaluation. Uses D078 geometry and public budget proxies; same 240 training cases regenerated for necessary new estimates, no previous test replay or threshold selection. Exact six D078 per-use/scope threshold pairs copied from results.json. New seed 2026120304 generates 840 cases, 420 per use, 120 per scenario (60/use). Exact ID and full original geometry uniqueness over 1080 training/new cases checked, not independent real engineering. No private data, no real project/date claims. All RC same city/year, no basement; JS approximation of weighted Top8, not C#.

Scenarios (deliberately balanced stress, not estimated occurrence rates):
1. Current plan and routine D078 changes.
2. Approved revision with refreshed plan: before actual takeoff, increase column width by .04–.08m, beam depth .05–.12m, slab thickness .02–.05m, add two beam/column bars, reduce spacing .02m.
3. Same revision but known stale original plan.
4. Missing plan.
5. Known scope mismatch, plan quantities/cost reduced by 20% as controlled mismatch.
6. Same revision with undetected stale original plan falsely labeled current.
7. Legitimate 15–25% rate increase on top of routine repricing; price basis flagged, quantity basis still current.

These are explicit hypothetical geometry and repricing stress assumptions, not verified engineering or market tolerances. All revised controls are treated as legitimate within this simulation; design correctness not certified. Each case has unmodified control and eight ±10/20/30/50% single-scope aggregate injections, not actual fraud labels. 840 controls and 6720 injections per scope, repeated observations per case.

A: D078 history P15/P85. B: D078 calibrated history log residual. C: naive plan log residual; missing evidence abstains. D: only evaluate plan if status current, otherwise abstain. E: D with explicit B fallback on known invalid/missing plan, not an independent evidence result. Invalid evidence statuses are provided by the generator (oracle metadata for known defects); D/E do not detect unrecorded stale metadata or parse real files. Do not interpret gate as automatic document verification.

Report all-control FPR lower bound FP/N and worst bound (FP+AN)/N for abstaining methods, conditional FPR among decided, recall including positive abstentions in denominator, decided recall, coverage, accuracy and sample precision. AP/AN are positive/negative abstentions; never counted normal. By scenario and factor counts reconcile; no threshold refitting. Sample precision affected by 8:1 injection ratio. No real-world rates or iid confidence intervals from repeated injection. Balanced scenario prevalence not real deployment prevalence.

Replay: node tests/D079EvidenceStress/experiment.js; actual V8 tool execution and re-fetch exact JSON comparison PASS; Node CLI/C#/CI not executed. Source and output JSON public synthetic only. No product/db writes or deployment.
Conclusion: D078 ideal current plan does not generalize to stale or scope mismatch; known invalid inputs need abstention or labeled fallback, and apparently current but actually stale evidence remains dangerous. E gives full classification coverage but not 90/90/5. Keep history risk screening and document-consistency assessment distinct. No deployment or threshold changes. Stop further same-family threshold experiments; evaluate independent evidence availability and explicit version/scope requirements before considering implementation. Formal E02/E03 remain blocked.
