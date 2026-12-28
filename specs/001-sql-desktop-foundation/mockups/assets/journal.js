'use strict';

function renderJournal(){
  installReviewChrome('journal');
  $('app-title').innerHTML=frameTitle('Journal entry');
  const preset=params.get('preset') || 'new';
  const fixture=MOCK.entries.find(entry=>entry.id===+(params.get('entry')||8)) || MOCK.entries[7];
  const openingExisting=['edit','warning','conflict','error'].includes(preset);
  const account=params.get('account') ?? 'Assets:Checking';
  const busy=preset==='busy';
  const emptyBook=params.get('returnState')==='empty';
  const accounts=emptyBook?[]:MOCK.accounts;
  const accountPaths=new Set(accounts.map(item=>item.path));
  const blank=()=>({account:'',debit:'',credit:'',status:0,original:null});
  const plainMoney=cents=>money(cents).replaceAll(',','');
  const amountError='Enter a decimal amount with at most two decimal places; trailing zeros are allowed.';
  const dateHelp='YYYY-MM-DD. Press − for the previous day, + for the next day, or T for book-local today.';
  const dates=[{input:$('date'),label:'Accounting date'},{input:$('bank-date'),label:'Bank posting date'}];
  let draft, validationRequested=false, savedNotice='';
  let selectedOutcome=preset==='conflict'?'conflict':preset==='error'?'error':'success';

  if(openingExisting){
    draft=fixture.lines.map(line=>({
      account:line.account,debit:line.debit?plainMoney(line.debit):'',credit:line.credit?plainMoney(line.credit):'',status:line.status,original:line
    }));
    $('payee').value=fixture.payee;
    $('description').value=fixture.description;
    $('bank-date').value=fixture.bankDate;
  }else if(preset==='new'){
    draft=[{...blank(),account:accountPaths.has(account)?account:''},blank()];
  }else{
    draft=[{...blank(),account:'Expenses:Groceries',debit:'20.00'},
      {...blank(),account:'Expenses:Dining',debit:'5.00'},{...blank(),account:'Assets:Checking',credit:'25.00'}];
    $('payee').value='Corner Shop';
    $('description').value='Household split';
  }
  $('date').value=openingExisting?fixture.date:MOCK.date;
  if(preset==='warning'){draft[0].debit='21.00';draft.at(-1).credit='26.00';}
  if(preset==='unbalanced')draft[2].credit='24.00';
  if(preset==='invalid')draft[0].debit='abc';
  if(preset==='long'){
    draft=Array.from({length:29},()=>({...blank(),account:MOCK.accounts[8].path,debit:'1.00'}));
    draft.push({...blank(),account:'Assets:Checking',credit:'29.00'});
  }
  $('outcome').value=selectedOutcome;
  $('outcome').onchange=event=>selectedOutcome=event.target.value;
  $('account-options').innerHTML=[...accountPaths].sort().map(path=>`<option value="${escapeHtml(path)}"></option>`).join('');

  function writeStatus(message,isError=false){
    $('journal-status').textContent=message;
    $('journal-status').classList.toggle('error',isError);
  }
  function saveError(outcome){
    writeStatus(outcome==='conflict'?'This entry changed. Reload before retrying. Your draft is retained.'
      :'Save was not confirmed. Keep this draft and reload before retrying.',true);
  }
  function parse(text){
    if(!text.trim())return 0;
    const clean=text.trim();
    if(!/^(?:(?:\d+|\d{1,3}(?:,\d{3})+)(?:\.\d*)?|\.\d+)$/.test(clean))return null;
    const [whole,fraction='']=clean.replaceAll(',','').split('.');
    if(/[1-9]/.test(fraction.slice(2)))return null;
    const cents=Number(whole)*100+Number((fraction+'00').slice(0,2));
    return Number.isSafeInteger(cents)?cents:null;
  }
  function totals(){
    let debit=0,credit=0;
    for(const line of draft){
      const d=parse(line.debit),c=parse(line.credit);
      if(d===null||c===null)return null;
      debit+=d;
      credit+=c;
    }
    return {debit,credit,unbalanced:debit!==credit};
  }
  function willReset(line){
    const original=line.original;
    if(!original?.status)return false;
    if(line.account!==original.account)return true;
    const debit=parse(line.debit),credit=parse(line.credit);
    return debit!==null&&credit!==null&&(debit!==original.debit||credit!==original.credit);
  }
  const resetLines=()=>draft.flatMap((line,i)=>willReset(line)?[i]:[]);
  function parseDate(text){
    if(!/^\d{4}-\d{2}-\d{2}$/.test(text)||text.startsWith('0000'))return null;
    const date=new Date(text+'T12:00:00Z');
    return Number.isFinite(date.getTime())&&date.toISOString().slice(0,10)===text?date:null;
  }
  function dateError(input){
    const text=input.value.trim();
    if(text&&!parseDate(text))return input.dataset.stepError||'Enter a valid date in YYYY-MM-DD format.';
    return !text&&input===$('date')&&validationRequested?'Choose an accounting date.':'';
  }
  function setInvalid(input,message,help=''){
    input.classList.toggle('invalid',Boolean(message));
    input.title=message||help;
    if(message)input.setAttribute('aria-invalid','true');
    else input.removeAttribute('aria-invalid');
  }
  function update(){
    const total=totals();
    let announcement='Enter valid amounts to check the balance.';
    let status='<span class="muted">Enter valid amounts to check the balance.</span>', debit='', credit='';
    if(total){
      const difference=money(Math.abs(total.debit-total.credit));
      const shortSide=(total.debit>total.credit?'Credits':'Debits')+' short by '+difference;
      announcement=`Debit: USD ${money(total.debit)}. Credit: USD ${money(total.credit)}. ${total.unbalanced?'Out of balance: USD '+difference:'Balanced.'}`;
      status=total.unbalanced?`<span class="error">${shortSide}</span>`:'<span class="muted">Balanced</span>';
      debit=`<span${total.debit>total.credit?' class="error"':''}>${money(total.debit)}</span>`;
      credit=`<span${total.credit>total.debit?' class="error"':''}>${money(total.credit)}</span>`;
    }
    $('balance-summary').innerHTML=`<span class="vh">${announcement}</span><div class="footing-cells" aria-hidden="true"><span></span><span class="status-foot"><span class="foot-label">Totals:</span>${status}</span><span class="amount-foot">${debit}</span><span class="amount-foot">${credit}</span><span></span></div>`;
    $('save').disabled=busy||Boolean(total?.unbalanced);
    $('continue').disabled=$('save').disabled;

    const errors=[];
    for(const {input,label} of dates){
      const message=dateError(input);
      setInvalid(input,message,dateHelp);
      if(message)errors.push(label+': '+message);
    }
    const resets=[];
    document.querySelectorAll('.posting-row').forEach((row,i)=>{
      const line=draft[i], reset=willReset(line);
      const debitValue=parse(line.debit),creditValue=parse(line.credit);
      const fields={
        account:validationRequested&&!accountPaths.has(line.account)?'Choose an available account.':'',
        debit:debitValue===null?amountError:'',
        credit:creditValue===null?amountError:''
      };
      const missingAmount=validationRequested&&debitValue===0&&creditValue===0;
      const rowError='Enter one positive Debit or Credit.';
      for(const [field,error] of Object.entries(fields)){
        const input=row.querySelector(`[data-field="${field}"]`);
        const label=field[0].toUpperCase()+field.slice(1);
        setInvalid(input,error||(field!=='account'&&missingAmount?rowError:''),field==='account'?line.account:'');
        if(error)errors.push(`Line ${i+1} · ${label}: ${error}`);
      }
      if(missingAmount)errors.push(`Line ${i+1} · Amount: ${rowError}`);
      row.querySelector('.line-no').classList.toggle('warn',reset);
      row.querySelector('.line-no').classList.toggle('err',missingAmount||Object.values(fields).some(Boolean));
      if(reset)resets.push(`Line ${i+1} (${line.account||line.original.account})`);

      const status=reset?0:line.status;
      const button=row.querySelector('[data-field="status"]');
      button.dataset.status=status;
      button.textContent=symbol(status);
      button.title=statusName(status);
      button.setAttribute('aria-label',`Reconciliation status, line ${i+1}: ${statusName(status)}`);
    });
    if(validationRequested&&total?.unbalanced)errors.push('Balance: Total Debit must equal total Credit.');
    $('reset-warning').hidden=!resets.length;
    $('reset-warning').textContent=resets.length?'Saving will reset to Uncleared: '+resets.join('; ')+'.':'';
    $('errors').innerHTML=errors.map(error=>`<div>${escapeHtml(error)}</div>`).join('');
    if(!errors.length&&$('journal-status').textContent==='Correct the fields below.')writeStatus('');
    return {errors,resets};
  }

  function draw(){
    const disabled=busy?' disabled':'';
    $('postings').innerHTML=draft.map((line,i)=>`<div class="posting-row" data-line="${i}"><span class="line-no" aria-hidden="true">${i+1}</span><input data-field="account" list="account-options" autocomplete="off" aria-label="Account, line ${i+1}" value="${escapeHtml(line.account)}"${disabled}><button type="button" class="c-toggle" data-field="status"${disabled}></button><input class="amount" data-field="debit" inputmode="decimal" aria-label="Debit, line ${i+1}" value="${escapeHtml(line.debit)}"${disabled}><input class="amount" data-field="credit" inputmode="decimal" aria-label="Credit, line ${i+1}" value="${escapeHtml(line.credit)}"${disabled}><button type="button" class="remove-line" tabindex="-1" aria-label="Remove posting ${i+1}" title="Remove posting (Ctrl+Shift+Delete; at least two required)"${busy||draft.length<=2?' disabled':''}>×</button></div>`).join('');
    document.querySelectorAll('.posting-row').forEach((row,i)=>{
      const line=draft[i];
      const status=row.querySelector('[data-field="status"]');
      const changeStatus=key=>{if(!busy&&!willReset(line)){line.status=nextStatus(line.status,key);update();}};
      status.onclick=()=>changeStatus();
      row.onkeydown=event=>{
        if(event.ctrlKey&&event.shiftKey&&event.key==='Delete'){event.preventDefault();remove(i);return;}
        if(event.target===status&&!event.ctrlKey&&!event.altKey&&!event.metaKey&&['r','c','u'].includes(event.key.toLowerCase())){
          event.preventDefault();
          changeStatus(event.key);
        }
        if(event.target.dataset.field==='credit'&&i===draft.length-1&&event.key==='Tab'&&!event.shiftKey&&totals()?.unbalanced){
          event.preventDefault();add();
        }
      };
      row.querySelectorAll('input').forEach(input=>{
        const field=input.dataset.field;
        if(field==='account')input.onfocus=()=>input.select();
        input.oninput=()=>{
          const alreadyReset=willReset(line);
          line[field]=input.value;
          if(field!=='account'&&input.value.trim()){
            const opposite=field==='debit'?'credit':'debit';
            line[opposite]='';
            row.querySelector(`[data-field="${opposite}"]`).value='';
          }
          if(!alreadyReset&&willReset(line))line.status=line.original.status;
          update();
        };
        input.onblur=()=>{
          if(field==='account'||!input.value.trim())return;
          const cents=parse(input.value);
          if(cents!==null)line[field]=input.value=plainMoney(cents);
        };
      });
      row.querySelector('.remove-line').onclick=()=>remove(i);
    });
    update();
  }
  function focusAccount(i){document.querySelector(`[data-line="${i}"] input`)?.focus();}
  function add(){if(busy)return;draft.push(blank());draw();focusAccount(draft.length-1);}
  function remove(i){if(busy||draft.length<=2)return;draft.splice(i,1);draw();focusAccount(Math.min(i,draft.length-1));}
  function returnToRegister(){
    const target=new URLSearchParams();
    if(account)target.set('account',account);
    const entry=params.get('entry')||(openingExisting?fixture.id:null);
    if(entry)target.set('entry',entry);
    if(params.has('line'))target.set('line',params.get('line'));
    if(emptyBook)target.set('state','empty');
    if(savedNotice&&savedNotice.lines.length){
      target.set('state','reset');
      target.set('entry',savedNotice.entry);
      for(const line of savedNotice.lines)target.append('resetLine',line);
    }
    location.href='main.html?'+target;
  }
  function save(keepOpen){
    if(busy||totals()?.unbalanced)return;
    validationRequested=true;
    const {errors,resets}=update();
    if(errors.length){writeStatus('Correct the fields below.',true);return;}
    if(selectedOutcome!=='success'){saveError(selectedOutcome);return;}
    savedNotice={entry:fixture.id,lines:resetLines()};
    if(!keepOpen){returnToRegister();return;}
    writeStatus(resets.length?resetMessage(resets):'Entry saved.');
    validationRequested=false;
    draft=[blank(),blank()];
    $('payee').value='';
    $('description').value='';
    $('bank-date').value='';
    draw();
    $('date').focus();
    $('date').select();
  }
  $('add-line').onclick=add;
  $('save').onclick=()=>save(false);
  $('continue').onclick=()=>save(true);
  $('cancel').onclick=returnToRegister;
  for(const {input} of dates){
    input.oninput=()=>{delete input.dataset.stepError;update();};
    input.onkeydown=event=>{
      if(event.ctrlKey||event.altKey||event.metaKey)return;
      const key=event.key.toLowerCase();
      if(key==='-'&&input.selectionStart===input.selectionEnd&&[4,7].includes(input.selectionStart)&&
         input.selectionStart===input.value.length&&/^\d{4}(?:-\d{2})?$/.test(input.value))return;
      if(!['-','+','t'].includes(key))return;
      event.preventDefault();
      if(key==='t')input.value=MOCK.date;
      else{
        const date=parseDate(input.value.trim()||MOCK.date);
        if(!date){
          input.dataset.stepError='Enter a valid date or press T for today.';
          update();
          return;
        }
        date.setUTCDate(date.getUTCDate()+(key==='+'?1:-1));
        const next=date.toISOString().slice(0,10);
        if(parseDate(next))input.value=next;
      }
      delete input.dataset.stepError;
      update();
    };
  }
  document.onkeydown=event=>{
    if(event.ctrlKey&&event.key==='Enter'){event.preventDefault();save(false);}
    if(event.key==='Escape'&&!busy)returnToRegister();
  };
  $('journal-fields').disabled=busy;
  $('journal-fields').inert=busy;
  $('cancel').disabled=busy;
  $('add-line').disabled=busy;
  draw();
  if(busy)writeStatus('Saving entry…');
  else{
    if(selectedOutcome!=='success')saveError(selectedOutcome);
    $('date').focus({preventScroll:true});
    $('date').select();
  }
}

renderJournal();
