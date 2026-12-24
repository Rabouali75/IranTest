using System;
using System.IO;
using System.Net;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;

using System.Net.WebSockets;
using System.Web.Script.Serialization;
using System.Threading;
using J=System.Collections.Generic.Dictionary<string,object>;
class BrowserInfo {
 public string path,name; public bool manual;
 public override string ToString(){return name;}
 [System.Runtime.InteropServices.DllImport("shlwapi.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
 static extern int AssocQueryStringW(uint flags,uint type,string assoc,string extra,StringBuilder target,ref uint length);
 public static string DefaultPath(){
 try{uint size=4096;var b=new StringBuilder(4096);
 if(AssocQueryStringW(0x1000,2,"https","open",b,ref size)==0)return b.ToString();}
 catch{}return "";
 }
 public static List<BrowserInfo> Find(){
 var all=new List<BrowserInfo>();var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 string standard=DefaultPath();
 Action<string> add=p=>{
 try{
 if(String.IsNullOrWhiteSpace(p))return;
 p=Environment.ExpandEnvironmentVariables(p.Trim().Trim('"'));
 if(!Path.IsPathRooted(p)||p.StartsWith(@"\\")||!File.Exists(p))return;
 p=Path.GetFullPath(p);
 string exe=Path.GetFileName(p).ToLowerInvariant(),name;
 switch(exe){
 case "msedge.exe":name="Edge";break;
 case "chrome.exe":name="Chrome";break;
 case "chromium.exe":name="Chromium";break;
 case "brave.exe":name="Brave";break;
 case "vivaldi.exe":name="Vivaldi";break;
 case "opera.exe":name=p.ToLowerInvariant().Contains("opera gx")?"Opera GX":"Opera";break;
 default:return;
 }
 if(!seen.Add(p))return;
 if(p.IndexOf("chromium",StringComparison.OrdinalIgnoreCase)>=0)name="Chromium";
 if(p.IndexOf(" Dev\\",StringComparison.OrdinalIgnoreCase)>=0)name+=" Dev";
 if(p.IndexOf(" Beta\\",StringComparison.OrdinalIgnoreCase)>=0)name+=" Beta";
 string key=name;int k=2;while(all.Any(x=>x.name==name))name=key+" "+k++;
 all.Add(new BrowserInfo{path=p,name=name});
 }catch{}
 };
 add(standard);
 var dirs=new[]{Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)};
 foreach(var rel in new[]{@"Microsoft\Edge\Application\msedge.exe",@"Google\Chrome\Application\chrome.exe",@"BraveSoftware\Brave-Browser\Application\brave.exe",@"Chromium\Application\chrome.exe",@"Vivaldi\Application\vivaldi.exe",@"Programs\Opera\opera.exe",@"Programs\Opera GX\opera.exe",@"Opera\opera.exe",@"Opera GX\opera.exe"})
 foreach(string dir in dirs)if(dir!="")add(Path.Combine(dir,rel));
 foreach(var hive in new[]{Microsoft.Win32.RegistryHive.LocalMachine,Microsoft.Win32.RegistryHive.CurrentUser})
 foreach(var view in new[]{Microsoft.Win32.RegistryView.Registry64,Microsoft.Win32.RegistryView.Registry32})
 try{using(var h=Microsoft.Win32.RegistryKey.OpenBaseKey(hive,view)){
 foreach(string file in new[]{"chrome","chromium","msedge","brave","vivaldi","opera"})try{using(var key=h.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\"+file+".exe"))if(key!=null)add(key.GetValue("") as string);}catch{}
 using(var reg=h.OpenSubKey(@"SOFTWARE\Clients\StartMenuInternet"))if(reg!=null)foreach(var sub in reg.GetSubKeyNames())try{
 using(var k=reg.OpenSubKey(sub+@"\shell\open\command"))if(k!=null)add(Regex.Match(Convert.ToString(k.GetValue("")),@"(?i)^\s*""?([^""]+?\.exe)\b").Groups[1].Value);
 }catch{}
 }}catch{}
 return all;
 }
}
class Prefs{
 public int limit=5,preset=1,quick=6,render=2;
 public bool same=true;
 public string open="",test="";
 public void Limit(){
 limit=Math.Min(30,Math.Max(1,limit));
 if(preset<0||preset>3)preset=1;
 quick=preset<3?new[]{2,6,10}[preset]:Math.Min(10,Math.Max(1,quick));
 render=preset<3?new[]{1,2,3}[preset]:Math.Min(3,Math.Max(1,render));
 }
 public Prefs Copy(){return (Prefs)MemberwiseClone();}
}

class WebResult {
 public string state="Review",why="",host="",shape="",title="",country="?",engine="",status="-",key="";
 public byte[] shot;public BrowserSession live;public string automatic="",original="";
 public double seconds;
 public static string Clean(string s){
 return Regex.Replace(s.ToLowerInvariant().Replace('ي','ی').Replace('ك','ک').Replace('ى','ی').Replace("آ","ا"),@"[\s\u200c\u200d\u200e\u200f\u064b-\u065f‌ـ\p{P}]+","");
 }
 public static string Block(string text){
 var t=Clean(text);
 if(Regex.IsMatch(t,@"(?:ip|ایپی|نشانیاینترنتی|کاربر|موقعیت|دسترسی|اتصال|ورود|استفاده|امکان|سرویس|متصل).{0,55}(?:خارجاز(?:کشور|ایران)|غیرایرانی|خارجایران)|(?:خارجازکشور|خارجازایران).{0,45}(?:امکانپذیرنیست|ممنوع|محدود|مجازنیست)|(?:فقط|تنها|صرفا).{0,40}(?:داخلا?یران|داخلکشور|ایپیایران|ipایران)|(?:فیلترشکن|vpn|ویپیان).{0,32}(?:خاموش|غیرفعال|قطعی?کنید)|(?:outsideiran|onlyavailableiniran|notavailableinyour(?:country|region)|geoblocked|iranianiprequired)"))return "Location or VPN notice";
 if(Regex.IsMatch(t,@"دسترسی(?:شما)?(?:به.{0,30})?(?:محدودشده|غیرمجاز|مسدود)|accessdenied|requestblocked|forbidden|عدممجوزدسترسی"))return "Access denied";
 return "";
 }
 public void Judge(string text,string heading,int controls,int broken,bool loading,string reference){
 state="Review";string warn=Block(text),main=Block(heading);int len=Clean(text).Length;
 if(status=="403"||status=="451"){state="Restricted";why="HTTP "+status;return;}
 if(main!=""||warn!=""&&len<420&&controls<3&&!Regex.IsMatch(text,@"(?i)FAQ|سوالات متداول|پرسش‌های متداول")){state="Restricted";why=main!=""?main:warn;return;}
 if(warn!=""){why="Possible restriction / FAQ";return;}
 if(Regex.IsMatch(Clean(text),@"verifyyouarehuman|checkingyourbrowser|justamoment|رباتنیستم|درحالبررسیمرورگر")){why="Human verification";return;}
 if(status.StartsWith("5")||status.StartsWith("4")){state="Failed";why="HTTP "+status;return;}
  bool populated=len>=70&&controls>=3;
 if(!populated&&(loading||len<12&&controls==0||broken>0)){state="Partial";why=loading?"Still loading":broken>0?broken+" failed page resources":"Blank or little content";return;}
 if(reference!=""&&reference!=shape){why="Reference changed";return;}
 if(host!=key&&reference==""){why="Different destination host";return;}
 if(status=="-"||len<60&&controls<1&&reference==""){why="Too little evidence";return;}
 state="Looks ready";why=reference!=""?"Reference matched":"Visible content";if(broken>0||loading)why="Content visible"+(broken>0?", "+broken+" resource errors":"")+(loading?", busy":"");
 }
}
class BrowserSession:IDisposable {
 public static string Brave(){return new[]{Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)}.Select(p=>Path.Combine(p,@"BraveSoftware\Brave-Browser\Application\brave.exe")).FirstOrDefault(File.Exists);}
 public static string Edge(){return new[]{Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)}.Select(p=>Path.Combine(p,@"Microsoft\Edge\Application\msedge.exe")).FirstOrDefault(File.Exists);}
 public static string Flags(string path,string proxy){
 return "--user-data-dir=\""+path+"\" --no-first-run --no-default-browser-check --disable-background-networking --disable-sync --disable-quic --disable-extensions --force-webrtc-ip-handling-policy=disable_non_proxied_udp "+(proxy==""?"":"--proxy-server=\""+proxy+"\" ");
 }
 readonly JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=8000000};
 ClientWebSocket ws=new ClientWebSocket();CancellationTokenSource timeout=new CancellationTokenSource(30000);
 Process proc;string dir;int id;
 HashSet<string> issues=new HashSet<string>();string status="-",mainId="",problem="";
 public static string Str(J j,string k){return j!=null&&j.ContainsKey(k)?Convert.ToString(j[k]):"";}
 public void Start(string browser,string proxy){
 dir=Path.Combine(Path.GetTempPath(),"IranTest-preview-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
 proc=Process.Start(new ProcessStartInfo(browser,Flags(dir,proxy)+"--headless=new "+"--remote-debugging-address=127.0.0.1 --remote-debugging-port=0 --window-size=1280,800 about:blank"){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden});
 var path=Path.Combine(dir,"DevToolsActivePort");string addr=null;
 for(int i=0;i<60&&addr==null;i++){
 Thread.Sleep(100);
 if(!File.Exists(path)){if(proc.HasExited&&proc.ExitCode!=0)break;continue;}
 try{
 int port=int.Parse(File.ReadAllLines(path)[0]);
 var req=(HttpWebRequest)WebRequest.Create("http://127.0.0.1:"+port+"/json/list");req.Timeout=900;req.Proxy=null;
 using(var response=req.GetResponse())using(var sr=new StreamReader(response.GetResponseStream())){
 var tabs=json.Deserialize<J[]>(sr.ReadToEnd());var page=tabs.First(t=>Str(t,"type")=="page"&&Str(t,"url")=="about:blank");
 string s=Str(page,"webSocketDebuggerUrl");if(s.StartsWith("ws://127.0.0.1:"+port+"/devtools/page/"))addr=s;
 }
 }catch{}
 }
 if(addr==null)throw new Exception("Browser startup failed");
 ws.Options.Proxy=new WebProxy();ws.ConnectAsync(new Uri(addr),timeout.Token).GetAwaiter().GetResult();
 Call("Page.enable",new{});Call("Network.enable",new{});Call("Page.setDownloadBehavior",new{behavior="deny"});
 Call("Emulation.setDeviceMetricsOverride",new{width=1280,height=800,deviceScaleFactor=1,mobile=false});
 }
 void Event(J msg){
 if(!msg.ContainsKey("params"))return;
 var p=(J)msg["params"];string name=Str(msg,"method"),type=Str(p,"type"),rid=Str(p,"requestId");
 if(name=="Network.requestWillBeSent"&&type=="Document"&&mainId=="")mainId=rid;
 if(name=="Network.responseReceived"){
 J res=(J)p["response"];string sc=Str(res,"status");
 if(type=="Document"&&rid==mainId)status=sc;
 if(Regex.IsMatch(type,"^(Script|Stylesheet|XHR|Fetch)$")&&Regex.IsMatch(sc,"^[45]"))issues.Add(rid);
 }
 if(name=="Network.loadingFailed"&&Str(p,"canceled")!="True"){
 if(rid==mainId)problem=Str(p,"errorText");
 else if(Regex.IsMatch(type,"^(Script|Stylesheet|XHR|Fetch)$"))issues.Add(rid);
 }}
 J Call(string method,object args){
 int mine=++id;
 var data=Encoding.UTF8.GetBytes(json.Serialize(new{id=mine,method=method,@params=args}));
 ws.SendAsync(new ArraySegment<byte>(data),WebSocketMessageType.Text,true,timeout.Token).GetAwaiter().GetResult();
 byte[] chunk=new byte[32768];
 while(true){
 using(var output=new MemoryStream()){
 WebSocketReceiveResult part;
 do{part=ws.ReceiveAsync(new ArraySegment<byte>(chunk),timeout.Token).GetAwaiter().GetResult();
 if(part.MessageType==WebSocketMessageType.Close||output.Length>7500000)throw new Exception("Browser disconnected");
 output.Write(chunk,0,part.Count);}while(!part.EndOfMessage);
 var obj=json.Deserialize<J>(Encoding.UTF8.GetString(output.ToArray()));
 if(!obj.ContainsKey("id")){Event(obj);continue;}
 if((int)obj["id"]!=mine)continue;
 if(obj.ContainsKey("error"))throw new Exception("Browser command failed");
 return (J)obj["result"];
 }}}
 J Evaluate(string code){
 J result=(J)Call("Runtime.evaluate",new{expression=code,returnByValue=true})["result"];
 if(!result.ContainsKey("value"))throw new Exception("Page changing");
 return (J)result["value"];
 }
 // Read only the provider's displayed table. Never follow a cross-site pager.
 public static string Refusal(string title){
 return Regex.IsMatch(title??"", @"(?i)just a moment|verify (?:that )?you are human|attention required|checking your browser|security verification")?"403 Security challenge detected":"403 Access denied";
 }
 public int advertised,visibleRows;
 public string WalkList(string url,Func<bool> stopped,Func<string,int> accept){
 var root=new Uri(url);
 bool fixture=root.Scheme=="data";
 if(!fixture&&(root.Scheme!="https"||!root.IsDefaultPort||!(root.Host=="proxyhub.me"||root.Host=="proxy5.net")))throw new ArgumentException();
 timeout.CancelAfter(45000);
 var nav=Call("Page.navigate",new{url=url});
 if(Str(nav,"errorText")!="")return "Browser navigation failed";
 var seen=new HashSet<string>();
 const string read=@"(()=>{
 const rows=[...document.querySelectorAll('table tr')].filter(r=>r.getClientRects().length&&/\d+\.\d+\.\d+\.\d+/.test(r.innerText));
 const total=(document.body?.innerText||'').match(/entries out of\s+([\d,]+)/i);
 return {title:document.title.slice(0,200),total:total?total[1].replace(/,/g,''):'',url:location.href,table:rows.map(r=>[...r.cells].map(c=>c.innerText.trim()).join(' ')).join('\n').slice(0,500000)};
 })()";
 const string click=@"(()=>{
 if(location.hostname==='proxyhub.me'){
 const n=Number(new URL(location.href).searchParams.get('page')||1);
 const a=[...document.querySelectorAll('a.page-link[href]')].find(x=>x.origin===location.origin&&x.pathname===location.pathname&&x.search==='?page='+(n+1)&&x.getClientRects().length);
 if(a){location.assign(a.href);return {ok:true};}
 return {ok:false};
 }
 if(location.hostname==='proxy5.net'||(location.protocol==='data:'&&document.querySelector('#load-more'))){
 const load=document.querySelector('button#load-more');
 if(!load||load.disabled||load.getAttribute('aria-disabled')==='true'||!load.getClientRects().length)return {ok:false};
 load.click();return {ok:true};
 }
 const items=[...document.querySelectorAll('a,button,[role=button],.pagination li,.next,[rel=next],.pagination-next,.page-next,.paginate_button.next')].filter(x=>x.getClientRects().length&&!x.closest('.disabled,[disabled],[aria-disabled=true]'));
 const more=items.find(x=>x.rel==='next'||/^(next( page)?|load more|show more|»|›|→|>>|>)$/i.test((x.getAttribute('aria-label')||x.title||x.innerText||'').trim())||x.matches('.pagination .next,.page-next,.pagination-next,.paginate_button.next'));
 const active=document.querySelector('.pagination .active,[aria-current=page],.pager .current');
 const next=more||items.find(x=>active&&x.closest('.pagination,.pager,nav')&&Number(x.innerText.trim())===Number(active.innerText.trim())+1);
 if(!next)return {ok:false};
 const a=next.closest('a')||next.querySelector('a');
 if(a&&a.getAttribute('href')&&!a.getAttribute('href').startsWith('#')&&(a.origin!==location.origin||a.pathname!==location.pathname))return {ok:false};
 (a||next).click();return {ok:true};
 })()";
 while(!stopped()&&seen.Count<20){
 string rows="";
 for(int i=0;i<22&&!stopped();i++){
 Thread.Sleep(225);
 J state;
 try{state=Evaluate(read);}catch(Exception){continue;}
 if(status=="403")return Refusal(Str(state,"title"));
 if(status=="429")return "429 Rate limited";
 if(status=="404")return "404 Page not found";
 if(problem!="")return "Navigation / "+problem;
 Uri here;
 if(!Uri.TryCreate(Str(state,"url"),UriKind.Absolute,out here)||here.Scheme=="about")continue;
 if(!fixture&&(here.Scheme!="https"||here.Host!=root.Host||!here.IsDefaultPort||here.AbsolutePath.TrimEnd('/')!=root.AbsolutePath.TrimEnd('/')))return "Unexpected redirect";
 int currentTotal;if(int.TryParse(Str(state,"total"),out currentTotal))advertised=currentTotal;
 var text=Str(state,"table");
 if(text!=""&&!seen.Contains(text)){rows=text;break;}
 }
 if(stopped())return "Stopped";
 if(rows=="")return seen.Count==0?"Dynamic table unavailable":"Next page unchanged";
 seen.Add(rows);
 visibleRows=rows.Split('\n').Length;
 int count=accept(rows);
 if(count<0)return "Unrecognized table format";
 if(count==0)return "";
 if(advertised>0&&visibleRows>=advertised)return "";
 bool clicked=false;
 for(int wait=0;wait<8&&!stopped();wait++){
 if(Convert.ToBoolean(Evaluate(click)["ok"])){clicked=true;break;}
 if(fixture||advertised==0&&root.Host!="proxyhub.me")break;
 Thread.Sleep(180);
 }
 if(!clicked)return advertised>visibleRows?"Load More unavailable":"";
 }
 return stopped()?"Stopped":"20-page limit";
 }
 public void Read(string url,WebResult w,string reference,Func<bool> stopped){
 var watch=Stopwatch.StartNew();
 var nav=Call("Page.navigate",new{url=url});
 if(Str(nav,"errorText")!="")throw new Exception(Str(nav,"errorText"));
 J page=null;
 const string script=@"(()=>{const q=s=>[...document.querySelectorAll(s)].filter(x=>x.getClientRects().length&&getComputedStyle(x).visibility!='hidden');
 const fields=q('input:not([type=hidden]),textarea,select'),buttons=q('button,[role=button],a[href]'),t=(document.body?.innerText||'').slice(0,32000);
 return {host:location.hostname,uri:location.protocol,ready:document.readyState,text:t,title:document.title.slice(0,120),heading:q('h1,[role=alert],[role=dialog]').slice(0,4).map(n=>n.innerText).join(' ').slice(0,600),controls:fields.length+buttons.length,shape:fields.slice(0,30).map(n=>n.type).sort().join(',')+'|'+Math.min(5,buttons.length)+'|'+Math.min(3,q('form').length),loading:q('[aria-busy=true],progress:not([value])').length>0||/^(loading|please wait|در حال بارگذاری|لطفا صبر کنید)/i.test(t.trim().slice(0,80))&&t.length<120}})()";
 for(int i=0;i<30;i++){
 if(stopped())throw new Exception("Stopped");
 Thread.Sleep(350);
 try{page=Evaluate(script);}catch(Exception){if(i==29)throw;continue;}
 if(i>=5&&Str(page,"ready")=="complete"&&Str(page,"loading")!="True"&&(Str(page,"text").Length>5||Str(page,"controls")!="0"))break;
 }
 if(page==null||problem!=""||Str(page,"uri")!="https:"&&!url.StartsWith("data:"))throw new Exception(problem!=""?problem:"Unexpected page");
 w.host=Str(page,"host");w.status=url.StartsWith("data:")?"200":status;w.title=Str(page,"title");
 w.shape=w.host+"|"+Str(page,"shape");
 w.seconds=watch.Elapsed.TotalSeconds;
 w.Judge(Str(page,"text"),Str(page,"heading"),Convert.ToInt32(page["controls"]),issues.Count,Str(page,"loading")=="True"||Str(page,"ready")!="complete",reference);
 try{w.shot=Convert.FromBase64String(Str(Call("Page.captureScreenshot",new{format="jpeg",quality=65}),"data"));}catch{}
 }
  public void Park(){timeout.CancelAfter(5000);Call("Network.disable",new{});timeout.CancelAfter(Timeout.Infinite);} public string Stamp(){return Str(Evaluate("({stamp:String(performance.timeOrigin)})"),"stamp");} 
 public byte[] ReadView(int delta){
 timeout.CancelAfter(6000);
 try{
 if(delta!=0){Evaluate("(()=>{window.scrollBy(0,"+delta+");return {ok:true}})()");Thread.Sleep(240);}
 return Convert.FromBase64String(Str(Call("Page.captureScreenshot",new{format="jpeg",quality=78}),"data"));
 }finally{timeout.CancelAfter(Timeout.Infinite);}
 } public void Dispose(){
 try{if(ws.State==WebSocketState.Open)ws.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes("{\"id\":99999,\"method\":\"Browser.close\"}")),WebSocketMessageType.Text,true,CancellationToken.None).Wait(300);}catch{}
 ws.Dispose();timeout.Dispose();
 try{if(proc!=null&&!proc.WaitForExit(1200))proc.Kill();}catch{}
 if(proc!=null)proc.Dispose();
 try{if(dir!=null&&Path.GetDirectoryName(dir).TrimEnd('\\')==Path.GetTempPath().TrimEnd('\\')&&Path.GetFileName(dir).StartsWith("IranTest-preview-")&&Directory.Exists(dir))Directory.Delete(dir,true);}catch{}
 }
}

static class App { static string curl=Path.Combine(Environment.SystemDirectory,"curl.exe");
 public static Process Open(string args){
 var p=new ProcessStartInfo(curl,"-q -s --proto =https -L --max-redirs 4 "+args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true};
 p.EnvironmentVariables["NO_PROXY"]="";return Process.Start(p);
 }
 public static bool Valid(string host){
 var a=host.Split(':'); IPAddress ip; ushort port;
 if(a.Length!=2||!IPAddress.TryParse(a[0],out ip)||ip.ToString()!=a[0]||!ushort.TryParse(a[1],out port)||port==0)return false;
 var b=ip.GetAddressBytes();int x=b[0],y=b[1];
 return b.Length==4&&x>0&&x<224&&x!=10&&x!=127&&!(x==169&&y==254)&&!(x==172&&y>=16&&y<=31)&&!(x==192&&(y==168||y==0))&&!(x==100&&y>=64&&y<=127)&&!(x==198&&(y==18||y==19));
 }
 public static IEnumerable<string> Parse(string data,string type){
 string pattern=@"\b((?:\d{1,3}\.){3}\d{1,3})";
 if(type=="five")type="hub"; if(type=="hub")data=Regex.Replace(data,"<[^>]+>"," ");
 foreach(Match m in Regex.Matches(data,type=="hub"?pattern+@"\s+(\d{1,5})\s+(HTTP|SOCKS5)\b":"(?m)^"+pattern+@":(\d{1,5})\s*$")){
 string host=m.Groups[1]+":"+m.Groups[2];if(Valid(host))yield return ((type=="hub"?m.Groups[3].Value.ToLowerInvariant():type)=="http"?"http://":"socks5://")+host;
 }}
 [STAThread] static void Main(string[] args){
 Application.EnableVisualStyles();
 if(args.Length>0){try{if(args[0]=="isolate"){Check.Isolate();return;}if(args[0]=="webtest"){var result=Check.TestWeb();Console.WriteLine(result);if(result.Contains("FAIL"))Environment.Exit(42);}else Check.Tests();}catch(Exception ex){Console.WriteLine(ex.ToString());Environment.Exit(99);}return;}
 Application.Run(new Check());
 }
}
class Check:Form {
 static readonly string Root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"IranTest10-Data");
 static string settingsPath=Path.Combine(Root,"preferences.json");
 Prefs prefs=new Prefs();
 List<BrowserInfo> browsers=BrowserInfo.Find();
 Button settings=new Button();
 ComboBox speed=new ComboBox(),browserBox=new ComboBox();
 bool updating;
 BrowserInfo chosen,testing;
 string openedExe="";
 static void EnsureData(){
 if(Directory.Exists(Root)&&(File.GetAttributes(Root)&FileAttributes.ReparsePoint)!=0)throw new IOException("Unexpected data folder link.");
 Directory.CreateDirectory(Root);
 }
 static void DeleteTree(string path){
 var full=Path.GetFullPath(path);
 if(!full.StartsWith(Root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)||!Directory.Exists(full))return;
 var d=new DirectoryInfo(full);
 if((d.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException("Linked directory skipped.");
 foreach(var sub in d.GetDirectories())DeleteTree(sub.FullName);
 foreach(var f in d.GetFiles())f.Delete();
 d.Delete();
 }
 static void ClearData(){
 if(!Directory.Exists(Root))return;
 EnsureData();
 var profiles=Path.Combine(Root,"Profiles");
 if(Directory.Exists(profiles)){
 if((File.GetAttributes(profiles)&FileAttributes.ReparsePoint)!=0)throw new IOException("Linked directory skipped.");
 foreach(string p in Directory.GetDirectories(profiles))if(Regex.IsMatch(Path.GetFileName(p),"^[0-9a-f]{32}$"))DeleteTree(p);
 }
 string refs=Path.Combine(Root,"Website references");
 if(Directory.Exists(refs)){
 if((File.GetAttributes(refs)&FileAttributes.ReparsePoint)!=0)throw new IOException("Linked directory skipped.");
 foreach(string f in Directory.GetFiles(refs,"*.txt"))if(Regex.IsMatch(Path.GetFileName(f),@"^[A-F0-9]{64}\.txt$"))File.Delete(f);}
 foreach(var feed in Feeds())File.Delete(CacheFile(Root,feed));
 foreach(string f in new[]{"preferences.json","history.tsv"})File.Delete(Path.Combine(Root,f));
 }
 void SavePrefs(){
 try{EnsureData();var p=prefs.Copy();
 if(browsers.Any(b=>b.manual&&b.name==p.open))p.open="";
 if(browsers.Any(b=>b.manual&&b.name==p.test))p.test="";
 File.WriteAllText(settingsPath,new JavaScriptSerializer().Serialize(p));}
 catch{sources.Text="Preferences not saved. Extract the app into a writable folder.";}
 }
 BrowserInfo Resolve(string key){return browsers.FirstOrDefault(b=>b.name==key)??browsers.FirstOrDefault();}
 void Populate(ComboBox box,string key){
 box.Items.Clear();box.Items.Add(browsers.Count>0?"Auto ("+browsers[0].name+")":"Auto (none found)");
 foreach(var b in browsers)box.Items.Add(b);
 box.SelectedIndex=1+browsers.FindIndex(b=>b.name==key);
 }
 string Choice(ComboBox box){return box.SelectedIndex<=0?"":((BrowserInfo)box.SelectedItem).name;}
 void Sync(){
 updating=true;prefs.Limit();speed.SelectedIndex=prefs.preset;
 Populate(browserBox,prefs.open);updating=false;
 }
 void OptionsBar(){
 try{if(File.Exists(settingsPath))prefs=new JavaScriptSerializer().Deserialize<Prefs>(File.ReadAllText(settingsPath))??new Prefs();}catch{prefs=new Prefs();}
 speed.DropDownStyle=browserBox.DropDownStyle=ComboBoxStyle.DropDownList;
 speed.Items.AddRange(new[]{"Eco  2 / 1","Balanced  6 / 2","Fast  10 / 3","Custom"});
 speed.SetBounds(169,9,147,30);browserBox.SetBounds(326,9,193,30);
 settings.SetBounds(530,7,128,32);settings.Text="Settings";
 var portable=new Label{Bounds=new Rectangle(672,13,215,22),Text="Portable   /   IranTest 10.4",ForeColor=Color.Teal,TextAlign=ContentAlignment.TopRight};
 Controls.AddRange(new Control[]{speed,browserBox,settings,portable});
 Sync();
 settings.Click+=(s,e)=>Preferences();
 speed.SelectedIndexChanged+=(s,e)=>{if(updating)return;if(speed.SelectedIndex==3){Preferences(true);Sync();}else{prefs.preset=speed.SelectedIndex;prefs.Limit();SavePrefs();}};
 browserBox.SelectedIndexChanged+=(s,e)=>{if(!updating){prefs.open=Choice(browserBox);chosen=Resolve(prefs.open);SavePrefs();Actions();}};
 }
 void Preferences(bool customMode=false){
 if(busy)return;
 using(var f=new Form{Text="IranTest 10.4   /   Settings",Font=Font,ClientSize=new Size(604,536),BackColor=Color.White,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,StartPosition=FormStartPosition.CenterParent}){
 Action<string,int> label=(text,y)=>f.Controls.Add(new Label{Text=text,Bounds=new Rectangle(22,y,556,24),ForeColor=Color.FromArgb(25,60,78)});
 label("Website performance",18);
 var presets=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Bounds=new Rectangle(22,48,165,30)};
 presets.Items.AddRange(new[]{"Eco","Balanced","Fast","Custom"});
 var q=new NumericUpDown{Minimum=1,Maximum=10,Value=prefs.quick,Bounds=new Rectangle(203,48,58,27)};
 var r=new NumericUpDown{Minimum=1,Maximum=3,Value=prefs.render,Bounds=new Rectangle(400,48,58,27)};
 f.Controls.Add(new Label{Text="connections",Bounds=new Rectangle(267,51,126,25)});
 f.Controls.Add(new Label{Text="browsers",Bounds=new Rectangle(465,51,105,25)});
 presets.SelectedIndexChanged+=(a,b)=>{var p=prefs.Copy();p.preset=presets.SelectedIndex;p.Limit();q.Enabled=r.Enabled=p.preset==3;q.Value=p.quick;r.Value=p.render;};
 presets.SelectedIndex=customMode?3:prefs.preset;
 label("Interactive browser",100);
 var o=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Bounds=new Rectangle(22,129,367,28)};
 var pick=new Button{Text="Browse...",Bounds=new Rectangle(400,127,178,32)};
 var same=new CheckBox{Text="Use the same browser for testing and browsing",Bounds=new Rectangle(22,172,545,26),Checked=prefs.same};
 label("Preview browser",211);
 var t=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Bounds=new Rectangle(22,238,367,28)};
 var verify=new Button{Text="Check compatibility",Bounds=new Rectangle(400,236,178,32)};
 var msg=new Label{Bounds=new Rectangle(22,279,556,55),ForeColor=Color.Teal};
 Populate(o,prefs.open);Populate(t,prefs.test);
 Action change=()=>{t.Enabled=!same.Checked;if(same.Checked&&o.SelectedIndex>=0)t.SelectedIndex=o.SelectedIndex;
 var x=Resolve(Choice(t));msg.Text=x==null?"Select a Chromium browser using Browse.":x.path;};
 same.CheckedChanged+=(a,b)=>change();o.SelectedIndexChanged+=(a,b)=>change();t.SelectedIndexChanged+=(a,b)=>{if(!same.Checked)change();};change();
 pick.Click+=(a,b)=>{using(var dlg=new OpenFileDialog{Filter="Chromium browser (*.exe)|*.exe",Title="Select a trusted browser executable"}){
 if(dlg.ShowDialog(f)!=DialogResult.OK)return;
 var found=browsers.FirstOrDefault(x=>String.Equals(x.path,dlg.FileName,StringComparison.OrdinalIgnoreCase));
 if(found==null){found=new BrowserInfo{manual=true,path=dlg.FileName,name="Custom "+(browsers.Count+1)};browsers.Add(found);o.Items.Add(found);t.Items.Add(found);}
 o.SelectedItem=found;msg.Text="Manual paths are session-only. Select the browser executable, not an installer."; }};
 label("Portable data   /   Stored beside the app in IranTest10-Data",343);
 label("Share the original ZIP. It contains no preferences, history or browser profiles.",371);
 label("Consecutive failures before removal (per working mode)",407);
 var limit=new NumericUpDown{Minimum=1,Maximum=30,Value=prefs.limit,Bounds=new Rectangle(501,403,77,30)};
 f.Controls.Add(limit);
 var reset=new Button{Text="Reset personal data",Bounds=new Rectangle(22,468,190,36)};
 var ok=new Button{Text="Save",Bounds=new Rectangle(465,468,113,36),BackColor=Color.Teal,ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
 var cancel=new Button{Text="Cancel",Bounds=new Rectangle(345,468,110,36),DialogResult=DialogResult.Cancel};
 bool checking=false;
 f.FormClosing+=(a,b)=>{if(checking)b.Cancel=true;};
 verify.Click+=async(a,b)=>{
 var x=Resolve(Choice(t));if(x==null)return;
 checking=true;foreach(Control c in f.Controls)if(c!=msg)c.Enabled=false;msg.Text="Checking "+x.name+" on a local page...";
 try{await Task.Run(()=>Verify(x));msg.Text=x.name+" passed local rendering and screenshot checks.";}
 catch(Exception ex){msg.Text=x.name+" failed: "+ex.Message;}
 finally{checking=false;foreach(Control c in f.Controls)c.Enabled=true;t.Enabled=!same.Checked;r.Enabled=q.Enabled=presets.SelectedIndex==3;}
 };
 reset.Click+=(a,b)=>{
 if(Existing()!=IntPtr.Zero){MessageBox.Show("Close the app's browser window before resetting.");return;}
 if(MessageBox.Show("Close all IranTest browser windows first. Permanently remove this copy's preferences, proxy history, website references and browser profiles? Earlier versions and your regular browser are untouched.","Reset portable data",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 try{ClearData();ReleasePages();table.Items.Clear();link.Clear();custom.Clear();stats.Clear();beforeWeb.Clear();saveEnabled=true;Persist();prefs=new Prefs();fresh=new string[0];scope.SelectedIndex=0;totals.Text="History cleared.";checkedUrl=refShape=refPath="";browsers=BrowserInfo.Find();trusted.Checked=false;geo.Checked=true;progress.Value=0;report="No sources loaded yet.";extra=null;imported=scanned=new Feed[0];testedKeys.Clear();passedKeys.Clear();copy.Enabled=false;note.Text="Portable data reset.";sources.Text="";f.Close();}
 catch(Exception ex){msg.Text="Reset incomplete. Close any open profiles and retry. "+ex.Message;}
 };
 ok.Click+=(a,b)=>{prefs=new Prefs{limit=(int)limit.Value,preset=presets.SelectedIndex,quick=(int)q.Value,render=(int)r.Value,same=same.Checked,open=Choice(o),test=Choice(t)};prefs.Limit();SavePrefs();HistoryCount();f.Close();};
 f.CancelButton=cancel;f.Controls.AddRange(new Control[]{presets,q,r,o,same,t,pick,msg,verify,reset,ok,cancel});f.ShowDialog(this);Sync();chosen=Resolve(prefs.open);Actions();
 }}
 static void Verify(BrowserInfo candidate){
 using(var b=new BrowserSession()){b.Start(candidate.path,"http://127.0.0.1:1");var w=new WebResult();
 b.Read("data:text/html,"+Uri.EscapeDataString("<h1>Local browser test</h1><button>OK</button>"),w,"",()=>false);
 if(w.shot==null||w.state!="Looks ready")throw new Exception("Could not render test page.");}
 }

 const int Sample=262144, Full=10485760;
 TextBox link=new TextBox(),custom=new TextBox();
 Button run=new Button(),scan=new Button(),copy=new Button();
 ListView table=new ListView();
 Label note=new Label();
 volatile bool stop;
 HashSet<Process> active=new HashSet<Process>();
 bool busy;
 

 Label sources=new Label();
 ProgressBar progress=new ProgressBar();
 int done,passed,total,skipped;
 const string title="Proxy | Range 256 KiB | Normal GET | Bytes | KiB/s | Type";
 void LabelAt(string text,int y){
 Controls.Add(new Label{Text=text,Bounds=new Rectangle(18,y,866,24),ForeColor=Color.FromArgb(32,61,83)});
 }
 public Check(){
 Font=new Font("Segoe UI",10); Text="IranTest 10.4   /   Download checks";ClientSize=new Size(904,548);
 StartPosition=FormStartPosition.CenterScreen;BackColor=Color.White;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
 LabelAt("Direct HTTPS link to a public file",15);
 link.SetBounds(18,41,720,29);run.SetBounds(748,38,138,33);run.Text="Start scan";run.BackColor=Color.Teal;run.ForeColor=Color.White;run.FlatStyle=FlatStyle.Flat;
 LabelAt("Optional proxy URL    /    Enter one proxy to override the scan mode.",82);
 scope.DropDownStyle=ComboBoxStyle.DropDownList;scope.Items.AddRange(new[]{"Smart scan","History only","Fresh only"});scope.SelectedIndex=0;
 scope.SetBounds(18,106,155,30);Controls.Add(scope);
 totals.SetBounds(18,416,868,25);totals.ForeColor=Color.Teal;totals.Font=new Font("Segoe UI",9,FontStyle.Bold);
 Controls.Add(totals);
 custom.SetBounds(183,108,375,27);scan.SetBounds(568,105,154,32);scan.Text="Copy proxy";
 copy.SetBounds(732,105,154,32);copy.Text="Copy results";copy.Enabled=false;
 table.SetBounds(18,153,868,236);table.View=View.Details;table.FullRowSelect=true;table.HideSelection=false;table.MultiSelect=false;
 int i=0;int[] widths={206,166,200,105,72,93};
 foreach(string name in title.Split('|'))table.Columns.Add(name.Trim(),widths[i++]);
 progress.SetBounds(18,399,868,7); note.SetBounds(18,443,868,25);
 note.Text="Four parallel tests. Each valid sample starts its own GET immediately, up to 10 MiB.";
 sources.SetBounds(18,473,868,26);sources.Text="Fresh lists load on each full scan. Location unverified.";
 LabelAt("Public links only. Samples discarded. Only proxy history is saved. No changes to IDM or Brave.",509);
 Controls.AddRange(new Control[]{link,custom,run,scan,copy,table,note,progress,sources});
 Setup();SetupWeb();OptionsBar();
 scope.SelectedIndexChanged+=(a,b)=>ScopeHint();ScopeHint(); run.Click+=async(s,e)=>{if(busy){Cancel();run.Enabled=false;note.Text="Stopping...";}else await Run();};
 FormClosing+=(s,e)=>{Cancel();foreach(var r in results.Values)if(r.live!=null)r.live.Dispose();};
 scan.Click+=(s,e)=>{if(table.SelectedItems.Count>0)CopyText(table.SelectedItems[0].Text);else note.Text="Select a proxy row first.";};
 copy.Click+=(s,e)=>CopyText((web?webTitle:title)+"\r\n"+String.Join("\r\n",table.Items.Cast<ListViewItem>().Select(row=>String.Join(" | ",row.SubItems.Cast<ListViewItem.ListViewSubItem>().Select(c=>c.Text)))));
 }
 void CopyText(string data){try{Clipboard.SetText(data);}catch{note.Text="Clipboard busy. Try again.";}}
 void Cancel(){stop=true;lock(active)foreach(var p in active)Kill(p);} static void Kill(Process p){try{if(p!=null&&!p.HasExited)p.Kill();}catch{}}
 // Read the EBML header and its DocType element, not just the file extension.
 static long Vint(byte[] b,ref int pos,int end,bool id){
 if(pos>=end||b[pos]==0)return -1;
 int mask=128,len=1;while((b[pos]&mask)==0){mask>>=1;len++;}
 if(pos+len>end||len>(id?4:8))return -1;
 long value=b[pos++]&(id?255:mask-1);
 while(--len>0)value=(value<<8)+b[pos++];return value;
 }
 static bool MKV(byte[] b,int n){
 int p=0;if(Vint(b,ref p,n,true)!=0x1A45DFA3)return false;
 long size=Vint(b,ref p,n,false);if(size<1||size>n-p)return false;
 int end=p+(int)size;
 while(p<end){
 long id=Vint(b,ref p,end,true),len=Vint(b,ref p,end,false);
 if(id<0||len<0||len>end-p)return false;
 if(id==0x4282)return len==8&&Encoding.ASCII.GetString(b,p,8)=="matroska";
 p+=(int)len;
 }return false;
 }
 static string Error(int code){
 switch(code){case 5:return "Proxy DNS";case 6:return "Host DNS";case 7:return "Connect failed";case 18:return "Transfer cut short";case 28:return "Timeout";case 35:return "TLS handshake";case 47:return "Redirect limit";case 52:return "No reply";case 56:return "Receive failed";case 60:return "Certificate error";case 97:return "Proxy handshake";default:return "Transfer failed";}
 }
 static string[] Assess(string head,byte[] buf,int n,int code,bool range,double seconds){
 var blocks=Regex.Split(head,@"(?m)^HTTP/").Skip(1).Where(x=>!Regex.IsMatch(x,@"(?i)^[\d.]+ 200 Connection established")).ToArray();
 string h=blocks.LastOrDefault()??"";
 string status=Regex.Match(h,@"^[\d.]+ (\d{3})").Groups[1].Value;
 string mime=Regex.Match(h,@"(?im)^content-type:[ \t]*([^;\r\n ]+)").Groups[1].Value.ToLowerInvariant();
 int count=Math.Min(n,buf.Length);
 string prefix=Encoding.UTF8.GetString(buf,0,Math.Min(count,2048)).TrimStart('\uFEFF',' ','\r','\n','\t');
 string magic=BitConverter.ToString(buf,0,Math.Min(count,12));
 bool attachment=Regex.IsMatch(h,@"(?im)^content-disposition:\s*attachment\b");
 bool page=mime.Contains("html")||Regex.IsMatch(prefix,@"(?is)^(?:<!--.*?-->\s*)*<(?:!doctype\s+html|html|head|body|script|title|form)\b");
 string kind=count==0?"-":page?"HTML":MKV(buf,count)?"MKV":
 magic.StartsWith("25-50-44-46-2D")?"PDF":magic.StartsWith("50-4B-03-04")?"ZIP family":
 magic.StartsWith("37-7A-BC-AF-27-1C")?"7z":magic.StartsWith("52-61-72-21")?"RAR":
 magic.StartsWith("89-50-4E-47")?"PNG":magic.StartsWith("FF-D8-FF")?"JPEG":
 magic.StartsWith("1F-8B")?"GZip":magic.StartsWith("49-44-33")?"MP3":
 count>=8&&Encoding.ASCII.GetString(buf,4,4)=="ftyp"?"MP4 family":
 mime==""||mime=="application/octet-stream"?"Data":mime.Split('/').Last();
 var cr=Regex.Match(h,@"(?im)^content-range:[ \t]*bytes 0-(\d+)/(\d+|\*)\s*$");
 var length=Regex.Match(h,@"(?im)^content-length:[ \t]*(\d+)\s*$");
 long size=-1;
 if(status=="206"&&cr.Success)long.TryParse(cr.Groups[2].Value,out size);
 else if(status=="200"&&length.Success)long.TryParse(length.Groups[1].Value,out size);
 string result;
 if(code==28)result=n==0?"Timeout (0 bytes)":"Timeout mid-transfer";
 else if(code!=0)result=Error(code)+" ("+code+")";
 else if(status!="200"&&!(range&&status=="206"))result="Unexpected response";
 else if(count==0)result="Empty response";
 else if(page)result="HTML page";
 else if(!attachment&&Regex.IsMatch(prefix,@"(?i)^(access denied|forbidden|unauthorized|too many requests|request blocked|not found|bad gateway)\b|^\{\s*""(error|errors)""\s*:"))result="Error message";
 else if(range&&status=="206"&&(!cr.Success||cr.Groups[1].Value!=(n-1).ToString()||(n<Sample&&size!=n)||(size>0&&size<n)))result="Invalid range";
 else if(range)result=status=="206"?"Range OK":"Range ignored";
 else if(n>=Full)result="10 MiB received";
 else if(size==n||size<0)result="Complete file";
 else result="Size mismatch";
 string signature=Convert.ToBase64String(buf,0,Math.Min(count,65536));
 return new[]{status==""?"-":status,n.ToString("N0"),(n/1024.0/Math.Max(.001,seconds)).ToString("F1"),kind,result,signature,size.ToString(),n.ToString()};
 } static int Pump(Stream stream,byte[] prefix,int limit,Action<int> update){
 int n=0;var chunk=new byte[32768];
 while(n<limit){
 int k=stream.Read(chunk,0,Math.Min(limit-n,chunk.Length));if(k==0)break;
 if(n<prefix.Length)Buffer.BlockCopy(chunk,0,prefix,n,Math.Min(k,prefix.Length-n));
 n+=k;update(n);
 }return n;
 }
 string[] Probe(string target,string proxy,bool range,ListViewItem row){
 string path=Path.GetTempFileName();
 try{
 var timer=Stopwatch.StartNew();long last=0;
 var b=new byte[65536];int n,code;
 string args="--connect-timeout 8 --max-time "+(range?"30 -r 0-262143":"300")+" --noproxy \"\" --proxy "+proxy.Replace("socks5:","socks5h:").Replace("socks4:","socks4a:")+" -D \""+path+"\" --url \""+target+"\"";
 using(var p=App.Open(args)){
 lock(active){active.Add(p);if(stop)Kill(p);}try{
 n=Pump(p.StandardOutput.BaseStream,b,range?Sample:Full,count=>{
 if(timer.ElapsedMilliseconds-last<400||stop||IsDisposed)return;last=timer.ElapsedMilliseconds;
 double speed=count/1024.0/timer.Elapsed.TotalSeconds;
 BeginInvoke(new Action(()=>{row.SubItems[3].Text=count.ToString("N0");row.SubItems[4].Text=speed.ToString("F1");}));
 });
 bool capped=n==(range?Sample:Full);
 if(capped)Kill(p);
 p.WaitForExit();code=capped?0:p.ExitCode; }finally{lock(active)active.Remove(p);Kill(p);}
 }
 return Assess(File.ReadAllText(path),b,n,code,range,timer.Elapsed.TotalSeconds);
 }finally{File.Delete(path);}
 }
 static bool Eligible(string[] r){
 return ((r[0]=="206"&&r[4]=="Range OK")||(r[0]=="200"&&r[4]=="Range ignored"));
 }
 static string Result(string[] r){return (r[0]=="-"?"":r[0]+" ")+r[4];}
 readonly Stopwatch downloadClock=new Stopwatch();
 static string DownloadEta(int finished,int count,double seconds){
 if(finished>=count)return "Complete";
 if(finished<Math.Min(5,Math.Max(1,count/2))||seconds<2)return "Estimating...";
 double left=Math.Ceiling(seconds*(count-finished)/finished);
 if(left<1)return "Finishing...";
 return "~"+(int)(left/60)+"m "+(int)(left%60)+"s left";
 }
 void Status(){
 progress.Value=done;
 note.Text=String.Format("{0} / {1} finished     {2} passed GET     {3} skipped GET     {4}",done,total,passed,skipped,stop?"Stopped":DownloadEta(done,total,downloadClock.Elapsed.TotalSeconds));
 }
 static void Rank(ListView table,ListViewItem row,double speed){
 row.Tag=speed;row.ForeColor=Color.Teal;row.Remove();int i=0;
 while(i<table.Items.Count&&table.Items[i].Tag is double&&(double)table.Items[i].Tag>=speed)i++;
 table.Items.Insert(i,row);
 }
 Func<string,string,bool,ListViewItem,string[]> probe;
 static bool Matches(string[] first,string[] second){
 return first[5]==second[5]&&(first[6]==second[6]||long.Parse(first[6])<=0||long.Parse(second[6])<=0)
 &&(second[4]!="Complete file"||int.Parse(second[7])>=int.Parse(first[7])&&(long.Parse(first[6])<=0||first[6]==second[7]));
 }
 async Task Worker(string url,Queue<ListViewItem> queue){
 while(!stop&&queue.Count>0){
 var row=queue.Dequeue();int col=1;bool retried=false;
 try{
 string server=row.Text;
 string[] first=null;
 for(int step=1;step<=2;step++){
 if(stop)return;
 col=step;bool range=col==1;
 row.SubItems[col].Text="Connecting...";
 row.SubItems[3].Text="0";row.SubItems[4].Text="-";
 var r=await Task.Run(()=>probe(url,server,range,row));
 if(!stop&&!IsDisposed&&!retried&&reliable.Contains(server)&&TimedOut(r[4])){
 retried=true;retryCount++;Summary();row.SubItems[col].Text="Retrying...";
 r=await Task.Run(()=>probe(url,server,range,row));
 }
 if(IsDisposed)return;
 if(stop){row.SubItems[col].Text="Stopped";return;}
 for(int j=1;j<=3;j++)row.SubItems[j+2].Text=r[j];
 row.SubItems[col].Text=Result(r);
 if(range){
 if(!Eligible(r))break;
 first=r;continue;
 }
 if(r[4]=="10 MiB received"||r[4]=="Complete file"){
 if(Matches(first,r)){Rank(table,row,double.Parse(r[2]));passed++;}
 else row.SubItems[2].Text="Content mismatch";
 }
 }
 }catch(Exception ex){if(IsDisposed)return;row.SubItems[col].Text=ex.GetType().Name;}
 if(col==1){row.SubItems[2].Text="Skipped";skipped++;}
 if(row.Tag==null)row.ForeColor=Color.Maroon;
 Record(row);done++;Status();
 }} async Task Batch(string target,string[] list){
 downloadClock.Restart();done=passed=skipped=0;total=list.Length;progress.Value=0;progress.Maximum=total;Status();
 var initial=new Queue<ListViewItem>();
 table.BeginUpdate();
 foreach(string proxy in list){
 var row=new ListViewItem(new[]{proxy,"Waiting","-","-","-","-"});
 initial.Enqueue(row);table.Items.Add(row);
 }
 table.EndUpdate();
 using(var tick=new System.Windows.Forms.Timer{Interval=1000}){
 tick.Tick+=(sender,args)=>{if(!IsDisposed&&!stop)Status();};tick.Start();
 try{await Task.WhenAll(Enumerable.Range(0,4).Select(i=>Worker(target,initial)));}
 finally{tick.Stop();downloadClock.Stop();}
 }
 if(!IsDisposed){if(stop)foreach(ListViewItem row in table.Items)foreach(ListViewItem.ListViewSubItem cell in row.SubItems)if(cell.Text=="Waiting")cell.Text="Stopped";Status();}
 }
 class Feed {
 public string name,url,kind,status="";public int pages,expected,cachedCount; public string detail="";
 public HashSet<string> entries=new HashSet<string>();
 public Feed(string n,string u,string k){name=n;url=u;kind=k;}
 }
 static IEnumerable<Feed> Feeds(){
 foreach(var p in new[]{"http","https","socks4","socks5"})yield return new Feed("ProxySpace "+p,"https://proxyspace.pro/country/ir/"+p+".txt",p);
 yield return new Feed("ProxyHub","https://proxyhub.me/en/ir-free-proxy-list.html","html");
 foreach(var p in new[]{"http","https","socks4","socks5"})yield return new Feed("ProxyHub "+p,"https://proxyhub.me/en/ir-"+p+"-proxy-list.html","html");
 yield return new Feed("Proxy5","https://proxy5.net/free-proxy/iran","html");
 yield return new Feed("Proxifly","https://raw.githubusercontent.com/proxifly/free-proxy-list/main/proxies/countries/IR/data.json","uri");
 yield return new Feed("Litport","https://raw.githubusercontent.com/litportnet/free-proxy-list/main/proxies/countries/ir/all.txt","uri");
 const string git="https://raw.githubusercontent.com/";
 foreach(var p in new[]{"http","socks4","socks5"})yield return new Feed("Databay "+p,git+"databay-labs/free-proxy-list/master/by-country/ir/"+p+".txt",p);
 yield return new Feed("Hproxy",git+"hproxy-com/free-proxy-list/main/live.json","hp");
 yield return new Feed("Free Proxy Health",git+"xyzs996/free-proxy-health-list/main/proxies/countries/ir/data.json","health");
 yield return new Feed("Monosans",git+"monosans/proxy-list/main/proxies.json","mono");
 yield return new Feed("ProxyScrape",git+"ProxyScrape/free-proxy-list/main/proxies/countries/ir/data.txt","uri");
 }
 const string schemes="http|https|socks4|socks5";
 const string ip=@"(?:[0-9]{1,3}\.){3}[0-9]{1,3}";
 static bool Safe(string value){return Regex.IsMatch(value,@"\A(?:"+schemes+")://"+ip+@":[0-9]{1,5}\z")&&App.Valid(value.Split('/').Last());}
 static string Field(J obj,string name){return BrowserSession.Str(obj,name).Trim().ToLowerInvariant();}
 static J Child(J obj,string name){return obj!=null&&obj.ContainsKey(name)?obj[name] as J:null;}
 static bool Structured(string kind){return kind=="mono"||kind=="health"||kind=="hp";}
 static IEnumerable<string> RegionalRows(string raw,string kind){
 var serializer=new JavaScriptSerializer{MaxJsonLength=3145728,RecursionLimit=20};
 var rows=serializer.DeserializeObject(raw) as object[];
 if(rows==null)throw new FormatException();
 foreach(var obj in rows){
 var row=obj as J;if(row==null)continue;
 string country=kind=="mono"?Field(Child(Child(row,"geolocation"),"country"),"iso_code"):Field(row,"country");
 if(country!="ir"||Field(row,"username")!=""||Field(row,"password")!=""||Field(row,"alive")=="false")continue;
 string risk=Field(row,"threat");
 if(kind=="health"&&risk!=""&&risk!="none"&&risk!="unknown")continue;
 string addr=Field(row,kind=="hp"?"ip":"host")+":"+Field(row,"port");
 if(!App.Valid(addr))continue;
 object[] protocols=kind=="hp"?(row.ContainsKey("protocols")?row["protocols"] as object[]:null):new object[]{Field(row,"protocol")};
 if(protocols==null)continue;
 foreach(object item in protocols){
 string proto=Convert.ToString(item).Trim().ToLowerInvariant();
 // Use HTTP CONNECT for destinations advertised as HTTPS-capable.
 if(proto=="https"&&(kind=="hp"||kind=="health"))proto="http";
 string key=proto+"://"+addr;
 if(Safe(key))yield return key;
 }
 }
 }
 static IEnumerable<string> Decode(string raw,string kind){
 if(Structured(kind)){foreach(var a in RegionalRows(raw,kind))yield return a;yield break;}
 string pat=@"(?m)^\s*("+ip+@":[0-9]{1,5})\s*$";
 if(kind=="html"){
 raw=WebUtility.HtmlDecode(Regex.Replace(raw,"<[^>]+>"," "));
 pat=@"\b("+ip+@")\s*[:\s]\s*([0-9]{1,5})\s+((?:"+schemes+@")\b(?:[ ,/|]+(?:"+schemes+@")\b)*)";
 }else if(kind=="uri")pat=@"\b("+schemes+")://("+ip+@":[0-9]{1,5})\b";
 foreach(Match m in Regex.Matches(raw,pat,RegexOptions.IgnoreCase)){
 var g=m.Groups;
 if(kind=="html"){
 foreach(string protocol in Regex.Split(g[3].Value.ToLowerInvariant(),@"[ ,/|]+")){
 var key=protocol+"://"+g[1].Value+":"+g[2].Value;if(Safe(key))yield return key;
 }
 continue;
 }
 string a=kind=="uri"?m.Value:kind+"://"+g[1].Value;
 a=a.ToLowerInvariant();if(Safe(a))yield return a;
 }}
 static IEnumerable<string> Pages(string html,Uri root){
 foreach(Match m in Regex.Matches(html,@"(?is)<a\b([^>]*?)href\s*=\s*['""]([^'""<>]+)['""]([^>]*)>(.*?)</a>")){
 string label=WebUtility.HtmlDecode(Regex.Replace(m.Groups[4].Value,"<[^>]+>","")).Trim();
 if(!Regex.IsMatch(m.Groups[1].Value+" "+m.Groups[3].Value,@"(?i)\bclass\s*=\s*['""][^'""]*\bpage-link\b")&&!Regex.IsMatch(label,@"^[›»>→]+\s*\d+$")&&!Regex.IsMatch(label,@"(?i)^(\d+|next.*|>|>>|»|›|→)$")&&!Regex.IsMatch(m.Value,@"(?i)(?:rel|aria-label|title)\s*=\s*['""]next"))continue;
 Uri u;if(!Uri.TryCreate(root,WebUtility.HtmlDecode(m.Groups[2].Value),out u)||u.Scheme!="https"||u.Host!=root.Host||!u.IsDefaultPort||u.UserInfo!=""||u.Fragment!="")continue;
 if(u.AbsolutePath==root.AbsolutePath&&Regex.IsMatch(u.Query,@"^\?(?:page|p|offset|start)=\d{1,6}$",RegexOptions.IgnoreCase))yield return u.AbsoluteUri;
 else if(Regex.IsMatch(u.AbsolutePath,@"^/en/ir-(?:free|http|https|socks4|socks5)-proxy-list(?:-page)?-\d+\.html$")&&u.Query=="")yield return u.AbsoluteUri;
 }}
 static int PageNumber(string url){
 var m=Regex.Match(url,@"[?&]page=(\d{1,6})$");return m.Success?int.Parse(m.Groups[1].Value):1;
 }
 static string SourceError(string code){
 switch(code){
 case "403":return "403 Access denied";
 case "404":return "404 Page not found";
 case "429":return "429 Rate limited";
 default:return "HTTP "+code;
 }}
 static string NoRows(string raw){
 string t=raw.Trim();
 if(t=="[]"||Regex.IsMatch(t,@"(?i)\bno proxies (?:available|found)\b"))return "Empty list";
 if(t=="")return "Empty response";
 if(Regex.IsMatch(t,@"(?i)loading free proxy list|load more"))return "Dynamic table";
 return "No readable rows";
 }
 static int Expected(string raw){
 var m=Regex.Match(WebUtility.HtmlDecode(Regex.Replace(raw,"<[^>]+>"," ")),@"(?i)browse the latest\s+([\d,]+)\s+free");
 int n;return int.TryParse(m.Groups[1].Value.Replace(",",""),out n)?n:0;
 }
 static string Coverage(Feed f,string issue){
 if(issue!="")return (f.entries.Count>0?"Partial / ":"")+issue;
 if(f.expected>f.entries.Count)return "Partial / "+f.expected+" advertised";
 return f.entries.Count==0?"No readable rows":"OK";
 }
 readonly object listBrowser=new object();
 BrowserInfo sourceBrowser;
 Feed ReadFeed(Feed f){
 var pending=new Queue<string>();pending.Enqueue(f.url);var seen=new HashSet<string>{f.url};
 bool dynamicTable=false;
 try{
 if(f.name=="Proxy5"&&sourceBrowser!=null){
 f.detail="Public Iran table / "+sourceBrowser.name;
 lock(listBrowser){
 if(stop){f.status="Stopped";return f;}
 using(var session=new BrowserSession()){
 session.Start(sourceBrowser.path,"");
 string result=session.WalkList(f.url,()=>stop,rows=>{
 var values=Decode(rows,"html").ToArray();
 if(values.Length==0)return -1;
 f.pages++;f.entries.UnionWith(values);return values.Length;
 });
 f.status=Coverage(f,result);
 if(session.advertised>0)f.detail+=" / "+session.visibleRows+" of "+session.advertised+" rows";
 if(result.Contains("challenge"))f.detail+=" / Verification required. Automatic import stopped. Optional manual export available.";else if(result.Contains("403"))f.detail+=" / Provider refused the request. Try an official export.";
 return f;
 }}
 }
 f.detail="HTTPS list";
 while(!stop&&pending.Count>0&&f.pages<20){
 string address=pending.Dequeue(),raw;
 using(var p=App.Open("--max-time 12 --max-filesize 3145728 -w \"\\n%{http_code}\" --url \""+address+"\"")){
 lock(active){active.Add(p);if(stop)Kill(p);}
 try{
 raw=p.StandardOutput.ReadToEnd();p.WaitForExit();
 if(stop){f.status="Stopped";return f;}
 if(p.ExitCode!=0){f.detail+=" / page "+PageNumber(address);f.status=Coverage(f,Error(p.ExitCode)+" ("+p.ExitCode+")");return f;}
 int i=raw.LastIndexOf('\n');if(i<0){f.status="Missing status";return f;}
 string status=raw.Substring(i+1).Trim();raw=raw.Substring(0,i);
 if(status!="200"){
 f.detail+=" / page "+PageNumber(address)+" / "+Reason(status,raw);
 f.status=Coverage(f,SourceError(status));return f;}
 }finally{lock(active)active.Remove(p);Kill(p);}
 }
 f.pages++;
 string[] items;
 try{items=Decode(raw,f.kind).ToArray();}catch(ArgumentException){if(!Structured(f.kind))throw;f.status="Invalid feed JSON";return f;}catch(FormatException){f.status="Unexpected feed format";return f;}
 if(Structured(f.kind)&&items.Length==0){f.status="No eligible IR rows";return f;}
 f.entries.UnionWith(items);
 if(f.kind=="html"){
 f.expected=Math.Max(f.expected,Expected(raw));
 dynamicTable=(f.name=="Proxy5"&&NoRows(raw)!="Empty list"&&raw.Trim()!="")||NoRows(raw)=="Dynamic table"||Regex.IsMatch(raw,@"(?i)(pagination|load-more|page-next)");
 foreach(string next in Pages(raw,new Uri(address)).OrderBy(PageNumber))if(seen.Add(next))pending.Enqueue(next);
 if(pending.Count>1)pending=new Queue<string>(pending.OrderBy(PageNumber));
 }
 if(items.Length==0&&pending.Count==0&&(!dynamicTable||NoRows(raw)=="Empty list")&&f.expected==0){f.status=Coverage(f,NoRows(raw));return f;}
 }
 string issue=stop?"Stopped":pending.Count>0?"20-page limit":"";
 if(issue==""&&f.kind=="html"&&f.pages<20&&(f.expected>f.entries.Count||dynamicTable&&f.expected==0)){
 if(sourceBrowser==null)issue="Dynamic / no browser";
 else lock(listBrowser){
 if(stop){f.status="Stopped";return f;}
 using(var session=new BrowserSession()){
 session.Start(sourceBrowser.path,"");
 int rendered=0;
 f.detail+=" / "+sourceBrowser.name+" pagination";
 issue=session.WalkList(f.url,()=>stop,rows=>{
 var items=Decode(rows,"html").ToArray();
 if(items.Length==0)return -1;
 rendered++;f.pages=Math.Max(f.pages,rendered);f.entries.UnionWith(items);return f.expected>0&&f.entries.Count>=f.expected?0:items.Length;
 });
 }
 }
 }
 if(f.expected>f.entries.Count&&issue=="")f.detail+=" / No further usable page link";
 f.status=Coverage(f,issue);
 }catch(Exception e){f.status=Coverage(f,stop?"Stopped":e is OperationCanceledException?"Browser timeout":e.GetType().Name);}
 return f;
 }
 static string Reason(string code,string body){
 if(code=="429")return "Too many requests";
 if(Regex.IsMatch(body,@"(?i)verify (?:that )?you are human|captcha|checking your browser|just a moment\.\.\."))return "Verification page detected";
 if(Regex.IsMatch(body,@"(?i)rate limit|too many requests"))return "Rate limit message";
 if(code=="403")return "Access refused. No specific reason confirmed";
 return SourceError(code);
 }
 static string CacheFile(string folder,Feed f){
 if(!Feeds().Any(x=>x.name==f.name&&x.url==f.url))throw new ArgumentException();
 return Path.Combine(folder,"source-"+f.name.Replace(" ","-")+".tsv");
 }
 static void ApplyCache(string folder,Feed f,DateTime now,bool fallback){
 if(f.kind=="local"||f.status=="Stopped")return;
 string tmp=null;
 try{
 var path=CacheFile(folder,f);
 string[] old=new string[0];double hours=0;
 if(File.Exists(path)){
 if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException();
 if(new FileInfo(path).Length<4000000){
 var lines=File.ReadAllLines(path);
 long ticks;
 if(lines.Length>2&&lines[0]==f.url&&long.TryParse(lines[1],out ticks)&&ticks>0&&ticks<=now.Ticks){
 hours=TimeSpan.FromTicks(now.Ticks-ticks).TotalHours;
 if(hours<24)old=lines.Skip(2).Where(Safe).Distinct().ToArray();
 else {File.Delete(path);f.detail+=" / Cache expired";}
 }else f.detail+=" / Invalid cache ignored";
 }
 }
 bool complete=f.status=="OK"&&f.entries.Count>0;
 if(f.status=="Empty list"){File.Delete(path);return;}
 if(!complete&&fallback&&old.Length>0){
 int before=f.entries.Count;
 f.entries.UnionWith(old);f.cachedCount=f.entries.Count-before;
 if(f.cachedCount>0){
 f.detail+=" / Cache age "+hours.ToString("0.0")+" h";
 f.status+=" +"+f.cachedCount+" cached";return;
 }
 }
 if(!complete&&(!f.status.StartsWith("Partial")||old.Length>0||f.entries.Count==0))return;
 tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
 File.WriteAllLines(tmp,new[]{f.url,now.Ticks.ToString(Inv)}.Concat(f.entries.OrderBy(s=>s)));
 if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
 }catch{f.detail+=" / Local cache unavailable";}
 finally{try{if(tmp!=null&&File.Exists(tmp))File.Delete(tmp);}catch{}}
 }
 Feed Fetch(Feed f,bool fallback){
 ReadFeed(f);
 if(!stop)try{EnsureData();ApplyCache(Root,f,DateTime.UtcNow,fallback);}catch{f.detail+=" / Cache unavailable";}
 return f;
 }
 void PublishOne(Feed selected){
 var group=imported.Where(x=>x.kind!="local"&&x.name!=selected.name).Concat(new[]{selected}).ToArray();
 PublishLists(group);report="Last refreshed "+selected.name+" only. Other rows retain previous counts. "+report;
 }
 void PublishLists(Feed[] group){
 var feeds=group.Where(x=>x.kind!="local").ToArray();
 if(extra!=null)feeds=feeds.Concat(new[]{extra}).ToArray();
 foreach(var f in feeds)if(f.status=="")f.status="Stopped";
 imported=feeds;
 fresh=feeds.SelectMany(f=>f.entries).Distinct().ToArray();
 int cached=feeds.Sum(f=>f.cachedCount);
 report=fresh.Length+" distinct available entries, "+(feeds.Sum(f=>f.entries.Count)-fresh.Length)+" overlaps, "+cached+" cached additions before deduplication.";
 if(stop)fresh=new string[0];
 sources.Text=stop?"Refresh stopped. History kept.":fresh.Length>0?fresh.Length+" distinct entries. See Sources for cache, counts and errors.":"No entries. Smart scan can still use history.";
 }
 static void CacheTests(){
 var folder=Path.Combine(Path.GetTempPath(),"IranTest-cache-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
 var now=DateTime.UtcNow;
 Func<Feed> sample=()=>Feeds().First(x=>x.name=="Proxy5");
 const string one="http://1.2.3.4:80",two="socks5://8.8.8.8:1080";
 try{
 var f=sample();f.status="OK";f.entries.Add(one);ApplyCache(folder,f,now,true);
 f=sample();f.status="403 Access denied";ApplyCache(folder,f,now.AddHours(1),false);
 if(f.entries.Count!=0)throw new Exception("Fresh only");
 f=sample();f.status="403 Access denied";ApplyCache(folder,f,now.AddHours(2),true);
 if(!f.entries.Contains(one)||f.cachedCount!=1)throw new Exception("Cache fallback");
 f=sample();f.status="Partial / browser timeout";f.entries.Add(two);ApplyCache(folder,f,now.AddHours(23),true);
 if(f.entries.Count!=2)throw new Exception("Partial recovery");
 f=sample();f.status="Timeout";ApplyCache(folder,f,now.AddHours(24),true);
 if(f.entries.Count!=0||File.Exists(CacheFile(folder,f)))throw new Exception("Cache TTL");
 }finally{File.Delete(CacheFile(folder,sample()));Directory.Delete(folder);}
 }
 Button refresh=new Button(),details=new Button(),history=new Button();
 
 string report="No sources loaded yet.";
 string db=Path.Combine(Root,"history.tsv");
 static readonly System.Globalization.CultureInfo Inv=System.Globalization.CultureInfo.InvariantCulture;
 const string Header="IranTest10\tproxy history v1";
 class RecordSet {
 public int tries,hits,fail;
 public double avg;
 public DateTime last;
 public bool Active(int limit){return hits>0 && fail<limit;}
 public RecordSet Copy(){return (RecordSet)MemberwiseClone();}
 public double Rate{get{return tries==0?0:(double)hits/tries;}}
 public string Summary{get{return tries==0?"—":hits+"/"+tries+"  "+Rate.ToString("P0");}}
 public void Add(bool pass,double value){
 tries++;
 if(!pass){fail++;return;}
 hits++;fail=0;last=DateTime.UtcNow;
 avg+=(value-avg)/hits;
 }
 public string Pack(){return String.Join("\t",tries,hits,fail,avg.ToString("R",Inv),last.Ticks);}
 public static RecordSet Parse(string[] a,int i){
 var m=new RecordSet{tries=int.Parse(a[i],Inv),hits=int.Parse(a[i+1],Inv),fail=int.Parse(a[i+2],Inv),avg=double.Parse(a[i+3],Inv),last=new DateTime(long.Parse(a[i+4],Inv),DateTimeKind.Utc)};
 if(m.tries<0||m.tries>100000000||m.hits<0||m.hits>m.tries||m.fail<0||m.fail>m.tries-m.hits||double.IsNaN(m.avg)||m.avg<0||m.avg>1e12||m.last>DateTime.UtcNow.AddDays(1)||(m.hits==0)!=(m.last.Ticks==0))throw new FormatException("Invalid proxy statistics.");
 return m;
 }
 }
 class Stat{
 public RecordSet file=new RecordSet(),page=new RecordSet();
 public RecordSet For(bool website){return website?page:file;}
 public Stat Copy(){return new Stat{file=file.Copy(),page=page.Copy()};}
 public DateTime Last{get{return page.last>file.last?page.last:file.last;}}
 public void Set(bool website,RecordSet record){if(website)page=record;else file=record;}
 public bool HasResults{get{return file.hits>0||page.hits>0;}}
 }
 Dictionary<string,Stat> stats=new Dictionary<string,Stat>();
 bool saveEnabled=false;
 ComboBox scope=new ComboBox();
 Label totals=new Label();
 HashSet<string> prior=new HashSet<string>(),reliable=new HashSet<string>();
 Dictionary<string,Stat> beforeWeb=new Dictionary<string,Stat>();
 HashSet<string> successes=new HashSet<string>(),removed=new HashSet<string>();
 int freshCount,overlap,savedCount,retryCount;
 string oneTime;
 string scopeName="Smart scan";
 string[] fresh=new string[0];
 bool unsaved;
 static Dictionary<string,Stat> LoadHistory(string path){
 var data=new Dictionary<string,Stat>();
 if(new FileInfo(path).Length>16000000)throw new IOException("History file is too large.");
 bool first=true,legacy=true;
 foreach(var line in File.ReadLines(path)){
 if(first){first=false;if(line==Header){legacy=false;continue;}}
 if(String.IsNullOrWhiteSpace(line))continue;
 var v=line.Split('\t');
 if(v.Length!=(legacy?6:11)||!Safe(v[0])||data.ContainsKey(v[0]))throw new FormatException("Invalid or duplicate history row.");
 Stat s=new Stat();
 if(legacy){
 double speed;
 if(!double.TryParse(v[4].Replace(',','.'),System.Globalization.NumberStyles.Float,Inv,out speed))speed=0;
 var date=DateTime.ParseExact(v[3],"yyyy-MM-dd HH:mm:ss",Inv);
 s.file=RecordSet.Parse(new[]{v[1],v[2],"0",speed.ToString("R",Inv),date.Ticks.ToString(Inv)},0);
 }else{s.file=RecordSet.Parse(v,1);s.page=RecordSet.Parse(v,6);}
 if(s.Last.Ticks==0)throw new FormatException("Missing successful test.");
 data.Add(v[0],s);
 }
 return data;
 }
 static string LegacyPath{get{return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"IranTest9-Data","history.tsv");}}
 void Restore(){
 if(File.Exists(db))stats=LoadHistory(db);
 else if(File.Exists(LegacyPath)){
 stats=LoadHistory(LegacyPath);Persist();
 }
 }
 string ModeName{get{return web?"Website":"Download";}}
 int SavedCount{get{return stats.Count(x=>x.Value.For(web).Active(prefs.limit));}}
 void HistoryCount(){
 history.Text=!saveEnabled?"History unavailable":unsaved?"History (unsaved)":"History ("+SavedCount+")";
 }
 void Forget(string key){
 Stat s;if(!stats.TryGetValue(key,out s))return;
 s.Set(web,new RecordSet());if(!s.HasResults)stats.Remove(key);
 beforeWeb.Remove(key);
 }
 int MergeHistory(Dictionary<string,Stat> incoming){
 int count=0;
 foreach(var x in incoming){
 var m=x.Value.For(web);if(!m.Active(prefs.limit))continue;
 Stat s;if(!stats.TryGetValue(x.Key,out s))s=new Stat();
 if(s.For(web).Active(prefs.limit))continue;
 s.Set(web,m.Copy());stats[x.Key]=s;beforeWeb.Remove(x.Key);count++;
 }
 return count;
 }
 void WriteHistory(string path,bool selectedOnly=false){
 if(selectedOnly&&String.Equals(Path.GetFullPath(path),Path.GetFullPath(db),StringComparison.OrdinalIgnoreCase))throw new IOException("Choose a backup file outside the active history file.");
 var records=stats.AsEnumerable();
 if(selectedOnly)records=records.Where(x=>x.Value.For(web).Active(prefs.limit));
 var tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
 try{
 File.WriteAllLines(tmp,new[]{Header}.Concat(records.Select(x=>x.Key+"\t"+(selectedOnly&&web?new RecordSet():x.Value.file).Pack()+"\t"+(selectedOnly&&!web?new RecordSet():x.Value.page).Pack())));
 if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
 }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 void Persist(){
 if(!saveEnabled)return;
 try{EnsureData();WriteHistory(db);unsaved=false;}
 catch{unsaved=true;}
 HistoryCount();
 }
 double Priority(Stat s){
 var m=s.For(web);
 var age=Math.Max(0,(DateTime.UtcNow-(m.hits==0?s.Last:m.last)).TotalDays);
 double performance=m.hits==0?0:web?1/(1+m.avg/5):m.avg/(500+m.avg);
 return (m.Active(prefs.limit)?3:0)+(m.fail>=3?-2:0)+2*m.Rate+1/(1+age/7)+performance-m.fail*.18;
 }
 string[] Winners(){return stats.Where(x=>x.Value.For(web).Active(prefs.limit)).OrderByDescending(x=>Priority(x.Value)).ThenByDescending(x=>x.Value.For(web).last).Select(x=>x.Key).ToArray();}
 void Summary(){
 totals.Text=scopeName+"    |    Lists "+freshCount+"    Saved "+savedCount+"    Overlap "+overlap+"    Recovered "+successes.Count(k=>prior.Contains(k))+"    New "+successes.Count(k=>!prior.Contains(k))+"    Retried "+retryCount+"    Removed "+removed.Count;
 }
 string[] Plan(string proxy){
 beforeWeb.Clear();successes.Clear();removed.Clear();retryCount=0;
 prior=new HashSet<string>(Winners());
 reliable=new HashSet<string>(prior.Where(k=>stats[k].For(web).Rate>=.5&&stats[k].For(web).fail<3));
 bool single=proxy!="";
 scopeName=single?"Single proxy":scope.Text;
 var saved=single||scope.SelectedIndex==2?new string[0]:Winners();
 var incoming=single||scope.SelectedIndex==1?new string[0]:fresh;
 savedCount=saved.Length;freshCount=incoming.Length;
 var list=single?new[]{proxy}:saved.Concat(incoming).Distinct().ToArray();
 overlap=single?0:savedCount+freshCount-list.Length;
 Summary();return list;
 }
 static bool TimedOut(string text){return Regex.IsMatch(text??"","timeout|timed[ _-]?out",RegexOptions.IgnoreCase);}
 void Track(string key,bool website,bool pass,double value){
 Score(key,pass);
 if(!saveEnabled||isTrusted||!Safe(key))return;
 Stat s;bool existed=stats.TryGetValue(key,out s);
 if(website){
 if(!beforeWeb.ContainsKey(key))beforeWeb[key]=s==null?null:s.Copy();
 var old=beforeWeb[key];s=old==null?null:old.Copy();
 stats.Remove(key);removed.Remove(key);successes.Remove(key);
 }
 if(!pass&&(s==null||!s.For(website).Active(prefs.limit))){
 if(s!=null)stats[key]=s;
 if(website&&existed){Persist();Summary();}
 return;
 }
 if(s==null)s=new Stat();
 if(pass&&!s.For(website).Active(prefs.limit))s.Set(website,new RecordSet());
 s.For(website).Add(pass,value);
 if(pass)successes.Add(key);
 if(!s.For(website).Active(prefs.limit)){s.Set(website,new RecordSet());removed.Add(key);}
 if(s.HasResults)stats[key]=s;else stats.Remove(key);
 Persist();Summary();
 }
 void Record(ListViewItem row){Track(row.Text,false,row.Tag is double,row.Tag is double?(double)row.Tag:0);}
 void ShowText(string heading,string text){
 using(var d=new Form{Text=heading,ClientSize=new Size(850,395),StartPosition=FormStartPosition.CenterParent}){
 d.Controls.Add(new TextBox{ReadOnly=true,Multiline=true,WordWrap=false,ScrollBars=ScrollBars.Both,Dock=DockStyle.Fill,Font=new Font("Consolas",10),Text=text});d.ShowDialog(this);}
 }
 void HistoryWindow(){
 if(busy)return;
 if(!saveEnabled){MessageBox.Show("History is unavailable. Check the data folder and history.tsv before restarting.");return;}
 string retest=null;
 using(var f=new Form{Text="IranTest 10.4   /   "+ModeName+" history",Font=Font,ClientSize=new Size(1000,470),StartPosition=FormStartPosition.CenterParent,BackColor=Color.White,MinimumSize=new Size(850,420)}){
 var grid=new ListView{View=View.Details,FullRowSelect=true,MultiSelect=false,HideSelection=false,Bounds=new Rectangle(16,54,968,310),Anchor=AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Top|AnchorStyles.Bottom};
 string[] heads={"Proxy","Passes / tests",web?"Avg seconds":"Avg KiB/s","Last pass (UTC)","Failure streak","Status"};
 int[] sizes={248,155,125,175,125,106};
 for(int i=0;i<heads.Length;i++)grid.Columns.Add(heads[i],sizes[i]);
 var titleLabel=new Label{Bounds=new Rectangle(16,16,962,30),Font=new Font(Font,FontStyle.Bold),ForeColor=Color.Teal};
 var hint=new Label{Bounds=new Rectangle(16,373,960,34),Anchor=AnchorStyles.Bottom|AnchorStyles.Left,Text="All actions apply only to "+ModeName+" history. Retest uses the address in the main window."};
 f.Controls.AddRange(new Control[]{grid,titleLabel,hint});
 Action fill=()=>{
 grid.BeginUpdate();grid.Items.Clear();
 foreach(string key in Winners()){
 var s=stats[key];
 var current=s.For(web);int fail=current.fail;
 string state=fail>=prefs.limit?"Inactive":fail>=3?"Unstable":fail>0?"Retry":current.tries==0?"Untested":current.hits<3?"New":current.Rate>=.85?"Excellent":current.Rate>=.5?"Good":"Mixed";
 var item=new ListViewItem(new[]{key,current.Summary,current.avg.ToString(web?"F1":"N1"),current.last.ToString("yyyy-MM-dd HH:mm"),fail.ToString(),state});
 item.ForeColor=fail>=3?Color.Maroon:fail>0?Color.DarkGoldenrod:Color.Teal;grid.Items.Add(item);
 }
 grid.EndUpdate();titleLabel.Text=ModeName+" history     /     "+SavedCount+" saved     /     Removal after "+prefs.limit+" consecutive failures";
 };
 Func<string> selected=()=>grid.SelectedItems.Count==1?grid.SelectedItems[0].Text:null;
 int left=16;
 Action<string,Action> add=(caption,action)=>{
 var btn=new Button{Text=caption,Bounds=new Rectangle(left,416,122,36),Anchor=AnchorStyles.Bottom|AnchorStyles.Left};
 left+=132;
 btn.Click+=(sender,args)=>{try{action();}catch(Exception ex){MessageBox.Show(f,ex.Message,"History");}};
 f.Controls.Add(btn);
 };
 add("Copy",()=>{var key=selected();if(key!=null)CopyText(key);else hint.Text="Select a proxy first.";});
 add("Retest",()=>{var key=selected();if(key==null){hint.Text="Select a proxy first.";return;}
 Uri u;if(!TryTarget(link.Text,web,out u)||web&&trusted.Checked){hint.Text="Enter a valid address in the main window and turn off trusted-only mode before retesting.";return;}
 retest=key;f.Close();});
 add("Remove",()=>{var key=selected();if(key==null)return;if(MessageBox.Show(f,"Remove "+key+" from "+ModeName+" history?","Remove proxy",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
 Forget(key);Persist();fill();});
 add("Clear all",()=>{if(MessageBox.Show(f,"Clear only "+ModeName+" history?","Clear history",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 foreach(var key in stats.Keys.ToArray())Forget(key);Persist();fill();});
 add("Import",()=>{using(var dlg=new OpenFileDialog{Filter="IranTest history (*.tsv)|*.tsv",Title="Import v9 or v10 history"}){
 if(dlg.ShowDialog(f)!=DialogResult.OK)return;
 var incoming=LoadHistory(dlg.FileName);int count=MergeHistory(incoming);
 Persist();fill();hint.Text="Imported "+count+" proxies. Existing rows were kept. Skipped "+(incoming.Count-count)+".";
 }});
 add("Export",()=>{using(var dlg=new SaveFileDialog{Filter="IranTest history (*.tsv)|*.tsv",FileName="IranTest10-"+ModeName+"-history.tsv"}){
 if(dlg.ShowDialog(f)!=DialogResult.OK)return;
 WriteHistory(dlg.FileName,true);hint.Text="Saved "+SavedCount+" proxy records. Keep backups private.";
 }});
 add("Close",()=>f.Close());
 fill();f.ShowDialog(this);
 }
 if(retest!=null){oneTime=retest;run.PerformClick();oneTime=null;}
 }

 void ScopeHint(){
 totals.Text=!saveEnabled?"History unavailable. Check the data folder and history.tsv.":unsaved?"History could not be saved. Check folder permissions.":scope.SelectedIndex==1?"Saved "+ModeName+" proxies only. No public lists will be fetched.":scope.SelectedIndex==2?"Current source lists only. Successful proxies will still be saved.":"Saved "+ModeName+" proxies first, then fresh entries. Overlaps are checked once.";
 }
 Feed[] imported=new Feed[0],scanned=new Feed[0];
 Feed extra;
 string lastMode="";
 HashSet<string> testedKeys=new HashSet<string>(),passedKeys=new HashSet<string>();
 void Score(string key,bool ok){
 testedKeys.Add(key);
 if(ok)passedKeys.Add(key);else passedKeys.Remove(key);
 }
 void BeginReport(string proxy,string[] list){
 testedKeys.Clear();passedKeys.Clear();
 lastMode=mode.Text+" / "+scopeName;
 var group=new List<Feed>();
 if(proxy==""&&scope.SelectedIndex!=1)group.AddRange(imported);
 if(proxy!=""||scope.SelectedIndex!=2){
 var local=new Feed(proxy!=""?"Single proxy":"Saved history","","local"){status="Local"};
 local.entries.UnionWith(proxy!=""?list:list.Where(k=>prior.Contains(k)).ToArray());
 group.Add(local);
 }
 scanned=group.ToArray();
 }
 static string Provider(Feed f){
 if(f.kind=="local")return "";
 foreach(string p in new[]{"ProxyHub","ProxySpace","Databay"})if(f.name.StartsWith(p+" "))return p;
 return f.name;
 }
 static Dictionary<string,string> Owners(Feed[] group){
 var owners=new Dictionary<string,string>();
 foreach(var f in group){
 string provider=Provider(f);if(provider=="")continue;
 foreach(var key in f.entries){
 string previous;
 if(!owners.TryGetValue(key,out previous))owners[key]=provider;
 else if(previous!=provider)owners[key]="";
 }
 }
 return owners;
 }
 static string Rows(Feed[] group,HashSet<string> tested,HashSet<string> passed){
 var sb=new StringBuilder();var owners=Owners(group);
 const string format="{0,-19}{1,6}{2,8}{3,11}{4,8}{5,8}{6,18}{7,8}   {8}";
 sb.AppendLine(String.Format(format,"Source","Pages","Unique","Exclusive","Tested","Passed","Exclusive passes","Rate","Status"));
 foreach(var f in group){
 bool local=f.kind=="local";
 int n=tested==null?0:f.entries.Count(tested.Contains),v=passed==null?0:f.entries.Count(passed.Contains);
 int only=0,wins=0;
 if(!local)foreach(var key in f.entries)if(owners[key]!=""){only++;if(passed!=null&&passed.Contains(key))wins++;}
 sb.AppendLine(String.Format(format,f.name,local?"-":f.pages.ToString(),f.entries.Count,local?"-":only.ToString(),tested==null?"-":n.ToString(),n==0?"-":v.ToString(),local||n==0?"-":wins.ToString(),n==0?"-":(100.0*v/n).ToString("0.#")+"%",f.status));
 }
 sb.AppendLine("Exclusive = listed by just one provider in this import. History and manual imports are excluded.");
 sb.AppendLine("Exclusive passes = those entries that passed. Rows for the same provider may overlap.");
 return sb.ToString();
 }
 string ReportText(){
 var sb=new StringBuilder();
 if(scanned.Length>0){
 sb.AppendLine(lastMode+"     |     "+testedKeys.Count+" distinct tested     "+passedKeys.Count+" passed");
 sb.Append(Rows(scanned,testedKeys,passedKeys));
 sb.AppendLine("Shared proxies count for each source that listed them. Each proxy is tested once plus any retry.");
 sb.AppendLine("Rates use completed tests only. A dash means pending or not applicable. Manual reviews update the same record.");
 sb.AppendLine();
 }
 if(imported.Length>0&&!imported.All(f=>scanned.Contains(f)))sb.AppendLine(scanned.Length==0?"Most recent refresh":"Most recent refresh (separate from the scan above)").Append(Rows(imported,null,null));
 if(imported.Length>0||scanned.Length==0)sb.AppendLine(report);
 foreach(var f in imported.Where(x=>x.detail!=""&&(x.status!="OK"||x.name=="Proxy5")))sb.AppendLine(f.name+"   "+f.detail);
 sb.AppendLine("Pages = list pages or table batches. Unique counts include any labeled cache additions.");
 sb.AppendLine("403 = access denied. Use a provider export if available. 404 = missing page.");
 return sb.ToString();
 }
 static IEnumerable<string> JsonLines(object item,int depth){
 if(item==null||depth>12)yield break;
 var d=item as J;
 if(d!=null){
 var vals=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
 foreach(var kv in d){
 var list=kv.Value as object[];
 vals[kv.Key]=list==null?Convert.ToString(kv.Value):String.Join(" ",list.Select(x=>Convert.ToString(x)));
 }
 string host="",port="",proto="";
 foreach(string k in new[]{"ip","address","ip_address","host","ipAddress","ip_addr"})if(vals.ContainsKey(k)){host=vals[k];break;}
 if(vals.ContainsKey("port"))port=vals["port"];
 foreach(string k in new[]{"protocols","protocol","type","scheme","proxy_type","proxyType"})if(vals.ContainsKey(k)){proto=vals[k];break;}
 if(host!=""&&port!="")yield return host+" "+port+" "+proto;
 foreach(var v in d.Values)if(v is J||v is object[])foreach(var line in JsonLines(v,depth+1))yield return line;
 }else if(item is object[])foreach(var v in (object[])item)foreach(var line in JsonLines(v,depth+1))yield return line;
 else if(item is string)yield return (string)item;
 }
 static string[] ExportRows(string data,string fallback){
 if(data.Length>3145728)throw new FormatException("Choose a file under 3 MB.");
 if(data.TrimStart().StartsWith("[")||data.TrimStart().StartsWith("{")){
 var serializer=new JavaScriptSerializer{MaxJsonLength=3145728,RecursionLimit=20};
 data=String.Join("\n",JsonLines(serializer.DeserializeObject(data),0).Take(20000));
 }
 var keys=new HashSet<string>();
 foreach(var line in data.Split('\n')){
 if(line.Length>4096||line.Contains("@"))continue;
 string clean=Regex.Replace(line.Trim(),@"[""',;\t\[\]]+"," ").Trim();
 var direct=Regex.Match(clean,@"(?i)^(http|https|socks4|socks5)://("+ip+@":\d{1,5})$");
 if(direct.Success){string key=clean.ToLowerInvariant();if(Safe(key))keys.Add(key);continue;}
 var m=Regex.Match(clean,@"(?:^|\s)("+ip+@")[:\s]+(\d{1,5})(?:$|\s)");
 if(!m.Success)continue;
 string host=m.Groups[1].Value+":"+m.Groups[2].Value;
 var types=Regex.Matches(clean,@"(?i)\b("+schemes+@")\b").Cast<Match>().Select(x=>x.Value.ToLowerInvariant()).ToList();
 if(types.Count==0&&fallback!=""&&Regex.IsMatch(clean,"^"+ip+@":\d+$"))types.Add(fallback);
 foreach(string type in types)if(Safe(type+"://"+host))keys.Add(type+"://"+host);
 }
 return keys.ToArray();
 }
 void SourceDialog(){
 using(var f=new Form{Text="IranTest 10.4   /   Sources and results",ClientSize=new Size(994,615),MinimumSize=new Size(940,610),StartPosition=FormStartPosition.CenterParent,Font=Font,BackColor=Color.White}){
 var text=new TextBox{ReadOnly=true,Multiline=true,WordWrap=false,ScrollBars=ScrollBars.Both,Font=new Font("Consolas",10),Bounds=new Rectangle(14,68,965,403),Anchor=AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Top|AnchorStyles.Bottom};
 var msg=new Label{Bounds=new Rectangle(14,483,925,60),Anchor=AnchorStyles.Bottom|AnchorStyles.Left,ForeColor=Color.Teal};
 var proto=new ComboBox{Bounds=new Rectangle(14,558,177,30),DropDownStyle=ComboBoxStyle.DropDownList,Anchor=AnchorStyles.Bottom|AnchorStyles.Left};
 proto.Items.AddRange(new[]{"Auto (with protocol)","http","https","socks4","socks5"});proto.SelectedIndex=0;
 var add=new Button{Bounds=new Rectangle(200,555,175,34),Text="Import proxy list",Anchor=proto.Anchor};
 var clear=new Button{Bounds=new Rectangle(385,555,142,34),Text="Clear import",Anchor=proto.Anchor};
 var copyReport=new Button{Bounds=new Rectangle(540,555,150,34),Text="Copy report",Anchor=proto.Anchor};
 var close=new Button{Bounds=new Rectangle(829,555,150,34),Text="Close",Anchor=AnchorStyles.Bottom|AnchorStyles.Right,DialogResult=DialogResult.Cancel};
 var picker=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Bounds=new Rectangle(14,17,210,29)};
 picker.Items.AddRange(Feeds().Select(x=>x.name).ToArray());picker.SelectedItem="Proxy5";
 var fetch=new Button{Text="Refresh selected",Bounds=new Rectangle(236,13,170,36),BackColor=Color.Teal,ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
 var openPage=new Button{Text="Open Proxy5 exports",Bounds=new Rectangle(418,13,189,36)};
 var cacheLabel=new Label{Text="24 h backup   /   Smart scan only",Bounds=new Rectangle(628,21,340,26),ForeColor=Color.Teal};
 f.Controls.AddRange(new Control[]{picker,fetch,openPage,cacheLabel});
 bool fetching=false;
 openPage.Click+=(a,b)=>{try{Process.Start(new ProcessStartInfo("https://proxy5.net/free-proxy/iran"){UseShellExecute=true});}catch{msg.Text="Open https://proxy5.net/free-proxy/iran to download a public list.";}};
 Action update=()=>{
 picker.Enabled=fetch.Enabled=!busy;
 text.Text=ReportText();text.Select(0,0);add.Enabled=proto.Enabled=!busy;clear.Enabled=!busy&&extra!=null;
 msg.Text=(extra==null?"Import a public Iran list (Proxy5 JSON, CSV or TXT). Choose a protocol for bare IP:port lines.":extra.entries.Count+" imported proxies included in future Smart and Fresh scans this session. Another import replaces them.")+Environment.NewLine+(busy?"Stop or finish the scan to change imports.":"Use public lists only. Imported entries are unverified until tested. Successful proxies enter local history.");
 };
 f.FormClosing+=(a,b)=>{if(fetching){Cancel();b.Cancel=true;f.DialogResult=DialogResult.None;msg.Text="Stopping refresh...";}};
 fetch.Click+=async(a,b)=>{
 if(busy)return;
 var selected=Feeds().First(x=>x.name==picker.Text);
 fetching=busy=true;stop=false;close.Text="Stop";
 sourceBrowser=Resolve(prefs.same?prefs.open:prefs.test);
 bool useBackup=scope.SelectedIndex==0;update();msg.Text="Refreshing "+selected.name+" only...";
 try{
 await Task.Run(()=>Fetch(selected,useBackup));
 if(!stop){
 PublishOne(selected);
 }
 }finally{busy=fetching=false;close.Text="Close";update();text.SelectionStart=text.TextLength;text.ScrollToCaret();text.SelectionLength=0;
 msg.Text=stop?"Refresh stopped. Previous lists kept.":selected.name+"   /   "+selected.status+"   /   "+selected.entries.Count+" entries. "+selected.detail;}
 };
 add.Click+=(a,b)=>{
 using(var dlg=new OpenFileDialog{Title="Choose a public Iran proxy export without credentials",Filter="Public proxy lists|*.json;*.csv;*.txt"}){
 if(dlg.ShowDialog(f)!=DialogResult.OK)return;
 try{
 if(new FileInfo(dlg.FileName).Length>3145728)throw new FormatException();
 var arr=ExportRows(File.ReadAllText(dlg.FileName),proto.SelectedIndex==0?"":proto.Text);
 if(arr.Length==0){msg.Text="No valid rows. For plain IP:port text, select its protocol and try again.";return;}
 extra=new Feed("Imported list","","local"){status="Session file"};extra.entries.UnionWith(arr);update();
 }catch{msg.Text="Cannot read this export. Use a valid JSON, CSV or TXT file under 3 MB.";}
 }};
 clear.Click+=(a,b)=>{extra=null;update();};
 copyReport.Click+=(a,b)=>CopyText(text.Text);
 f.Controls.AddRange(new Control[]{text,msg,proto,add,clear,copyReport,close});f.CancelButton=close;
 f.Load+=(s,e)=>{var area=Screen.FromControl(this).WorkingArea;f.ClientSize=new Size(Math.Min(1140,area.Width-32),Math.Min(720,area.Height-50));f.Location=new Point(area.Left+(area.Width-f.Width)/2,area.Top+(area.Height-f.Height)/2);};
 f.Shown+=(s,e)=>{text.Select(0,0);text.ScrollToCaret();};update();using(var timer=new System.Windows.Forms.Timer{Interval=1000}){
 timer.Tick+=(a,b)=>{if(!String.Equals(text.Text,ReportText(),StringComparison.Ordinal)||add.Enabled==busy)update();};timer.Start();f.ShowDialog(this);}
 }}
 async Task Discover(){
 sources.Text="Loading lists...";var feeds=Feeds().ToArray();bool useBackup=scope.SelectedIndex==0;
 sourceBrowser=Resolve(prefs.same?prefs.open:prefs.test);
 report="Import in progress...";imported=new Feed[0];
 var queue=new Queue<Feed>(feeds);int finished=0;
 Func<Task> worker=async()=>{while(!stop&&queue.Count>0){var f=queue.Dequeue();await Task.Run(()=>Fetch(f,useBackup));if(IsDisposed)return;sources.Text="Sources processed: "+(++finished)+" / "+feeds.Length;}};
 await Task.WhenAll(Enumerable.Range(0,4).Select(i=>worker()));
 if(IsDisposed)return;
 PublishLists(feeds);
 }
 string AllWorking(){return String.Join("\r\n",table.Items.Cast<ListViewItem>().Where(r=>r.Tag is double).Select(r=>r.Text));}
 void Setup(){
 var all=new Button{Text="Copy all working",Bounds=new Rectangle(552,543,190,32)};
 Controls.Add(all);
 all.Click+=(s,e)=>{string text=AllWorking();if(text.Length>0)CopyText(text);else MessageBox.Show("No working results in this scan yet.");};
 ClientSize=new Size(904,590);refresh.SetBounds(18,543,164,32);refresh.Text="Refresh lists";details.SetBounds(192,543,150,32);details.Text="Sources";history.SetBounds(352,543,190,32);history.Text="History";
 Controls.AddRange(new Control[]{refresh,details,history});
 try{EnsureData();saveEnabled=true;Restore();HistoryCount();}catch{saveEnabled=false;history.Text="History unavailable";}
 details.Click+=(s,e)=>SourceDialog();
 history.Click+=(s,e)=>HistoryWindow();
 refresh.Click+=async(s,e)=>{
 if(busy)return;busy=true;stop=false;mode.Enabled=demo.Enabled=refresh.Enabled=false;run.Text="Stop";
 try{await Discover();}finally{busy=false;if(!IsDisposed){mode.Enabled=demo.Enabled=refresh.Enabled=run.Enabled=true;run.Text="Start scan";}}
 };
 }
 static bool TryTarget(string input,bool website,out Uri u){
 string target=input.Trim();
 if(website && !Regex.IsMatch(target,@"^[a-zA-Z][a-zA-Z0-9+.-]*:") && !target.StartsWith("/"))
     target="https://"+target;
 if(!Uri.TryCreate(target,UriKind.Absolute,out u)||u.Scheme!="https"||u.UserInfo!=""||u.HostNameType!=UriHostNameType.Dns||!u.Host.Contains(".")||Regex.IsMatch(target,@"[\s""\\]"))return false;
 return !website || (u.IsDefaultPort && !u.Host.TrimEnd('.').EndsWith(".local") && !u.Host.TrimEnd('.').EndsWith(".localhost"));
 }
 async Task Run(){
 Uri u;string proxy=oneTime??custom.Text.Trim().ToLowerInvariant();
 if(!TryTarget(link.Text,web,out u)){
 note.Text=web?"Enter a public domain or HTTPS website, such as example.com, without credentials or a custom port.":"Use a public HTTPS file link without credentials.";return;
 }
 if(web)link.Text=u.AbsoluteUri;
 if(proxy!=""&&!Safe(proxy)){note.Text="Use a supported protocol followed by ://IP:port or leave blank.";return;}
 bool nextTrusted=web&&trusted.Checked;if(nextTrusted&&proxy==""){note.Text="Trusted mode requires your own proxy. No public lists were contacted.";return;} history.Enabled=scope.Enabled=mode.Enabled=trusted.Enabled=geo.Enabled=demo.Enabled=false;busy=true;stop=false;run.Text="Stop";refresh.Enabled=copy.Enabled=link.Enabled=custom.Enabled=false;
 try{
 probe=Probe;settings.Enabled=speed.Enabled=browserBox.Enabled=false;if(web&&!await PrepareBrowser())return;
 string[] list={proxy};
 if(proxy==""){
 if(scope.SelectedIndex!=1)await Discover();else sources.Text="Using saved history. No lists requested.";if(stop||IsDisposed)return;
 }else sources.Text="Single proxy test   /   "+proxy;
 if(proxy==""&&(scope.SelectedIndex==1?SavedCount==0:fresh.Length==0&&(scope.SelectedIndex==2||SavedCount==0))){ScopeHint();note.Text=scope.SelectedIndex==1?"No saved proxies. Run a Smart scan or import history.":"No proxies to check. See Sources for details.";return;}
 isTrusted=nextTrusted;list=Plan(proxy);BeginReport(proxy,list);table.Items.Clear();progress.Value=0; if(web)await WebBatch(u.AbsoluteUri,list,geo.Checked);else await Batch(u.AbsoluteUri,list);
 }catch(Exception ex){if(!IsDisposed)note.Text=ex.Message;}
 finally{busy=false;if(!IsDisposed){settings.Enabled=true;speed.Enabled=browserBox.Enabled=web;pause.Enabled=false;PauseScan(false);run.Text="Start scan";refresh.Enabled=run.Enabled=link.Enabled=custom.Enabled=true;copy.Enabled=table.Items.Count>0;history.Enabled=scope.Enabled=mode.Enabled=trusted.Enabled=geo.Enabled=demo.Enabled=true;Actions();}}
 }
 ComboBox mode=new ComboBox();
 bool web{get{return mode.SelectedIndex==1;}}
 Button preview=new Button(),launch=new Button(),saveRef=new Button(),demo=new Button();
 CheckBox trusted=new CheckBox(),geo=new CheckBox();
 const string webTitle="Proxy | Page | HTTP | Time | Exit | Browser | Details";
 Dictionary<ListViewItem,WebResult> results=new Dictionary<ListViewItem,WebResult>();
 string checkedUrl="",refShape="",refPath="",localFolder=Root;
 bool isTrusted=false;

 int retained,webDone,webTotal;
 Button other=new Button();
 void ReleasePages(){
 foreach(var item in results.Values){
 var browser=item.live;item.live=null;
 if(browser!=null){Interlocked.Decrement(ref retained);Task.Run(()=>browser.Dispose());}
 }
 results.Clear();
 }
 void WebProgress(){
 if(!web)return;
 int ready=results.Values.Count(r=>r.state=="Looks ready");
 int manual=results.Values.Count(r=>r.state=="Looks ready"&&r.why.StartsWith("Manual"));
 note.Text=webDone+" / "+webTotal+" checked     "+ready+" ready ("+manual+" manual)     "+quickActive+" connecting     "+renderActive+" rendering     "+waiting+" waiting     "+Eta();
 }
 [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode,EntryPoint="SendMessageW")] static extern IntPtr Cue(IntPtr hwnd,int message,IntPtr flag,string value);
 void SetupWeb(){
 ClientSize=new Size(904,690);Text="IranTest 10.4   /   Download and website checks";
  other.SetBounds(18,640,133,34);other.Text="Browser info";
 var info=new Label{Text="Opening a browser makes a new connection.",Bounds=new Rectangle(465,646,426,46)};
 Controls.AddRange(new Control[]{other,info});
 other.Click+=(sender,args)=>ShowText("Browser detection","Detected Chromium candidates"+Environment.NewLine+String.Join(Environment.NewLine,browsers.Select(x=>x.name+"  "+x.path))+Environment.NewLine+"Current scan: "+(testing==null?"-":testing.name)+" / open: "+(chosen==null?"-":chosen.name));read.SetBounds(159,640,143,34);read.Text="Read live page";read.Click+=(sender,args)=>ReadLive();pause.SetBounds(310,640,145,34);pause.Text="Pause checks";pause.Enabled=false;pause.Click+=(sender,args)=>PauseScan(!paused);Controls.AddRange(new Control[]{read,pause});
 mode.DropDownStyle=ComboBoxStyle.DropDownList;mode.Items.AddRange(new[]{"Download","Website"});mode.SetBounds(18,9,142,30);
 var label=Controls.OfType<Label>().First(x=>x.Top==15);label.Visible=false;
 var foot=Controls.OfType<Label>().First(x=>x.Top==509);
 preview.SetBounds(18,594,111,34);preview.Text="Preview";
 saveRef.SetBounds(135,594,151,34);saveRef.Text="Save reference";
 launch.SetBounds(292,594,165,34);launch.Text="Open browser";launch.BackColor=Color.Teal;launch.ForeColor=Color.White;launch.FlatStyle=FlatStyle.Flat;
 trusted.SetBounds(469,593,236,36);trusted.Text="My trusted proxy only";
 geo.SetBounds(711,593,174,36);geo.Text="Check exit country";
 demo.SetBounds(753,543,132,32);demo.Text="Local test";
 Controls.AddRange(new Control[]{mode,preview,saveRef,launch,trusted,geo,demo});
 geo.Checked=true; trusted.CheckedChanged+=(a,b)=>{if(trusted.Checked)geo.Checked=false;};
 mode.SelectedIndexChanged+=(a,b)=>{HistoryCount();ScopeHint();speed.Enabled=browserBox.Enabled=web;
 table.Items.Clear();table.Columns.Clear();ReleasePages();progress.Value=0;copy.Enabled=false;
 int i=0;var widths=web?new[]{197,105,50,59,46,91,291}:new[]{206,166,200,105,72,93};
 foreach(string name in (web?webTitle:title).Split('|'))table.Columns.Add(name.Trim(),widths[i++]);
 Cue(link.Handle,0x1501,new IntPtr(1),web?"Website (example.com or https://example.com)":"Direct HTTPS file link");
 foot.Text=web?"Public proxies are for public browsing only. Never enter passwords or bank details. Country via Cloudflare.":"File samples discarded. Proxy history stores results without addresses of tested files or sites.";
 note.Text=web?"Quick HTTPS check, then a browser preview. Select a row to inspect the result.":"Four parallel checks. Each valid sample starts its own GET immediately.";
 sources.Text=web?"Use a trusted private proxy for sensitive sites. No forms are filled or submitted by the tester.":"Lists refresh on each full scan.";
 foreach(var c in new Control[]{preview,saveRef,launch,trusted,geo,info,other,read,pause})c.Visible=web;
 Actions();
 };
 mode.SelectedIndex=0;
 table.SelectedIndexChanged+=(a,b)=>Actions();
 table.DoubleClick+=(a,b)=>{if(web&&preview.Enabled)Preview();};
 preview.Click+=(a,b)=>Preview();
 saveRef.Click+=(a,b)=>SaveShape();
 launch.Click+=(a,b)=>{if(chosen!=null)NewWindow(chosen.name);};
 demo.Click+=async(a,b)=>{
 if(busy)return;
 busy=true;run.Enabled=refresh.Enabled=demo.Enabled=mode.Enabled=false;
 string prior=note.Text;note.Text="Running local browser tests without external sites ...";
 try{string reportText=await Task.Run(()=>TestWeb());if(!IsDisposed)ShowText("Local browser tests",reportText);}
 catch(Exception ex){if(!IsDisposed)MessageBox.Show(ex.Message);}
 finally{busy=false;if(!IsDisposed){note.Text=prior;run.Enabled=refresh.Enabled=demo.Enabled=mode.Enabled=true;}}
 };
 }
 WebResult Selected(){
 WebResult w=null;if(table.SelectedItems.Count==1)results.TryGetValue(table.SelectedItems[0],out w);return w;
 }
 void Actions(){
 var w=Selected();preview.Enabled=w!=null&&w.shot!=null;
 saveRef.Enabled=preview.Enabled&&!busy&&w.shape!=""&&(w.state=="Looks ready"||w.state=="Review");
 read.Enabled=w!=null&&w.live!=null;launch.Text=chosen==null?"Open browser":"Open "+chosen.name;other.Enabled=true;launch.Enabled=web&&chosen!=null&&w!=null&&(w.state=="Looks ready"||w.state=="Review"||w.state=="Partial")&&w.shape!="";
 }
 void SaveShape(){
 var w=Selected();if(w==null||w.shape=="")return;
 if(MessageBox.Show("Use the selected public page as a working reference? Only the final host, input types and counts of controls are saved locally. No text, screenshots or field values.","Save reference",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
 try{Directory.CreateDirectory(Path.GetDirectoryName(refPath));File.WriteAllText(refPath,w.shape);note.Text="Reference saved. Future checks compare the layout for this host and path.";}catch(Exception e){MessageBox.Show(e.Message);}
 }
 void Preview(){
 var w=Selected();if(w==null||w.shot==null)return;
 using(var ms=new MemoryStream(w.shot))using(var img=Image.FromStream(ms))using(var d=new Form{Text="Read-only preview   /   "+w.host,StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(950,655)}){
  d.Controls.Add(new PictureBox{Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom,Image=img});
 var row=table.SelectedItems[0];
 var panel=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=44};
 panel.Controls.Add(new Label{Text="Your assessment",Width=138,Height=36,TextAlign=ContentAlignment.MiddleCenter});
 foreach(string choice in new[]{"Looks ready","Partial","Restricted","Review"}){
 var mark=new Button{Text=choice,Width=132,Height=34};
 mark.Click+=(sender,args)=>{
 if(w.state!=choice)Track(row.Text,true,choice=="Looks ready",w.seconds);
 w.state=choice;w.why="Manual / "+w.automatic+" / "+w.original;row.SubItems[1].Text=choice;row.SubItems[6].Text=w.why;
 row.Tag=choice=="Looks ready"?(object)(1/Math.Max(.001,w.seconds)):null;
 row.ForeColor=choice=="Looks ready"?Color.Teal:choice=="Restricted"?Color.Maroon:Color.DarkGoldenrod;
 WebProgress();Actions();d.Close();
 };
 panel.Controls.Add(mark);}
 d.Controls.Add(panel);
 d.Controls.Add(new Label{Dock=DockStyle.Top,Height=54,Text=w.state+"  /  "+w.why+"  /  "+w.engine+"  /  "+w.host+"\r\n"+w.title,Padding=new Padding(8)});
 d.ShowDialog(this);}
 }
 readonly Button read=new Button(),pause=new Button();
 bool paused=false;
 void PauseScan(bool value){
 paused=value;if(pause.Enabled){if(value)elapsed.Stop();else elapsed.Start();}pause.Text=paused?"Resume checks":"Pause checks";
 if(busy&&web&&pause.Enabled)WebProgress();
 }
 void ReadLive(){
 var w=Selected();if(w==null||w.live==null)return;
 var session=w.live;
 if(pause.Enabled)PauseScan(true);
 using(var d=new Form{Text="Read live page   /   "+w.host,StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(1024,700)}){
 var pic=new PictureBox{Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom};
 var bar=new FlowLayoutPanel{Height=48,Dock=DockStyle.Top};
 var status=new Label{Text="Read only. Scrolling uses the existing page. Resume checks when ready.",Width=540,Height=40,TextAlign=ContentAlignment.MiddleLeft};
 bool updating=false;
 Func<int,Task> move=async delta=>{
 if(updating||d.IsDisposed)return;updating=true;
 try{
 var bytes=await Task.Run(()=>session.ReadView(delta));
 if(d.IsDisposed)return;
 using(var ms=new MemoryStream(bytes))using(var img=Image.FromStream(ms)){
 var old=pic.Image;pic.Image=new Bitmap(img);if(old!=null)old.Dispose();}
 }catch{if(!d.IsDisposed)status.Text="Live view unavailable. The original screenshot is still under Preview.";}
 finally{updating=false;}
 };
 foreach(int delta in new[]{-635,635,0}){
 var btn=new Button{Text=delta<0?"Up":delta>0?"Down":"Redraw",Width=110,Height=34};
 btn.Click+=async(s,e)=>await move(delta);bar.Controls.Add(btn);
 }
 d.MouseWheel+=async(s,e)=>await move(e.Delta>0?-360:360);
 bar.Controls.Add(status);d.Controls.Add(pic);d.Controls.Add(bar);
 d.Shown+=async(s,e)=>await move(0);
 d.FormClosing+=(s,e)=>{if(updating)e.Cancel=true;};
 d.ShowDialog(this);if(pic.Image!=null)pic.Image.Dispose();
 }
 }
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr window);
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool ShowWindowAsync(IntPtr window,int cmd);
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool IsIconic(IntPtr window);
 Process opened;string openedName="",openedProxy="",openedURL="",openedFolder="";
 DateTime startedAt;
 IntPtr Existing(){
 if(opened==null)return IntPtr.Zero;
 try{opened.Refresh();if(!opened.HasExited&&opened.MainWindowHandle!=IntPtr.Zero)return opened.MainWindowHandle;}catch{}
 // Some Chromium starters hand off to a different process. Match our unique profile only.
 try{
 string exe=Path.GetFileName(openedExe).Replace("'","");
 using(var search=new System.Management.ManagementObjectSearcher("SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name='"+exe+"'")){
 search.Options.Timeout=TimeSpan.FromSeconds(2);
 using(var data=search.Get())foreach(System.Management.ManagementObject obj in data){
 var command=Convert.ToString(obj["CommandLine"]);
 if(command.IndexOf(openedFolder,StringComparison.OrdinalIgnoreCase)<0||command.Contains("--type="))continue;
 using(var p=Process.GetProcessById(Convert.ToInt32(obj["ProcessId"])))if(p.MainWindowHandle!=IntPtr.Zero)return p.MainWindowHandle;
 }}
 }catch{}
 return IntPtr.Zero;
 }
 void NewWindow(string choice){
 if(!launch.Enabled||Selected()==null)return;
 var app=chosen.path;if(!File.Exists(app)){MessageBox.Show(choice+" installation not found.");return;}
 string server=table.SelectedItems[0].Text;
 if(!Safe(server))return;
 if(opened!=null){
 var hwnd=Existing();
 if(hwnd!=IntPtr.Zero){
 if(choice!=openedName||server!=openedProxy||checkedUrl!=openedURL)MessageBox.Show("Your "+openedName+" window is still open on "+openedProxy+". Close that window first to switch. No settings have been changed.");
 if(IsIconic(hwnd))ShowWindowAsync(hwnd,9);
 SetForegroundWindow(hwnd);return;
 }
 if((DateTime.UtcNow-startedAt).TotalSeconds<8){note.Text="Waiting for the previous window. No duplicate launched.";return;}
 if(MessageBox.Show("The previous "+openedName+" window could not be located. If it is still open, return to it using Alt+Tab. Has it closed, and do you want to open a new connection?","Check previous window",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 }
 if(!isTrusted&&MessageBox.Show("Open a new "+choice+" connection using "+server+"? Public pages only. Do not sign in or accept certificate warnings. Checks already in progress may finish while paused.","Public browsing",MessageBoxButtons.OKCancel,MessageBoxIcon.Warning)!=DialogResult.OK)return;
 if(pause.Enabled)PauseScan(true);
 try{
 var profile=Path.Combine(localFolder,"Profiles",Guid.NewGuid().ToString("N"));
 Directory.CreateDirectory(profile);
 var proc=Process.Start(new ProcessStartInfo(app,BrowserSession.Flags(profile,server)+"--new-window \""+checkedUrl+"\""){UseShellExecute=false});
 if(opened!=null)opened.Dispose();
 opened=proc;openedExe=app;openedName=choice;openedProxy=server;openedURL=checkedUrl;openedFolder=profile;startedAt=DateTime.UtcNow;
 if(proc.WaitForExit(400)&&proc.ExitCode!=0)MessageBox.Show(choice+" exited during startup.");
 }catch(Exception e){MessageBox.Show(e.Message);}
 }
 string SmallRequest(string url,string server,bool trace){
 string arg="--noproxy \"\" --proxy "+server.Replace("socks5:","socks5h:").Replace("socks4:","socks4a:")+" --connect-timeout 7 --max-time 12 "+(trace?"--max-filesize 4096":"--max-filesize 2097152 -o NUL -w \"%{http_code} %{content_type}\"")+" --url \""+url+"\"";
 using(var p=App.Open(arg)){
 lock(active){active.Add(p);if(stop)Kill(p);}
 try{
 var data=p.StandardOutput.ReadToEnd();p.WaitForExit();
 if(p.ExitCode!=0&&(trace||p.ExitCode!=63))throw new Exception(Error(p.ExitCode)+" ("+p.ExitCode+")");
 return data;
 }finally{lock(active)active.Remove(p);Kill(p);}
 }}
 readonly Stopwatch elapsed=new Stopwatch();
 int quickActive,renderActive,waiting;
 string Eta(){
 if(webDone==webTotal)return "Complete";
 if(paused)return "Paused";
 if(webDone<5||elapsed.Elapsed.TotalSeconds<2)return "Estimating...";
 var remaining=TimeSpan.FromSeconds(Math.Min(86400,(webTotal-webDone)*elapsed.Elapsed.TotalSeconds/webDone));
 return "~"+(int)remaining.TotalMinutes+"m "+remaining.Seconds+"s left";
 }
 static BrowserSession Engine(ref string name,BrowserInfo app,string proxy){
 var b=new BrowserSession();
 try{b.Start(app.path,proxy);name=app.name;return b;}
 catch{b.Dispose();throw;}
 }
 WebResult Quick(string server){
 var w=new WebResult{key=new Uri(checkedUrl).Host};
 try{
 string quick=SmallRequest(checkedUrl,server,false);
 w.status=quick.Split(' ')[0];
 if(w.status=="403"||w.status=="451"){w.state="Restricted";w.why="HTTP refusal, reason unknown";}
 else if(w.status!="200")w.why="Quick check HTTP "+w.status;
 else if(Regex.IsMatch(quick,@"(?i) (application/(octet-stream|zip|pdf)|audio/|video/)"))w.why="Try download mode";
 }catch(Exception e){w.state="Failed";w.why=e.Message;}
 return w;
 }
 WebResult Render(string server,WebResult w,bool country){
 try{
 if(stop||IsDisposed)return w;
 bool held=false;
 var browser=Engine(ref w.engine,testing,server);
 try{
 browser.Read(checkedUrl,w,refShape,()=>stop||IsDisposed);
 if(!isTrusted&&!stop&&!IsDisposed&&w.state!="Restricted"&&w.state!="Failed"&&w.shot!=null&&Interlocked.CompareExchange(ref retained,1,0)==0){
 try{browser.Park();held=true;w.live=browser;}catch{Interlocked.Exchange(ref retained,0);}
 }
 }finally{if(!held)browser.Dispose();}
 if(country&&!stop)try{var m=Regex.Match(SmallRequest("https://www.cloudflare.com/cdn-cgi/trace",server,true),@"(?m)^loc=([A-Z]{2})");if(m.Success)w.country=m.Groups[1].Value;}catch{}
 }catch(Exception e){w.state="Failed";w.why=e.Message.Length>90?e.Message.Substring(0,90):e.Message;}
 return w;
 }
 async Task Pipeline(string[] inputs,int connections,int renders,Func<bool> stopping,Func<bool> isPaused,Func<string,WebResult> first,Func<string,WebResult,WebResult> second,Action<string,string> stage,Action<string,WebResult> finish){
 // Queues are owned by the UI context. Only the blocking requests run on worker threads.
 var pending=new Queue<string>(inputs);
 var ready=new Queue<KeyValuePair<string,WebResult>>();
 int producers=connections;
 var retried=new HashSet<string>();
 quickActive=renderActive=waiting=0;
 Func<Task> screen=async()=>{
 try{
 while(!stopping()){
 while(!stopping()&&pending.Count>0&&(isPaused()||ready.Count>=renders))await Task.Delay(60);
 if(stopping()||pending.Count==0)return;
 var key=pending.Dequeue();quickActive++;stage(key,"Connecting");
 WebResult w;
 try{w=await Task.Run(()=>first(key));}
 catch(Exception ex){w=new WebResult{state="Failed",why=ex.Message};}
 finally{quickActive--;}
 if(stopping())return;
 if(!stopping()&&reliable.Contains(key)&&TimedOut(w.why)&&retried.Add(key)){
 retryCount++;Summary();stage(key,"Retrying");
 while(!stopping()&&isPaused())await Task.Delay(60);
 if(stopping())return;
 quickActive++;
 try{w=await Task.Run(()=>first(key));}
 catch(Exception ex){w=new WebResult{state="Failed",why=ex.Message};}
 finally{quickActive--;}
 if(stopping())return;
 }
 if(w.status=="200"&&w.why==""){ready.Enqueue(new KeyValuePair<string,WebResult>(key,w));waiting=ready.Count;stage(key,"Waiting");}
 else finish(key,w);
 }
 }finally{producers--;}
 };
 Func<Task> display=async()=>{
 while(!stopping()){
 if(ready.Count==0&&producers==0)return;
 if(isPaused()||ready.Count==0){await Task.Delay(45);continue;}
 var pair=ready.Dequeue();waiting=ready.Count;renderActive++;stage(pair.Key,"Rendering");
 WebResult w;
 try{w=await Task.Run(()=>second(pair.Key,pair.Value));}
 catch(Exception ex){w=new WebResult{state="Failed",why=ex.Message};}
 finally{renderActive--;}
 if(stopping()){if(w.live!=null){w.live.Dispose();Interlocked.Exchange(ref retained,0);}return;}
 if(w.state=="Failed"&&reliable.Contains(pair.Key)&&TimedOut(w.why)&&retried.Add(pair.Key)){
 retryCount++;Summary();stage(pair.Key,"Retrying");
 if(w.live!=null){w.live.Dispose();Interlocked.Exchange(ref retained,0);}
 while(!stopping()&&isPaused())await Task.Delay(60);
 if(stopping())return;
 renderActive++;
 try{w=await Task.Run(()=>second(pair.Key,new WebResult{status="200",key=pair.Value.key}));}
 catch(Exception ex){w=new WebResult{state="Failed",why=ex.Message};}
 finally{renderActive--;}
 if(stopping()){if(w.live!=null){w.live.Dispose();Interlocked.Exchange(ref retained,0);}return;}
 }
 finish(pair.Key,w);
 }};
 await Task.WhenAll(Enumerable.Range(0,connections).Select(i=>screen()).Concat(Enumerable.Range(0,renders).Select(i=>display())));
 }
 async Task WebBatch(string target,string[] list,bool country){
 checkedUrl=target;ReleasePages();webTotal=list.Length;webDone=0;
 string key=target.Split('?','#')[0];string slug;
 using(var hash=System.Security.Cryptography.SHA256.Create())slug=BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(key))).Replace("-","");
 refPath=Path.Combine(localFolder,"Website references",slug+".txt");
 refShape=File.Exists(refPath)?File.ReadAllText(refPath):"";
 var rows=new Dictionary<string,ListViewItem>();progress.Maximum=list.Length;
 table.BeginUpdate();
 foreach(var p in list){var row=new ListViewItem(new[]{p,"Waiting","-","-","-","-",""});rows.Add(p,row);table.Items.Add(row);}
 table.EndUpdate();
 sources.Text="Preview: "+testing.name+"   /   Open: "+chosen.name+"   /   "+prefs.quick+" connections, "+prefs.render+" browsers    |    See Sources for imports";note.Text="Checking public pages";elapsed.Restart();PauseScan(false);pause.Enabled=true;
 try{
 await Pipeline(list,prefs.quick,prefs.render,()=>stop||IsDisposed,()=>paused,Quick,(p,w)=>Render(p,w,country),
 (p,stage)=>{rows[p].SubItems[1].Text=stage;WebProgress();},
 (p,w)=>{
 var row=rows[p];
 Track(p,true,w.state=="Looks ready",w.seconds);
 w.automatic=w.state;w.original=w.why;results[row]=w;
 var values=new[]{w.state,w.status,w.seconds==0?"-":w.seconds.ToString("F1")+"s",w.country,w.engine+(w.live!=null?" view":""),w.why};
 for(int i=0;i<values.Length;i++)row.SubItems[i+1].Text=values[i];
 if(w.state=="Looks ready")Rank(table,row,1/Math.Max(.001,w.seconds));
 else row.ForeColor=w.state=="Partial"||w.state=="Review"?Color.DarkGoldenrod:Color.Maroon;
 progress.Value=++webDone;Actions();WebProgress();
 });
 }finally{elapsed.Stop();}
 if(!IsDisposed&&stop){foreach(var row in rows.Values)if(!results.ContainsKey(row))row.SubItems[1].Text="Stopped";note.Text="Stopped after "+webDone+" checks.";}
 }
 async Task<bool> PrepareBrowser(){
 chosen=Resolve(prefs.open);testing=prefs.same?chosen:Resolve(prefs.test);
 if(testing==null){note.Text="No Chromium browser detected. Select a browser in Settings.";return false;}
 bool automatic=(prefs.same?prefs.open:prefs.test)=="";
 foreach(var item in new[]{testing}.Concat(browsers.Where(b=>automatic&&b!=testing&&!b.manual))){
 if(stop||IsDisposed)return false;
 note.Text="Checking "+item.name+" with a local test page...";
 try{await Task.Run(()=>Verify(item));testing=item;if(prefs.same)chosen=item;
 if(!IsDisposed){sources.Text="Preview: "+testing.name+"    Open: "+chosen.name;Actions();}return !stop;}
 catch{if(!automatic)break;}
 }
 note.Text="Preview failed. Choose a different browser or separate testing and browsing in Settings.";return false;
 }
 public static string TestWeb(){
 var log=new StringBuilder();
 string[] pages={
 "<h1>در حال بارگذاری</h1><script>setTimeout(()=>document.querySelector('h1').innerText='دسترسی از خارج از کشور امکان‌پذیر نیست',200)</script>",
 "<main><h1>Portal</h1><button>View the public catalogue</button></main>",
 "<h2>Loading...</h2><progress></progress>",
 "<h2>FAQ</h2><a href='#one'>Home</a><button>More</button><button>Help</button><p>دسترسی از خارج از کشور امکان‌پذیر نیست</p>"};
 string[] expect={"Restricted","Looks ready","Partial","Review"};
 BrowserInfo edge=null;foreach(var candidate in BrowserInfo.Find()){try{Verify(candidate);edge=candidate;break;}catch{}}if(edge==null)return "FAIL No compatible browser";log.AppendLine("Using "+edge.name);
 using(var test=new BrowserSession()){
 test.Start(edge.path,"http://127.0.0.1:1");
 var keys=new HashSet<string>();
 var demo="<table><tr><td id='ip'>1.2.3.4</td><td>1080</td><td>SOCKS5</td></tr></table><button onclick=\"document.querySelector('#ip').textContent='8.8.8.8';this.disabled=true\">Next</button>";
 string outcome=test.WalkList("data:text/html;charset=utf-8,"+Uri.EscapeDataString(demo),()=>false,rows=>{keys.UnionWith(Decode(rows,"html"));return 1;});
 log.AppendLine("List pagination "+(keys.Count==2&&outcome==""?"PASS":"FAIL "+outcome));
 }
 using(var test=new BrowserSession()){
 test.Start(edge.path,"http://127.0.0.1:1");
 var keys=new HashSet<string>();
 var demo="<table><tbody id='data'><tr><td>1.2.3.4</td><td>3128</td><td>HTTP, HTTPS</td></tr></tbody></table><button id='load-more' onclick=\"document.querySelector('#data').insertAdjacentHTML('beforeend','<tr><td>8.8.8.8</td><td>1080</td><td>SOCKS5</td></tr>');this.disabled=true\">Load More</button><div>1 - 2 entries out of 2</div>";
 string outcome=test.WalkList("data:text/html;charset=utf-8,"+Uri.EscapeDataString(demo),()=>false,rows=>{keys.UnionWith(Decode(rows,"html"));return 1;});
 log.AppendLine("Proxy5 cumulative table "+(keys.Count==3&&test.visibleRows==2&&outcome==""?"PASS":"FAIL "+outcome));
 }
 for(int i=0;i<pages.Length;i++){
 var w=new WebResult();
 try{
 using(var b=Engine(ref w.engine,edge,"http://127.0.0.1:1")){
 
 b.Read("data:text/html;charset=utf-8,"+Uri.EscapeDataString(pages[i]),w,"",()=>false); if(i==1){
 string stamp=b.Stamp();b.Park();
 string otherName="";
 using(var second=Engine(ref otherName,edge,"http://127.0.0.1:1")){
 var r=new WebResult();
 second.Read("data:text/html;charset=utf-8,"+Uri.EscapeDataString("<h1>Another preview</h1><a href='#'>Home</a>"),r,"",()=>false);
 if(r.shot==null||r.state!="Looks ready")throw new Exception("Second preview failed");
 }
 if(stamp==""||stamp!=b.Stamp()||b.ReadView(400).Length<200||b.ReadView(-400).Length<200)throw new Exception("First preview lost");
 log.AppendLine("PASS  Original page retained after a second headless preview opened and closed");
 }
 }bool good=w.state==expect[i]&&w.shot!=null&&w.shot.Length>200;
 log.AppendLine((good?"PASS":"FAIL")+"  "+w.engine+"  "+expect[i]+" -> "+w.state+" / "+w.why+" / preview "+(w.shot==null?"missing":"OK"));
 }catch(Exception e){log.AppendLine("FAIL  "+e.Message);break;}
 }
 log.AppendLine("Synthetic public pages only. No external browser windows, live proxies or logins were tested.");
 return log.ToString();
 }
  public static void Isolate(){
 var engine=BrowserInfo.Find().First(x=>x.name=="Edge");
 using(var barrier=new Barrier(3)){
 Task.WaitAll(Enumerable.Range(0,3).Select(i=>Task.Run(()=>{
 using(var b=new BrowserSession()){
 b.Start(engine.path,"http://127.0.0.1:"+(i+1));
 var w=new WebResult();
 string title="Isolated "+i;
 b.Read("data:text/html,"+Uri.EscapeDataString("<title>"+title+"</title><main>Public test "+i+"<button>Open</button></main>"),w,"",()=>false);
 if(w.title!=title||w.shot==null||w.state!="Looks ready")throw new Exception("Unexpected page");
 string before=b.Stamp();b.Park();
 if(!barrier.SignalAndWait(20000))throw new Exception("Barrier timed out");
 Thread.Sleep(i*800);
 if(b.Stamp()!=before||b.ReadView(0).Length<100)throw new Exception("Session lost");
 Console.WriteLine("PASS "+title);
 }
 })).ToArray());
 }}
 void TestParallel(){
 foreach(int n in new[]{0,1,2,3}){
 var p=new Prefs{preset=n,quick=3,render=2};p.Limit();
 int q=0,r=0,hits=0,maxQ=0,maxR=0;
 var keys=Enumerable.Range(0,281).Select(i=>i.ToString()).ToArray();
 var completed=new HashSet<string>();
 var watch=Stopwatch.StartNew();
 System.Threading.SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
 var job=Pipeline(keys,p.quick,p.render,()=>false,()=>false,k=>{
 Interlocked.Increment(ref q);Thread.Sleep(10);Interlocked.Decrement(ref q);return new WebResult{status=int.Parse(k)%8==0?"200":"403"};},
 (k,w)=>{Interlocked.Increment(ref r);Thread.Sleep(27);Interlocked.Decrement(ref r);return w;},
 (k,s)=>{maxQ=Math.Max(maxQ,quickActive);maxR=Math.Max(maxR,renderActive);},(k,w)=>{if(!completed.Add(k))throw new Exception("Duplicate");if(w.status=="200")hits++;});
 while(!job.IsCompleted){Application.DoEvents();Thread.Sleep(1);}
 job.GetAwaiter().GetResult();
 Console.WriteLine("Mode "+n+" tested "+completed.Count+" rendered "+hits+" peak "+maxQ+"/"+maxR+" time "+watch.ElapsedMilliseconds);
 if(completed.Count!=281||hits!=36||maxQ>p.quick||maxR>p.render||q!=0||r!=0||maxQ<2||maxR<1)Environment.Exit(60);
 }
 }

 static void SourceTests(){
 if(Feeds().Count()!=19||Feeds().Select(x=>x.url).Distinct().Count()!=19)throw new Exception("Feed definitions");
 var hp=Decode(@"[{""country"":""IR"",""ip"":""1.2.3.4"",""port"":80,""protocols"":[""http"",""https"",""socks5""]},{""country"":""DE"",""ip"":""2.2.2.2"",""port"":80,""protocols"":[""http""]}]","hp").Distinct().ToArray();
 if(hp.Length!=2||!hp.Contains("http://1.2.3.4:80"))throw new Exception("Hproxy");
 string health=@"[{""country"":""IR"",""host"":""1.2.3.4"",""port"":80,""protocol"":""https"",""threat"":""unknown""}]";
 if(Decode(health,"health").Single()!="http://1.2.3.4:80"||Decode(health.Replace("unknown","scanner"),"health").Any()||Decode(health.Replace("1.2.3.4","127.0.0.1"),"health").Any())throw new Exception("Health");
 string mono=@"[{""geolocation"":{""country"":{""iso_code"":""IR""}},""host"":""1.2.3.4"",""port"":80,""protocol"":""socks4""}]";
 if(Decode(mono,"mono").Single()!="socks4://1.2.3.4:80"||Decode(mono.Replace("IR","US"),"mono").Any())throw new Exception("Monosans");
 var hub=new Uri("https://proxyhub.me/en/ir-free-proxy-list.html");
 var real=Pages("<a class='page-link' href='?page=2'>? 2</a><a href='?page=11'>» 11</a><a href='https://other.example/?page=5'>› 5</a>",hub).OrderBy(PageNumber).ToArray();
 if(real.Length!=2||PageNumber(real[0])!=2||PageNumber(real[1])!=11)throw new Exception("ProxyHub arrows");
 if(Decode("1.2.3.4 80 HTTP, HTTPS Transparent Iran","html").Distinct().Count()!=2)throw new Exception("Proxy5 multiple protocols");
 if(!Reason("403","Please verify you are human").Contains("Verification"))throw new Exception("Diagnostics");
 var feeds=Feeds().Where(f=>f.name.StartsWith("ProxyHub")).ToArray();
 if(feeds.Length!=5||feeds.Skip(1).Any(f=>f.url.Contains("free"))||!feeds[0].url.EndsWith("ir-free-proxy-list.html"))throw new Exception("Hub links");
 if(SourceError("403")!="403 Access denied"||SourceError("404")!="404 Page not found"||NoRows("[]")!="Empty list"||NoRows("Loading free proxy list...")!="Dynamic table")throw new Exception("Source status");
 if(Expected("Browse the latest <b>203</b> free proxies")!=203)throw new Exception("Advertised count");
 if(ExportRows("IP Address,Port,Protocols\n1.2.3.4,80,\"HTTP, SOCKS5\"\n127.0.0.1,9000,HTTP","").Length!=2)throw new Exception("CSV");
 if(ExportRows(@"{""data"":[{""ip"":""1.2.3.4"",""port"":8080,""protocols"":[""http"",""https""]}]}","").Length!=2)throw new Exception("JSON");
 if(ExportRows("1.2.3.4:80\n1.2.3.4:80\n10.0.0.1:80\nhttp://a:b@1.2.3.4:80\nsocks5://8.8.8.8:8080","http").Length!=2||ExportRows("1.2.3.4:80","").Length!=0)throw new Exception("TXT");
 if(Pages("<a aria-label='Next' href='?page=2'></a><a href='https://other.example/?page=3'>Next</a><a href='?page=4'>»</a>",new Uri(feeds[0].url)).Count()!=2)throw new Exception("Page links");
 }
 void ReportTests(){
 var a=new Feed("A","","html");var b=new Feed("B","","html");
 a.entries.UnionWith(new[]{"one","two"});b.entries.Add("one");
 imported=new[]{a,b};scope.SelectedIndex=0;
 BeginReport("",new[]{"one","two"});Score("one",true);Score("two",false);
 if(testedKeys.Count!=2||passedKeys.Count!=1||!ReportText().Contains("100%")||!ReportText().Contains("50%"))throw new Exception("Source attribution");
 var combined=new Feed("ProxyHub","","html");var part=new Feed("ProxyHub http","","html");var hist=new Feed("Saved history","","local");
 combined.entries.Add("two");part.entries.Add("two");hist.entries.Add("two");
 if(Owners(new[]{combined,part,hist})["two"]!="ProxyHub"||Owners(new[]{a,b})["one"]!="")throw new Exception("Provider overlap");
 Score("two",true);
 if(!Regex.IsMatch(Rows(new[]{a,b},testedKeys,passedKeys),@"A\s+0\s+2\s+1\s+2\s+2\s+1\s+100%"))throw new Exception("Exclusive passes");
 Score("two",false);
 Score("one",false);if(passedKeys.Count!=0)throw new Exception("Reassessment");
 var replacement=new Feed("A","","html");replacement.entries.Add("three");
 PublishOne(replacement);
 if(imported.Length!=2||!imported.Contains(b)||!imported.Contains(replacement)||!scanned.Contains(a)||!new HashSet<string>(fresh).SetEquals(new[]{"one","three"}))throw new Exception("Single source refresh");
 scope.SelectedIndex=1;BeginReport("",new[]{"one"});if(scanned.Length!=1||scanned[0].name!="Saved history"||testedKeys.Count!=0)throw new Exception("Source reset");
 scope.SelectedIndex=0;
 }
 public static void PolicyTests(){
 if(WebResult.Block("آی‌پی شما خارج از ایران است")==""||WebResult.Block("فیلترشکن خود را خاموش کنید")==""||WebResult.Block("This service is not available in your region")==""||WebResult.Block("Welcome to the library")!="")Environment.Exit(30);
 var w=new WebResult{key="a",host="a",status="200",shape="page"};
 w.Judge("Home","",1,0,false,"other");if(w.state!="Review")Environment.Exit(31);
 w.Judge("Home","",1,0,false,"page");if(w.state!="Looks ready")Environment.Exit(32);
 w.Judge("Home","",1,2,false,"page");if(w.state!="Partial")Environment.Exit(33);w.Judge(new string((char)65,150),"Home",8,1,true,"");if(w.state!="Looks ready"||!w.why.Contains("resource"))Environment.Exit(34);
 }

 void HistoryTests(){
 const string a="socks5://1.2.3.4:1080",b="http://9.9.9.9:8080",c="http://8.8.8.8:80";
 File.WriteAllText(db,a+"\t4\t3\t2025-01-02 12:00:00\t140.5\tOK\n");
 Restore();if(stats[a].file.hits!=3)throw new Exception("legacy");
 prefs.limit=5;fresh=new[]{a,b};scope.SelectedIndex=0;
 if(Plan("").Length!=2||overlap!=1||!reliable.Contains(a))throw new Exception("merge");
 Track(c,true,true,4);Track(c,true,true,4);
 if(stats[c].page.hits!=1)throw new Exception("duplicate");
 Track(c,true,false,4);if(LoadHistory(db).ContainsKey(c))throw new Exception("revoke");
 Track(c,true,true,4);
 Track(a,true,true,2);
 for(int i=0;i<5;i++)Track(a,false,false,0);
 if(!stats.ContainsKey(a)||stats[a].file.hits!=0||stats[a].page.hits!=1)throw new Exception("other mode");
 scope.SelectedIndex=1;
 if(Plan("").Length!=0||reliable.Count!=0||SavedCount!=0)throw new Exception("Download isolation");
 mode.SelectedIndex=1;
 scope.SelectedIndex=1;if(Plan("").Length!=2)throw new Exception("saved");
 scope.SelectedIndex=2;if(Plan("").Contains(c))throw new Exception("fresh");
 scope.SelectedIndex=0;if(Plan("").Length!=3)throw new Exception("old");
 for(int i=0;i<4;i++){Plan("");Track(a,true,false,0);}
 Plan("");Track(a,true,true,4);
 if(stats[a].page.fail!=0||stats[a].page.avg!=3)throw new Exception("reset");
 for(int i=0;i<5;i++){Plan("");Track(a,true,false,0);}
 if(stats.ContainsKey(a)||LoadHistory(db).ContainsKey(a))throw new Exception("expiry");
 Track(a,true,true,3);if(stats[a].page.hits!=3)throw new Exception("manual");
 stats.Clear();Restore();if(stats.Count!=2)throw new Exception("restore");
 isTrusted=true;Track(b,true,true,2);isTrusted=false;if(stats.ContainsKey(b))throw new Exception("private");
 int attempts=0,finished=0;
 Plan("");
 var t=Pipeline(new[]{c},1,1,()=>false,()=>false,key=>new WebResult{why=++attempts==1?"Timeout (28)":"net::ERR_TIMED_OUT",state="Failed"},(key,res)=>res,(key,stage)=>{},(key,res)=>finished++);
 while(!t.IsCompleted){Application.DoEvents();Thread.Sleep(1);}t.GetAwaiter().GetResult();
 if(attempts!=2||finished!=1||retryCount!=1)throw new Exception("retry");
 attempts=finished=0;Plan("");
 t=Pipeline(new[]{c},1,1,()=>false,()=>false,key=>new WebResult{status="200"},(key,res)=>new WebResult{state=++attempts==1?"Failed":"Looks ready",why="net::ERR_TIMED_OUT"},(key,stage)=>{},(key,res)=>finished++);
 while(!t.IsCompleted){Application.DoEvents();Thread.Sleep(1);}t.GetAwaiter().GetResult();
 if(attempts!=2||finished!=1||retryCount!=1)throw new Exception("browser retry");
 mode.SelectedIndex=0;
 attempts=0;Plan("");int start=stats[a].file.tries;
 probe=(url,proxy,range,row)=>{attempts++;return new[]{"-","0","0","-","Timeout (0 bytes)"};};
 SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());t=Batch("",new[]{a});while(!t.IsCompleted){Application.DoEvents();Thread.Sleep(1);}t.GetAwaiter().GetResult();
 if(attempts!=1||retryCount!=0||stats[a].file.tries!=start||done!=1)throw new Exception("unstable retry");
 table.Items.Clear();attempts=0;Plan("");
 probe=(url,proxy,range,row)=>{attempts++;return range?new[]{"206","262144","100","Data","Range OK","abc","12000000","262144"}:new[]{"200","500000","10","Data","Timeout (partial)"};};
 SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());t=Batch("",new[]{c});while(!t.IsCompleted){Application.DoEvents();Thread.Sleep(1);}t.GetAwaiter().GetResult();
 if(attempts!=2||retryCount!=0||stats[c].file.tries!=0||done!=1||passed!=0||skipped!=0||SavedCount!=0||LoadHistory(db)[c].page.hits!=1)throw new Exception("range success followed by GET timeout");
 Track(c,false,true,100);Track(b,false,true,80);Plan("");
 attempts=0;table.Items.Clear();t=Batch("",new[]{c});while(!t.IsCompleted){Application.DoEvents();Thread.Sleep(1);}t.GetAwaiter().GetResult();
 if(attempts!=3||retryCount!=1||stats[c].file.fail!=1||stats[c].page.fail!=0)throw new Exception("download retry isolation");
 table.Items.Clear();
 if(!reliable.Contains(c)||!Winners().Contains(b))throw new Exception("download eligibility");
 var backup=db+".backup";
 try{
 WriteHistory(backup,true);var saved=LoadHistory(backup);
 if(saved.Count!=2||saved[c].page.hits!=0||saved[c].file.hits!=1)throw new Exception("mode export");
 Forget(c);if(stats[c].page.hits!=1||Winners().Contains(c)||MergeHistory(saved)!=1||stats[c].page.hits!=1)throw new Exception("mode merge");
 }finally{File.Delete(backup);}
 mode.SelectedIndex=1;Plan("");if(Winners().Contains(b)||reliable.Contains(b))throw new Exception("website isolation");
 if(DownloadEta(5,20,10)!="~0m 30s left"||DownloadEta(0,10,10)!="Estimating..."||DownloadEta(5,5,50)!="Complete")throw new Exception("eta");
 table.Items.Clear();
 prefs.limit=1;Plan("");Track(c,true,false,0);if(!stats.ContainsKey(c)||stats[c].page.hits!=0||stats[c].file.hits!=1)throw new Exception("custom limit");
 mode.SelectedIndex=0;
 prefs.limit=5;
 stats.Clear();File.Delete(db);fresh=new string[0];Plan("");
 }
 public static void Tests(){
 if(BrowserSession.Refusal("Just a moment...")!="403 Security challenge detected"||BrowserSession.Refusal("Forbidden")!="403 Access denied")throw new Exception("Verification title");
 PolicyTests();SourceTests();CacheTests();
 Uri site;
 foreach(var host in new[]{"example.com","www.example.com","sub.example.org/path?x=1#top","example.org/"})
 if(!TryTarget(" "+host+" ",true,out site)||site.AbsoluteUri!=new Uri("https://"+host).AbsoluteUri)Environment.Exit(50);
 foreach(var bad in new[]{"","bad name.com","localhost","site.local","host.localhost","127.0.0.1","http://example.org","user@example.org","https://user:pass@example.org","example.org:8080","https://example.org:8080","ftp://example.org","//example.org"})
 if(TryTarget(bad,true,out site))Environment.Exit(51);
 if(!TryTarget("https://example.org/Case?q=Test",true,out site)||site.AbsoluteUri!="https://example.org/Case?q=Test"||TryTarget("example.org/file",false,out site)||!TryTarget("https://example.org/file",false,out site))Environment.Exit(52);
 byte[] data=new byte[Full+1024],b=new byte[65536];
 byte[] header={0x1a,0x45,0xdf,0xa3,0x8b,0x42,0x82,0x88};
 header.CopyTo(data,0);Encoding.ASCII.GetBytes("matroska").CopyTo(data,8);
 string ok="HTTP/1.1 200 Connection established\r\n\r\nHTTP/2 302\r\n\r\nHTTP/2 200\r\n";
 string partial="HTTP/2 206\r\nContent-Range: bytes 0-262143/1000000000\r\n\r\n";
 int n=Pump(new MemoryStream(data),b,Full,x=>{});
 if(n!=Full||Assess(ok,b,n,0,false,2)[4]!="10 MiB received")Environment.Exit(3);
 n=Pump(new MemoryStream(data,0,Sample),b,Full,x=>{});
 if(n!=Sample||Assess(partial,b,n,0,true,1)[4]!="Range OK")Environment.Exit(4);
 if(Assess(ok,b,n,18,false,1)[4]!="Transfer cut short (18)"||Assess(ok,b,n,0,false,1)[4]!="Complete file")Environment.Exit(5);
 if(Assess(ok,b,n,0,true,1)[4]!="Range ignored"||Assess(partial,b,n,56,true,1)[4]!="Receive failed (56)")Environment.Exit(6);
 b[8]=65;if(MKV(b,b.Length)||MKV(b,3)||MKV(new byte[100],100)||Assess(ok,b,Full,0,false,1)[3]=="MKV")Environment.Exit(7);

 if(App.Parse("1.2.3.4:80\n127.0.0.1:8080","http").Count()!=1||App.Parse("<td>1.2.3.4</td><td>1080</td><td>SOCKS5</td>","hub").Count()!=1)Environment.Exit(9);
 using(var ui=new Check()){ui.mode.SelectedIndex=1;if(ui.table.Columns.Count!=7||ui.launch.Enabled||ui.read.Enabled)Environment.Exit(36);ui.PauseScan(true);if(!ui.paused||ui.pause.Text!="Resume checks")Environment.Exit(38);ui.PauseScan(false);if(ui.paused)Environment.Exit(39);ui.mode.SelectedIndex=0;if(ui.table.Columns.Count!=6)Environment.Exit(37);System.Threading.SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
 if(Decode("1.2.3.4:80\n127.0.0.1:8080","https").Single()!="https://1.2.3.4:80"||Decode("SOCKS4://1.2.3.4:1080","uri").Count()!=1||Decode("<td>1.2.3.4</td><td>1080</td><td>SOCKS5</td>","html").Count()!=1)Environment.Exit(12);
 if(Pages("<a href='?page=2'>2</a><a href='https://invalid.example/'>3</a>",new Uri("https://proxyhub.me/en/ir-free-proxy-list.html")).Count()!=1)Environment.Exit(13);
 ui.TestParallel();System.Threading.SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());ui.db=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".tsv");
 ui.stats.Clear();ui.saveEnabled=true;ui.HistoryTests();ui.ReportTests();SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
 var calls=new List<string>();
 string[] servers={"timeout1","timeout2","fast","slow","normal","invalid","last"};
 ui.probe=(url,proxy,range,row)=>{
 if(!range)lock(calls)calls.Add(proxy);
 if(proxy.StartsWith("timeout"))return Assess("",b,0,28,true,1);
 if(proxy=="invalid")return Assess(partial.Replace("262143","123"),b,Sample,0,true,1);
 if(range)return Assess(partial,data,Sample,0,true,1);
 return Assess(ok,data,Full,0,false,proxy=="fast"?1:proxy=="last"?2:proxy=="slow"?10:3);
 };
 var job=ui.Batch("",servers);
 while(!job.IsCompleted){Application.DoEvents();System.Threading.Thread.Sleep(1);}
 job.GetAwaiter().GetResult();
 if(ui.done!=7||ui.passed!=4||ui.skipped!=3||calls.Count!=4||calls.Any(x=>x.StartsWith("timeout")||x=="invalid"))Environment.Exit(10);
  if(ui.AllWorking().Split(new[]{"\r\n"},StringSplitOptions.None).Length!=4)Environment.Exit(14);
 var rr=new ListViewItem(new[]{"socks5://1.2.3.4:1080","206","200","10485760","100","Yes"});rr.Tag=100.0;ui.Record(rr);rr.Tag=null;ui.Record(rr);ui.stats.Clear();ui.Restore();if(ui.stats.Count!=1||ui.stats[rr.Text].file.tries!=2||ui.stats[rr.Text].file.hits!=1)Environment.Exit(15);
 File.Delete(ui.db);
 if(ui.table.Items[0].Text!="fast"||ui.table.Items[1].Text!="last"||ui.table.Items[3].Text!="slow")Environment.Exit(11);
 ui.saveEnabled=false;ui.table.Items.Clear();ui.stats.Clear();
 var batch=Enumerable.Range(0,109).Select(x=>x%6==0?"ok"+x:"timeout"+x).ToArray();
 calls.Clear();
 System.Threading.SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());job=ui.Batch("",batch);while(!job.IsCompleted){Application.DoEvents();System.Threading.Thread.Sleep(1);}
 job.GetAwaiter().GetResult();
 var exported=ui.AllWorking().Split(new[]{"\r\n"},StringSplitOptions.None);
 if(ui.done!=109||ui.passed!=19||ui.skipped!=90||calls.Count!=19||exported.Distinct().Count()!=19||!exported.Contains("ok108"))Environment.Exit(16);
 var pdf=Encoding.ASCII.GetBytes("%PDF-1.6 test");
 var txt=Encoding.UTF8.GetBytes("name,number\nabc,102\n");
 var zip=new byte[]{80,75,3,4,0,20,25};
 var html=Encoding.UTF8.GetBytes("<html><title>Login</title>");
 foreach(var bytes in new[]{pdf,txt,zip}){
 var small=Assess(partial.Replace("262143/1000000000",(bytes.Length-1)+"/"+bytes.Length),bytes,bytes.Length,0,true,1);
 var full=Assess(ok,bytes,bytes.Length,0,false,1);
 if(!Eligible(small)||full[4]!="Complete file"||!Matches(small,full))Environment.Exit(17);
 }
 if(Eligible(Assess(ok,html,html.Length,0,true,1))||Matches(Assess(ok,pdf,pdf.Length,0,true,1),Assess(ok,zip,zip.Length,0,false,1)))Environment.Exit(18);
 ui.table.Items.Clear();calls.Clear();
 var gate=new System.Threading.ManualResetEventSlim(false);
 bool timely=false;int late=0;
 ui.probe=(url,proxy,range,row)=>{
 if(!range){
 if(proxy=="0"){timely=true;gate.Set();}
 lock(calls)calls.Add(proxy);
 return Assess(ok,pdf,pdf.Length,0,false,1);
 }
 if(proxy!="0"&&!gate.Wait(1500)){System.Threading.Interlocked.Increment(ref late);return Assess("",b,0,28,true,1);}
 if(int.Parse(proxy)%70!=0)return Assess("",b,0,28,true,1);
 return Assess(ok,pdf,pdf.Length,0,true,1);
 };
 System.Threading.SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
 job=ui.Batch("",Enumerable.Range(0,282).Select(x=>x.ToString()).ToArray());
 while(!job.IsCompleted){Application.DoEvents();System.Threading.Thread.Sleep(1);}
 job.GetAwaiter().GetResult();
 if(late!=0||!timely||ui.done!=282||ui.skipped!=277||ui.passed!=5||calls.Count!=5||calls.First()!="0")Environment.Exit(19);
 }
 }
}


















