const cp=require('child_process'),assert=require('assert');
const h=cp.spawn('dist/Mica.exe',process.argv[2]==='firefox'?['mozilla.json','mica-spotify@mica.local']:['chrome-extension://ffilnodohkckglkjjaohbiaaabmdhich/','--parent-window=0'],{windowsHide:true});
let data=Buffer.alloc(0),ok=false;
const timer=setTimeout(()=>{h.kill();process.exitCode=1},9000);
h.stdout.on('data',d=>{
 data=Buffer.concat([data,d]);if(data.length<4||data.length<4+data.readUInt32LE())return;
 let msg=JSON.parse(data.subarray(4).toString());assert.equal(msg.cmd,'start');
 ok=true;
 for(let i=0;i<7;i++){
 let frame=Buffer.from(JSON.stringify({title:'Трек '+i,artist:'Музыка 🎧',img:'',playing:true,pos:i,len:180,saved:false,key:'xyz'}));
 let head=Buffer.alloc(4);head.writeUInt32LE(frame.length);h.stdin.write(head);h.stdin.write(frame);
 }
 setTimeout(()=>h.stdin.end(),1200);
});
h.on('exit',code=>{clearTimeout(timer);console.log({code,ok});assert(ok&&code===0)});
