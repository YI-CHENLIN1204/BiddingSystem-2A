using ClosedXML.Excel;
using 崴正.Services;
if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true")throw new Exception("CI only");
using var wb=new XLWorkbook();
void Add(string sheet,params (string Name,string Unit,decimal Qty,decimal Rate,decimal Amount,string Category)[] data){
 var ws=wb.Worksheets.Add(sheet);
 string[] headers=["項次","工項名稱","規格","單位","數量","單價","複價","工程大項"];
 for(int c=0;c<headers.Length;c++)ws.Cell(1,c+1).Value=headers[c];
 for(int i=0;i<data.Length;i++){var x=data[i];int r=i+2;ws.Cell(r,1).Value=i+1;ws.Cell(r,2).Value=x.Name;ws.Cell(r,4).Value=x.Unit;ws.Cell(r,5).Value=x.Qty;ws.Cell(r,6).Value=x.Rate;ws.Cell(r,7).Value=x.Amount;ws.Cell(r,8).Value=x.Category;}
}
Add("工程總表",("結構體工程","式",1,1100,1100,""));
Add("甲表",("預拌混凝土","m3",10,20,200,""),("混凝土澆置工資","m3",10,5,50,""),("預拌混凝土供料及施工","m3",5,20,100,""));
Add("乙表",("竹節鋼筋 SD420","kg",100,3,300,""),("鋼筋加工及綁紮","kg",100,1,100,""));
Add("任意名稱",("普通模板","m2",10,30,300,""),("模板拆除","m2",10,5,50,""));
Add("基礎表",("基礎模板","m2",10,8,80,""));
Add("待確認表",("模板","m2",10,9,90,"門窗工程"));
Add("未選舊版",("甲種模板","m2",100,90,9000,""));
using var ms=new MemoryStream();wb.SaveAs(ms);var bytes=ms.ToArray();
Directory.CreateDirectory(args[0]);File.WriteAllBytes(Path.Combine(args[0],"multi.xlsx"),bytes);
Console.WriteLine("D086 fixture ready: seven sheets");
