using 崴正.Services.Research;
if(args.Length>0)return ReplayAudit.Run(args);
var snapshot=new MasterSnapshot[]{new(1,"混凝土","m3",true,true,1),new(2,"鋼筋","kg",true,true,1),new(3,"結構鋼骨","kg",true,true,1)};
var service=new BidCandidatePreviewService(snapshot);
int checks=0;
void Check(bool ok,string name){if(!ok)throw new Exception("FAIL "+name);checks++;Console.WriteLine("PASS "+name);}
CandidateInput R(string n,string u="kg",decimal? q=1,string t="住宅",string spec="",string note="",string major="結構體工程",string item="1",string sheet="A",int row=1,string doc="demo")=>new(doc,sheet,row,t,major,item,n,spec,note,u,q);
foreach(var t in new[]{"住宅","廠房"}){
    var steel=service.Evaluate(R("鋼筋材料費","頓",2,t));Check(steel.CandidateMaterialId==2 && steel.PreviewQuantity==2000 && !steel.CanPublish,t+" steel conversion");
    var concrete=service.Evaluate(R("混凝土","M3",3,t));Check(concrete.CandidateMaterialId==1 && concrete.PreviewQuantity==3 && !concrete.CanPublish,t+" concrete short name");
    var bundled=service.Evaluate(R("鋼筋及彎紮組立","kg",1,t));Check(bundled.CandidateMaterialId==2 && bundled.PreviewQuantity==1 && !bundled.CanPublish,t+" bundled preview");
    foreach(var r in new[]{R("鋼筋加工費",t:t),R("鋼筋",t:t,spec:"不含材料"),R("預拌混凝土","M3",t:t,note:"僅壓送，不含材料"),R("鋼筋",t:t,spec:"混凝土"),R("混凝土或級配回填","M3",t:t),R("鋼筋","M3",t:t),R("鋼筋",q:0,t:t),R("鋼筋",q:null,t:t),R("鋼筋",t:t,item:"拆"),R("鋼筋",t:t,item:"增"),R("鋼筋",t:t,major:"基礎工程")})
        Check(service.Evaluate(r).PreviewQuantity is null,t+" reject "+r.Name+" "+r.Spec+" "+r.Note+" "+r.ItemCode+" "+r.MajorCategory+" "+r.Unit+" "+r.Quantity);
    var frame=service.Evaluate(R("鋼柱工程",t:t));Check(frame.CandidateMaterialId==3 && frame.PreviewQuantity is null,t+" steel frame identity only");
    Check(service.Evaluate(R("工業捲門","樘",t:t)).Families.SequenceEqual(new[]{"工業捲門工程"}),t+" door cross use");
    Check(service.Evaluate(R("浴廁防水","M2",t:t)).Families.SequenceEqual(new[]{"衛浴防水"}),t+" waterproof hierarchy");
}
Check(service.Evaluate(R("鋼筋",t:"未知")).PreviewQuantity is null,"unknown type");
Check(service.Evaluate(R("工業捲門","樘",t:"廠房")).ProfileHints.Length==1 && service.Evaluate(R("工業捲門","樘")).ProfileHints.Length==0,"profile hints only");
var dupe=service.EvaluateDocument(new[]{R("鋼筋","噸",1,sheet:"A"),R("鋼筋","kg",1000,sheet:"B")});
Check(dupe.All(r=>r.PreviewQuantity is null && r.Reason=="DUPLICATE_MEASUREMENT_REVIEW" && !r.CanPublish),"cross-sheet duplicate");
try {service.EvaluateDocument(new[]{R("鋼筋"),R("鋼筋")});throw new Exception("accepted repeated source");}catch(ArgumentException){Check(true,"duplicate locator rejected");}
try {service.EvaluateDocument(new[]{R("鋼筋"),R("鋼筋",doc:"other")});throw new Exception("accepted multiple docs");}catch(ArgumentException){Check(true,"mixed documents rejected");}
try {new BidCandidatePreviewService(snapshot.Append(new(9,"鋼筋","kg",true,true,1)));throw new Exception("accepted ambiguous master");}catch(ArgumentException){Check(true,"ambiguous master rejected");}
try {new BidCandidatePreviewService(snapshot.Where(s=>s.Id!=2));throw new Exception("accepted missing master");}catch(ArgumentException){Check(true,"missing master rejected");}
Check(service.Evaluate(R("鋼筋","噸",decimal.MaxValue)).Reason=="QUANTITY_OVERFLOW","overflow guarded");
// Additional catalog contracts: expected identities do not constitute engineering truth.
foreach(var t in new[]{"住宅","廠房"}){
    foreach(var (n,u,want) in new (string,string,string)[]{
        ("抽水電費","月","臨時水電及設備"),("施工電梯","式","施工機具及運輸服務"),
        ("防雷避雷針","式","防雷工程"),("木纖門","樘","門窗工程"),
        ("消防警報探測器","只","消防設備"),("空調風管","M2","空調設備"),
        ("電氣配管 EMT","M","電氣配管配線"),("地下室連續壁止水處理","M","防水工程"),
        ("金屬鋼板屋面","M2","金屬屋面工程"),("F11 整體粉光","M2","整體粉光工資")})
        Check(service.Evaluate(R(n,u,t:t)).Families.SequenceEqual(new[]{want}),t+" catalog "+n);
    var composite=service.Evaluate(R("水泥砂漿打底貼磁磚","M2",t:t));
    Check(composite.Families.SequenceEqual(new[]{"磁磚鋪貼複合工項"}) && composite.ComponentEvidence.Length==2 && composite.IdentityState=="COMPOSITE_REVIEW" && composite.PreviewQuantity==null,t+" composite evidence");
    var ambiguous=service.Evaluate(R("金屬鋼板屋面及金屬外牆板","M2",t:t));
    Check(ambiguous.Families.Length==2 && ambiguous.IdentityState=="AMBIGUOUS_REVIEW" && !ambiguous.CanPublish,t+" ambiguous identities");
    Check(service.Evaluate(R("混凝土試體","M3",t:t)).PreviewQuantity==null,t+" non-main concrete name");
}
Console.WriteLine($"ALL {checks} CHECKS PASSED");

return 0;
