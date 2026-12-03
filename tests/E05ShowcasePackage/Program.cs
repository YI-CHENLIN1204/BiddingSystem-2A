using System.Globalization;
using ClosedXML.Excel;
using System.Text.Json;
using 崴正.Services;

// Offline packaging only: no EF, DB connection, HTTP calls or history writes.
var data=JsonDocument.Parse(File.ReadAllText(args[0])).RootElement;
var all=JsonDocument.Parse(File.ReadAllText(args[1])).RootElement;
var dir=args[2];var verified=args[3];
Directory.CreateDirectory(Path.Combine(dir,"history"));
Directory.CreateDirectory(Path.Combine(dir,"targets"));
int checks=0;
void Check(bool ok,string name){if(!ok)throw new InvalidOperationException("FAIL: "+name);checks++;}
string S(JsonElement x,string k)=>x.GetProperty(k).GetString()!;
decimal D(JsonElement x,string k)=>decimal.Parse(S(x,k),CultureInfo.InvariantCulture);
int I(JsonElement x,string k)=>int.Parse(S(x,k),CultureInfo.InvariantCulture);
decimal Site(JsonElement x)=>((I(x,"nx")*I(x,"span_mm")+I(x,"column_mm"))/1000m+6)*((I(x,"ny")*I(x,"span_mm")+I(x,"column_mm"))/1000m+6);
var train=data.GetProperty("train").EnumerateArray().ToArray();
var test=data.GetProperty("test").EnumerateArray().ToArray();
Check(train.Length==24&&test.Length==24&&!train.Select(x=>S(x,"group")).Intersect(test.Select(x=>S(x,"group"))).Any(),"frozen partition");
var boq=all.GetProperty("boq").EnumerateArray().GroupBy(x=>S(x,"project_id")).ToDictionary(g=>g.Key,g=>g.ToArray());
var truth=all.GetProperty("truth").EnumerateArray().ToDictionary(x=>S(x,"project_id"));
byte[] Build(JsonElement[] source){
 using var book=new XLWorkbook();var sh=book.Worksheets.Add("結構體工程");
 string[] header=["項次","工項名稱","規格","單位","數量","單價","複價","工程大項"];
 for(int i=0;i<header.Length;i++)sh.Cell(1,i+1).Value=header[i];
 int row=2;
 foreach(var x in source){
  var kind=S(x,"item");var spec=S(x,"spec");var scope=S(x,"scope");
  string name=kind=="concrete"?(scope=="material_charge"?"預拌混凝土材料":"混凝土澆置工資及輔助費"):kind=="rebar"?(scope=="material_charge"?"竹節鋼筋材料":"鋼筋綁紮工資及輔助費"):"普通模板組立拆除";
  sh.Cell(row,1).Value=S(x,"line_id");sh.Cell(row,2).Value=name;sh.Cell(row,3).Value=spec+" "+S(x,"part");sh.Cell(row,4).Value=S(x,"unit");
  sh.Cell(row,5).Value=D(x,"quantity");sh.Cell(row,6).Value=D(x,"unit_price_ntd");sh.Cell(row,7).Value=D(x,"amount_ntd");sh.Cell(row,8).Value="結構體工程";row++;
 }
 using var ms=new MemoryStream();book.SaveAs(ms);return ms.ToArray();
}

var parser=new TenderExcelParser();
var projects=new List<object>();var review=new List<object>();var targets=new List<object>();
int histRows=0,physicalRows=0,targetRows=0;
foreach(var p in train){
 var id=S(p,"project_id");var rows=boq[id];var y=truth[id];
 var bytes=Build(rows);var path=Path.Combine(dir,"history",id+".xlsx");File.WriteAllBytes(path,bytes);
 var parsed=parser.Parse(new MemoryStream(bytes),id+".xlsx",["結構體工程"]);
 Check(parsed.Count==28&&parsed.Sum(z=>z.Amount)==D(y,"selected_direct_amount"),"history count and price "+id);
 for(int i=0;i<rows.Length;i++){
  var x=rows[i];var z=parsed[i];var physical=S(x,"count_in_core_material_quantity")=="True";
  Check(z.RowNumber==i+2&&z.Qty==D(x,"quantity")&&z.UnitPrice==D(x,"unit_price_ntd")&&z.Amount==D(x,"amount_ntd")&&z.SourceEvidenceJson!=null,"history row "+id+" "+i);
  histRows++;if(physical)physicalRows++;
  review.Add(new{project_id=id,row=i+2,line_id=S(x,"line_id"),action=physical?"MANUAL_MAP":"EXCLUDE_QUANTITY_ONLY",material=physical?(S(x,"unit")=="kg"?"鋼筋":"混凝土"):null,price_included=true});
 }
 projects.Add(new{project_id=id,use=S(p,"use"),structure="RC",city="臺南市",area_m2=D(p,"total_floor_area_m2"),site_m2=Site(p),floors=I(p,"floors"),basements=0,group=S(p,"group"),source="SYNTHETIC",history_eligible=false,fixture_close_date="2026-01-22",fixture_approval_date_utc="2026-01-23T00:00:00Z",concrete_m3=D(y,"concrete_m3"),rebar_kg=D(y,"rebar_kg"),selected_direct_amount=D(y,"selected_direct_amount")});
}
foreach(var (file,id,kind) in new[]{("RC-001.xlsx","RC-001","original"),("RC-049.xlsx","RC-049","original"),("quantity-only.xlsx","RC-001","quantity-only"),("price-only.xlsx","RC-001","price-only")}){
 var p=test.Single(x=>S(x,"project_id")==id);var rows=boq[id];
 var bytes=File.ReadAllBytes(Path.Combine(verified,file));File.WriteAllBytes(Path.Combine(dir,"targets",file),bytes);
 var parsed=parser.Parse(new MemoryStream(bytes),file,["結構體工程"]);
 Check(parsed.Count==28&&parsed.All(x=>x.SourceEvidenceJson!=null),"target parser "+file);
 decimal concrete=0,steel=0,price=0;
 for(int i=0;i<rows.Length;i++){
  var x=rows[i];var z=parsed[i];bool physical=S(x,"count_in_core_material_quantity")=="True";
  decimal qty=D(x,"quantity"),rate=D(x,"unit_price_ntd"),amount=D(x,"amount_ntd");
  if(kind=="quantity-only"&&physical){qty*=1.5m;rate=Math.Round(amount/qty,8,MidpointRounding.AwayFromZero);}
  if(kind=="price-only"){rate*=1.5m;amount=Math.Round(qty*rate,2,MidpointRounding.AwayFromZero);}
  Check(z.RowNumber==i+2&&z.Qty==qty&&z.UnitPrice==rate&&z.Amount==amount,"target cell "+file+" "+i);
  if(physical){if(S(x,"unit")=="kg")steel+=qty;else concrete+=qty;}
  price+=amount;targetRows++;
 }
 targets.Add(new{file,project_id=id,kind,use=S(p,"use"),structure="RC",city="臺南市",area_m2=D(p,"total_floor_area_m2"),site_m2=Site(p),floors=I(p,"floors"),basements=0,source="SYNTHETIC",history_eligible=false,concrete_m3=concrete,rebar_kg=steel,selected_direct_amount=price});
}
Check(histRows==672&&physicalRows==288&&review.Count==672&&targetRows==112,"all 28 workbooks and 784 rows");
var options=new JsonSerializerOptions{WriteIndented=true,Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping};
File.WriteAllText(Path.Combine(dir,"metadata.json"),JsonSerializer.Serialize(new{source="SYNTHETIC",history_eligible=false,projects,targets,review,checks,histRows,physicalRows,targetRows},options));
Console.WriteLine($"D071 OFFLINE PACKAGE PASS {checks} checks; 24 history + 4 targets, {histRows+targetRows} rows, {physicalRows} physical history rows");
