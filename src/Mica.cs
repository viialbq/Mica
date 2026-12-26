using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Text;
using System.Reflection;
using System.Diagnostics;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Runtime.InteropServices;
using System.Net;
using Microsoft.Win32;
using System.Threading.Tasks;
using System.Threading;
using Timer=System.Windows.Forms.Timer;

[assembly: AssemblyFileVersion("1.3.0.0")]
partial class Mica:Form {
 const string id="ffilnodohkckglkjjaohbiaaabmdhich", host="local.mica.spotify";
 static readonly string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MicaSpotify"), ext=Path.Combine(root,"Extension"), cfg=Path.Combine(root,"prefs.txt");
 static string[] browsers={@"Google\Chrome",@"Microsoft\Edge",@"Chromium",@"BraveSoftware\Brave-Browser"};
 static string reg(string b){return @"Software\"+b+@"\NativeMessagingHosts\"+host;}
 static JavaScriptSerializer json=new JavaScriptSerializer();
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 [DllImport("user32.dll")] static extern bool ReleaseCapture();
 [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h,int m,int w,int l);
 static bool test,smoke;
 [STAThread] static void Main(string[] a){
 SetProcessDPIAware();Application.EnableVisualStyles();
 smoke=a.Length>0&&a[0]=="--smoke";test=smoke||a.Length>0&&a[0]=="--test";
 native=Array.IndexOf(a,"chrome-extension://"+id+"/")>=0||Array.IndexOf(a,firefoxId)>=0;
 if(native){try{using(var signal=EventWaitHandle.OpenExisting("Local\\MicaSpotifySwitch"))signal.Set();}catch(WaitHandleCannotBeOpenedException){}}
 if(!native&&!test)Directory.CreateDirectory(root);
 Application.Run(new Mica());
 }
 const string firefoxId="mica-spotify@mica.local";
 static readonly string ff=Path.Combine(root,"Firefox");
 static Form wizard;
 static void Extract(string dir,bool firefox){
   Directory.CreateDirectory(dir);
   foreach(var name in new[]{"manifest.json","player.js","bridge.js","icon.png"}){
     string resource=(firefox&&name=="manifest.json")?"firefox.json":name;
     using(var src=Assembly.GetExecutingAssembly().GetManifestResourceStream(resource))
     using(var dst=File.Create(Path.Combine(dir,name)))src.CopyTo(dst);
   }
 }
 static void Install(){
   Extract(ext,false);Extract(ff,true);
   var path=Path.Combine(root,"Mica.exe");
   if(!String.Equals(Application.ExecutablePath,path,StringComparison.OrdinalIgnoreCase))File.Copy(Application.ExecutablePath,path,true);
   var file=Path.Combine(root,"host.json");
   var mozilla=Path.Combine(root,"mozilla.json");
   File.WriteAllText(file,json.Serialize(new{name=host,description="Mica",path=path,type="stdio",allowed_origins=new[]{"chrome-extension://"+id+"/"}}),new UTF8Encoding(false));
   File.WriteAllText(mozilla,json.Serialize(new{name=host,description="Mica",path=path,type="stdio",allowed_extensions=new[]{firefoxId}}),new UTF8Encoding(false));
   foreach(string b in browsers)using(var k=Registry.CurrentUser.CreateSubKey(reg(b)))k.SetValue("",file);
   using(var k=Registry.CurrentUser.CreateSubKey(reg("Mozilla")))k.SetValue("",mozilla);
 }
 static Color C(int i){return Color.FromArgb(i>>16,(i>>8)&255,i&255);}
 void Setup(){
   if(wizard!=null&&!wizard.IsDisposed){wizard.Activate();return;}
   var f=wizard=new Form{Text="Mica   /   Spotify Web Player",FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(490,424),BackColor=C(0x141518),ForeColor=Color.White,Font=new Font("Segoe UI",10),AutoScaleMode=AutoScaleMode.Dpi};
   Func<string,int,int,int,Label> line=(s,y,h,size)=>{
     var l=new Label{Text=s,Location=new Point(22,y),Size=new Size(448,h),Font=new Font("Segoe UI",size,size>11?FontStyle.Bold:FontStyle.Regular),ForeColor=size>11?Color.White:C(0xd0d0da)};
     f.Controls.Add(l);return l;
   };
   line("Likes and playlists",17,38,17);
   line("Mica will save the extension to %LocalAppData%\\MicaSpotify and connect it to your browsers for this Windows account.",61,55,10);
   var select=new ComboBox{Location=new Point(25,119),Size=new Size(158,30),DropDownStyle=ComboBoxStyle.DropDownList};
   var labels=new[]{"Firefox","Chrome","Edge","Brave","Chromium"};
   var pages=new[]{"about:debugging#/runtime/this-firefox","chrome://extensions","edge://extensions","brave://extensions","chrome://extensions"};
   var apps=new[]{@"Mozilla Firefox\firefox.exe",@"Google\Chrome\Application\chrome.exe",@"Microsoft\Edge\Application\msedge.exe",@"BraveSoftware\Brave-Browser\Application\brave.exe",@"Chromium\Application\chrome.exe"};
   select.Items.AddRange(labels);f.Controls.Add(select);
   var b=new Button{Text="Set up and open",Location=new Point(195,115),Size=new Size(269,34),FlatStyle=FlatStyle.Flat,BackColor=C(0xa6f3ce),ForeColor=Color.Black};
   f.Controls.Add(b);
   var instructions=line("",169,114,10);
   var info=line("",283,58,10);info.ForeColor=C(0xa6f3ce);
   var link=new LinkLabel{Text="Open Spotify",Location=new Point(24,364),AutoSize=true,LinkColor=C(0xa6f3ce)};
   var copy=new LinkLabel{Text="Copy path again",Location=new Point(221,364),AutoSize=true,LinkColor=C(0xa6f3ce),Enabled=false};
   f.Controls.Add(link);f.Controls.Add(copy);
   Func<string> target=()=>select.SelectedIndex==0?Path.Combine(ff,"manifest.json"):ext;
   Action<string> launch=address=>{
     foreach(var d in new[]{Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)}){
       var exe=Path.Combine(d,apps[select.SelectedIndex]);
       if(File.Exists(exe)){Process.Start(exe,address);return;}
     }
     MessageBox.Show(f,"Open in your browser: "+address,"Mica");
   };
   select.SelectedIndexChanged+=(s,e)=>{
     int n=select.SelectedIndex;
     instructions.Text="1. If the page does not open, go to "+pages[n]+"\n"+(n==0?"2. Click Load Temporary Add-on, paste the path in the file name field and press Enter. Repeat after restarting Firefox.":"2. Turn on Developer mode. Click Load unpacked, paste the path into the folder field and confirm.");
     info.Text="3. Open or refresh Spotify to start the widget automatically.";copy.Enabled=File.Exists(Path.Combine(root,"host.json"));
   };
   string prog=Convert.ToString(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\Shell\Associations\UrlAssociations\https\UserChoice","ProgId","")).ToLowerInvariant();
   select.SelectedIndex=prog.Contains("firefox")?0:prog.Contains("edge")?2:prog.Contains("brave")?3:prog.Contains("chrom")?1:0;
   b.Click+=(s,e)=>{try{Install();Clipboard.SetText(target());copy.Enabled=true;info.Text="Path copied. After loading the extension, open or refresh Spotify to start the widget.";launch(pages[select.SelectedIndex]);}catch(Exception err){MessageBox.Show(f,err.Message,"Mica");}};
   copy.Click+=(s,e)=>{try{Clipboard.SetText(target());}catch{MessageBox.Show(f,target());}};
   link.Click+=(s,e)=>launch("https://open.spotify.com/");
   f.StartPosition=FormStartPosition.CenterScreen;f.Show(this);
 }
 int[][] themes={new[]{0x151719,0xf3f6f5,0x9da6a4,0x80e5b0,0x353a3b},new[]{0xf6f4ee,0x252720,0x686c63,0x287451,0xdedfd7},new[]{0x181522,0xf6f0ff,0xafa4c8,0xc4a1ff,0x373048},new[]{0x101d2c,0xf1f7ff,0x99b0c8,0x77caff,0x293e55},new[]{0x080808,0xffffff,0xaaaaaa,0xffffff,0x313131}};
 string[] names={"Mint","Paper","Lilac","Ocean","Mono"};
 int theme=0,hover=-1;float scale=1;
 Color col(int i){return C(themes[theme][i]);}
 string title="Connecting…",artist="Spotify Web Player",key="",url="",notice="";
 bool playing,saved;int pos,len;long stamp;Bitmap cover;
 Timer tick=new Timer{Interval=1000},hide=new Timer{Interval=3500};
 ToolTip tips=new ToolTip();
 string[] hints={"Liked Songs","Previous","Play / Pause","Next","Add to playlist","Menu","Open Spotify","Resize"};
 int[] centers={150,195,240,285,330};
 Mica(){
 Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);Text="Mica";FormBorderStyle=FormBorderStyle.None;DoubleBuffered=true;TopMost=true;StartPosition=FormStartPosition.Manual;
 var r=Screen.PrimaryScreen.WorkingArea;Location=new Point(r.Right-420,r.Bottom-190);
 try{var a=File.ReadAllLines(cfg);theme=int.Parse(a[0]);if(theme<0||theme>=themes.Length)theme=0;scale=int.Parse(a[1])/100f;Location=new Point(int.Parse(a[2]),int.Parse(a[3]));TopMost=bool.Parse(a[4]);}catch{}
 Fit(scale);
 var area=Screen.FromControl(this).WorkingArea;
 Location=new Point(Math.Max(area.Left,Math.Min(Left,area.Right-Width)),Math.Max(area.Top,Math.Min(Top,area.Bottom-Height)));
 tick.Tick+=(s,e)=>{if(elapsed()>=len)tick.Stop();Invalidate(new Rectangle((int)(145*scale),(int)(60*scale),(int)(224*scale),(int)(26*scale)));};
 hide.Tick+=(s,e)=>{notice="";hide.Stop();Invalidate();};
 FormClosed+=(s,e)=>{if(registration!=null)registration.Unregister(null);if(handover!=null)handover.Dispose();try{if(!test)File.WriteAllLines(cfg,new[]{theme.ToString(),((int)Math.Round(scale*100)).ToString(),Left.ToString(),Top.ToString(),TopMost.ToString()});}catch{}};
 Shown+=(s,e)=>{if(smoke)Smoke();else if(test)Test();else if(!native)StartWindows();else{Task.Run((Action)Read);Send("start",-1);}};
 }
 void Fit(float v){
 scale=Math.Max(.8f,Math.Min(2.5f,v));Size=new Size((int)(372*scale),(int)(148*scale));
 using(var p=Round(0,0,Width,Height,18*scale)){var old=Region;Region=new Region(p);if(old!=null)old.Dispose();}
 BackColor=col(0);Invalidate();
 }
 static GraphicsPath Round(float x,float y,float w,float h,float d){
 var p=new GraphicsPath();p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;
 }
 int elapsed(){return Math.Min(len,pos+(playing?(int)((Stopwatch.GetTimestamp()-stamp)/Stopwatch.Frequency):0));}
 string time(int n){return (n/60)+":"+(n%60).ToString("00");}
 void label(Graphics g,string t,int x,int y,int w,int h,float sz,int c,bool bold){
 using(var f=new Font("Segoe UI",sz,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
 using(var b=new SolidBrush(col(c)))
 using(var fmt=new StringFormat{FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter,LineAlignment=StringAlignment.Center})g.DrawString(t,f,b,new RectangleF(x,y,w,h),fmt);
 }
 protected override void OnPaint(PaintEventArgs e){
 var g=e.Graphics;g.ScaleTransform(scale,scale);g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
 using(var fg=new SolidBrush(col(1)))using(var dim=new SolidBrush(col(2)))using(var accent=new SolidBrush(col(3)))using(var bg=new SolidBrush(col(0)))using(var soft=new SolidBrush(col(4)))using(var pen=new Pen(col(1),1.8f)){pen.StartCap=pen.EndCap=LineCap.Round;
 using(var p=Round(14,14,120,120,18)){
 var clip=g.Save();g.SetClip(p,CombineMode.Intersect);
 if(cover!=null)g.DrawImage(cover,14,14,120,120);
 else{g.FillPath(soft,p);for(int i=0;i<5;i++){int h=new[]{14,32,50,26,18}[i];using(var bar=Round(51+i*10,74-h/2,6,h,6))g.FillPath(accent,bar);}}
 g.Restore(clip);}
 label(g,title,147,11,181,25,16,1,true);label(g,notice==""?artist:notice,148,35,210,20,12,notice==""?2:3,false);
 if(hover==5)g.FillEllipse(soft,328,8,30,30);
 for(int i=0;i<3;i++)g.FillEllipse(dim,335+i*6,22,3,3);
 g.FillRectangle(soft,150,63,205,3);int now=elapsed();
 if(len>0)g.FillRectangle(accent,150,63,205f*now/len,3);
 label(g,time(now),148,68,62,15,10,2,false);label(g,time(len),len>=600?324:330,68,41,15,10,2,false);
 g.TranslateTransform(12,0);
 for(int i=0;i<5;i++)if(hover==i)g.FillEllipse(soft,centers[i]-17,94,34,34);
 using(var heart=new GraphicsPath()){
 heart.AddBezier(150,119,131,107,146,98,150,106);heart.AddBezier(150,106,154,98,169,107,150,119);
 if(saved)g.FillPath(accent,heart);else g.DrawPath(pen,heart);}
 foreach(int d in new[]{-1,1}){int x=240+d*45;g.FillPolygon(fg,new Point[]{new Point(x-6*d,104),new Point(x+5*d,111),new Point(x-6*d,118)});g.DrawLine(pen,x+6*d,105,x+6*d,117);}
 g.FillEllipse(hover==2?accent:fg,220,91,40,40);
 if(playing){g.FillRectangle(bg,234,104,4,14);g.FillRectangle(bg,242,104,4,14);}
 else g.FillPolygon(bg,new[]{new Point(235,102),new Point(248,111),new Point(235,120)});
 g.DrawLine(pen,323,111,337,111);g.DrawLine(pen,330,104,330,118);
 g.TranslateTransform(-12,0);using(var grip=new Pen(col(2),1)){g.DrawLine(grip,357,141,365,133);g.DrawLine(grip,362,141,365,138);}
 }}
 int hit(Point p){
 float x=p.X/scale,y=p.Y/scale;
 if(x>349&&y>128)return 7;if(x>325&&y<43)return 5;if(x<135)return 6;
 if(y>87&&y<134)for(int i=0;i<5;i++)if(Math.Abs(x-12-centers[i])<21)return i;return -1;
 }
 bool resizing;Point origin;float initial;
 protected override void OnMouseMove(MouseEventArgs e){
 if(resizing){Fit(initial+(MousePosition.X-origin.X)/372f);return;}
 int i=hit(e.Location);if(hover==i)return;hover=i;Cursor=i==7?Cursors.SizeNWSE:i<0?Cursors.Default:Cursors.Hand;tips.SetToolTip(this,i>=0?hints[i]:"Drag to move • Scroll to resize");Invalidate();
 }
 protected override void OnMouseLeave(EventArgs e){hover=-1;Invalidate();}
 protected override void OnMouseWheel(MouseEventArgs e){Fit(scale+Math.Sign(e.Delta)*.1f);}
 protected override void OnMouseDown(MouseEventArgs e){
 int i=hit(e.Location);
 if(e.Button==MouseButtons.Right||i==5){MenuAt(e.Location);return;}
 if(i==7){origin=MousePosition;initial=scale;resizing=true;Capture=true;return;}
 if(i<0){ReleaseCapture();SendMessage(Handle,0xa1,2,0);return;}
 Send(i==6?"open":new[]{"like","skip-back","playpause","skip-forward","lists"}[i],-1);
 }
 protected override void OnMouseUp(MouseEventArgs e){resizing=false;Capture=false;}
 protected override void Dispose(bool disposing){
   if(disposing){
     if(popup!=null&&!popup.IsDisposed)popup.Dispose();
     tips.Dispose();tick.Dispose();hide.Dispose();
     if(cover!=null){cover.Dispose();cover=null;}
   }
   base.Dispose(disposing);
 }
 BinaryWriter output=new BinaryWriter(Console.OpenStandardOutput());
 void Send(string cmd,int index){
 if(test)return;if(!native){WindowsCommand(cmd);return;}
 try{var b=Encoding.UTF8.GetBytes(json.Serialize(new{cmd,index,key=key}));output.Write(b.Length);output.Write(b);output.Flush();}catch{Close();}
 }
 public class Msg{public string title,artist,img,error,key;public int pos,len;public bool playing,saved;public string[] lists,images;}
 void Read(){
 try{var input=new BinaryReader(Console.OpenStandardInput());var parser=new JavaScriptSerializer();
 while(true){int n=input.ReadInt32();if(n<=0||n>1048576)break;
 var m=parser.Deserialize<Msg>(Encoding.UTF8.GetString(input.ReadBytes(n)));BeginInvoke(new Action(()=>UpdateMsg(m)));}}
 catch{}try{BeginInvoke(new Action(Close));}catch{}
 }
 void UpdateMsg(Msg m){
 if(m.error!=null){notice=m.error;hide.Stop();hide.Start();Invalidate();return;}
 if(m.lists!=null){Playlist(m.lists,m.images);return;}
 if(m.title==null)return;
 if(notice=="Refresh the Spotify tab"||notice.StartsWith("Open Spotify"))notice="";
 title=m.title;artist=m.artist;key=m.key;pos=m.pos;len=m.len;playing=m.playing;saved=m.saved;stamp=Stopwatch.GetTimestamp();
 tick.Enabled=playing&&pos<len;
 if(m.img!=url){url=m.img;if(cover!=null)cover.Dispose();cover=null;LoadArt(url);}
 Invalidate();
 }
 async void LoadArt(string src){
 try{
 Uri u=new Uri(src);
 if(u.Scheme!="https"||!(u.Host.EndsWith(".scdn.co")||u.Host.EndsWith(".spotifycdn.com")||u.Host.EndsWith(".spotify.com")))return;
 using(var client=new WebClient()){
 var data=await client.DownloadDataTaskAsync(u);if(src!=url||IsDisposed)return;
 using(var ms=new MemoryStream(data))using(var im=Image.FromStream(ms)){cover=new Bitmap(im,240,240);Invalidate();}}
 }catch{}
 }
 async void Smoke(){
   StartWindows();Setup();await Task.Delay(1600);
   using(var bmp=new Bitmap(wizard.Width,wizard.Height)){wizard.DrawToBitmap(bmp,wizard.ClientRectangle);bmp.Save("dist/setup.png");}
   File.WriteAllText("dist/check.txt",manager!=null?"Windows media OK":"Unavailable "+notice);Close();
 }
 void CapturePreview(Form f,string name){
   using(var img=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(img,f.ClientRectangle);img.Save("dist/"+name+".png");}
 }
 async void Test(){
 UpdateMsg(new Msg{title="Midnight Bloom",artist="Mica  •  Demo",key="demo",lists=null,error=null,pos=84,len=213,playing=true,saved=true,img=""});
 await Task.Delay(300);
 using(var bmp=new Bitmap(Width,Height)){DrawToBitmap(bmp,ClientRectangle);bmp.Save("dist/preview.png");}
 for(int i=0;i<5;i++){theme=i;Fit(1);Refresh();if(hit(new Point(centers[i]+12,111))!=i)throw new Exception();}
 tick.Stop();
 theme=0;Fit(1);
 for(int i=0;i<10;i++){
   MenuAt(Point.Empty);
   popup.Pick(i%5);await Task.Delay(35);
   if(i<2)CapturePreview(popup,"theme"+i);
   popup.Close();
   if(theme!=i%5)throw new Exception();
 }
 theme=0;Fit(1);
 foreach(var sample in new[]{new[]{"Sunday Morning"},new[]{"Sunday Morning","Late Night","Road Trip","Jazz","Focus","Sunset","More"}}){
   BeginInvoke(new Action(()=>{CapturePreview(popup,"list"+sample.Length);popup.Pick(100);}));
   UpdateMsg(new Msg{lists=sample,images=null});
 }
 File.WriteAllText("dist/menu-test.txt","Themes and playlists OK");
 await Task.Delay(500);var p=Process.GetCurrentProcess();var cpu=p.TotalProcessorTime;
 await Task.Delay(4000);p.Refresh();File.WriteAllText("dist/stats.txt",p.WorkingSet64+" "+p.PrivateMemorySize64+" "+(p.TotalProcessorTime-cpu).TotalMilliseconds);Close();
 }
}
