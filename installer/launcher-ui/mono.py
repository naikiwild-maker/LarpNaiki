from pathlib import Path
def redesign(s):
    def edit(x,y):
        nonlocal s
        assert s.count(x)==1,x
        s=s.replace(x,y)
    edit('class oc{boot;config;tab="Settings"', 'class oc{boot;config;tab="Home"')
    edit('function fl(e){switch(e){','function fl(e){switch(e){case"Home":return e;')
    edit('il={Play:{label:', 'il={Home:{label:"Home",icon:k.play,page:{render:monoHome,update:monoSync}},Play:{label:')
    edit('n.tab==="Play"&&!n.firstRunPending&&(n.tab="Settings")','n.tab==="Play"&&!n.firstRunPending&&(n.tab="Home")')
    edit('!i&&n.tab==="Settings"&&n.settingsTab==="graphics"','!i&&(n.tab==="Settings"||n.tab==="Home")&&n.settingsTab==="graphics"')
    edit('<span class="slab"></span>\n          ${cl.map','''<button type="button" class="nv" role="tab" id="tab-Home" data-tab="Home" aria-controls="pane" aria-selected="${lt()==='Home'}" title="${ne()==='ru'?'Главная':'Home'}"><svg class="navicon" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linejoin="round"><path d="M3 10 12 3l9 7v11h-7v-7h-4v7H3z"/></svg>${ne()==='ru'?'Главная':'Home'}</button>
          <span class="slab"></span>
          ${cl.map''')
    edit('class="nv" id="tab-${a}"','class="nv" title="${d(a)}" id="tab-${a}"')
    edit('<div class="rail-links">', '<div class="rail-links">${monoVersionMenu()}')
    edit('is();for(const a of se.querySelectorAll(".action-menu"))',
         'is();monoBindUpdates();for(const a of se.querySelectorAll(".action-menu"))')
    edit('ba=!1,await v("finish_close")}catch(t)', 'ba=!1,await v("finish_close");return true}catch(t)')
    edit('<span class="section-caption" data-tauri-drag-region></span>', '''<span class="section-caption" data-tauri-drag-region></span><button type="button" class="mono-profile" data-action="manage-profiles"><svg viewBox="0 0 24 24" width="17" height="17" stroke="currentColor" stroke-width="1.7" fill="none"><circle cx="12" cy="8" r="4"/><path d="M4 21q0-7 8-7t8 7"/></svg><bdi id="mono-user"></bdi>${k.chevron}</button>''')
    edit('function Re(){const e=', 'function Re(){monoSync();const e=')
    edit('function Pe(){const e=',Path("mono.js").read_text()+'\nfunction Pe(){const e=')
    edit('if(e.ctrlKey&&/^[1-5]$/','if(e.ctrlKey&&e.key==="0")J("Home",!0);else if(e.ctrlKey&&/^[1-5]$/')
    edit('case"saves-refresh":case"saves-backup":','case"mono-recover":await monoRecoverSaves();break;case"saves-refresh":case"saves-backup":')
    edit('      ${u?`<p class="save-warning">', '''      <div class="mono-recovery"><div><strong>${monoUpdateText("Старый профиль LarpNaiki","Previous LarpNaiki profile")}</strong><p>${monoUpdateText("Перед переносом можно проверить слоты. Текущие сохранения получат резервную копию.","Review the slots before importing. Current saves are backed up first.")}</p></div><button type="button" class="btn primary" id="mono-recover" data-action="mono-recover" ${xt()?"disabled":""}>${monoUpdateText("Восстановить сохранения","Recover saves")}</button></div>
      ${u?`<p class="save-warning">''')
    edit('const e=m("saves-backup"),t=n.saveOverview','const recovery=m("mono-recover");if(recovery)recovery.disabled=xt();const e=m("saves-backup"),t=n.saveOverview')
    return s
