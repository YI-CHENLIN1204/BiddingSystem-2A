using ClosedXML.Excel;
using 崴正.Models;
using 崴正.Services;
using 崴正.Services.Research;

int checks=0;
void Check(bool condition,string name){if(!condition)throw new Exception("FAIL "+name);checks++;Console.WriteLine("PASS: "+name);}
TenderImportRowDto Row(string name,string spec="",string c1="",string c2="",string c3="",string sheet="any") => new(){ItemName=name,Spec=spec,Category1=c1,Category2=c2,Category3=c3,SheetName=sheet};
var fixtures=new (TenderImportRowDto Row,string? Code,string? Major,string State)[]{
 (Row("普通模板"),"FORMWORK","結構體工程","Provisional"),
 (Row("甲種模版","","","","","完全不同表名"),"FORMWORK","結構體工程","Provisional"),
 (Row("樓板模板組立"),"FORMWORK","結構體工程","Candidate"),
 (Row("模板拆除"),"FORMWORK","結構體工程","Provisional"),
 (Row("基礎模板"),"FORMWORK","土方及基礎工程","Candidate"),
 (Row("甲種模板","","基礎工程"),"FORMWORK","土方及基礎工程","Candidate"),
 (Row("模板","","門窗工程"),"FORMWORK",null,"Review"),
 (Row("樓板模板","","基礎工程"),"FORMWORK",null,"Review"),
 (Row("基礎模板","","結構體工程"),"FORMWORK",null,"Review"),
 (Row("既有模板拆除"),"FORMWORK",null,"Review"),
 (Row("混凝土打除"),"CONCRETE_WORK",null,"Review"),
 (Row("道路混凝土"),"CONCRETE_WORK",null,"Review"),
 (Row("預拌混凝土","280"),"CONCRETE_WORK","結構體工程","Provisional"),
 (Row("混凝土澆置工資"),"CONCRETE_WORK","結構體工程","Provisional"),
 (Row("竹節鋼筋","SD420"),"REBAR_WORK","結構體工程","Provisional"),
 (Row("鋼筋加工及綁紮"),"REBAR_WORK","結構體工程","Provisional"),
 (Row("鋼筋混凝土合併"),null,null,"Review"),
 (Row("鋼筋組立用室內架"),"REBAR_WORK",null,"Review"),
 (Row("未知工項","","結構體工程"),null,null,"Review"),
 (Row("鋼筋","SD420","結構體工程","基礎工程"),"REBAR_WORK",null,"Review"),
 (Row("鋼筋","SD420","結構體工程"),"REBAR_WORK","結構體工程","Candidate"),
 (Row("模板","地梁"),"FORMWORK","土方及基礎工程","Candidate"),
};
foreach(var f in fixtures){var d=StandardWorkCandidate.Classify(f.Row);Check((d.WorkCode,d.MajorCategory,d.State)==(f.Code,f.Major,f.State),f.Row.ItemName+" | "+f.Row.Category1+" | "+d.State);}
Check(StandardWorkCandidate.Classify(Row("模板","","門窗工程"),"結構體工程").State=="Manual","confirmed canonical category override");
Check(StandardWorkCandidate.Classify(Row("模板"),"非法分類").MajorCategory==null,"invalid override rejected");
Check(StandardWorkCandidate.Classify(Row("普通模板",sheet:"總表"))==StandardWorkCandidate.Classify(Row("普通模板",sheet:"明細表")),"sheet title has no effect on classification");

// Actual parser, fixed synthetic workbook. Summary contains only a category total, not template details.
using var wb=new XLWorkbook();
void Add(string sheet,params (string Name,string Unit,decimal Qty,decimal Rate,decimal Amount,string Category)[] data){
 var ws=wb.Worksheets.Add(sheet);
 string[] headers=["項次","工項名稱","規格","單位","數量","單價","複價","工程大項"];
 for(int c=0;c<headers.Length;c++)ws.Cell(1,c+1).Value=headers[c];
 for(int i=0;i<data.Length;i++){var x=data[i];int r=i+2;ws.Cell(r,1).Value=i+1;ws.Cell(r,2).Value=x.Name;ws.Cell(r,4).Value=x.Unit;ws.Cell(r,5).Value=x.Qty;ws.Cell(r,6).Value=x.Rate;ws.Cell(r,7).Value=x.Amount;ws.Cell(r,8).Value=x.Category;}
}
Add("工程總表",("結構體工程","式",1,1000,1000,""));
Add("甲表",("預拌混凝土","m3",10,20,200,""),("混凝土澆置工資","m3",10,5,50,""));
Add("乙表",("竹節鋼筋 SD420","kg",100,3,300,""),("鋼筋加工及綁紮","kg",100,1,100,""));
Add("任意名稱",("普通模板","m2",10,30,300,""),("模板拆除","m2",10,5,50,""));
Add("基礎表",("基礎模板","m2",10,8,80,""));
Add("待確認表",("模板","m2",10,9,90,"門窗工程"));
Add("未選舊版",("甲種模板","m2",100,90,9000,""));
using var ms=new MemoryStream();wb.SaveAs(ms);var bytes=ms.ToArray();var parser=new TenderExcelParser();
List<TenderImportRowDto> Parse(params string[] sheets)=>parser.Parse(new MemoryStream(bytes),"synthetic.xlsx",sheets);
var selected=new[]{"工程總表","甲表","乙表","任意名稱","基礎表","待確認表"};
var rows=Parse(selected);
Check(rows.Count==8,"actual parser retains eight detail rows, category summary skipped");
Check(!rows.Any(x=>x.SheetName=="工程總表"||x.SheetName=="未選舊版"),"known summary and unselected old version excluded");
Check(rows.Select(x=>(x.SheetName,x.RowNumber)).Distinct().Count()==8,"source locators unique");
Check(rows.Count(x=>TwoAScopePolicy.ResolveMajorCategory(x.Category1,x.Category2,x.Category3)==null)==7,"old heading-only classification misses seven rows");
var decisions=rows.Select(x=>(Row:x,D:StandardWorkCandidate.Classify(x))).ToArray();
var structural=decisions.Where(x=>x.D.MajorCategory=="結構體工程").ToArray();
Check(structural.Length==6,"six candidate structural detail rows across three sheets");
Check(structural.Sum(x=>x.Row.Amount)==1000,"candidate price includes formwork and pure labor once");
Check(decisions.Where(x=>x.D.MajorCategory=="土方及基礎工程").Sum(x=>x.Row.Amount)==80,"foundation kept separate");
Check(decisions.Count(x=>x.D.State=="Review")==1&&decisions.Where(x=>x.D.State=="Review").Sum(x=>x.Row.Amount)==90,"conflicting 90 remains unresolved, not discarded");
Check(structural.All(x=>x.D.State=="Provisional"),"scope defaults are provisional, not approved");
var quantities=structural.Select(x=>(x.Row,Kind:TenderImportInspectionService.ClassifyQuantityCandidate(x.Row.ItemName,x.Row.Spec))).ToArray();
Check(quantities.Where(x=>x.Kind=="Rebar").Sum(x=>x.Row.Qty)==100&&quantities.Where(x=>x.Kind=="Concrete").Sum(x=>x.Row.Qty)==10,"existing quantity candidate excludes services and formwork");
Check(quantities.Where(x=>x.Kind=="Excluded").Sum(x=>x.Row.Amount)==150,"pure service price retained independently");
Check(Parse("任意名稱").Sum(x=>x.Amount)==350,"template-only selection parses detail price");
Check(Parse("工程總表").Count==0,"summary-only selection yields no detail in this fixture");
Check(rows.Sum(x=>x.Amount)==1170,"all selected detail amounts reconcile without summary");
Console.WriteLine("D083 PASS "+checks);
