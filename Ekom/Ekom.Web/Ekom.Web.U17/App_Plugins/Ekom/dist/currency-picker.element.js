var C = Object.defineProperty;
var L = (o, i, e) => i in o ? C(o, i, { enumerable: !0, configurable: !0, writable: !0, value: e }) : o[i] = e;
var c = (o, i, e) => L(o, typeof i != "symbol" ? i + "" : i, e);
import { UmbChangeEvent as A } from "@umbraco-cms/backoffice/event";
const M = "ADEUR AEAED AFAFN AGXCD AIXCD ALALL AMAMD AOAOA ARARS ASUSD ATEUR AUAUD AWAWG AXEUR AZAZN BABAM BBBBD BDBDT BEEUR BFXOF BGEUR BHBHD BIBIF BJXOF BLEUR BMBMD BNBND BOBOB BQUSD BRBRL BSBSD BTBTN BWBWP BYBYN BZBZD CACAD CCAUD CDCDF CFXAF CGXAF CHCHF CIXOF CKNZD CLCLP CMXAF CNCNY COCOP CRCRC CUCUP CVCVE CWXCG CXAUD CYEUR CZCZK DEEUR DGUSD DJDJF DKDKK DMXCD DODOP DZDZD EAEUR ECUSD EEEUR EGEGP EHMAD ERERN ESEUR ETETB FIEUR FJFJD FKFKP FMUSD FODKK FREUR GAXAF GBGBP GDXCD GEGEL GFEUR GGGBP GHGHS GIGIP GLDKK GMGMD GNGNF GPEUR GQXAF GREUR GSGBP GTGTQ GUUSD GWXOF GYGYD HKHKD HNHNL HREUR HTHTG HUHUF ICEUR IDIDR IEEUR ILILS IMGBP ININR IOUSD IQIQD IRIRR ISISK ITEUR JEGBP JMJMD JOJOD JPJPY KEKES KGKGS KHKHR KIAUD KMKMF KNXCD KPKPW KRKRW KWKWD KYKYD KZKZT LALAK LBLBP LCXCD LICHF LKLKR LRLRD LSZAR LTEUR LUEUR LVEUR LYLYD MAMAD MCEUR MDMDL MEEUR MFEUR MGMGA MHUSD MKMKD MLXOF MMMMK MNMNT MOMOP MPUSD MQEUR MRMRU MSXCD MTEUR MUMUR MVMVR MWMWK MXMXN MYMYR MZMZN NANAD NCXPF NEXOF NFAUD NGNGN NINIO NLEUR NONOK NPNPR NRAUD NUNZD NZNZD OMOMR PAPAB PEPEN PFXPF PGPGK PHPHP PKPKR PLPLN PMEUR PNNZD PRUSD PSILS PTEUR PWUSD PYPYG QAQAR REEUR RORON RSRSD RURUB RWRWF SASAR SBSBD SCSCR SDSDG SESEK SGSGD SHSHP SIEUR SJNOK SKEUR SLSLE SMEUR SNXOF SOSOS SRSRD SSSSP STSTN SVUSD SXXCG SYSYP SZSZL TCUSD TDXAF TGXOF THTHB TJTJS TKNZD TLUSD TMTMT TNTND TOTOP TRTRY TTTTD TVAUD TWTWD TZTZS UAUAH UGUGX UMUSD USUSD UYUYU UZUZS VAEUR VCXCD VEVED VGUSD VIUSD VNVND VUVUV WFXPF WSWST XKEUR YEYER YTEUR ZAZAR ZMZMW ZWZWG", w = ["is-IS", "en-US", "de-DE", "en-GB", "da-DK", "sv-SE", "nb-NO", "pl-PL"], N = 50, k = 12345.678, g = "custom", S = new Map(
  M.split(" ").map((o) => [o.slice(0, 2), o.slice(2)])
);
let y;
function R(o, i) {
  try {
    return new Intl.DisplayNames(["en"], { type: o }).of(i) ?? i;
  } catch {
    return i;
  }
}
function h(o) {
  try {
    const i = new Intl.Locale(o.trim()), e = i.region == null ? void 0 : S.get(i.region);
    return e == null || i.region == null ? void 0 : {
      culture: i.toString(),
      code: e,
      currencyName: R("currency", e),
      cultureName: `${R("language", i.language)} (${R("region", i.region)})`
    };
  } catch {
    return;
  }
}
function F() {
  if (y != null)
    return y;
  const o = [];
  for (const i of S.keys()) {
    let e = "en";
    try {
      e = new Intl.Locale(`und-${i}`).maximize().language;
    } catch {
    }
    const s = h(`${e === "und" ? "en" : e}-${i}`);
    s != null && o.push(s);
  }
  return y = o.sort((i, e) => i.cultureName.localeCompare(e.cultureName, "en")), y;
}
function I(o) {
  const i = o.trim().toLowerCase(), e = F();
  if (i.length === 0)
    return w.map((t) => e.find((n) => n.culture === t) ?? h(t)).filter((t) => t != null);
  const s = (t) => {
    const n = t.code.toLowerCase(), a = t.culture.toLowerCase();
    if (n === i || a === i) return 0;
    if (n.startsWith(i) || a.startsWith(i)) return 1;
    const l = `${t.currencyName} ${t.cultureName}`.toLowerCase();
    return l.split(/[\s()]+/).some((d) => d.startsWith(i)) ? 2 : l.includes(i) ? 3 : -1;
  }, r = e.map((t) => ({ item: t, rank: s(t) })).filter((t) => t.rank >= 0).sort((t, n) => t.rank - n.rank).map((t) => t.item);
  if (/^[a-z]{2,3}(-[a-z]{4})?-[a-z]{2}$/i.test(i)) {
    const t = h(i);
    t != null && !r.some((n) => n.culture === t.culture) && r.unshift(t);
  }
  return r.slice(0, N);
}
function v(o) {
  const i = /^c(\d{0,2})$/i.exec(o.trim());
  if (i != null)
    return i[1].length === 0 ? "default" : Number.parseInt(i[1], 10);
}
function T(o, i) {
  const e = h(o), s = v(i);
  if (e == null || s == null)
    return "";
  const r = s === "default" ? {} : { minimumFractionDigits: s, maximumFractionDigits: s };
  try {
    return new Intl.Locale(e.culture).language === "is" ? `${new Intl.NumberFormat("de-DE", s === "default" ? { maximumFractionDigits: 0 } : r).format(k)} kr` : Intl.NumberFormat.supportedLocalesOf([e.culture]).length === 0 ? "" : new Intl.NumberFormat(e.culture, { style: "currency", currency: e.code, ...r }).format(k);
  } catch {
    return "";
  }
}
function p(o) {
  return o.replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;").replace(/"/g, "&quot;");
}
const D = {
  up: '<svg viewBox="0 0 16 16" aria-hidden="true"><path d="M8 3.5 3 8.5l1.1 1.1L7.2 6.4V13h1.6V6.4l3.1 3.2L13 8.5z"/></svg>',
  down: '<svg viewBox="0 0 16 16" aria-hidden="true"><path d="M8 12.5 3 7.5l1.1-1.1 3.1 3.2V3h1.6v6.6l3.1-3.2L13 7.5z"/></svg>',
  remove: '<svg viewBox="0 0 16 16" aria-hidden="true"><path d="M6 2h4l.5 1H13v1.5H3V3h2.5zM4 5.5h8l-.6 8a1 1 0 0 1-1 .9H5.6a1 1 0 0 1-1-.9z"/></svg>'
}, G = `
  .ekom-currency-picker { display: grid; gap: var(--uui-size-space-4, 12px); max-width: 820px; color: var(--uui-color-text, #1b264f); }
  .ekom-currency-picker p { margin: 0; }
  .ekom-currency-list { display: grid; gap: var(--uui-size-space-2, 6px); margin: 0; padding: 0; list-style: none; }
  .ekom-currency-row { display: grid; grid-template-columns: auto minmax(120px, 1fr) 190px 110px auto; align-items: center; gap: var(--uui-size-space-4, 12px); padding: var(--uui-size-space-3, 9px) var(--uui-size-space-4, 12px); border: 1px solid var(--uui-color-border, #d8d7d9); border-radius: var(--uui-border-radius, 3px); background: var(--uui-color-surface, #fff); }
  .ekom-currency-code { flex: none; min-width: 46px; padding: 4px 6px; border-radius: var(--uui-border-radius, 3px); background: var(--uui-color-surface-alt, #f3f3f5); font-weight: 700; font-size: 13px; letter-spacing: 0.04em; text-align: center; }
  .ekom-currency-name { min-width: 0; display: grid; gap: 2px; }
  .ekom-currency-name strong { display: flex; flex-wrap: wrap; align-items: center; gap: 8px; font-weight: 600; }
  .ekom-currency-name small, .ekom-currency-hint, .ekom-currency-empty { color: var(--uui-color-text-alt, #515054); font-size: 12px; }
  .ekom-currency-default { padding: 1px 7px; border-radius: 10px; background: var(--uui-color-positive, #2bc37c); color: var(--uui-color-positive-contrast, #fff); font-size: 11px; font-weight: 600; }
  .ekom-currency-unknown { color: var(--uui-color-danger, #d42054); }
  .ekom-currency-format { display: grid; gap: 2px; font-size: 12px; color: var(--uui-color-text-alt, #515054); }
  .ekom-currency-format > span { display: grid; gap: 4px; }
  .ekom-currency-format select, .ekom-currency-format input { width: 100%; }
  .ekom-currency-preview { text-align: right; font-variant-numeric: tabular-nums; font-weight: 600; white-space: nowrap; }
  .ekom-currency-preview small { display: block; font-weight: 400; color: var(--uui-color-text-alt, #515054); font-size: 11px; }
  .ekom-currency-actions { display: flex; flex: none; gap: 2px; }
  .ekom-currency-picker select, .ekom-currency-picker input { box-sizing: border-box; min-height: 32px; border: 1px solid var(--uui-color-border, #d8d7d9); border-radius: var(--uui-border-radius, 3px); padding: 4px 8px; background: var(--uui-color-surface, #fff); color: var(--uui-color-text, #1b264f); font: inherit; }
  .ekom-currency-picker input[data-custom-format] { font-family: monospace; }
  .ekom-currency-picker select:focus, .ekom-currency-picker input:focus { outline: none; border-color: var(--uui-color-focus, #3879ff); }
  .ekom-currency-actions button { display: grid; place-items: center; width: 30px; height: 30px; padding: 0; border: 0; border-radius: var(--uui-border-radius, 3px); background: transparent; color: var(--uui-color-interactive, #1b264f); cursor: pointer; }
  .ekom-currency-actions button:hover:not(:disabled) { background: var(--uui-color-surface-emphasis, #e9e9eb); }
  .ekom-currency-actions button[data-action='remove']:hover:not(:disabled) { color: var(--uui-color-danger, #d42054); }
  .ekom-currency-actions svg { width: 16px; height: 16px; fill: currentColor; }
  .ekom-currency-picker :disabled { cursor: not-allowed; opacity: 0.45; }
  .ekom-currency-empty { padding: var(--uui-size-space-4, 12px); border: 1px dashed var(--uui-color-border, #d8d7d9); border-radius: var(--uui-border-radius, 3px); }
  .ekom-currency-add { position: relative; display: grid; gap: 4px; }
  .ekom-currency-add label { font-weight: 600; }
  .ekom-currency-add input { width: 100%; }
  .ekom-currency-results { position: absolute; z-index: 10; top: 100%; left: 0; right: 0; max-height: 280px; margin: 2px 0 0; padding: 4px; overflow-y: auto; list-style: none; border: 1px solid var(--uui-color-border, #d8d7d9); border-radius: var(--uui-border-radius, 3px); background: var(--uui-color-surface, #fff); box-shadow: var(--uui-shadow-depth-3, 0 6px 16px rgba(0, 0, 0, 0.18)); }
  .ekom-currency-results[hidden] { display: none; }
  .ekom-currency-results li { display: flex; align-items: center; gap: 12px; padding: 6px 8px; border-radius: var(--uui-border-radius, 3px); cursor: pointer; }
  .ekom-currency-results li[aria-selected='true'] { background: var(--uui-color-surface-emphasis, #e9e9eb); }
  .ekom-currency-results li[aria-disabled='true'] { cursor: default; opacity: 0.5; }
  .ekom-currency-results li span:nth-child(2) { flex: 1; min-width: 0; }
  .ekom-currency-results li small { color: var(--uui-color-text-alt, #515054); font-size: 12px; white-space: nowrap; }
  .ekom-currency-results .ekom-currency-none { cursor: default; color: var(--uui-color-text-alt, #515054); }
`;
class P extends HTMLElement {
  constructor() {
    super(...arguments);
    c(this, "manifest");
    c(this, "name");
    c(this, "dataSourceAlias");
    c(this, "config");
    c(this, "mandatory");
    c(this, "mandatoryMessage");
    c(this, "list");
    c(this, "searchInput");
    c(this, "resultsList");
    c(this, "currencies", []);
    c(this, "results", []);
    c(this, "activeResult", 0);
    // Rows whose format select shows "Custom" although the stored format is still a standard one.
    c(this, "customFormatRows", /* @__PURE__ */ new Set());
  }
  get value() {
    return this.currencies;
  }
  set value(e) {
    this.currencies = this.normalizeValue(e), this.customFormatRows.clear(), this.renderList();
  }
  get readonly() {
    return this.hasAttribute("readonly");
  }
  set readonly(e) {
    var s;
    this.toggleAttribute("readonly", e), this.renderList(), (s = this.searchInput) == null || s.toggleAttribute("disabled", e);
  }
  connectedCallback() {
    this.render();
  }
  render() {
    var e, s, r, t, n, a, l, d;
    this.innerHTML = `
      <style>${G}</style>
      <div class="ekom-currency-picker">
        <ul class="ekom-currency-list"></ul>
        <div class="ekom-currency-add">
          <label for="ekom-currency-search">Add a currency</label>
          <input id="ekom-currency-search" type="text" role="combobox" autocomplete="off" spellcheck="false"
            aria-expanded="false" aria-controls="ekom-currency-results"
            placeholder="Search by currency, country or culture, for example EUR, Iceland or da-DK" />
          <ul id="ekom-currency-results" class="ekom-currency-results" role="listbox" hidden></ul>
          <p class="ekom-currency-hint">The country decides the currency and how prices are written. The first currency is the default.</p>
        </div>
      </div>
    `, this.list = this.querySelector(".ekom-currency-list") ?? void 0, this.searchInput = this.querySelector(".ekom-currency-add input") ?? void 0, this.resultsList = this.querySelector(".ekom-currency-results") ?? void 0, (e = this.list) == null || e.addEventListener("click", (u) => this.onListClick(u)), (s = this.list) == null || s.addEventListener("change", (u) => this.onListChange(u)), (r = this.searchInput) == null || r.addEventListener("focus", () => this.openResults()), (t = this.searchInput) == null || t.addEventListener("input", () => this.openResults()), (n = this.searchInput) == null || n.addEventListener("blur", () => this.closeResults()), (a = this.searchInput) == null || a.addEventListener("keydown", (u) => this.onSearchKeydown(u)), (l = this.resultsList) == null || l.addEventListener("mousedown", (u) => this.onResultMouseDown(u)), (d = this.searchInput) == null || d.toggleAttribute("disabled", this.readonly), this.renderList();
  }
  renderList() {
    if (this.list == null)
      return;
    if (this.currencies.length === 0) {
      this.list.innerHTML = `<li class="ekom-currency-empty">No currencies added yet. Until one is added, prices use the currency of the store's culture.</li>`;
      return;
    }
    const e = this.readonly ? " disabled" : "", s = this.currencies.length - 1;
    this.list.innerHTML = this.currencies.map((r, t) => {
      const n = h(r.currencyValue), a = v(r.currencyFormat), l = a == null || this.customFormatRows.has(t), d = l ? g : a === "default" ? "C" : `C${a}`, u = [
        ["C", "Standard for the currency"],
        ["C0", "No decimals"],
        ["C2", "2 decimals"]
      ];
      !l && !u.some(([f]) => f === d) && u.push([d, `${a} decimals`]);
      const x = [...u, [g, "Custom format"]].map(([f, U]) => `<option value="${f}"${f === d ? " selected" : ""}>${U}</option>`).join(""), b = T(r.currencyValue, r.currencyFormat), E = n == null ? '<strong class="ekom-currency-unknown">Unknown culture</strong>' : `<strong>${p(n.currencyName)}${t === 0 ? '<span class="ekom-currency-default" title="Used when the visitor has not chosen a currency and none matches the site language">Default</span>' : ""}</strong>`, m = p((n == null ? void 0 : n.code) ?? r.currencyValue);
      return `
        <li class="ekom-currency-row" data-index="${t}">
          <span class="ekom-currency-code">${p((n == null ? void 0 : n.code) ?? "?")}</span>
          <div class="ekom-currency-name">
            ${E}
            <small>${n == null ? "" : `${p(n.cultureName)} &middot; `}${p(r.currencyValue)}</small>
          </div>
          <label class="ekom-currency-format">
            Decimals
            <span>
              <select data-format aria-label="Decimals for ${m}"${e}>${x}</select>
              ${l ? `<input data-custom-format type="text" value="${p(r.currencyFormat)}" aria-label=".NET format string for ${m}" autocomplete="off" spellcheck="false"${e} />` : ""}
            </span>
          </label>
          <span class="ekom-currency-preview">${b.length > 0 ? `${p(b)}<small>Example price</small>` : ""}</span>
          <span class="ekom-currency-actions">
            <button type="button" data-action="up" title="Move up" aria-label="Move ${m} up"${t === 0 ? " disabled" : e}>${D.up}</button>
            <button type="button" data-action="down" title="Move down" aria-label="Move ${m} down"${t === s ? " disabled" : e}>${D.down}</button>
            <button type="button" data-action="remove" title="Remove" aria-label="Remove ${m}"${e}>${D.remove}</button>
          </span>
        </li>`;
    }).join("");
  }
  rowIndex(e) {
    var r;
    const s = (r = e == null ? void 0 : e.closest) == null ? void 0 : r.call(e, "[data-index]");
    return s == null ? -1 : Number.parseInt(s.getAttribute("data-index") ?? "-1", 10);
  }
  onListClick(e) {
    var a, l, d;
    const s = (l = (a = e.target) == null ? void 0 : a.closest) == null ? void 0 : l.call(a, "button[data-action]"), r = this.rowIndex(e.target);
    if (this.readonly || s == null || r < 0)
      return;
    e.preventDefault();
    const t = s.getAttribute("data-action"), n = [...this.currencies];
    if (t === "remove")
      n.splice(r, 1);
    else {
      const u = t === "up" ? r - 1 : r + 1;
      if (u < 0 || u >= n.length)
        return;
      [n[r], n[u]] = [n[u], n[r]];
    }
    this.customFormatRows.clear(), this.setCurrencies(n), (d = this.querySelector(`[data-index="${t === "up" ? r - 1 : t === "down" ? r + 1 : -1}"] [data-action="${t}"]:not(:disabled)`)) == null || d.focus();
  }
  onListChange(e) {
    var t;
    const s = e.target, r = this.rowIndex(s);
    if (!(this.readonly || s == null || r < 0)) {
      if (s.hasAttribute("data-format")) {
        if (s.value === g) {
          this.customFormatRows.add(r), this.renderList(), (t = this.querySelector(`[data-index="${r}"] [data-custom-format]`)) == null || t.focus();
          return;
        }
        this.customFormatRows.delete(r), this.setFormat(r, s.value);
        return;
      }
      if (s.hasAttribute("data-custom-format")) {
        const n = s.value.trim();
        this.setFormat(r, n.length > 0 ? n : "C");
      }
    }
  }
  setFormat(e, s) {
    this.setCurrencies(this.currencies.map((r, t) => t === e ? { ...r, currencyFormat: s } : r));
  }
  setCurrencies(e) {
    this.currencies = e.map((s, r) => ({ ...s, sort: r })), this.renderList(), this.dispatchEvent(new A());
  }
  isAdded(e) {
    return this.currencies.some((s) => s.currencyValue.toLowerCase() === e.toLowerCase());
  }
  openResults() {
    this.readonly || this.searchInput == null || this.resultsList == null || (this.results = I(this.searchInput.value), this.activeResult = Math.max(0, this.results.findIndex((e) => !this.isAdded(e.culture))), this.renderResults(), this.resultsList.hidden = !1, this.searchInput.setAttribute("aria-expanded", "true"));
  }
  closeResults() {
    var e;
    this.resultsList != null && (this.resultsList.hidden = !0), (e = this.searchInput) == null || e.setAttribute("aria-expanded", "false");
  }
  renderResults() {
    var e, s;
    if (this.resultsList != null) {
      if (this.results.length === 0) {
        this.resultsList.innerHTML = '<li class="ekom-currency-none">No match. Try a currency code, a country, or a culture name such as fr-CH.</li>';
        return;
      }
      this.resultsList.innerHTML = this.results.map((r, t) => {
        const n = this.isAdded(r.culture);
        return `
        <li role="option" data-result="${t}" aria-selected="${t === this.activeResult && !n}" aria-disabled="${n}">
          <span class="ekom-currency-code">${p(r.code)}</span>
          <span>${p(r.currencyName)}</span>
          <small>${n ? "Added" : `${p(r.cultureName)} &middot; ${p(r.culture)}`}</small>
        </li>`;
      }).join(""), (s = (e = this.resultsList.querySelector('[aria-selected="true"]')) == null ? void 0 : e.scrollIntoView) == null || s.call(e, { block: "nearest" });
    }
  }
  onSearchKeydown(e) {
    var s, r;
    if (e.key === "Escape") {
      this.closeResults();
      return;
    }
    if (e.key === "ArrowDown" || e.key === "ArrowUp") {
      if (e.preventDefault(), ((s = this.resultsList) == null ? void 0 : s.hidden) !== !1) {
        this.openResults();
        return;
      }
      const t = e.key === "ArrowDown" ? 1 : -1;
      let n = this.activeResult;
      for (let a = 0; a < this.results.length; a += 1)
        if (n = (n + t + this.results.length) % this.results.length, !this.isAdded(this.results[n].culture)) {
          this.activeResult = n;
          break;
        }
      this.renderResults();
      return;
    }
    e.key === "Enter" && (e.preventDefault(), ((r = this.resultsList) == null ? void 0 : r.hidden) === !1 && this.addCurrency(this.results[this.activeResult]));
  }
  onResultMouseDown(e) {
    var r, t;
    e.preventDefault();
    const s = (t = (r = e.target) == null ? void 0 : r.closest) == null ? void 0 : t.call(r, "[data-result]");
    s != null && this.addCurrency(this.results[Number.parseInt(s.getAttribute("data-result") ?? "-1", 10)]);
  }
  addCurrency(e) {
    this.readonly || e == null || this.isAdded(e.culture) || (this.searchInput != null && (this.searchInput.value = ""), this.closeResults(), this.setCurrencies([...this.currencies, { currencyFormat: "C", currencyValue: e.culture, sort: this.currencies.length }]));
  }
  normalizeValue(e) {
    return Array.isArray(e) ? e.filter((s) => s != null && typeof s == "object").map((s, r) => {
      const t = s;
      return {
        currencyFormat: t.currencyFormat ?? "",
        currencyValue: t.currencyValue ?? "",
        sort: t.sort ?? t.Sort ?? r
      };
    }).sort((s, r) => s.sort - r.sort) : [];
  }
}
customElements.define("ekom-currency-picker", P);
export {
  P as EkomCurrencyPickerElement,
  P as default,
  h as describeCulture,
  F as knownCultures,
  T as previewPrice,
  I as searchCultures,
  v as standardFormatDecimals
};
