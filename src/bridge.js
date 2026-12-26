const api=globalThis.browser||globalThis.chrome;
let host,active,ready=false;
const send=m=>{if(host)host.postMessage(m)};
async function focusTab(){
  const t=await api.tabs.get(active);
  await api.windows.update(t.windowId,{focused:true});
  await api.tabs.update(active,{active:true});
}
function relay(cmd){
  if(active!=null)api.tabs.sendMessage(active,cmd).catch(()=>send({error:'Refresh the Spotify tab'}));
}
function connect(id){
  if(active!=null&&active!==id)relay({cmd:'stop'});
  active=id;
  api.action.setBadgeText({text:''});
  if(host){relay({cmd:'start'});return}
  ready=false;
  host=api.runtime.connectNative('local.mica.spotify');
  host.onMessage.addListener(m=>{
    ready=true;
    if(m.cmd==='open')focusTab().catch(()=>api.tabs.create({url:'https://open.spotify.com/'}));
    else relay(m);
  });
  host.onDisconnect.addListener(port=>{
    const err=api.runtime.lastError||port?.error;
    host=null;
    relay({cmd:'stop'});
    if(err&&!ready)api.action.setBadgeText({text:'ERR'});
  });
}
api.action.onClicked.addListener(async tab=>{
  let [t]=await api.tabs.query({url:'https://open.spotify.com/*'});
  if(tab.url?.startsWith('https://open.spotify.com/'))t=tab;
  if(!t)t=await api.tabs.create({url:'https://open.spotify.com/'});
  connect(t.id);
});
api.runtime.onMessage.addListener((m,s)=>{
  if(!s.url?.startsWith('https://open.spotify.com/')||!s.tab||s.frameId!==0)return;
  if(m.hello&&(!host||active==null)){connect(s.tab.id);return}
  if(!host||s.tab.id!==active)return;
  if(m.hello)relay({cmd:'start'});
  else if(m.focus)focusTab().catch(()=>{});
  else send(m);
});
api.tabs.onRemoved.addListener(id=>{
  if(id===active){active=null;send({error:'Open Spotify and click Mica'});}
});
