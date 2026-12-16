var q = Object.defineProperty;
var L = (c, l, t) => l in c ? q(c, l, { enumerable: !0, configurable: !0, writable: !0, value: t }) : c[l] = t;
var d = (c, l, t) => L(c, typeof l != "symbol" ? l + "" : l, t);
import { E as R, P as I, m as p, s as N, e as U, f as D, r as j, a as V, b as z, c as m, d as J, g as _, h as T, i as E, j as w, p as B, k as G, l as H, n as Z, o as Y, q as K, t as W } from "./manager-shared.js";
import { UmbElementMixin as Q } from "@umbraco-cms/backoffice/element-api";
const X = 864e5, k = (c) => c.toISOString().slice(0, 10), v = (c) => /* @__PURE__ */ new Date(`${c}T00:00:00Z`);
function C(c, l) {
  const t = (s) => {
    const e = v(s), i = e.getUTCMonth();
    return e.setUTCFullYear(e.getUTCFullYear() - 1), e.getUTCMonth() !== i && e.setUTCDate(0), k(e);
  };
  return { dateFrom: t(c), dateTo: t(l) };
}
function O(c, l = /* @__PURE__ */ new Date()) {
  const t = new Date(Date.UTC(l.getFullYear(), l.getMonth(), l.getDate())), s = new Date(t);
  return c === "7" && s.setUTCDate(s.getUTCDate() - 6), c === "30" && s.setUTCDate(s.getUTCDate() - 29), c === "month" && s.setUTCDate(1), c === "year" && (s.setUTCMonth(0), s.setUTCDate(1)), { dateFrom: k(s), dateTo: k(t) };
}
function tt(c, l, t, s = /* @__PURE__ */ new Date()) {
  if (t === "") return "";
  const e = ["today", "7", "30", "month", "year"];
  return t && e.includes(t) && e.unshift(t), e.find((i) => {
    const o = O(i, s);
    return o.dateFrom === c && o.dateTo === l;
  }) || "";
}
function et(c, l, t) {
  var n;
  const s = [], e = c.ordersChart.points, i = new Map(l == null ? void 0 : l.revenueChart.points.map((g) => [g.x, Number(g.y || 0)])), o = new Map(l == null ? void 0 : l.ordersChart.points.map((g) => [g.x, Number(g.y || 0)]));
  let a = 0;
  for (; a < e.length; ) {
    const g = e[a].x, u = v(g);
    t === "month" ? (u.setUTCDate(1), u.setUTCMonth(u.getUTCMonth() + 1)) : t === "week" ? u.setUTCDate(u.getUTCDate() + (7 - (u.getUTCDay() + 6) % 7)) : u.setUTCDate(u.getUTCDate() + 1);
    let r = 0, h = 0, y = 0, b = 0;
    do
      r += Number(((n = c.revenueChart.points[a]) == null ? void 0 : n.y) || 0), h += Number(e[a].y || 0), a++;
    while (a < e.length && v(e[a].x).getTime() < u.getTime());
    const P = e[a - 1].x, f = C(g, P);
    if (l)
      for (let x = v(f.dateFrom).getTime(); x <= v(f.dateTo).getTime(); x += X) {
        const A = k(new Date(x));
        y += i.get(A) || 0, b += o.get(A) || 0;
      }
    s.push({
      start: g,
      end: P,
      amount: r,
      orders: h,
      average: h ? r / h : null,
      ...l ? {
        previousStart: f.dateFrom,
        previousEnd: f.dateTo,
        previousAmount: y,
        previousOrders: b,
        previousAverage: b ? y / b : null
      } : {}
    });
  }
  return s;
}
function M(c) {
  const l = c.revenueChart.points.reduce((s, e) => s + Number(e.y || 0), 0), t = c.ordersChart.points.reduce((s, e) => s + Number(e.y || 0), 0);
  return { amount: l, orders: t, average: t ? l / t : null };
}
function F(c, l) {
  if (c == null || l == null) return "No comparison available";
  if (l === 0) return c === 0 ? "No change" : "No prior value";
  const t = (c - l) / Math.abs(l) * 100;
  return `${t > 0 ? "+" : ""}${t.toLocaleString(void 0, { maximumFractionDigits: 1 })}%`;
}
const st = 6e4;
class at extends Q(HTMLElement) {
  constructor() {
    super(...arguments);
    d(this, "api", new R());
    d(this, "pollGate", new I(() => this.api.orderChangeMarker()));
    d(this, "loading", !0);
    d(this, "loadingMostSoldProducts", !1);
    d(this, "error", "");
    d(this, "productError", "");
    d(this, "chartData");
    d(this, "previousData");
    d(this, "chartFilters");
    d(this, "customerInsights");
    d(this, "previousCustomerInsights");
    d(this, "loadingCustomerInsights", !1);
    d(this, "customerInsightsError", "");
    d(this, "insightRequest", 0);
    d(this, "insightAbort");
    d(this, "mostSoldProducts", { products: [], count: 0, totalPages: 0, page: 1 });
    d(this, "pageMostSoldProducts", 1);
    d(this, "resizeObserver");
    d(this, "themeObserver");
    d(this, "themeLoaded", () => this.renderCharts());
    d(this, "chartRequest", 0);
    d(this, "productRequest", 0);
    d(this, "chartAbort");
    d(this, "productAbort");
    d(this, "disposed", !1);
    d(this, "productsVisible", !1);
    d(this, "metric", "amount");
    d(this, "grouping", "day");
    d(this, "compare", !0);
    d(this, "table", !1);
    d(this, "datePreset");
    d(this, "pollingSeconds", 0);
    d(this, "pollingTimer", 0);
    d(this, "polling", !1);
    d(this, "previousLoadedAt", 0);
  }
  setPolling(t) {
    [0, 2, 5, 10, 20, 30].includes(t) && (window.clearInterval(this.pollingTimer), this.pollingSeconds = t, t && (this.pollingTimer = window.setInterval(() => void this.pollAnalytics(), t * 1e3)), this.render());
  }
  flashPolled() {
    const t = this.querySelector(".ekom-polling summary");
    t == null || t.classList.add("just-refreshed"), t == null || t.addEventListener("animationend", (s) => {
      s.target === t && t.classList.remove("just-refreshed");
    }, { once: !0 });
  }
  /** Refreshes the charts only. Customer insights and most-sold products are never polled. */
  async pollAnalytics() {
    if (!this.pollingSeconds || this.polling || this.disposed || document.hidden || this.loading || this.contains(document.activeElement) || this.querySelector('details[open], dialog[open], [role="dialog"]')) return;
    const t = { ...p.filters };
    if (!t.store) return;
    const s = this.chartRequest, e = this.compare, i = JSON.stringify([t, e]);
    this.polling = !0;
    try {
      const a = await this.pollGate.unchanged(i);
      if (this.disposed || !this.pollingSeconds || s !== this.chartRequest || this.loading) return;
      if (a && !this.error && this.chartData && JSON.stringify(t) === JSON.stringify(this.chartFilters)) {
        this.flashPolled();
        return;
      }
    } finally {
      this.polling = !1;
    }
    const o = e && !!this.previousData && Date.now() - this.previousLoadedAt < st && JSON.stringify(t) === JSON.stringify(this.chartFilters);
    this.polling = !0;
    try {
      const [a, n] = await Promise.all([
        this.api.charts(t),
        e ? o ? Promise.resolve(this.previousData) : this.api.charts({ ...t, ...C(t.dateFrom, t.dateTo) }) : Promise.resolve(void 0)
      ]);
      if (this.disposed || !this.pollingSeconds || s !== this.chartRequest || e !== this.compare || JSON.stringify(t) !== JSON.stringify(p.filters) || this.contains(document.activeElement) || this.querySelector('details[open], dialog[open], [role="dialog"]')) return;
      const g = this.error || JSON.stringify([a, n]) !== JSON.stringify([this.chartData, this.previousData]);
      this.chartData = a, this.previousData = n, o || (this.previousLoadedAt = Date.now()), this.chartFilters = t, this.error = "", a.mixedCurrencies && (this.metric = "orders"), g && this.render(), this.pollGate.refreshed(i), this.flashPolled();
    } catch {
    } finally {
      this.polling = !1;
    }
  }
  connectedCallback() {
    var t;
    if (super.connectedCallback(), this.hasAttribute("classic") || (t = this.consumeContext) == null || t.call(this, "umbThemeContext", (s) => {
      s && this.observe(s.theme, (e) => {
        this.toggleAttribute("data-ekom-dark", e === "umb-dark-theme");
      }, "ekom-manager-theme");
    }), this.disposed = !1, this.hasAttribute("classic"))
      for (const s of ["store", "dateFrom", "dateTo"]) {
        const e = this.getAttribute(s.toLowerCase());
        e && (p.filters[s] = e);
      }
    this.render(), this.resizeObserver = new ResizeObserver(() => this.renderCharts()), this.resizeObserver.observe(this), typeof MutationObserver < "u" && (this.themeObserver = new MutationObserver(() => this.renderCharts()), this.themeObserver.observe(document.head, { childList: !0, subtree: !0, attributes: !0, attributeFilter: ["href"] }), document.head.addEventListener("load", this.themeLoaded, !0)), this.initialize();
  }
  disconnectedCallback() {
    var t, s, e, i, o;
    this.disposed = !0, window.clearInterval(this.pollingTimer), this.pollingSeconds = 0, this.chartRequest++, this.productRequest++, this.insightRequest++, (t = this.chartAbort) == null || t.abort(), (s = this.productAbort) == null || s.abort(), (e = this.insightAbort) == null || e.abort(), (i = this.resizeObserver) == null || i.disconnect(), this.resizeObserver = void 0, (o = this.themeObserver) == null || o.disconnect(), typeof document < "u" && document.head.removeEventListener("load", this.themeLoaded, !0), super.disconnectedCallback();
  }
  get currency() {
    var t;
    return this.currencyFor(((t = this.chartFilters) == null ? void 0 : t.currency) || p.filters.currency);
  }
  currencyFor(t) {
    return N(p.stores.find((s) => {
      var e;
      return s.alias === (((e = this.chartFilters) == null ? void 0 : e.store) || p.filters.store);
    }), t);
  }
  async initialize() {
    var t;
    try {
      const [s, e, i] = await Promise.all([this.api.statusList(), this.api.stores(), this.hasAttribute("classic") ? Promise.resolve(!1) : this.api.printingEnabled()]);
      if (p.printingEnabled = i, this.disposed) return;
      p.statusList = s || [], p.stores = e || [], p.stores.some((o) => o.alias === p.filters.store) || (p.filters.store = ((t = p.stores[0]) == null ? void 0 : t.alias) || ""), this.hasAttribute("classic") || U(), await this.loadAnalytics();
    } catch (s) {
      if (this.disposed) return;
      this.error = $(s, "Unable to load Analytics."), this.loading = !1, this.render();
    }
  }
  async loadAnalytics() {
    await Promise.all([this.loadCharts(), this.loadCustomerInsights(), this.productsVisible ? this.loadMostSoldProducts() : Promise.resolve()]);
  }
  /** Loaded beside the charts, never with them: the charts must not wait for this slower query. */
  async loadCustomerInsights() {
    var i;
    const t = ++this.insightRequest;
    (i = this.insightAbort) == null || i.abort();
    const s = this.insightAbort = new AbortController(), e = { ...p.filters };
    if (this.customerInsights = void 0, this.previousCustomerInsights = void 0, this.customerInsightsError = "", this.loadingCustomerInsights = !!e.store, this.updateCustomerInsights(), !!e.store)
      try {
        const [o, a] = await Promise.all([
          this.api.customerInsights(e, s.signal),
          this.compare ? this.api.customerInsights({ ...e, ...C(e.dateFrom, e.dateTo) }, s.signal) : Promise.resolve(void 0)
        ]);
        if (t !== this.insightRequest || this.disposed) return;
        this.customerInsights = o, this.previousCustomerInsights = a;
      } catch (o) {
        t === this.insightRequest && !this.disposed && (this.customerInsightsError = $(o, "Unable to load customer insights."));
      } finally {
        t === this.insightRequest && !this.disposed && (this.loadingCustomerInsights = !1, this.updateCustomerInsights());
      }
  }
  /** Redraws the insights alone, so a late answer does not take focus or close an open menu. */
  updateCustomerInsights() {
    const t = this.querySelector("[data-customer-insights]");
    t && (t.innerHTML = this.renderCustomerInsights(), this.bindCustomerInsightEvents());
  }
  bindCustomerInsightEvents() {
    var t;
    (t = this.querySelector("[data-insights-retry]")) == null || t.addEventListener("click", () => void this.loadCustomerInsights());
  }
  async loadCharts() {
    var i;
    const t = ++this.chartRequest;
    (i = this.chartAbort) == null || i.abort();
    const s = this.chartAbort = new AbortController(), e = { ...p.filters };
    if (e.store || (this.chartData = void 0, this.previousData = void 0), this.error = "", this.loading = !!e.store, this.render(), !!e.store)
      try {
        const o = this.compare ? { ...e, ...C(e.dateFrom, e.dateTo) } : void 0, [a, n] = await Promise.all([
          this.api.charts(e, s.signal),
          o ? this.api.charts(o, s.signal) : Promise.resolve(void 0)
        ]);
        if (t !== this.chartRequest || this.disposed) return;
        this.chartData = a, this.previousData = n, this.previousLoadedAt = Date.now(), this.chartFilters = e, a.mixedCurrencies && (this.metric = "orders");
      } catch (o) {
        if (t !== this.chartRequest || this.disposed) return;
        this.chartData = void 0, this.previousData = void 0, this.error = $(o, "Unable to load charts.");
      } finally {
        t === this.chartRequest && !this.disposed && (this.loading = !1, this.render());
      }
  }
  async loadMostSoldProducts() {
    var i;
    const t = ++this.productRequest;
    (i = this.productAbort) == null || i.abort();
    const s = this.productAbort = new AbortController(), e = { ...p.filters };
    if (this.mostSoldProducts = { products: [], count: 0, totalPages: 0, page: this.pageMostSoldProducts }, this.productError = "", this.loadingMostSoldProducts = !!e.store, this.render(), !!e.store)
      try {
        const o = await this.api.mostSoldProducts(e, this.pageMostSoldProducts, 20, s.signal);
        if (t !== this.productRequest || this.disposed) return;
        this.mostSoldProducts = { ...o, products: o.products || [] }, this.pageMostSoldProducts = o.page || this.pageMostSoldProducts;
      } catch (o) {
        t === this.productRequest && !this.disposed && (this.productError = $(o, "Unable to load products."));
      } finally {
        t === this.productRequest && !this.disposed && (this.loadingMostSoldProducts = !1, this.render());
      }
  }
  get buckets() {
    return this.chartData ? et(this.chartData, this.previousData, this.grouping) : [];
  }
  get comparisonMoneyAvailable() {
    var t, s;
    return !!this.previousData && !((t = this.chartData) != null && t.mixedCurrencies) && !this.previousData.mixedCurrencies && (!((s = this.chartData) != null && s.currency) || !this.previousData.currency || this.chartData.currency === this.previousData.currency);
  }
  amount(t) {
    var e, i, o, a, n;
    if (t == null || (e = this.chartData) != null && e.mixedCurrencies) return "—";
    const s = ((i = this.chartData) == null ? void 0 : i.currency) || ((o = this.previousData) == null ? void 0 : o.currency);
    return !s || s === ((a = this.currency) == null ? void 0 : a.currencyValue) || s === ((n = this.currency) == null ? void 0 : n.isoCurrencySymbol) ? D(t, this.currency) : /^[A-Z]{3}$/.test(s) ? D(t, this.currencyFor(s)) : `${t.toLocaleString(void 0, { maximumFractionDigits: 2 })} ${s}`;
  }
  label(t) {
    return t === "orders" ? "Orders" : t === "average" ? "Average order value" : "Order amount";
  }
  value(t, s = this.metric) {
    return s === "orders" ? t == null ? "—" : t.toLocaleString() : this.amount(t);
  }
  previousValue(t) {
    return this.metric === "orders" ? t.previousOrders : this.metric === "average" ? t.previousAverage : t.previousAmount;
  }
  range(t, s) {
    const e = (i) => i && E() ? w(i.slice(0, 10)) : i || "";
    return t === s ? e(t) : `${e(t)} – ${e(s)}`;
  }
  render() {
    const t = p.filters, s = tt(t.dateFrom, t.dateTo, this.datePreset);
    j(this, `<style>${V}${this.hasAttribute("classic") ? `
      ekom-analytics-section-view { display:block;color:var(--uui-color-text,#20232e) }
      .analytics {background:var(--uui-color-background,#f3f4f7);min-height:80vh}
      .analytics .card {background:var(--uui-color-surface,#fff);border:1px solid #dfe2e8;border-radius:10px;padding:18px;text-align:left;box-shadow:none}
      .analytics .analytics-main {margin-top:18px}
      .analytics h3 {margin:0;font-size:16px}
      .analytics button:disabled {opacity:.5;cursor:default}
      .analytics-toolbar {display:flex;flex-wrap:wrap;gap:12px;align-items:end;margin-bottom:18px}
      .analytics-toolbar label {display:grid;gap:5px;font-size:12px}
      .analytics-toolbar input,.analytics-toolbar select,.analytics-toolbar button,.analytics-table button {font:inherit;padding:8px 12px;border:1px solid #dfe2e8;border-radius:6px;background:var(--uui-color-surface,#fff);color:inherit}
      .analytics-toolbar button {cursor:pointer}
      .analytics-toolbar button[aria-pressed=true] {background:#e7f1ed;border-color:#26795c}
      .analytics-summary {display:grid;grid-template-columns:repeat(auto-fit,minmax(180px,1fr));gap:12px;margin:18px 0}
      .analytics-summary .card > span:first-child {display:block;color:#646b7c;font-size:12px;margin-bottom:8px}
      .analytics-summary strong {display:block;font-size:23px;margin:0 0 8px}
      .analytics-muted {color:#70778a;font-size:12px;line-height:1.5}
      .analytics-table-wrap {overflow:auto;max-height:520px}
      .analytics-table {width:100%;border-collapse:collapse}
      .analytics-table th,.analytics-table td {text-align:left;padding:15px 10px;border-bottom:1px solid #e8e9ed;white-space:nowrap}
      .analytics-table th {position:sticky;top:0;background:var(--uui-color-surface,#fff);font-size:11px;text-transform:uppercase;letter-spacing:.07em;color:#70778a}
      .analytics-main {padding:22px}
      .analytics-insight-grid {display:grid;grid-template-columns:repeat(auto-fit,minmax(280px,1fr));gap:18px}
      .analytics-time-bars {display:grid;gap:8px;margin-top:16px}
      .analytics-hour-bars {grid-template-columns:repeat(auto-fit,minmax(150px,1fr));gap:10px 18px}
      .analytics-time-row {display:grid;grid-template-columns:64px 1fr 32px;align-items:center;gap:8px;font-size:12px}
      .analytics-time-track {height:8px;background:#edf2f0;border-radius:4px;overflow:hidden}
      .analytics-time-track span {display:block;height:100%;background:#25765c;border-radius:4px}
      .analytics-spinner {display:inline-block;width:14px;height:14px;margin-right:8px;border:2px solid #dfe2e8;border-top-color:#25765c;border-radius:50%;animation:analytics-spin 1s linear infinite}
      @keyframes analytics-spin {to {transform:rotate(360deg)}}
      @media (prefers-reduced-motion:reduce) {.analytics-spinner {animation:none}}
    ` : ""}</style>${this.hasAttribute("classic") ? "" : '<link rel="stylesheet" href="/App_Plugins/Ekom/dist/manager-layout.css"><link rel="stylesheet" href="/App_Plugins/Ekom/dist/analytics-layout.css">'}<section class="ekmManager analytics ekom-design" aria-busy="${this.loading}"><div class="ekmManager__body">${this.hasAttribute("classic") ? "" : z("analytics")}
      <div class="analytics-toolbar ekom-shared-filters">
        ${this.hasAttribute("classic") ? `<label>Store<select data-field="store">${p.stores.map((e) => `<option value="${m(e.alias)}" ${e.alias === t.store ? "selected" : ""}>${m(e.title)}</option>`).join("")}</select></label>` : ""}
        ${this.hasAttribute("classic") ? `        <label>Date From<input type="date" data-field="dateFrom" value="${m(t.dateFrom)}"></label>
        <label>Date To<input type="date" data-field="dateTo" value="${m(t.dateTo)}"></label>
        <label>Date preset<select data-preset><option value="">Custom range</option>${[["today", "Today"], ["7", "Last 7 days"], ["30", "Last 30 days"], ["month", "This month"], ["year", "This year"]].map(([e, i]) => `<option value="${e}" ${s === e ? "selected" : ""}>${i}</option>`).join("")}</select></label>
` : J()}
        ${this.hasAttribute("classic") ? `<label><span>Comparison</span><span><input type="checkbox" data-compare ${this.compare ? "checked" : ""}> Same dates last year</span></label><button data-refresh>Refresh</button>` : ""}
      </div>
      ${this.hasAttribute("classic") ? "" : `<div class="analytics-comparison-actions">
        <label class="analytics-compare"><input type="checkbox" data-compare ${this.compare ? "checked" : ""}><span>Compare to same dates last year</span></label>
        <details class="ekom-polling${this.pollingSeconds ? " is-active" : ""}"><summary aria-label="Analytics polling"><svg aria-hidden="true" width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M21 12a9 9 0 1 1-3-6.7"></path><path d="M21 3v6h-6"></path></svg><span>${this.pollingSeconds ? `Polling every ${this.pollingSeconds}s` : "Polling off"}</span><span aria-hidden="true">⌄</span></summary><div class="ekom-poll-options" role="group" aria-label="Polling interval">${[0, 2, 5, 10, 20, 30].map((e) => `<button type="button" data-poll-seconds="${e}" aria-pressed="${e === this.pollingSeconds}"><span aria-hidden="true">•</span>${e ? `Every ${e} seconds` : "Off"}</button>`).join("")}</div></details>
      </div>`}
      ${this.error ? `<p role="alert">${m(this.error)}</p>` : ""}
      ${this.loading ? _("Analytics", 3, 300) : t.store ? "" : "<p>No accessible stores.</p>"}
      ${this.chartData && !this.loading ? `${this.renderAnalytics()}<div data-customer-insights style="display:contents">${this.renderCustomerInsights()}</div>` : ""}
      <div class="card analytics-main analytics-products" ${this.loading ? "hidden" : ""}><div class="analytics-toolbar"><h3>Most Sold Products</h3><button data-products>${this.productsVisible ? "Hide products" : "Load product breakdown"}</button></div>
        <p class="analytics-muted">Fetch the most sold products for the selected store and dates. This may take a minute for larger date ranges. Totals include VAT and discounts, excluding shipping and payment fees.</p>
        ${this.productsVisible ? `${this.productError ? `<p role="alert">${m(this.productError)}</p><button data-product-retry>Retry products</button>` : ""}${this.loadingMostSoldProducts ? T("Calculating…") : this.renderMostSoldProducts()}` : ""}
      </div>
    </div></section>`), this.bindEvents(), this.renderCharts();
  }
  displayRange(t, s) {
    return !t || !s ? "" : E() ? `${w(t.slice(0, 10))} – ${w(s.slice(0, 10))}` : new Intl.DateTimeFormat("en-GB", { day: "numeric", month: "short", year: "numeric", timeZone: "UTC" }).formatRange(/* @__PURE__ */ new Date(`${t.slice(0, 10)}T00:00:00Z`), /* @__PURE__ */ new Date(`${s.slice(0, 10)}T00:00:00Z`));
  }
  renderAnalytics() {
    var e, i, o, a;
    const t = M(this.chartData), s = this.previousData ? M(this.previousData) : void 0;
    return `<div class="analytics-summary">${["amount", "orders", "average"].map((n) => `<div class="card"><span>${this.label(n)}</span><strong>${m(this.value(t[n], n))}</strong><span class="analytics-muted">${s && (n === "orders" || this.comparisonMoneyAvailable) ? m(F(t[n], s[n])) + " vs same dates last year" : this.compare ? "No monetary comparison available" : "Selected period"}</span></div>`).join("")}</div>
      <p class="analytics-muted">Order amount is the recorded charged amount, after gift cards; it is not refund-adjusted revenue. Dates use ${this.chartData.dateBasis === "PaidDate" ? "payment date" : "order creation date"}, matching Orders.</p>
      ${this.chartData.mixedCurrencies ? '<p role="status">This period contains multiple currencies. Monetary totals are hidden to avoid combining different currencies.</p>' : ""}
      ${this.previousData && !this.comparisonMoneyAvailable ? '<p class="analytics-muted">Monetary comparison is unavailable across different or mixed currencies.</p>' : ""}
      <div class="card analytics-main"><div class="analytics-toolbar">
        <div class="analytics-metrics">${["amount", "orders", "average"].map((n) => `<button data-metric="${n}" aria-pressed="${this.metric === n}" ${n !== "orders" && this.chartData.mixedCurrencies ? "disabled" : ""}>${this.label(n)}</button>`).join("")}</div>
        <label class="analytics-grouping">Group by<select data-grouping>${[["day", "Daily"], ["week", "Weekly"], ["month", "Monthly"]].map(([n, g]) => `<option value="${n}" ${this.grouping === n ? "selected" : ""}>${g}</option>`).join("")}</select></label>
        <button data-table aria-pressed="${this.table}">${this.table ? "Show chart" : "Show data table"}</button><button data-csv>Download CSV</button>
      </div>
      <p class="analytics-muted">${this.previousData ? `Solid: ${m(this.displayRange((e = this.chartFilters) == null ? void 0 : e.dateFrom, (i = this.chartFilters) == null ? void 0 : i.dateTo))}. Dashed: ${m(this.displayRange((o = this.previousData.ordersChart.points[0]) == null ? void 0 : o.x, (a = this.previousData.ordersChart.points.at(-1)) == null ? void 0 : a.x))}. Comparison buckets cover the same number of days.` : "Selected period."} Grouped ${this.grouping === "month" ? "monthly" : this.grouping === "week" ? "weekly" : "daily"}.</p>
      ${this.table ? this.renderTable() : `<div class="analytics-chart-frame" style="height:${this.hasAttribute("classic") ? 360 : 266}px"><canvas id="analytics-chart" style="width:100%;height:100%" role="img" aria-label="${this.label(this.metric)} over time. Use Show data table for exact values and order links."></canvas></div><div class="analytics-legend"><span><i></i>This period</span>${this.previousData ? '<span><i class="previous"></i>Same dates last year</span>' : ""}<span>Click a bucket to open its orders</span></div>`}
      </div>`;
  }
  renderCustomerInsights() {
    var g;
    if (this.loadingCustomerInsights) return `<div class="card analytics-main"><h3>Customer insights</h3>${T("Calculating customer insights…")}</div>`;
    if (this.customerInsightsError) return `<div class="card analytics-main"><h3>Customer insights</h3><p role="alert">${m(this.customerInsightsError)}</p><button data-insights-retry>Retry customer insights</button></div>`;
    const t = this.customerInsights;
    if (!t) return "";
    const s = this.previousCustomerInsights, e = [
      ["Unique purchasing customers", t.uniqueCustomers, s == null ? void 0 : s.uniqueCustomers, !1],
      ["First-time buyers", t.newCustomers, s == null ? void 0 : s.newCustomers, !1],
      ["Returning customer rate", t.returningCustomerRate, s == null ? void 0 : s.returningCustomerRate, !0]
    ], i = ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"], o = i.map((u, r) => t.orderTimes.filter((h) => h.weekday === r).reduce((h, y) => h + y.orders, 0)), a = Array.from({ length: 24 }, (u, r) => t.orderTimes.filter((h) => h.hour === r).reduce((h, y) => h + y.orders, 0)), n = (u, r) => u.map((h, y) => `<div class="analytics-time-row" tabindex="0" data-tooltip="${h}: ${r[y]} orders" aria-label="${h}: ${r[y]} orders"><span>${h}</span><div class="analytics-time-track" aria-hidden="true"><span style="width:${100 * r[y] / Math.max(1, ...r)}%"></span></div><span>${r[y]}</span></div>`).join("");
    return `<div class="analytics-summary">${e.map(([u, r, h, y]) => `<div class="card"><span>${u}</span><strong>${r == null ? "—" : m(r.toLocaleString(void 0, { maximumFractionDigits: y ? 1 : 0 })) + (y ? "%" : "")}</strong><span class="analytics-muted">${s ? y ? r == null || h == null ? "No comparison available" : `${(r - h).toLocaleString(void 0, { maximumFractionDigits: 1, signDisplay: "always" })} percentage points vs same dates last year` : `${F(r, h ?? null)} vs same dates last year` : "Selected period"}</span></div>`).join("")}</div>
      <div class="card analytics-main analytics-purchases"><h3>New and returning purchases</h3>
        <div class="analytics-table-wrap"><table class="analytics-table"><thead><tr><th>Purchase type</th><th>Buyers</th><th>Orders</th><th>Order amount</th></tr></thead><tbody>
          <tr><td>First purchase</td><td>${t.newCustomers}</td><td>${t.firstOrders}</td><td>${m(this.amount(t.firstOrderAmount))}</td></tr>
          <tr><td>Repeat purchase</td><td>${t.returningCustomers}</td><td>${t.repeatOrders}</td><td>${m(this.amount(t.repeatOrderAmount))}</td></tr>
        </tbody></table></div>
      </div>
      <div class="analytics-insight-grid">
        <div class="card analytics-main"><div class="analytics-chart-heading"><h3>Orders by weekday</h3><span>By creation day</span></div><div class="analytics-time-bars">${n(i, o)}</div></div>
        ${(g = this.hasAttribute) != null && g.call(this, "classic") ? `<div class="card analytics-main"><h3>Orders by hour</h3><p class="analytics-muted">Recorded creation time, 00–23. No timezone conversion. Totals are counts, not averages per hour.</p><div class="analytics-time-bars analytics-hour-bars">${n(a.map((u, r) => String(r).padStart(2, "0") + ":00"), a)}</div></div>` : `<div class="card analytics-main"><div class="analytics-chart-heading"><h3>Orders by hour</h3><span>${Math.max(...a) > 0 ? `Peak ${String(a.indexOf(Math.max(...a))).padStart(2, "0")}:00` : "No orders"}</span></div><div class="analytics-hour-columns">${a.map((u, r) => `<div class="analytics-hour-column" tabindex="0" data-tooltip="${String(r).padStart(2, "0")}:00: ${u} orders" aria-label="${String(r).padStart(2, "0")}:00: ${u} orders"><span class="analytics-hour-value">${u || ""}</span><span class="analytics-hour-bar" style="height:${130 * u / Math.max(1, ...a)}px"></span><span class="analytics-hour-label">${r % 3 === 0 ? String(r).padStart(2, "0") : ""}</span></div>`).join("")}</div></div>`}

      </div>`;
  }
  renderTable() {
    return `<div class="analytics-table-wrap"><table class="analytics-table"><thead><tr><th>Period</th><th>Orders</th><th>Order amount</th><th>Average order</th>${this.previousData ? `<th>Same dates last year</th><th>Previous ${this.label(this.metric).toLowerCase()}</th>` : ""}<th>Details</th></tr></thead><tbody>${this.buckets.map((t, s) => `<tr><td>${m(this.range(t.start, t.end))}</td><td>${t.orders}</td><td>${m(this.amount(t.amount))}</td><td>${m(this.amount(t.average))}</td>${this.previousData ? `<td>${m(this.range(t.previousStart, t.previousEnd))}</td><td>${m(this.metric === "orders" || this.comparisonMoneyAvailable ? this.value(this.previousValue(t)) : "—")}</td>` : ""}<td><button data-orders="${s}">Open orders</button></td></tr>`).join("")}</tbody></table></div>`;
  }
  renderMostSoldProducts() {
    return this.mostSoldProducts.products.length ? `
      <div class="umb-table">
        <div class="umb-table-head"><div class="umb-table-row"><div class="umb-table-cell">Product</div><div class="umb-table-cell">Sku</div><div class="umb-table-cell">Quantity</div><div class="umb-table-cell">Total</div></div></div>
        <div class="umb-table-body">
          ${this.mostSoldProducts.products.map((t) => `<div class="umb-table-row"><div class="umb-table-cell">${m(S(t, "title", "productTitle", "name"))}</div><div class="umb-table-cell">${m(S(t, "sku", "productSku"))}</div><div class="umb-table-cell">${m(S(t, "productCount", "quantity", "count"))}</div><div class="umb-table-cell">${m(D(Number(S(t, "total")), this.currency))}</div></div>`).join("")}
        </div>
      </div>
      ${this.mostSoldProducts.totalPages > 1 ? this.renderMostSoldProductsPagination() : ""}
    ` : "<p>No products found.</p>";
  }
  renderMostSoldProductsPagination() {
    return `
      <div class="pagination">
        <ul>
          ${B(this.pageMostSoldProducts, this.mostSoldProducts.totalPages).map((t) => {
      const s = Number(String(t).replace("...", ""));
      return `<li class="${s === this.pageMostSoldProducts ? "active" : ""}"><button type="button" data-action="set-most-sold-page" data-page="${s}" ${s === this.pageMostSoldProducts ? "disabled" : ""}>${m(t)}</button></li>`;
    }).join("")}
        </ul>
      </div>
    `;
  }
  renderCharts() {
    var a;
    const t = this.querySelector("#analytics-chart");
    if (!t || !this.chartData || this.table) return;
    const s = this.buckets, e = this.chartData.currency || ((a = this.previousData) == null ? void 0 : a.currency), i = e && /^[A-Z]{3}$/.test(e) ? this.currencyFor(e) : this.currency, o = this.previousData && (this.metric === "orders" || this.comparisonMoneyAvailable) ? { labels: [], points: s.map((n) => ({ x: this.range(n.previousStart, n.previousEnd), y: this.previousValue(n) })) } : void 0;
    G(t, { labels: [], points: s.map((n) => ({ x: this.range(n.start, n.end), y: n[this.metric] })) }, getComputedStyle(t).getPropertyValue("--ekom-accent").trim() || "#10694a", {
      templateStyle: !this.hasAttribute("classic"),
      formatAxisValue: (n) => n.toLocaleString(void 0, { notation: "compact", maximumFractionDigits: 1 }).replace("K", "k"),
      formatLabel: (n) => W(String(s[n].start).slice(0, 10), this.grouping === "month" ? "month" : "monthDay"),
      currency: this.metric === "orders" ? void 0 : i,
      integer: this.metric === "orders",
      comparison: o,
      formatValue: (n) => this.value(n),
      columnHover: !0,
      onSelect: (n) => this.openOrders(n)
    });
  }
  changedFilters() {
    this.pageMostSoldProducts = 1, this.dispatchEvent(new CustomEvent("analytics-filters-changed", { bubbles: !0, detail: { store: p.filters.store, dateFrom: p.filters.dateFrom, dateTo: p.filters.dateTo } })), this.loadAnalytics();
  }
  openOrders(t) {
    const s = this.buckets[t];
    if (!s || !this.chartFilters) return;
    const e = { ...this.chartFilters, dateFrom: s.start, dateTo: s.end };
    for (const i of ["query", "paymentProvider", "shippingProvider", "couponCode", "giftcardCode", "productSku", "trackingSource", "trackingMedium", "trackingCampaign", "trackingTerm", "trackingContent", "trackingClickId"]) e[i] = "";
    if (Object.assign(e, { orderStatus: H, paymentStatus: "", fulfillmentStatus: "" }), Object.assign(p.filters, e), this.hasAttribute("classic")) {
      const { paymentStatus: i, fulfillmentStatus: o, ...a } = e;
      this.dispatchEvent(new CustomEvent("analytics-open-orders", { bubbles: !0, detail: { ...a, orderStatus: Z } }));
    } else {
      const i = new URLSearchParams({ analyticsDrill: "1", store: e.store, currency: e.currency || "", start: e.dateFrom, end: e.dateTo }), o = document.createElement("a");
      o.href = location.pathname.replace(/\/analytics\/?$/, "/orders") + "?" + i, this.appendChild(o), o.click(), o.remove();
    }
  }
  exportCsv() {
    var e, i, o;
    const t = [["From", "To", "Orders", "Order amount", "Average order", "Currency", "Previous from", "Previous to", "Previous orders", "Previous amount", "Previous average"]];
    for (const a of this.buckets) t.push([a.start, a.end, String(a.orders), (e = this.chartData) != null && e.mixedCurrencies ? "" : String(a.amount), (i = this.chartData) != null && i.mixedCurrencies || a.average == null ? "" : String(a.average), ((o = this.chartData) == null ? void 0 : o.currency) || "", a.previousStart || "", a.previousEnd || "", a.previousOrders == null ? "" : String(a.previousOrders), this.comparisonMoneyAvailable ? String(a.previousAmount ?? "") : "", this.comparisonMoneyAvailable ? String(a.previousAverage ?? "") : ""]);
    const s = t.map((a) => a.map((n) => '"' + n.replaceAll('"', '""') + '"').join(",")).join(`\r
`);
    Y(new Blob(["\uFEFF", s], { type: "text/csv;charset=utf-8" }), "analytics.csv");
  }
  bindEvents() {
    var t, s, e, i, o, a, n, g, u;
    this.hasAttribute("classic") || K(this, () => {
      this.datePreset = void 0, this.changedFilters();
    }), this.querySelectorAll("[data-field]").forEach((r) => r.addEventListener("change", () => {
      const h = r.dataset.field;
      (h === "dateFrom" || h === "dateTo") && (this.datePreset = void 0), p.filters[h] = r.value, this.changedFilters();
    })), (t = this.querySelector("[data-preset]")) == null || t.addEventListener("change", (r) => {
      const h = r.target.value;
      this.datePreset = h, h ? (Object.assign(p.filters, O(h)), this.changedFilters()) : this.render();
    }), (s = this.querySelector("[data-compare]")) == null || s.addEventListener("change", () => {
      this.compare = !this.compare, this.loadCharts(), this.loadCustomerInsights();
    }), (e = this.querySelector("[data-grouping]")) == null || e.addEventListener("change", (r) => {
      this.grouping = r.target.value, this.render();
    }), this.querySelectorAll("[data-metric]").forEach((r) => r.addEventListener("click", () => {
      this.metric = r.dataset.metric, this.render();
    })), (i = this.querySelector("[data-table]")) == null || i.addEventListener("click", () => {
      this.table = !this.table, this.render();
    }), (o = this.querySelector("[data-csv]")) == null || o.addEventListener("click", () => this.exportCsv()), this.querySelectorAll("[data-poll-seconds]").forEach((r) => r.addEventListener("click", () => this.setPolling(Number(r.dataset.pollSeconds)))), (a = this.querySelector(".ekom-polling")) == null || a.addEventListener("keydown", (r) => {
      var y;
      if (r.key !== "Escape") return;
      const h = r.currentTarget;
      h.open = !1, (y = h.querySelector("summary")) == null || y.focus(), r.stopPropagation();
    }), (n = this.querySelector("[data-refresh]")) == null || n.addEventListener("click", () => void this.loadAnalytics()), this.querySelectorAll("[data-orders]").forEach((r) => r.addEventListener("click", () => this.openOrders(Number(r.dataset.orders)))), (g = this.querySelector("[data-products]")) == null || g.addEventListener("click", () => {
      var r;
      this.productsVisible = !this.productsVisible, this.productsVisible ? this.loadMostSoldProducts() : (this.productRequest++, (r = this.productAbort) == null || r.abort(), this.render());
    }), (u = this.querySelector("[data-product-retry]")) == null || u.addEventListener("click", () => void this.loadMostSoldProducts()), this.bindCustomerInsightEvents(), this.querySelectorAll('[data-action="set-most-sold-page"]').forEach((r) => r.addEventListener("click", () => {
      this.pageMostSoldProducts = Number(r.dataset.page), this.loadMostSoldProducts();
    }));
  }
}
function S(c, ...l) {
  for (const t of l) if (c[t] != null) return c[t];
  return "";
}
function $(c, l) {
  return c instanceof Error ? c.message : l;
}
customElements.define("ekom-analytics-section-view", at);
export {
  at as EkomAnalyticsSectionViewElement,
  at as default
};
