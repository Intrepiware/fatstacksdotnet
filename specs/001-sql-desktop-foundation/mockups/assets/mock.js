/* Review-only fixtures and UI simulation. No application API, database, or financial persistence. */
'use strict';
const MOCK = {
  date: '2026-11-23', revision: '2026-12-19 · Phase 1 desktop review',
  accounts: [
    {path:'Assets:Checking',group:'Banks',icon:'account_balance'},
    {path:'Assets:Savings',group:'Banks',icon:'savings'},
    {path:'Liabilities:Everyday Card',group:'Credit Cards',icon:'credit_card'},
    {path:'Assets:Brokerage',group:'Investments',icon:'pie_chart'},
    {path:'Liabilities:Home Loan',group:'Loans Payable',icon:'description'},
    {path:'Expenses:Groceries',group:'Other',type:'Expenses',icon:'shopping_basket'},
    {path:'Expenses:Dining',group:'Other',type:'Expenses',icon:'restaurant'},
    {path:'Expenses:Utilities',group:'Other',type:'Expenses',icon:'lightbulb'},
    {path:'Expenses:Household and Family:Travel and Accommodation Domestic',group:'Other',type:'Expenses',icon:'flight'},
    {path:'Expenses:Household and Family:Travel and Accommodation International',group:'Other',type:'Expenses',icon:'flight'},
    {path:'Income:Salary',group:'Other',type:'Income',icon:'payments'},
    {path:'Equity:Opening Balance',group:'Other',type:'Equity',icon:'balance'}
  ],
  entries: []
};
const fixtureRows = [
  ['2026-08-15','Opening balance','Initial checking balance','Equity:Opening Balance',100000,true],
  ['2026-11-02','Northwind Payroll','November salary','Income:Salary',280000,true],
  ['2026-11-03','Maple Market','Weekly groceries','Expenses:Groceries',-4590,true],
  ['2026-11-04','Oak Café','Coffee and lunch','Expenses:Dining',-1850,false],
  ['2026-11-05','City Utilities','Electricity','Expenses:Utilities',-9250,true],
  ['2026-11-06','Savings transfer','Monthly reserve','Assets:Savings',-30000,true],
  ['2026-11-07','Maple Market','Weekly groceries','Expenses:Groceries',-6325,true],
  ['2026-11-09','Corner Shop','Household split','Expenses:Groceries',-2500,true],
  ['2026-11-10','Oak Café','Lunch','Expenses:Dining',-1450,false],
  ['2026-11-11','City Utilities','Water','Expenses:Utilities',-4200,false],
  ['2026-11-12','Maple Market','Weekly groceries','Expenses:Groceries',-5780,true],
  ['2026-11-14','Everyday Card','Card payment','Liabilities:Everyday Card',-12000,false],
  ['2026-11-15','Northwind Payroll','Expense reimbursement','Income:Salary',18500,true],
  ['2026-11-16','Oak Café','Family lunch','Expenses:Dining',-3800,false],
  ['2026-11-18','Maple Market','Weekly groceries','Expenses:Groceries',-7190,false],
  ['2026-11-20','City Utilities','Internet','Expenses:Utilities',-6500,false],
  ['2026-11-21','Savings transfer','Additional reserve','Assets:Savings',-10000,false],
  ['2026-11-22','','Weekend breakfast','Expenses:Dining',-2450,false]
];
MOCK.entries = fixtureRows.map((r,i)=>({id:i+1,date:r[0],bankDate:'',payee:r[1],description:r[2],lines:[
  {account:'Assets:Checking',debit:r[4]>0?r[4]:0,credit:r[4]<0?-r[4]:0,status:r[5]?2:0},
  {account:r[3],debit:r[4]<0?-r[4]:0,credit:r[4]>0?r[4]:0,status:0}
]}));
MOCK.entries[7].lines=[{account:'Expenses:Groceries',debit:2000,credit:0,status:2},{account:'Expenses:Dining',debit:500,credit:0,status:1},{account:'Assets:Checking',debit:0,credit:2500,status:2}];
// US4: one side of this transfer is Cleared; its counter-line stays Uncleared.
MOCK.entries.find(e=>e.id===12).lines[0].status=2;
// US4: an entry with two Checking lines renders as two separate register rows, each with its own C control.
MOCK.entries.push({id:19,date:'2026-11-23',bankDate:'',payee:'Northwind Payroll',description:'Split payroll deposit',lines:[
  {account:'Assets:Checking',debit:10000,credit:0,status:2},
  {account:'Assets:Checking',debit:5000,credit:0,status:1},
  {account:'Income:Salary',debit:0,credit:15000,status:0}
]});
MOCK.entries[11].bankDate = '2026-11-15';
MOCK.entries.push({id:20,date:'2026-11-23',bankDate:'',payee:'',description:'Opening holding',kind:'holding',lines:[
  {account:'Assets:Brokerage',debit:25000,credit:0,status:0,security:'DEMO',quantity:'12.500'},
  {account:'Equity:Opening Balance',debit:0,credit:25000,status:0}
]});
const params = new URLSearchParams(location.search);
const $ = id => document.getElementById(id);
const money = cents => (cents/100).toLocaleString('en-US',{minimumFractionDigits:2,maximumFractionDigits:2});
const escapeHtml = value => String(value??'').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
const statusName = n => ['Uncleared','Reconciling','Cleared'][n] || 'Uncleared';
const symbol = n => ['', 'R', '✓'][n] || '';
const nextStatus = (current, key) => {
  const k = (key || '').toLowerCase();
  if (k === 'r') return current === 1 ? 0 : 1;
  if (k === 'c') return current === 2 ? 0 : 2;
  if (k === 'u') return 0;
  return (current + 1) % 3;
};
const summary = entry => `${escapeHtml(entry.payee)}${entry.payee && entry.description ? ' — ' : ''}${entry.description?`<em>${escapeHtml(entry.description)}</em>`:''}`;
const summaryText = entry => [entry.payee,entry.description].filter(Boolean).join(' — ');
const resetMessage = labels => 'Entry saved. Reset to Uncleared: '+labels.join('; ')+'.';
const reviewSections = [
  ["Main window", [
    ["main.html", "Populated bank register", "Five account groups, selected split and full details. The earlier opening balance is outside the 90-day display and still contributes to balances. FR-007/009/010/012."],
    ["main.html?account=Expenses%3AGroceries&entry=8", "Expense account and selected split", "Follow account links while retaining the selected journal entry. FR-012."],
    ["main.html?state=empty", "Empty book", "No accounts or postings after setup. FR-007."],
    ["main.html?state=loading", "Loading", "Selected-account read in progress. Constitution V."],
    ["main.html?state=error", "Read failure", "Register feedback and Reload recovery. FR-009."],
    ["main.html?warning=certificate", "SQL certificate trust warning", "The open book remains usable. Dismiss the connection warning below the entry details. FR-030."],
    ["main.html?state=reset", "Cleared postings reset after editing", "The save confirmation names the two Cleared postings that became Uncleared. FR-023."],
    ["main.html?account=Assets%3ABrokerage&entry=20", "Opening holding in the register", "Security and declared-scale Quantity on the holding line, with its USD carrying amount in Debit. FR-012/025/026."]
  ]],
  ["Journal entry", [
    ["journal.html", "New entry", "Book-local today, two Uncleared postings, and the Account, C, Debit, Credit Tab sequence. FR-013/019/021."],
    ["journal.html?preset=split", "Balanced split", "Centered amount headings and right-aligned inputs and totals. FR-013/015."],
    ["journal.html?preset=unbalanced", "Out of balance", "Credits short by 1.00, the debit total in red, and both save actions disabled. FR-015."],
    ["journal.html?preset=invalid", "Invalid amount", "Retained input, inline field error and live validation. FR-013/014/016."],
    ["journal.html?preset=edit", "Edit existing split", "Cleared and Reconciling postings load their saved statuses. FR-013/017/021."],
    ["journal.html?preset=warning", "Warning before a reset", "Restoring the original amounts restores the saved statuses and removes the warning. FR-023."],
    ["journal.html?preset=conflict", "Save conflict", "Retain the draft when a newer version exists. FR-017."],
    ["journal.html?preset=error", "Unconfirmed save", "The draft stays available. FR-016/017."],
    ["journal.html?preset=busy", "Pending save", "The draft is locked. Use Mock controls to leave this review state. FR-016/017."],
    ["journal.html?preset=long", "30-posting split", "Long account paths, scrolling rows, and keyboard or pointer removal. FR-013, P22."]
  ]],
  ["Reconciliation", [
    ["main.html?entry=12&state=reconciled", "Independent transfer statuses", "Start with a Cleared bank line and an Uncleared card line. Focus the register for R, C or U. FR-021/022."],
    ["main.html?entry=19", "Same-account split lines", "Each Checking posting has its own register row and running balance. The detail markers are read-only. FR-009/022."],
    ["main.html?state=reset-reconciling&entry=19&line=1", "Reconciling posting reset after editing", "Editing the second Checking posting from 50.00 to 55.00 resets it to Uncleared. The first Checking posting stays Cleared. FR-023."],
    ["main.html?entry=12&state=status-pending", "Pending status update", "Register status controls are disabled while the update is pending. Use Reload or Mock controls to leave this review state. FR-021/022."],
    ["main.html?entry=12&state=status-conflict", "Status conflict", "A stale write preserves the status and financial values. Reload simulates recovery. FR-017/021."],
    ["main.html?entry=12&state=status-error", "Unconfirmed status update", "The previous status and financial values stay visible. FR-017/021."]
  ]]
];
function installReviewChrome(screen){
  const bar=document.createElement('div');bar.className='mock-bar';
  bar.innerHTML=`<strong>HTML mock-up · ${MOCK.revision}</strong><span>Synthetic data, simulated operations</span><a href="index.html">Review index</a>`;
  const controls=document.createElement('details');controls.className='mock-controls';
  const links=reviewSections.flatMap(([,states])=>states).filter(([url])=>screen==='index'||url.startsWith(screen+'.html'));
  if(screen==='index'){
    $('review-states').innerHTML=reviewSections.map(([heading,states])=>
      `<section class="review-card"><h2>${heading}</h2><ul>${states.map(([url,label,note])=>
        `<li><a href="${escapeHtml(url)}">${escapeHtml(label)}</a><small>${escapeHtml(note)}</small></li>`
      ).join('')}</ul></section>`
    ).join('');
  }
  const outcomeLabel=screen==='journal'?'Next save outcome':'Next status outcome';
  const outcome=screen==='index'?'':`<label>${outcomeLabel} <select id="outcome"><option value="success">Success</option><option value="conflict">Conflict</option><option value="error">Unconfirmed failure</option></select></label>`;
  const help=screen==='main'?'Focus the register for reconciliation shortcuts. Reload retains status changes made on this page.':screen==='journal'?'Use the save outcome control to simulate a successful, conflicting, or unconfirmed save.':'Open a review state directly.';
  controls.innerHTML=`<summary>Mock controls — not part of design</summary><div class="controls"><label>Review state <select id="review-state"><option value="">Choose a state…</option>${links.map(([url,label])=>`<option value="${escapeHtml(url)}">${escapeHtml(label)}</option>`).join('')}</select></label>${outcome}<span>Persona: book owner · USD · UTC · fixed review date ${MOCK.date}</span></div><p>${help} Operations use fixtures only; changing pages resets the synthetic data.</p>`;
  document.body.prepend(controls);document.body.prepend(bar);
  $('review-state').onchange=e=>{if(e.target.value)location.href=e.target.value;};
}
function frameTitle(title){return `<div class="titlebar"><span class="material-symbols-outlined app-glyph" aria-hidden="true">account_balance_wallet</span>${title}<span class="window-actions" aria-hidden="true">—　□　×</span></div>`;}

if(document.body.dataset.screen==='index')installReviewChrome('index');
