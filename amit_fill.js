/* amit_fill.js  v1.00  (2026-12-04, Ryan)
   AmitFill: the one shared icon any Amit form can show. Pressing it is meant to start "show Amit something and Amit fills this form".
   STATE: icon only. The reading and filling are NOT built yet; pressing it says so plainly.
   Use on any form:  <script src="../amit_fill.js?v=1.00"></script>  (path adjusted per depth), then put amitFillIcon('formKey') in the form's heading.
   Design and rules: AmitFill\CLAUDE.md. Never use a native alert here. */
(function(){
  if (window.amitFillIcon) return;

  var css = document.createElement('style');
  css.textContent =
    '.amitfill-btn{display:inline-flex;align-items:center;justify-content:center;width:26px;height:26px;margin-left:10px;vertical-align:middle;' +
    'border:1px solid var(--gold,#c9a84c);border-radius:6px;background:transparent;color:var(--gold,#c9a84c);cursor:pointer;padding:0}' +
    '.amitfill-btn:hover{background:rgba(201,168,76,.18)}' +
    '.amitfill-btn svg{width:16px;height:16px}';
  document.head.appendChild(css);

  // The icon: a form (lines) with a spark, "fill this from what I show you".
  window.amitFillIcon = function(formKey){
    return '<button type="button" class="amitfill-btn" data-amitfill="' + String(formKey).replace(/[^\w-]/g,'') + '"' +
      ' title="AmitFill: show Amit something and it fills in this form" aria-label="AmitFill"' +
      ' onclick="amitFillStart(this.getAttribute(\'data-amitfill\'))">' +
      '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round">' +
      '<rect x="3" y="4" width="13" height="16" rx="2"/><path d="M6.5 9h6M6.5 13h6M6.5 17h3"/>' +
      '<path d="M19 3v4M17 5h4M20 11v3M18.5 12.5h3"/></svg></button>';
  };

  // Pressing it: not connected yet (icon stage).
  window.amitFillStart = function(formKey){
    var msg = 'AmitFill is not connected yet. The icon is in place on this form (' + formKey + '); the part that reads what you show Amit and fills the fields is the next step.';
    if (typeof abAlert === 'function') abAlert(msg);
    else if (window.console) console.log('[AmitFill] ' + msg);
  };
})();
