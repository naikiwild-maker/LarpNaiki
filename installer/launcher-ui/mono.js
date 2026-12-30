const monoUpdater = {base:"http://127.0.0.1:49371", version:"0.1.3-pre.2", checked:false,
 auto:true, connected:false, busy:false, downloading:false, latest:"", result:"", started:null};
const monoUpdateText = (ru,en) => ne()==="ru" ? ru : en;
function monoVersionMenu(){
 const t=monoUpdateText;
 return `<button type="button" id="mono-version-trigger" popovertarget="mono-update-menu" aria-expanded="false">
  <bdi id="mono-version-value">v${monoUpdater.version}</bdi><span>${t("Обновления","Updates")}</span>
 </button>
 <div id="mono-update-menu" popover role="group" aria-labelledby="mono-update-heading">
  <h2 id="mono-update-heading">${t("Версия и обновления","Version and updates")}</h2>
  <p id="mono-installed-version"></p>
  <p id="mono-update-status" role="status" aria-live="polite"></p>
  <label><input id="mono-auto-update" type="checkbox"> ${t("Проверять при запуске","Check on startup")}</label>
  <button type="button" class="btn sm" id="mono-check-update">${t("Проверить обновления","Check for updates")}</button>
  <button type="button" class="btn sm primary" id="mono-install-update" hidden></button>
 </div>`;
}
async function monoUpdateRequest(route,method="GET"){
 const response=await fetch(monoUpdater.base+route,{method,headers:{"X-LarpNaiki-Menu":"1"},
  cache:"no-store",credentials:"omit",signal:AbortSignal.timeout(route==="/install"?600000:12000)});
 const info=await response.json();
 if(!response.ok)throw Error(info.error||"HTTP "+response.status);
 return info;
}
function monoRenderUpdate(){
 const version=m("mono-version-value");
 if(!version)return;
 const t=monoUpdateText, u=monoUpdater;
 version.textContent="v"+u.version;
 m("mono-installed-version").textContent=t("Установлена версия ","Installed version ")+u.version;
 m("mono-update-status").textContent=u.downloading?t("Скачиваю и проверяю обновление…","Downloading and verifying the update…"):
  u.busy?t("Проверяю GitHub…","Checking GitHub…"):
  u.result|| (u.latest?t("Доступна версия ","Available version ")+u.latest:
  u.checked?t("Нет более новой стабильной версии.","No newer stable release."):
  t("Стабильный канал GitHub","GitHub stable channel"));
 const auto=m("mono-auto-update");
 auto.checked=u.auto;
 auto.disabled=!u.connected||u.busy;
 m("mono-check-update").disabled=u.busy;
 const install=m("mono-install-update");
 install.hidden=!u.latest;
 install.disabled=u.busy;
 install.textContent=t("Установить ","Install ")+u.latest;
}
async function monoCheckUpdates(){
 const u=monoUpdater;
 if(u.busy)return;
 u.busy=true;u.result="";u.latest="";
 monoRenderUpdate();
 try{
  const info=await monoUpdateRequest("/check","POST");
  u.connected=true;u.auto=info.auto;u.version=info.version;u.latest=info.latest||"";u.checked=true;
 }catch(error){
  u.result=u.connected?monoUpdateText("Ошибка проверки. ","Update check failed. ")+error.message:
   monoUpdateText("Открой лаунчер через ярлык LarpNaiki.","Open the launcher using the LarpNaiki shortcut.");
 }finally{u.busy=false;monoRenderUpdate();}
}
function monoBindUpdates(){
 const u=monoUpdater, menu=m("mono-update-menu"), trigger=m("mono-version-trigger");
 if(!menu||!trigger)return;
 monoRenderUpdate();
 menu.addEventListener("toggle",()=>{
  const open=menu.matches(":popover-open");
  trigger.setAttribute("aria-expanded",String(open));
  if(open){
   const anchor=trigger.getBoundingClientRect();
   menu.style.left=Math.max(12,Math.min(innerWidth-menu.offsetWidth-12,anchor.right+12))+"px";
   menu.style.top=Math.max(12,Math.min(innerHeight-menu.offsetHeight-12,anchor.bottom-menu.offsetHeight))+"px";
  }
 });
 m("mono-check-update").onclick=monoCheckUpdates;
 m("mono-auto-update").onchange=async event=>{
  try{const info=await monoUpdateRequest(event.target.checked?"/auto/on":"/auto/off","POST");u.auto=info.auto;}
  catch(error){u.result=error.message;}
  monoRenderUpdate();
 };
 m("mono-install-update").onclick=async()=>{
  if(u.busy)return;
  if(xn()||n.benchmarkActive){
   u.result=monoUpdateText("Дождись завершения игры или текущей операции.","Wait for the game or current operation to finish.");
   monoRenderUpdate();return;
  }
  u.busy=u.downloading=true;
  monoRenderUpdate();
  try{
   await monoUpdateRequest("/install","POST");
   if(xn()||n.benchmarkActive){
    await monoUpdateRequest("/cancel","POST");
    throw Error(monoUpdateText("Повтори установку после завершения операции.","Try installing again after the operation finishes."));
   }
   menu.hidePopover();
   if(!await hl()){
    await monoUpdateRequest("/cancel","POST");
    menu.showPopover();
    throw Error(monoUpdateText("Лаунчер не закрылся. Повтори установку.","The launcher stayed open. Try installing again."));
   }
  }catch(error){u.result=error.message;}
  finally{u.busy=u.downloading=false;monoRenderUpdate();}
 };
 if(!u.started)u.started=monoUpdateRequest("/status").then(info=>{
  u.connected=true;u.version=info.version;u.auto=info.auto;
  monoRenderUpdate();
  if(u.auto)void monoCheckUpdates();
 }).catch(()=>{});
}

function monoSync(){
 const profile=m('mono-user');if(profile&&n.config){const cap=Jt(n.config.activeProfile);if(profile.textContent!==cap)profile.textContent=cap}
 const gpu=m('mono-gpu');if(gpu&&n.hardware?.gpu)gpu.textContent=Ua(n.hardware.gpu)||n.hardware.gpu
}
function monoHome(){
 const ru=ne()==='ru';
 return `<section class="mono-home">
 <div class="mono-hero">
 ${monoCoast()}
 <div class="mono-type">
 <div class="mono-version"><i></i>${ru?'ВЕРСИЯ':'VERSION'} 0.1.3-pre.2</div>
 <h1 dir="ltr">LarpNaiki</h1>
 <div class="mono-machine"><svg viewBox="0 0 24 24" width="19" height="19" stroke="currentColor" stroke-width="1.6" fill="none"><rect x="2" y="5" width="20" height="13" rx="2"/><circle cx="8" cy="11.5" r="3"/><path d="M14 9h5m-5 4h5M7 18v2h9"/></svg><span id="mono-gpu">${g(Ua(n.hardware?.gpu)||o("Graphics"))}</span></div>
 </div>
 </div>
 <div class="mono-quick">${[['graphics',ru?'Графика':'Graphics',ru?'Качество и FPS':'Quality and FPS','M3 4h18v13H3zM8 21h8m-4-4v4'],['controls',ru?'Управление':'Controls',ru?'Клавиши и геймпад':'Keyboard and controller','M8 6h8q4 0 5 6l1 5q0 5-6-1H8q-6 6-6 1l1-5q1-6 5-6M6 11h4m-2-2v4m7-1h.2M18 10h.2'],['Benchmark',ru?'Бенчмарк':'Benchmark',ru?'Тест производительности':'Test performance','M3 3v17h18M7 15l4-6 4 3 6-8']].map(([id,title,sub,path])=>`<button type="button" ${id==='Benchmark'?'data-tab="Benchmark"':'data-settings-tab="'+id+'"'}><svg width="26" height="26" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round"><path d="${path}"/></svg><span><b>${title}</b><small>${sub}</small></span><svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8"><path d="M5 19 19 5M6 5h13v13"/></svg></button>`).join('')}</div>
 </section>`
}
var coastCache;
function monoCoast(){
 if(coastCache)return coastCache;
 let seed=903;const rand=()=>((seed=seed*16807%2147483647)/2147483647);
 let city='',water='',trees='';
 for(let layer=0;layer<3;layer++){
  for(let x=0;x<1150;){
   const w=Math.round(12+rand()*43),y=Math.round(368-rand()*(layer===0?144:layer===1?204:66)-16);
   const col=['#626262','#272727','#101010'][layer];
   city+=`<path fill="${col}" d="M${x} 374V${y}h${w}V374Z"/><path d="M${x+4} ${y}v-5h${w/2}v5" fill="${col}"/>`;
   if(rand()>.6)city+=`<path d="M${x+w/2} ${y}v-22" stroke="${col}"/>`;
   if(layer)for(let k=y+6;k<363;k+=7){
    const len=2+Math.floor(rand()*(w-5));
    if(rand()>.33)city+=`<path d="M${x+3} ${k}h${len}" stroke="#fff" stroke-dasharray="3 2" opacity="${rand()*.7}"/>`;
   }
   x+=w+Math.floor(rand()*7)
  }
 }
 for(let i=0;i<580;i++){
   let x=Math.floor(rand()*1100),y=375+Math.floor(rand()*119);
   water+=`<path d="M${x} ${y}h${1+Math.floor(rand()*47)}" stroke="#fff" opacity="${rand()*(x>600&&x<805?.74:.26)}"/>`
 }
 function palm(x,y,scale,rotate){
  let s=`<g transform="translate(${x} ${y}) rotate(${rotate}) scale(${scale})" fill="#060606"><path d="M-5 0Q-48 141 21 431H48Q-39 132 6 0Z"/>`
  for(let j=0;j<13;j++){
   let angle=j*24-145+rand()*12,l=116+rand()*82,bend=30+rand()*65;
   s+=`<g transform="rotate(${angle})"><path d="M0 0 Q${l*.6} -63 ${l} ${bend}Q${l*.6} -50 0 6Z"/>`;
   for(let f=0;f<27;f++){
    let t=f/28,u=1-t,xx=l*(1.2*u*t+t*t),yy=-120*u*t+bend*t*t,h=(12+rand()*32)*Math.sin(Math.PI*t)+6;
    s+=`<path d="M${xx} ${yy}q16 4 ${h*.58} ${h}q-11 -17 -${h*.58+5} -${h-5}Z"/>`
   }s+='</g>'
  }return s+'</g>'
 }
 trees=palm(992,73,1.14,8)+palm(880,191,.73,-9)+palm(464,290,.48,10);
 return coastCache=`<svg class="mono-scene" aria-hidden="true" viewBox="0 0 1100 490" preserveAspectRatio="xMidYMid slice"><defs><linearGradient id="sky" x2="0" y2="1"><stop stop-color="#161616"/><stop offset=".7" stop-color="#aaa"/><stop offset="1" stop-color="#111"/></linearGradient><linearGradient id="shade"><stop stop-color="#080808"/><stop offset=".28" stop-color="#080808" stop-opacity=".91"/><stop offset=".64" stop-color="#080808" stop-opacity="0"/></linearGradient><pattern id="screenprint" width="3" height="3" patternUnits="userSpaceOnUse"><circle cx="1" cy="1" r=".65" fill="#000" opacity=".34"/></pattern></defs><rect width="1100" height="490" fill="url(#sky)"/><circle cx="711" cy="194" r="130" fill="#fafafa"/>${city}<rect y="369" width="1100" height="130" fill="#161616"/>${water}${trees}<rect width="1100" height="490" fill="url(#screenprint)"/><rect width="1100" height="490" fill="url(#shade)"/></svg>`
}

async function monoRecoverSaves(){
 const t=monoUpdateText, dest=n.config.paths.dataDir;
 if(!dest||xt()||n.tab!=="Saves")return;
 const stillHere=()=>n.tab==="Saves"&&n.config.paths.dataDir===dest&&!Z()&&!n.updateInstalling&&!n.runtimeBusy;
 try{
  await Ls("saves-preview",async()=>{
   let source;
   try{source=(await monoUpdateRequest("/legacy-saves")).legacyData}
   catch(err){throw Error(t("Открой лаунчер через ярлык LarpNaiki. Если поиск недоступен, используй «Выбрать папку».","Start LarpNaiki from its shortcut or use Pick folder."))}
   if(!stillHere())return;
   if(!source){C(t("В старом профиле LarpNaiki нет сохранений GTA. Проверь резервные копии ниже.","No GTA saves in the old LarpNaiki profile. Check the backups below."),true);return}
   const norm=x=>x.replaceAll("/","\\").replace(/\\+$/,"").toLowerCase();
   if(norm(source)===norm(dest)){C(t("Этот профиль уже используется.","This profile is already active."));return}
   const preview=await gp(dest,source);
   if(!stillHere())return;
   if(!preview.slots){C(t("Нет доступных слотов для переноса.","No slots available to import."),true);return}
   if(!await kp(preview)||!stillHere())return;
   n.setupBusy="saves-import";Ft();
   const result=await mp(preview,"LarpNaiki");
   if(n.config.paths.dataDir===dest){
    To(dest,result.backupId);
    C(result.message||t("Сохранения восстановлены.","Saves restored."));
   }
  })
 }catch(err){if(n.config.paths.dataDir===dest)C(String(err),true)}
}
