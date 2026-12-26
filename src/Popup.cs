using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Net;
using System.IO;
using System.Reflection;

partial class Mica {
 Popup popup;
 void MenuAt(Point p){
   if(popup!=null&&!popup.IsDisposed){popup.Close();return;}
   popup=new Popup(this,null,null);popup.Show(this);
 }
 void Playlist(string[] lists,string[] images){
   if(popup!=null&&!popup.IsDisposed)popup.Close();
   var track=key;
   using(var f=new Popup(this,lists,images)){
     popup=f;
     if(f.ShowDialog(this)==DialogResult.OK&&track==key)Send("add",f.choice);
     else Send("cancel",-1);
   }
 }
 sealed class Popup:Form {
   readonly Mica app;
   readonly string[] lists,images;
   readonly List<int> rows=new List<int>();
   readonly Dictionary<int,Bitmap> covers=new Dictionary<int,Bitmap>();
   readonly TextBox search;
   int first,over=-1,top=70,visible;
   float zoom;
   public int choice=-1;
   Color Ink(int i){return app.col(i);}
   Color surface{get{return Blend(Ink(0),Ink(1),.065);}}
   static Color Blend(Color a,Color b,double t){return Color.FromArgb((int)(a.R+(b.R-a.R)*t),(int)(a.G+(b.G-a.G)*t),(int)(a.B+(b.B-a.B)*t));}
   public Popup(Mica owner,string[] items,string[] art){
     app=owner;lists=items;images=art;
     Text=items==null?"Mica":"Add to playlist";ShowInTaskbar=false;FormBorderStyle=FormBorderStyle.None;
     DoubleBuffered=true;KeyPreview=true;TopMost=owner.TopMost;StartPosition=FormStartPosition.Manual;
     BackColor=Ink(0);
     var area=Screen.FromControl(owner).WorkingArea;
     zoom=Math.Min(Math.Max(1,owner.scale),Math.Min(1.65f,area.Height/480f));
     if(items!=null){
       visible=Math.Max(1,Math.Min(6,items.Length));
       if(items.Length>5){
         top=119;
         search=new TextBox{BorderStyle=BorderStyle.None,BackColor=surface,ForeColor=Ink(1),Font=new Font("Segoe UI",14*zoom,GraphicsUnit.Pixel),Bounds=new Rectangle((int)(51*zoom),(int)(81*zoom),(int)(258*zoom),(int)(24*zoom))};
         search.TextChanged+=(s,e)=>Filter();Controls.Add(search);
       }
       Filter();
     }
     int h=items==null?(native?269:308):top+visible*54+14;
     Size=new Size((int)(344*zoom),(int)(h*zoom));
     using(var r=Round(0,0,Width,Height,32*zoom))Region=new Region(r);
     int y=owner.Top-Height-7;
     if(y<area.Top)y=owner.Bottom+7;
     Location=new Point(Math.Max(area.Left,Math.Min(area.Right-Width,owner.Right-Width)),Math.Max(area.Top,Math.Min(area.Bottom-Height,y)));
     Shown+=(s,e)=>{if(search!=null)search.Focus();};
     Deactivate+=(s,e)=>{if(!test&&Visible&&!IsDisposed)app.Post(()=>{if(!IsDisposed&&Visible&&!ContainsFocus)Close();});};
   }
   void Filter(){
     rows.Clear();first=0;over=-1;
     for(int i=0;i<lists.Length;i++)if(search==null||lists[i].IndexOf(search.Text,StringComparison.CurrentCultureIgnoreCase)>=0)rows.Add(i);
     Invalidate();
   }
   protected override void Dispose(bool disposing){
     if(disposing){foreach(var im in covers.Values)if(im!=null)im.Dispose();covers.Clear();}
     base.Dispose(disposing);
   }
   async void LoadThumb(int i){
     covers[i]=null;
     if(images==null||i>=images.Length)return;
     Uri u;
     if(!Uri.TryCreate(images[i],UriKind.Absolute,out u)||u.Scheme!="https"||!(u.Host.EndsWith(".scdn.co")||u.Host.EndsWith(".spotifycdn.com")||u.Host.EndsWith(".spotify.com")))return;
     try{
       using(var client=new WebClient()){
         var data=await client.DownloadDataTaskAsync(u);
         if(IsDisposed||Disposing||data.Length>4000000)return;
         using(var ms=new MemoryStream(data))using(var im=Image.FromStream(ms))covers[i]=new Bitmap(im,72,72);
         Invalidate();
       }
     }catch{}
   }
   void Box(Graphics g,Color c,int x,int y,int w,int h,int d){
     using(var b=new SolidBrush(c))using(var r=Round(x,y,w,h,d))g.FillPath(b,r);
   }
   void Line(Graphics g,Color c,float w,params int[] xy){
     using(var p=new Pen(c,w)){p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
       Point[] a=new Point[xy.Length/2];for(int i=0;i<a.Length;i++)a[i]=new Point(xy[i*2],xy[i*2+1]);g.DrawLines(p,a);}
   }
   void Dot(Graphics g,Color c,int x,int y,int d){using(var b=new SolidBrush(c))g.FillEllipse(b,x,y,d,d);}
   void Ring(Graphics g,Color c,int x,int y,int d){using(var p=new Pen(c,1.6f))g.DrawEllipse(p,x,y,d,d);}
   void Txt(Graphics g,string t,int x,int y,int w,int h,float sz,int c,bool bold){app.label(g,t,x,y,w,h,sz,c,bold);}
   protected override void OnPaint(PaintEventArgs e){
     Graphics g=e.Graphics;g.ScaleTransform(zoom,zoom);g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
     if(lists==null)Settings(g);else Library(g);
     if(over==99)Dot(g,Ink(4),296,12,32);
     Line(g,Ink(2),1.7f,307,23,317,33);Line(g,Ink(2),1.7f,317,23,307,33);
     using(var p=new Pen(Blend(Ink(0),Ink(1),.17),1))using(var r=Round(.6f,.6f,Width/zoom-1.2f,Height/zoom-1.2f,32))g.DrawPath(p,r);
   }
   void Settings(Graphics g){
     Txt(g,"Appearance",18,12,240,30,18,1,true);
     for(int i=0;i<5;i++){
       int x=18+i*63;var palette=app.themes[i];
       Color bg=C(palette[0]),a=C(palette[3]);
       Box(g,i==app.theme?Ink(3):over==i?Ink(2):Ink(4),x,55,55,49,19);
       Box(g,bg,x+2,57,51,45,16);
       Dot(g,a,x+16,68,23);
       if(i==app.theme)Line(g,bg,2.1f,x+22,79,x+26,83,x+33,75);
       using(var f=new Font("Segoe UI",12,GraphicsUnit.Pixel))
       using(var b=new SolidBrush(i==app.theme?Ink(1):Ink(2)))
       using(var fmt=new StringFormat{Alignment=StringAlignment.Center})g.DrawString(app.names[i],f,b,x+27,109,fmt);
     }
     Line(g,Ink(4),1,20,139,324,139);
     for(int i=0;i<(native?3:4);i++){
       int y=164+i*39;int id=native&&i==2?8:i+5;
       if(over==id)Box(g,surface,12,y-18,320,36,16);
       Color fg=Ink(2);
       if(id==5){
         Line(g,fg,1.6f,26,y-7,38,y-7);Line(g,fg,1.6f,28,y-7,28,y,25,y+3,39,y+3,36,y,36,y-7);
         Line(g,fg,1.6f,32,y+3,32,y+8);
         Box(g,app.TopMost?Ink(3):Ink(4),289,y-10,36,20,20);
         Dot(g,app.TopMost?Ink(0):Ink(1),app.TopMost?308:292,y-7,14);
       }else if(id==6){
         Line(g,fg,1.6f,25,y-1,25,y-7,31,y-7);Line(g,fg,1.6f,39,y+1,39,y+7,33,y+7);
         Line(g,fg,1.6f,25,y-7,39,y+7);
         Txt(g,"100 %",281,y-12,52,24,13,2,false);
       }else if(id==7){
         Ring(g,fg,24,y-8,16);Line(g,fg,1.4f,24,y,40,y);using(var p=new Pen(fg,1.3f))g.DrawEllipse(p,29,y-8,6,16);
         Line(g,fg,1.6f,316,y-4,320,y,316,y+4);
       }else{
         using(var p=new Pen(fg,1.6f))g.DrawArc(p,25,y-7,14,14,-56,292);
         Line(g,fg,1.8f,32,y-9,32,y-2);
       }
       Txt(g,new[]{"Always on top","Reset size","Connect browser","Quit Mica"}[id-5],51,y-13,220,26,14,1,false);
     }
   }
   void Library(Graphics g){
     Txt(g,"Add to playlist",18,11,275,29,18,1,true);
     Txt(g,app.title,19,39,299,20,12,2,false);
     if(search!=null){
       Box(g,surface,16,71,312,38,20);
       Ring(g,Ink(2),29,83,11);Line(g,Ink(2),1.7f,39,93,43,97);
     }
     if(rows.Count==0)Txt(g,"No playlists found",19,top,300,48,14,2,false);
     for(int j=0;j<visible&&first+j<rows.Count;j++){
       int i=rows[first+j],y=top+54*j;
       if(over==100+j||rows.Count==1)Box(g,over==100+j?Ink(4):surface,12,y,320,50,22);
       if(!covers.ContainsKey(i))LoadThumb(i);
       if(covers[i]!=null){
         var state=g.Save();using(var r=Round(21,y+7,36,36,13))g.SetClip(r);
         g.DrawImage(covers[i],21,y+7,36,36);g.Restore(state);
       }else{
         Color c=app.theme==1?Ink(3):C(new[]{0x84e6bb,0xc2a3ff,0x89cfff,0xffb987,0xff9fb1}[i%5]);
         Box(g,Blend(Ink(0),c,.19),21,y+7,36,36,14);
         Line(g,c,1.8f,35,y+30,35,y+19,45,y+17,45,y+28);
         Dot(g,c,30,y+28,6);Dot(g,c,40,y+26,6);
       }
       Txt(g,lists[i],67,y,216,50,14,1,true);
       Line(g,Ink(3),1.8f,299,y+25,311,y+25);Line(g,Ink(3),1.8f,305,y+19,305,y+31);
     }
     if(rows.Count>visible){int h=visible*54;Box(g,Ink(2),336,top+first*h/rows.Count,3,Math.Max(4,h*visible/rows.Count),3);}
   }
   int Hit(Point p){
     int x=(int)(p.X/zoom),y=(int)(p.Y/zoom);
     if(x>=294&&y<49)return 99;
     if(lists!=null){
       int j=(y-top)/54;
       return y>=top&&j<visible&&first+j<rows.Count?100+j:-1;
     }
     if(y>=51&&y<=131&&x>=14&&x<329)return (x-14)/63;
     if(y>=145&&y<145+39*(native?3:4)){int id=5+(y-145)/39;return native&&id==7?8:id;}
     return -1;
   }
   protected override void OnMouseMove(MouseEventArgs e){int i=Hit(e.Location);if(i!=over){over=i;Cursor=i<0?Cursors.Default:Cursors.Hand;Invalidate();}}
   protected override void OnMouseLeave(EventArgs e){over=-1;Invalidate();}
   protected override void OnMouseWheel(MouseEventArgs e){if(lists!=null){first=Math.Max(0,Math.Min(rows.Count-visible,first-Math.Sign(e.Delta)));Invalidate();}}
   protected override void OnMouseClick(MouseEventArgs e){if(e.Button==MouseButtons.Left)Pick(Hit(e.Location));}
   public void Pick(int i){
     if(i<0)return;
     if(i==99){Close();return;}
     if(i>=100){choice=rows[first+i-100];DialogResult=DialogResult.OK;return;}
     if(i<5){app.theme=i;app.Fit(app.scale);BackColor=Ink(0);Invalidate();return;}
     if(i==5){app.TopMost=!app.TopMost;TopMost=app.TopMost;Invalidate();return;}
     Close();
     if(i==6)app.Fit(1);if(i==7)app.Post(app.Setup);if(i==8)app.Post(app.Close);
   }
   protected override void OnKeyDown(KeyEventArgs e){
     if(e.KeyCode==Keys.Escape){Close();return;}
     if(lists!=null&&rows.Count>0){
       if(e.KeyCode==Keys.Enter){Pick(over>=100?over:100);return;}
       if(e.KeyCode==Keys.Up||e.KeyCode==Keys.Down){
         int i=over<100?first:first+over-100+(e.KeyCode==Keys.Up?-1:1);
         i=Math.Max(0,Math.Min(rows.Count-1,i));first=Math.Max(i-visible+1,Math.Min(first,i));over=100+i-first;Invalidate();e.SuppressKeyPress=true;
       }
     }
     base.OnKeyDown(e);
   }
 }
}
