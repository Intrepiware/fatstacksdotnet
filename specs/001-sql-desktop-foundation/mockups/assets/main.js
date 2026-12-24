'use strict';

const holdingHelp = 'This entry opens Holdings in the desktop app. The holdings dialog is outside this review.';
const registerStart = '2026-08-26';

function renderMain(){
  installReviewChrome('main');
  let state=params.get('state') || 'default';
  const emptyBook=state==='empty';
  const accounts=emptyBook?[]:MOCK.accounts;
  const entries=emptyBook?[]:MOCK.entries;
  const groups=[['Banks','account_balance'],['Credit Cards','credit_card'],['Investments','pie_chart'],['Loans Payable','description'],['Other','folder']];
  const group=params.get('group') || 'Banks';
  const current=accounts.find(a=>a.path===params.get('account')) || accounts.find(a=>a.group===group);
  const activeGroup=current?.group || group;
  let selectedEntry=+(params.get('entry') || 8);
  let selectedLine=params.has('line')?+params.get('line'):null;
  let selectedOutcome=state==='status-conflict'?'conflict':state==='status-error'?'error':'success';
  let visibleRows=[], selectedRow;
  $('app-title').innerHTML=frameTitle('Personal demo — Fat Stacks.NET');
  $('outcome').value=selectedOutcome;
  $('outcome').onchange=e=>selectedOutcome=e.target.value;

  function showStatusError(message){
    $('reconciliation-error').textContent=message;
    $('reconciliation-error').hidden=!message;
  }
  function rowsForAccount(){
    let balance=0;
    return entries.flatMap(entry=>{
      if(entry.date>MOCK.date)return [];
      const counters=[...new Set(entry.lines.filter(l=>l.account!==current?.path).map(l=>l.account))].sort();
      return entry.lines.flatMap((line,lineIndex)=>{
        if(line.account!==current?.path)return [];
        const delta=line.debit-line.credit;
        balance+=delta;
        return [{entry, key:entry.id+':'+lineIndex, line, lineIndex, delta, balance, counters}];
      });
    });
  }
  function focusRow(row, control=false){
    const element=document.querySelector(`tr[data-row="${row.key}"]`);
    (control?element?.querySelector('button'):element)?.focus({preventScroll:true});
    element?.scrollIntoView({block:'nearest'});
  }
  function select(row){
    selectedEntry=row.entry.id;
    selectedLine=row.lineIndex;
    selectedRow=row;
  }
  function drawSelection(){
    $('register-body').querySelectorAll('tr').forEach((tr,index)=>{
      const selected=visibleRows[index]===selectedRow;
      tr.classList.toggle('selected',selected);
      tr.setAttribute('aria-selected',String(selected));
      tr.tabIndex=selected||(!selectedRow&&index===0)?0:-1;
      tr.querySelector('button').tabIndex=selected?0:-1;
    });
    const entry=selectedRow?.entry;
    $('details').hidden=!entry;
    if(entry){
      $('detail-summary').innerHTML=summary(entry)+' <span class="muted">USD</span>';
      $('detail-summary').title=summaryText(entry);
      $('entry-id').textContent='Journal entry '+entry.id;
      $('detail-body').innerHTML=entry.lines.map(line=>
        `<tr><td><a href="main.html?account=${encodeURIComponent(line.account)}&amp;entry=${entry.id}" title="Open this account">${escapeHtml(line.account)}</a></td><td class="center"><span role="img" class="state-symbol" data-status="${line.status}" aria-label="${statusName(line.status)}" title="${statusName(line.status)}">${symbol(line.status)}</span></td><td class="num">${line.debit?money(line.debit):''}</td><td class="num">${line.credit?money(line.credit):''}</td><td>${escapeHtml(line.security)}</td><td class="num">${escapeHtml(line.quantity)}</td></tr>`
      ).join('');
    }
    const context=new URLSearchParams({account:current?.path||''});
    if(entry)context.set('entry',entry.id);
    if(selectedRow)context.set('line',selectedRow.lineIndex);
    if(emptyBook)context.set('returnState','empty');
    $('new-entry').href='journal.html?'+context;
    context.set('preset','edit');
    $('edit-entry').href='journal.html?'+context;
    $('edit-entry').setAttribute('aria-disabled',String(!entry||entry.kind==='holding'));
    $('edit-entry').title=entry?.kind==='holding'?holdingHelp:'Edit selected entry (E)';
  }
  function changeLineStatus(row,next,focusControl){
    if(state==='status-pending')return;
    select(row);
    const label=`Line ${row.lineIndex+1} (${row.line.account})`;
    if(next!==row.line.status){
      if(selectedOutcome==='conflict')showStatusError(`${label} was not changed: this entry changed. Reload before retrying.`);
      else if(selectedOutcome==='error')showStatusError(`Status update was not confirmed for ${label}. Retained ${statusName(row.line.status)}.`);
      else{
        row.line.status=next;
        showStatusError('');
      }
    }
    draw();
    focusRow(row,focusControl);
  }
  function drawRail(){
    $('account-tabs').innerHTML=groups.map(([name,icon])=>`<a href="main.html?group=${encodeURIComponent(name)}${emptyBook?'&amp;state=empty':''}" title="${name}" aria-label="${name}"${activeGroup===name?' class="active" aria-current="true"':''}><span class="material-symbols-outlined" aria-hidden="true">${icon}</span></a>`).join('');
    $('group-title').textContent=activeGroup.toUpperCase();
    const accountLink=a=>{
      const total=entries.flatMap(e=>e.lines).filter(l=>l.account===a.path||l.account.startsWith(a.path+':')).reduce((sum,l)=>sum+l.debit-l.credit,0);
      return `<a class="account-link${current===a?' active':''}" href="main.html?account=${encodeURIComponent(a.path)}" title="${escapeHtml(a.path)}"${current===a?' aria-current="true"':''}>${escapeHtml(a.path.split(':').at(-1))}<small${total<0?' class="negative"':''}>${money(total)} USD</small></a>`;
    };
    const members=accounts.filter(a=>a.group===activeGroup);
    if(activeGroup==='Other'){
      $('accounts').innerHTML=['Equity','Income','Expenses'].map(type=>{
        const section=members.filter(a=>a.type===type).sort((a,b)=>a.path.localeCompare(b.path));
        return section.length?`<div class="rail-group">${type}</div>${section.map(accountLink).join('')}`:'';
      }).join('');
    }else $('accounts').innerHTML=members.map(accountLink).join('');
    if(!members.length)$('accounts').innerHTML='<p class="no-accounts muted">No accounts in this group.</p>';
    $('account-count').textContent=accounts.length+' accounts · USD';
  }
  function draw(){
    const reading=state==='loading';
    const failed=state==='error';
    const pending=state==='status-pending';
    const all=rowsForAccount();
    const query=$('search').value.toLowerCase();
    visibleRows=reading||failed?[]:all.filter(row=>row.entry.date>=registerStart&&
      (row.entry.description.toLowerCase().includes(query)||row.counters.some(name=>name.toLowerCase().includes(query))));
    selectedRow=visibleRows.find(row=>row.entry.id===selectedEntry&&row.lineIndex===selectedLine)
      ||visibleRows.find(row=>row.entry.id===selectedEntry);
    if(selectedRow)select(selectedRow);
    const balance=all.at(-1)?.balance || 0;
    $('account-title').textContent=current?.path.split(':').at(-1)||'Transaction register';
    $('account-path').textContent=current?.path||'Select an account to view its transactions';
    $('current-balance').textContent=current&&!reading&&!failed?`USD ${money(balance)}`:'—';
    $('current-balance').classList.toggle('negative',balance<0&&!reading&&!failed);
    const count=visibleRows.length+' transactions';
    $('transaction-count').textContent=count;
    $('register-body').innerHTML=visibleRows.map(row=>{
      const {entry,line,lineIndex,delta}=row;
      const counter=row.counters.join(', ');
      return `<tr data-row="${row.key}"><td>${entry.date}</td><td><div class="summary-text" title="${escapeHtml(summaryText(entry))}">${summary(entry)}</div></td><td title="${escapeHtml(counter)}">${escapeHtml(counter)}</td><td class="center"><button type="button" class="c-toggle" data-status="${line.status}" ${pending?'disabled':''} aria-label="Reconciliation status for entry ${entry.id}, line ${lineIndex+1}: ${statusName(line.status)}" title="${statusName(line.status)}">${symbol(line.status)}</button></td><td class="num">${delta<0?money(-delta):''}</td><td class="num">${delta>0?money(delta):''}</td><td class="num${row.balance<0?' negative':''}">${money(row.balance)}</td></tr>`;
    }).join('');
    const readError='Register could not be loaded. Check the connection and search length, then refresh.';
    const [title,description]=reading?['Loading transactions…',"Reading the selected account’s register."]
      :failed?['Unable to load transactions',readError]
      :current?['No transactions to show','No matching transactions from Aug 26, 2026 through Nov 23, 2026.']
      :['Select an account','Choose an account in the left rail, or set up your accounts.'];
    $('empty-state').hidden=visibleRows.length>0;
    $('empty-state').innerHTML=`<h2>${title}</h2><p class="muted">${description}</p>`;
    drawSelection();
    $('register-status').textContent=failed?readError:reading?'Loading register…':current?count+' shown':'Create an account to start.';
    $('reconciliation-pending').hidden=!pending;

    $('register-body').querySelectorAll('tr').forEach((tr,index)=>{
      const row=visibleRows[index];
      tr.onclick=()=>{select(row);drawSelection();focusRow(row);};
      tr.ondblclick=editSelected;
      const toggle=tr.querySelector('button');
      toggle.onclick=event=>{event.stopPropagation();changeLineStatus(row,nextStatus(row.line.status),true);};
    });
  }
  function editSelected(event){
    if(event?.type==='dblclick'&&event.target.closest('.c-toggle'))return;
    if($('edit-entry').getAttribute('aria-disabled')==='false')location.href=$('edit-entry').href;
  }
  function reload(){
    if(!emptyBook)state='default';
    selectedOutcome='success';
    $('outcome').value=selectedOutcome;
    showStatusError('');
    draw();
  }
  $('edit-entry').onclick=event=>{event.preventDefault();editSelected(event);};
  $('search').oninput=draw;
  $('reload').onclick=reload;
  $('menu-reload').onclick=()=>{
    $('menu-reload').closest('details').open=false;
    reload();
  };
  $('dismiss-notice').onclick=()=>{$('save-notice').hidden=true;};
  $('session-warning').hidden=params.get('warning')!=='certificate';
  $('dismiss-session-warning').onclick=()=>{$('session-warning').hidden=true;};
  if(state==='reset'||state==='reset-reconciling'){
    const reconciling=state==='reset-reconciling';
    const entry=entries.find(item=>item.id===selectedEntry);
    const reset=params.has('resetLine')?params.getAll('resetLine').map(Number):reconciling?[1]:[0,2];
    const labels=entry?.lines.flatMap((line,i)=>{
      if(!reset.includes(i)||!line.status)return [];
      line.status=0;
      return [`Line ${i+1} (${line.account})`];
    }) || [];
    if(labels.length){
      if(!params.has('resetLine')){
        if(reconciling&&entry.id===19){entry.lines[1].debit=5500;entry.lines[2].credit=15500;}
        else if(entry.id===8){entry.lines[0].debit=2100;entry.lines[2].credit=2600;}
      }
      $('save-notice-text').textContent=resetMessage(labels);
      $('save-notice').hidden=false;
    }
  }
  if(state==='status-conflict')showStatusError('Line 1 (Assets:Checking) was not changed: this entry changed. Reload before retrying.');
  if(state==='status-error')showStatusError('Status update was not confirmed for Line 1 (Assets:Checking). Retained Cleared.');
  $('register-table').onkeydown=event=>{
    if(event.ctrlKey||event.altKey||event.metaKey||event.shiftKey)return;
    const row=visibleRows.find(item=>item.key===event.target.closest('tr')?.dataset.row);
    if(!row)return;
    const key=event.key.toLowerCase();
    if(key==='arrowup'||key==='arrowdown'){
      event.preventDefault();
      const index=visibleRows.indexOf(row)+(key==='arrowup'?-1:1);
      const next=visibleRows[index] || row;
      select(next);
      drawSelection();
      focusRow(next,state!=='status-pending');
    }else if(['r','c','u'].includes(key)||(key===' '&&event.target.matches('button'))){
      event.preventDefault();
      changeLineStatus(row,nextStatus(row.line.status,key),event.target.matches('button'));
    }else if(key==='enter'&&!event.target.matches('button')){
      select(row);
      drawSelection();
      focusRow(row);
    }
  };
  document.onkeydown=event=>{
    const key=event.key.toLowerCase();
    if(key==='f5'){event.preventDefault();reload();return;}
    if(event.ctrlKey&&key==='f'){event.preventDefault();$('search').focus();return;}
    if(event.target.matches('input,select,textarea')||event.ctrlKey||event.altKey||event.metaKey||event.shiftKey)return;
    if(key==='n')location.href=$('new-entry').href;
    if(key==='e')editSelected(event);
  };
  drawRail();
  draw();
  if(selectedRow)document.querySelector(`tr[data-row="${selectedRow.key}"]`)?.scrollIntoView({block:'nearest'});
}

renderMain();
