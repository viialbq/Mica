using System;
using System.IO;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using Windows.Media.Control;
using Session=Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Manager=Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;

partial class Mica {
 static bool native;
 static System.Threading.Tasks.Task<T> Complete<T>(Windows.Foundation.IAsyncOperation<T> operation){
   var result=new System.Threading.Tasks.TaskCompletionSource<T>();
   operation.Completed=(op,status)=>{
     try{result.TrySetResult(op.GetResults());}
     catch(Exception ex){result.TrySetException(ex);}
   };
   return result.Task;
 }
 Manager manager;
 Session session;
 int generation;
 bool queued;
 EventWaitHandle handover;
 RegisteredWaitHandle registration;
 async void StartWindows(){
   title="Play a song";artist="Windows  ·  Active player";Invalidate();
   try{
     handover=new EventWaitHandle(false,EventResetMode.AutoReset,"Local\\MicaSpotifySwitch");
     registration=ThreadPool.RegisterWaitForSingleObject(handover,(s,t)=>Post(Close),null,-1,true);
     manager=await Complete(Manager.RequestAsync());
     if(IsDisposed)return;
     manager.CurrentSessionChanged+=(s,e)=>Post(SelectPlayer);
     SelectPlayer();
   }catch{ShowError("Cannot access media controls");}
 }
 void Post(Action a){try{if(IsHandleCreated&&!IsDisposed)BeginInvoke(a);}catch(InvalidOperationException){}}
 void ShowError(string t){UpdateMsg(new Msg{error=t});}
 void SelectPlayer(){
   try{
     if(session!=null){
       session.MediaPropertiesChanged-=Metadata;
       session.PlaybackInfoChanged-=Playback;
       session.TimelinePropertiesChanged-=Timeline;
     }
     session=manager.GetCurrentSession();
     generation++;
     if(session==null){
       UpdateMsg(new Msg{title="Play a song",artist="Click the cover to open Spotify",img=""});
       return;
     }
     session.MediaPropertiesChanged+=Metadata;
     session.PlaybackInfoChanged+=Playback;
     session.TimelinePropertiesChanged+=Timeline;
     Metadata(session,null);RefreshTime();
   }catch{ShowError("Player unavailable");}
 }
 void Playback(Session s,PlaybackInfoChangedEventArgs e){Post(RefreshTime);}
 void Timeline(Session s,TimelinePropertiesChangedEventArgs e){Post(RefreshTime);}
 void RefreshTime(){
   if(session==null)return;
   try{
     var tl=session.GetTimelineProperties();
     playing=session.GetPlaybackInfo().PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
     double extra=playing?(DateTimeOffset.UtcNow-tl.LastUpdatedTime).TotalSeconds:0;
     len=Math.Max(0,(int)tl.EndTime.TotalSeconds);
     pos=Math.Max(0,(int)(tl.Position.TotalSeconds+Math.Max(0,extra)));
     stamp=System.Diagnostics.Stopwatch.GetTimestamp();
     tick.Enabled=playing&&len>pos;Invalidate();
   }catch{tick.Stop();}
 }
 void Metadata(Session s,MediaPropertiesChangedEventArgs e){Post(()=>{if(!queued){queued=true;RefreshTrack();}});}
 async void RefreshTrack(){
   queued=false;var s=session;int current=++generation;if(s==null)return;
   try{
     var track=await Complete(s.TryGetMediaPropertiesAsync());
     if(current!=generation||IsDisposed)return;
     title=String.IsNullOrEmpty(track.Title)?"Play a song":track.Title;
     artist=String.IsNullOrEmpty(track.Artist)?"Windows  ·  Active player":track.Artist;
     if(cover!=null){cover.Dispose();cover=null;}
     RefreshTime();Invalidate();
     if(track.Thumbnail==null)return;
     using(var input=await Complete(track.Thumbnail.OpenReadAsync())){
       if(current!=generation||IsDisposed||input.Size>16000000)return;
       using(var reader=new Windows.Storage.Streams.DataReader(input)){
         var count=await Complete(reader.LoadAsync((uint)input.Size));
         if(current!=generation||IsDisposed)return;
         var bytes=new byte[count];reader.ReadBytes(bytes);
         using(var data=new MemoryStream(bytes))
         using(var im=Image.FromStream(data))cover=new Bitmap(im,240,240);
         Invalidate();
       }
     }
   }catch{if(current==generation&&!IsDisposed)Invalidate();}
 }
 async void WindowsCommand(string cmd){
   try{
     if(cmd=="open"){System.Diagnostics.Process.Start("https://open.spotify.com/");return;}
     if(cmd=="like"||cmd=="lists"){Setup();return;}
     var s=session;if(s==null){ShowError("Play a track first");return;}
     bool ok;
     if(cmd=="playpause")ok=await Complete(s.TryTogglePlayPauseAsync());
     else if(cmd=="skip-forward")ok=await Complete(s.TrySkipNextAsync());
     else ok=await Complete(s.TrySkipPreviousAsync());
     if(!ok)ShowError("Control unavailable");
   }catch{ShowError("Player unavailable");}
 }
}
