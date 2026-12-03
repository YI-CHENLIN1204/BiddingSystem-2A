using System.IO.Compression;
using System.Text;
using System.Text.Json;
using 崴正.Services;

// Private local, read-only parser audit. Never call network or database.
if(args.Length!=1){Console.Error.WriteLine("Usage: dotnet run --project tests/E04PrivateReplay -c Release -- <local.zip>");return 2;}
Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
var parser=new TenderExcelParser();
int files=0,opened=0,failedFiles=0,sheets=0,nonempty=0,empty=0,failedSheets=0,rows=0;
var errors=new SortedDictionary<string,int>();
void Count(string key)=>errors[key]=errors.GetValueOrDefault(key)+1;
string Classify(Exception e)=>e.Message.Contains("量價欄非有效數字或公式缺少數值結果")?"InvalidNumericOrFormulaCache":
 e.Message.Contains("掃描上限")?"ScanLimit":
 e is InvalidDataException?"InvalidData":e.GetType().Name;
try{
 using var zip=ZipFile.OpenRead(args[0]);
 foreach(var entry in zip.Entries){
  var ext=Path.GetExtension(entry.Name).ToLowerInvariant();
  if(ext is not (".xlsx" or ".xls" or ".xlsm" or ".xlsb" or ".csv"))continue;
  files++;
  try{
   if(entry.Length>100L*1024*1024){failedFiles++;Count("FileSizeLimit");continue;}
   using var ms=new MemoryStream();using(var src=entry.Open())src.CopyTo(ms);
   var bytes=ms.ToArray();
   using var namesStream=new MemoryStream(bytes);
   var names=parser.GetSheetNames(namesStream,"input"+ext);
   opened++;
   foreach(var name in names){
    sheets++;
    try{
     using var stream=new MemoryStream(bytes);
     var parsed=parser.Parse(stream,"input"+ext,new[]{name},maxScanCells:250_000);
     if(parsed.Count==0)empty++;else nonempty++;
     rows+=parsed.Count;
    }catch(Exception e){failedSheets++;Count(Classify(e));}
   }
  }catch(Exception e){failedFiles++;Count(Classify(e));}
 }
}catch(Exception e){Console.Error.WriteLine("ArchiveOpenFailed: "+e.GetType().Name);return 2;}
Console.WriteLine(JsonSerializer.Serialize(new{files,opened,failedFiles,sheets,nonempty,empty,failedSheets,rows,errors,scanLimit=250000,mode="read-only-per-sheet-not-approved-import"}));
return files>0&&opened+failedFiles==files&&nonempty+empty+failedSheets==sheets?0:1;
