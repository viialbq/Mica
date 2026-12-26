const vm=require('vm'),fs=require('fs'),assert=require('assert');
const events=[],clicked=[];
let callback,rows=[],player={};
function button(name,cb){return {innerText:name,getClientRects:()=>[{}],getAttribute:()=>null,querySelector:()=>null,closest:()=>null,getBoundingClientRect:()=>({x:0,y:0}),isConnected:true,click(){clicked.push(name)},dispatchEvent:e=>cb?.(e.type)}}
let add=button("Добавить в плейлист",e=>{if(e==='mouseover')rows.push(button("Вечер"),button("Jazz"))});
let title=button("Song",e=>{if(e==='contextmenu')rows=[add,button("Добавить в Любимые треки")]});
title.textContent="Тест";title.href="track1";
player.querySelector=s=>s.includes('context-item-link')?title:null;
player.querySelectorAll=()=>[];
let env={document:{querySelector:s=>s.includes('now-playing')?player:s.includes('control-button')?button(s):null,querySelectorAll:()=>rows},window:{},navigator:{},MouseEvent:class{constructor(type){this.type=type}},setTimeout,clearTimeout,setInterval:()=>0,clearInterval,MutationObserver:class{observe(){}},chrome:{runtime:{sendMessage:async m=>events.push(m),onMessage:{addListener:fn=>callback=fn}}}};
vm.runInNewContext(fs.readFileSync("src/player.js","utf8"),env);
(async()=>{
 for(let cmd of ['start','playpause','skip-back','skip-forward','like','lists'])await callback({cmd,key:'track1'});
 assert(events.some(m=>m.title==='Тест'));assert(events.some(m=>m.lists?.[1]==='Jazz'));
 await callback({cmd:'add',index:1,key:'track1'});
 assert.equal(clicked.at(-1),'Jazz');
 title.href='track2';
 await callback({cmd:'add',index:1,key:'track1'});
 assert(events.at(-1).error);console.log(clicked,events.at(-1))
})();
