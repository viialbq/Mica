const fs=require('fs'),vm=require('vm'),assert=require('assert');
for(const name of ['browser','chrome']){
  const callbacks={},sent=[],received=[];
  const listen=k=>({addListener:fn=>callbacks[k]=fn});
  const port={onMessage:listen('native'),onDisconnect:listen('disconnect'),postMessage:m=>received.push(m)};
  const api={action:{onClicked:listen('click'),setBadgeText:()=>{}},runtime:{connectNative:()=>port,onMessage:listen('page')},tabs:{onRemoved:listen('removed'),sendMessage:async(id,m)=>sent.push({id,m})}};
  vm.runInNewContext(fs.readFileSync('src/bridge.js','utf8'),{[name]:api});
  const tab={frameId:0,tab:{id:4},url:'https://open.spotify.com/'};
  callbacks.page({hello:true},tab);
  callbacks.native({cmd:'start'});
  assert.equal(sent[0].id,4);
  callbacks.page({title:'bad'},{...tab,url:'https://other.example/'});
  callbacks.page({title:'bad'},{...tab,tab:{id:5}});
  callbacks.page({title:'ok'},tab);
  assert.deepEqual(received,[{title:'ok'}]);
  callbacks.disconnect(port);
  assert.equal(sent.at(-1).m.cmd,'stop');
  console.log(name+' bridge OK');
}
