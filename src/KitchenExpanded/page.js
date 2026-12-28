// Kitchen Expanded's web half. Runs in Root.html, the document every game page sits in as an iframe. While the cooking
// screen is open on a Professional Stove, the plugin sends through window.__slkitchen.set() the stove's id, its fuel
// backup switch, the line saying what it runs on now, and whether the first fuel slot can be taken out; null when the
// screen is closed or open on another station. The cooking page hides its fuel part for a station that runs on power,
// so it is shown again here, with the switch above the slots. Exiled's Toolkit's page API hands this script the page
// and keeps its styles, and its shared look (window.ExiledLook) draws the switch.
(function () {
  if (window.__slkitchen) return;

  var COOKING_PAGE = /\/Cooking\/Cooking\.html/;
  var BACKUP = 'slmod|kitchenexpanded|backup|';
  var ON = 'slkx-on';
  var TAKE = 'slkx-take';
  var state = null;
  var lastJson = '';
  var etk = null;
  var watch = null;

  // The page sets display none on the fuel part when the station runs on power. The first slot is made to look like
  // the slots behind it while it can be taken out, since it is not burning.
  var CSS =
    'html.' + ON + ' .fuel-section{display:block!important}' +
    '.slkx-backup{display:flex;align-items:center;gap:12px;margin-bottom:6px;padding:6px 10px;border-radius:6px;background:#2c251e;font-size:13px;line-height:1.35}' +
    '.slkx-text{flex:1;min-width:0}' +
    '.slkx-top{display:flex;flex-wrap:wrap;column-gap:14px}' +
    '.slkx-name{color:#ece6da;font-weight:700;cursor:pointer}' +
    '.slkx-line{color:#a9a196;font-size:12px}' +
    '.slkx-line span:not(:empty){margin-right:8px}' +
    '.slkx-status{display:flex;gap:7px;color:#74d162}' +
    '.slkx-status::before{content:"";flex:none;width:8px;height:8px;margin-top:5px;border-radius:4px;background:currentColor}' +
    '.slkx-status.slkx-fuel{color:#ffb02e}' +
    '.slkx-status.slkx-problem{color:#ff8a78}' +
    '.fuel-slot.' + TAKE + '{cursor:pointer;border-color:rgba(251,176,52,0.5);box-shadow:inset 0 2px 6px rgba(0,0,0,0.8);' +
    'background:linear-gradient(to bottom,rgba(70,55,40,0.9),rgba(45,35,25,0.9))}' +
    '.fuel-slot.' + TAKE + ':hover{filter:brightness(1.25);border-color:var(--warm-gold)}' +
    '.fuel-slot.' + TAKE + '::after{content:"\\FF0D";position:absolute;top:0;left:0;right:0;bottom:0;' +
    'background:rgba(224,85,85,0.85);color:white;font-size:28px;font-weight:bold;display:flex;justify-content:center;' +
    'align-items:center;opacity:0;transition:opacity 0.2s;z-index:10}' +
    '.fuel-slot.' + TAKE + ':hover::after{opacity:1}';

  function fixCooking(doc) {
    var root = doc.documentElement;
    var section = doc.querySelector('.fuel-section');
    var zone = doc.getElementById('fuelQueueZone');
    var slot = doc.getElementById('activeFuelSlot');

    if (!state) {
      root.classList.remove(ON);
      removeRow(section);
      if (slot) slot.classList.remove(TAKE);

      return;
    }

    etk.addStyle(doc, 'slkx-style', CSS);
    root.classList.add(ON);

    if (!section || !zone) return;

    fillRow(ownRow(doc, section, zone));

    if (slot) fixFirstSlot(doc, slot);
  }

  function removeRow(section) {
    var row = section && section.querySelector('.slkx-backup');

    if (row) row.parentNode.removeChild(row);
  }

  // Made once per page, above the slots; the page never rebuilds the fuel part's header.
  function ownRow(doc, section, zone) {
    var row = section.querySelector('.slkx-backup');

    if (row) return row;

    var look = window.ExiledLook;

    look.dress(doc);
    row = look.el(doc, 'div', 'slkx-backup');
    row.appendChild(look.el(doc, 'button', 'ex-sw')).type = 'button';

    var text = row.appendChild(look.el(doc, 'div', 'slkx-text'));

    var top = text.appendChild(look.el(doc, 'div', 'slkx-top'));
    var line = text.appendChild(look.el(doc, 'div', 'slkx-line'));

    row.__slkx = {
      name: top.appendChild(look.el(doc, 'div', 'slkx-name')),
      status: top.appendChild(look.el(doc, 'div', 'slkx-status')),
      line: line.appendChild(look.el(doc, 'span')),
      tip: line.appendChild(look.el(doc, 'span')),
    };
    section.insertBefore(row, zone);
    row.addEventListener('click', function (e) {
      if (state && (e.target.className === 'slkx-name' || e.target.tagName === 'BUTTON')) etk.send(BACKUP, state.id + '|' + (state.on ? 'off' : 'on'));
    });

    return row;
  }

  function fillRow(row) {
    var look = window.ExiledLook;
    var parts = row.__slkx;

    look.cls(row.firstChild, 'ex-sw' + (state.on ? ' on' : ''));
    look.text(parts.name, state.label);
    look.text(parts.status, state.status);
    look.cls(parts.status, 'slkx-status' + (state.problem ? ' slkx-problem' : state.fuel ? ' slkx-fuel' : ''));
    // A problem line already says what to do, and the Cooking Hub's screen is short on room here.
    look.text(parts.line, state.problem ? '' : state.line);
    look.text(parts.tip, state.take ? state.tip : '');
  }

  // The page only lets the player take out the slots behind the first, since on a fuel stove the first is burning.
  // Taking out slot 0 goes through the same message the page sends for the others.
  function fixFirstSlot(doc, slot) {
    slot.classList.toggle(TAKE, !!state.take);

    if (slot.__slkxClick) return;

    slot.__slkxClick = true;
    slot.addEventListener('click', function () {
      var core = doc.defaultView && doc.defaultView.core;

      if (!state || !state.take || !slot.classList.contains(TAKE) || !core) return;

      core.UnitySendEvent('FUEL_RETURN', { slotIndex: 0 });
    });
  }

  function set(next) {
    var json = JSON.stringify(next);

    if (json === lastJson) return;

    lastJson = json;
    state = next || null;

    if (watch) watch.refresh();
  }

  window.__slkitchen = { set: set };

  // Checked at every check while the page is shown, so a part the page draws again gets the switch back.
  (window.ExiledToolkitReady = window.ExiledToolkitReady || []).push(function (api) {
    etk = api;
    watch = etk.watchPages(COOKING_PAGE, fixCooking, { everyCheck: true });
  });
})();
