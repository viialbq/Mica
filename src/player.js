const api=globalThis.browser||globalThis.chrome;
const q=(s,r=document)=>r?.querySelector(s), test=id=>'[data-testid="'+id+'"]';
const send=m=>api.runtime.sendMessage(m).catch(()=>stop());
const wait=ms=>new Promise(r=>setTimeout(r,ms));
const label=e=>e?.getAttribute('aria-label')||e?.title||'';
const bar=()=>q(test('now-playing-widget'))||q(test('now-playing-bar'))||q('footer');
const titleEl=()=>q(test('context-item-link')+',a[href*="/track/"],a[href*="/episode/"]',bar());
const heart=()=>q(test('add-button')+','+test('control-button-heart')+',button[aria-label*="Liked Songs"],button[aria-label*="Любимые"],button[aria-label*="плейлист"]',bar());
function seconds(s){return (s||'0').split(':').reduce((n,v)=>n*60+(Number(v)||0),0)}
let previous='',timer,observer,debounce,choices=[],picked='',busy=false;
function state(){
 let b=bar(),meta=navigator.mediaSession?.metadata,t=titleEl(),p=q(test('control-button-playpause')),h=heart();
 let title=t?.textContent.trim()||meta?.title||'Play a song';
 let artist=q(test('context-item-info-subtitles'),b)?.textContent||[...(b?.querySelectorAll('a[href*="/artist/"]')||[])].map(a=>a.textContent).join(', ')||meta?.artist||'Spotify Web Player';
 let img=q('img',b)?.src||meta?.artwork?.[0]?.src||'';
 let pos=seconds(q(test('playback-position'))?.textContent),len=seconds(q(test('playback-duration'))?.textContent);
 return {title,artist,img,pos,len,playing:/pause|пауз|призупин|paus|duraklat/i.test(label(p))||navigator.mediaSession?.playbackState==='playing',
 saved:h?.getAttribute('aria-checked')==='true'||h?.getAttribute('aria-pressed')==='true'||/remove|удалить|изменить|edit playlist|добавлено|выбран/i.test(label(h))||!!q('[data-encore-id="icon"][data-testid*="check"]',h),key:t?.href||title+artist};
}
function sync(force=false){
 let s=state(),j=JSON.stringify(s);
 if(force||j!==previous){previous=j;send(s)}
}
function stop(){clearInterval(timer);clearTimeout(debounce);debounce=0;observer?.disconnect()}
function watch(){
 stop();sync(true);
 observer=new MutationObserver(()=>{if(!debounce)debounce=setTimeout(()=>{debounce=0;sync()},120)});
 const target=q(test('now-playing-bar'))||q('footer');
 if(target)observer.observe(target,{attributes:true,attributeFilter:['aria-label','aria-checked','aria-pressed','src'],subtree:true,childList:true,characterData:true});
 timer=setInterval(()=>{if(!target?.isConnected && (q(test('now-playing-bar'))||q('footer')))watch();else sync()},5000);
}
const items=()=>[...document.querySelectorAll('[role="menuitem"],[role="menuitemcheckbox"],#context-menu button,[data-testid="context-menu"] button')].filter(x=>x.getClientRects().length&&!x.disabled);
function mouse(el,type){
 let r=el.getBoundingClientRect();
 el.dispatchEvent(new MouseEvent(type,{view:window,bubbles:true,cancelable:true,clientX:r.x+5,clientY:r.y+5,button:type==='contextmenu'?2:0}));
}
async function menu(like){
 const t=titleEl()||bar();
 if(!t)throw Error('Play a track first');
 mouse(t,'contextmenu');await wait(250);
 if(!items().length&&bar()!==t){mouse(bar(),'contextmenu');await wait(260)}
 const find=re=>items().find(x=>re.test(x.innerText?.trim()||label(x)));
 if(like){
  const row=find(/^(save to your liked songs|remove from your liked songs|add to liked songs|добавить в [«"]?любимые треки|удалить из [«"]?любимых треков)/i);
  if(row){row.click();return}
  dismiss();let h=heart();
  if(h){
   const old=state().saved;
   h.click();await wait(360);
   const popup=q('[role="dialog"],[data-testid="add-to-playlist-menu"],#context-menu');
   if(popup||old)send({focus:true});
   return
  }
  throw Error('Like unavailable in this player');
 }
 let row=find(/^(add to (a )?playlist|добавить в плейлист|додати до списку|zur playlist hinzufügen|ajouter à (une |la )?playlist|añadir a (una )?playlist|dodaj do playlisty)/i);
 if(!row){send({focus:true});throw Error('Pick a playlist in Spotify')}
 const before=new Set(items());
 mouse(row,'mouseover');mouse(row,'mousemove');await wait(450);
 if(!items().some(x=>!before.has(x))){row.click();await wait(350)}
 choices=items().filter(x=>!before.has(x)&&!x.querySelector('button')&&x.innerText.trim()&&x.getAttribute('aria-haspopup')!=='true'&&!x.closest('[aria-disabled=true]')&&!/создать|новый плейлист|new playlist|create playlist/i.test(x.innerText));
 if(!choices.length){send({focus:true});throw Error('Pick a playlist in Spotify')}
 choices=choices.map(el=>({el,name:el.innerText.trim()}));picked=state().key;
 send({lists:choices.map(x=>x.name.slice(0,120)),images:choices.map(x=>{
   const img=x.el.querySelector('img');
   const url=img?.currentSrc||img?.src||'';
   return url.startsWith('https://')?url:'';
 })});
}
function dismiss(){
 (document.activeElement||document.body).dispatchEvent(new KeyboardEvent('keydown',{key:'Escape',code:'Escape',bubbles:true}));
}
api.runtime.onMessage.addListener(async ({cmd,index,key})=>{
 if(cmd==='start'){watch();return}
 if(cmd==='stop'){stop();if(choices.length){dismiss();dismiss();choices=[]}return}
 if(cmd==='cancel'){dismiss();dismiss();choices=[];return}
 if(busy)return;
 busy=true;
 try{
  if(['add','like','lists'].includes(cmd)&&key&&key!==state().key)throw Error('Track changed. Try again.');
  if(cmd==='add'){
   let ch=choices[index],e=ch?.el;
   if(!e?.isConnected||e.innerText.trim()!==ch.name||picked!==state().key)throw Error('Reopen the playlist picker');
   e.click();choices=[];
  }else if(cmd==='like'||cmd==='lists')await menu(cmd==='like');
  else{
   let btn=q(test('control-button-'+cmd));
   if(!btn||btn.disabled||btn.getAttribute('aria-disabled')==='true')throw Error('Unavailable in Spotify');
   btn.click();
  }
  setTimeout(()=>sync(true),300);
 }catch(e){send({error:e.message})}finally{busy=false}
});
send({hello:true});
