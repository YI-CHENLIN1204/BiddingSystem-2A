using ClosedXML.Excel;
var lines=new[]{
 ("竹節鋼筋","SD420","kg",1000m,30m,"純材料費"),
 ("鋼筋綁紮工資","","kg",1000m,8m,""),
 ("預拌混凝土","3000psi","m3",100m,2500m,"材料費"),
 ("預拌混凝土","3000psi","m3",100m,600m,"業主供料，僅計工資"),
 ("鋼筋連工帶料","","kg",200m,40m,""),
 ("竹節鋼筋","SD420","kg",1000m,30m,"另區獨立材料")
};
byte[] Workbook(string tag){
 using var book=new XLWorkbook();var sheet=book.Worksheets.Add("結構體工程");
 string[] headers=["項次","工項名稱","規格","單位","數量","單價","複價","工程大項","備註"];
 for(int i=0;i<headers.Length;i++)sheet.Cell(1,i+1).Value=headers[i];
 for(int i=0;i<lines.Length;i++){
    var(n,s,u,q,p,note)=lines[i];int row=i+2;
    sheet.Cell(row,1).Value=(i+1).ToString();sheet.Cell(row,2).Value=n;sheet.Cell(row,3).Value=s;sheet.Cell(row,4).Value=u;sheet.Cell(row,5).Value=q;sheet.Cell(row,6).Value=p;sheet.Cell(row,7).Value=q*p;sheet.Cell(row,8).Value="結構體工程";sheet.Cell(row,9).Value=note;
 }
 book.Worksheets.Add("fixture metadata").Cell(1,1).Value=tag;
 using var ms=new MemoryStream();book.SaveAs(ms);return ms.ToArray();
}

var dir=args.Single();Directory.CreateDirectory(dir);foreach(var tag in new[]{"d210-history","d210-target","d210-reviewed"})File.WriteAllBytes(Path.Combine(dir,tag+".xlsx"),Workbook(tag));
