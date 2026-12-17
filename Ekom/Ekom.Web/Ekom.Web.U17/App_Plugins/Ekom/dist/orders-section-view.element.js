var ke = Object.defineProperty;
var $e = (s, p, e) => p in s ? ke(s, p, { enumerable: !0, configurable: !0, writable: !0, value: e }) : s[p] = e;
var u = (s, p, e) => $e(s, typeof p != "symbol" ? p + "" : p, e);
import { E as we, P as Se, m as v, B as q, l as X, e as Oe, C as G, r as Ee, a as Le, c as d, b as Ce, D as Ie, d as Ae, F as $, w as R, A as T, x as Pe, y as ee, z as Re, G as te, q as Te, H as xe, o as qe, u as re, v as Y, i as De } from "./manager-shared.js";
import { UmbElementMixin as _e } from "@umbraco-cms/backoffice/element-api";
import { UMB_NOTIFICATION_CONTEXT as Fe } from "@umbraco-cms/backoffice/notification";
const z = ["NotStarted", "Pending", "Authorized", "Paid", "PartiallyPaid", "Failed", "PartiallyRefunded", "Refunded", "Voided"], B = ["Unfulfilled", "Picking", "Picked", "Packed", "PartiallyFulfilled", "Fulfilled"];
function ie(s) {
  if (!s || s.requiresReview) return "";
  const { orderStatus: p, paymentStatus: e, fulfillmentStatus: t } = s;
  return p === "Closed" && (e !== "Paid" || t !== "Fulfilled") ? "This order is closed. Check the payment and fulfillment details." : p === "Cancelled" && e === "Paid" ? "This cancelled order is still marked paid. Check whether a refund is needed." : p === "Draft" && e === "Paid" ? "This paid draft still needs review. Check the payment and reservations before opening it." : t === "Fulfilled" && e !== "Paid" ? "This order is fulfilled without a paid status. Check the payment details." : p === "Open" && e === "NotStarted" ? "Payment has not started for this open order. Check the payment before processing it." : "";
}
const Me = [
  { key: "customerName", label: "Name", property: "name" },
  { key: "customerEmail", label: "Email", property: "email" },
  { key: "customerAddress", label: "Address", property: "address" },
  { key: "customerApartment", label: "Apartment", property: "apartment" },
  { key: "customerCity", label: "City", property: "city" },
  { key: "customerCountry", label: "Country", property: "country" },
  { key: "customerZipCode", label: "Zipcode", property: "zipCode" },
  { key: "customerPhone", label: "Phone", property: "phone" }
], Ne = [
  { key: "shippingName", label: "Name", property: "name" },
  { key: "shippingEmail", label: "Email", property: "email" },
  { key: "shippingAddress", label: "Address", property: "address" },
  { key: "shippingApartment", label: "Apartment", property: "apartment" },
  { key: "shippingCity", label: "City", property: "city" },
  { key: "shippingCountry", label: "Country", property: "country" },
  { key: "shippingZipCode", label: "Zipcode", property: "zipCode" },
  { key: "shippingPhone", label: "Phone", property: "phone" }
], Ue = 180, se = 1, ae = 2;
class je extends _e(HTMLElement) {
  constructor() {
    super(...arguments);
    u(this, "api", new we());
    u(this, "pollGate", new Se(() => this.api.orderChangeMarker()));
    u(this, "notificationContext");
    u(this, "result", { orders: [], count: 0, totalPages: 0 });
    u(this, "page", 1);
    u(this, "loading", !0);
    u(this, "orderOpening", !1);
    u(this, "pendingListKey", "");
    u(this, "shownListKey");
    u(this, "error", "");
    u(this, "config");
    u(this, "configError", "");
    u(this, "notifyOrderStatusOverride");
    u(this, "searchTimer", 0);
    u(this, "pollingSeconds", 0);
    u(this, "pollingTimer", 0);
    u(this, "overlay", "");
    u(this, "reviews", []);
    u(this, "activeReview");
    u(this, "reviewSaving", !1);
    u(this, "reviewError", "");
    u(this, "reviewComment", "");
    u(this, "reviewResolved", !0);
    u(this, "orderTab", "order");
    u(this, "stateSaving", !1);
    u(this, "orderListRequest");
    u(this, "viewCounts", {});
    /** The column whose status filter is open, so it stays open while its choices reload the list. */
    u(this, "openColumnFilter", "");
    u(this, "returnFocusOrderId");
    u(this, "orderListScroll");
    u(this, "selectedOrder");
    u(this, "orderLogs", []);
    u(this, "orderPayments", null);
    u(this, "orderShipments", null);
    u(this, "shipmentTrackingEditorOpen", !1);
    u(this, "shipmentTrackingSaving", !1);
    u(this, "shipmentTrackingNumber", "");
    u(this, "shipmentTrackingUrl", "");
    u(this, "orderLogsLoading", !1);
    u(this, "orderLogsError", !1);
    u(this, "activityLogExpandedIndexes", /* @__PURE__ */ new Set());
    u(this, "orderActions", []);
    u(this, "orderActionsLoading", !1);
    u(this, "orderActionsError", !1);
    u(this, "executingActionKey", "");
    u(this, "orderRequestId", 0);
    u(this, "lockRequestId", 0);
    u(this, "orderLockStatus");
    u(this, "releasingOrderLock", !1);
    u(this, "orderLockWarning", "");
    u(this, "orderLockReleaseError", "");
    u(this, "orderLockLoading", !1);
    u(this, "orderLockError", !1);
    u(this, "recoveryAttempts");
    u(this, "recoveryLoading", !1);
    u(this, "recoveryError", !1);
    u(this, "recoveryRequestId", 0);
    u(this, "recoveryOperation", "");
    u(this, "recoveryMessage", "");
    u(this, "recoveryActionError", "");
    u(this, "recoveryRefreshError", !1);
    u(this, "recoveryScrollTop");
    u(this, "customerEditorOpen", !1);
    u(this, "customerSaving", !1);
    u(this, "customerEditModel");
    u(this, "orderLineEditorOpen", !1);
    u(this, "orderLineSaving", !1);
    u(this, "orderLineEditModel");
    u(this, "shippingProviderEditorOpen", !1);
    u(this, "shippingProviderSaving", !1);
    u(this, "shippingProviders", []);
    u(this, "filterProvidersRequestId", 0);
    u(this, "filterProvidersLoading", !1);
    u(this, "shippingProviderId", "");
    u(this, "shippingCustomFields", []);
    u(this, "removingOrderLineId", "");
    u(this, "exportIncludeOrderLines", !1);
    u(this, "exporting", !1);
    u(this, "dismissFulfillmentMenus", (e) => {
      const t = e.composedPath();
      this.querySelectorAll(".ekom-row-fulfillment[open], .ekom-fulfillment-menu[open], .ekom-column-filter[open]").forEach((r) => {
        t.includes(r) || (r.open = !1);
      });
    });
    u(this, "handleKeyDown", (e) => {
      var t, r, i;
      if (this.activeReview && e.key === "Escape") {
        e.preventDefault(), e.stopPropagation(), this.reviewSaving || (this.activeReview = void 0, this.render());
        return;
      }
      if (!(this.activeReview && e.key.startsWith("Arrow"))) {
        if (e.key === "Escape") {
          const o = this.querySelector(".ekom-row-fulfillment[open], .ekom-fulfillment-menu[open]");
          if (o) {
            e.preventDefault(), e.stopPropagation(), o.open = !1, (t = o.querySelector("summary")) == null || t.focus();
            return;
          }
        }
        if (["ArrowLeft", "ArrowRight", "ArrowUp", "ArrowDown"].includes(e.key) && this.overlay === "order") {
          const o = e.composedPath()[0];
          if (e.defaultPrevented || e.repeat || e.altKey || e.ctrlKey || e.metaKey || e.shiftKey || this.customerEditorOpen || this.orderLineEditorOpen || this.shippingProviderEditorOpen || this.stateSaving || this.executingActionKey || this.releasingOrderLock || this.recoveryOperation || (r = o == null ? void 0 : o.closest) != null && r.call(o, 'input, select, textarea, [contenteditable], [role="tablist"], details') || this.querySelector("details[open]")) return;
          const a = ["ArrowLeft", "ArrowUp"].includes(e.key) ? "Previous order" : "Next order", n = this.querySelector(`.ekom-order-navigation button[aria-label="${a}"]`);
          n && !n.disabled && (e.preventDefault(), n.click());
          return;
        }
        if ((e.key === "ArrowLeft" || e.key === "ArrowRight") && !this.overlay) {
          const o = e.composedPath()[0];
          if (e.defaultPrevented || e.altKey || e.ctrlKey || e.metaKey || e.shiftKey || this.loading || (i = o == null ? void 0 : o.closest) != null && i.call(o, 'input, select, textarea, [contenteditable], [role="tablist"], details') || this.querySelector("details[open]")) return;
          const a = e.key === "ArrowLeft" ? "Previous page" : "Next page", n = this.querySelector(`.ekom-list-footer button[aria-label="${a}"]`);
          n && !n.disabled && (e.preventDefault(), n.click());
          return;
        }
        if (e.key === "Tab" && this.overlay) {
          const o = this.querySelectorAll(".ekmCustomerInformationModal__panel, .ekmOverlay__panel"), a = o.item(o.length - 1), n = a ? Array.from(a.querySelectorAll('button:not([disabled]), input:not([disabled]), select:not([disabled]), textarea:not([disabled]), a[href], summary, [tabindex="0"]')).filter((c) => !c.closest("[hidden]") && c.getClientRects().length > 0) : [], l = n[0], h = n[n.length - 1];
          l && h && (!a.contains(document.activeElement) || (e.shiftKey ? document.activeElement === l : document.activeElement === h)) && (e.preventDefault(), (e.shiftKey ? h : l).focus());
          return;
        }
        if (!(e.key !== "Escape" || !this.overlay)) {
          if (this.customerEditorOpen) {
            if (this.customerSaving)
              return;
            this.customerEditorOpen = !1, this.customerEditModel = void 0, this.render();
            return;
          }
          if (this.orderLineEditorOpen) {
            if (this.orderLineSaving)
              return;
            this.orderLineEditorOpen = !1, this.orderLineEditModel = void 0, this.render();
            return;
          }
          if (this.shippingProviderEditorOpen) {
            if (this.shippingProviderSaving)
              return;
            this.shippingProviderEditorOpen = !1, this.render();
            return;
          }
          this.exporting || this.closeOverlay();
        }
      }
    });
  }
  connectedCallback() {
    var e;
    super.connectedCallback(), this.hasAttribute("classic") || (e = this.consumeContext) == null || e.call(this, "umbThemeContext", (t) => {
      t && this.observe(t.theme, (r) => {
        this.toggleAttribute("data-ekom-dark", r === "umb-dark-theme");
      }, "ekom-manager-theme");
    }), this.consumeContext(Fe, (t) => {
      this.notificationContext = t;
    }), document.addEventListener("keydown", this.handleKeyDown), document.addEventListener("pointerdown", this.dismissFulfillmentMenus, !0), this.render(), this.initialize();
  }
  disconnectedCallback() {
    var e;
    super.disconnectedCallback(), document.removeEventListener("keydown", this.handleKeyDown), document.removeEventListener("pointerdown", this.dismissFulfillmentMenus, !0), window.clearTimeout(this.searchTimer), this.searchTimer = 0, window.clearInterval(this.pollingTimer), (e = this.orderListRequest) == null || e.abort();
  }
  setPolling(e) {
    [0, 2, 5, 10, 20, 30].includes(e) && (window.clearInterval(this.pollingTimer), this.pollingSeconds = e, e && (this.pollingTimer = window.setInterval(() => {
      this.pollOrders();
    }, e * 1e3)), this.render());
  }
  flashPolled() {
    const e = this.querySelector(".ekom-polling summary");
    e && (e.classList.add("just-refreshed"), e.addEventListener("animationend", () => e.classList.remove("just-refreshed"), { once: !0 }));
  }
  beginOrderRequest() {
    var e;
    return (e = this.orderListRequest) == null || e.abort(), this.orderListRequest = new AbortController(), this.orderListRequest.signal;
  }
  async pollOrders() {
    const e = () => !this.pollingSeconds || !!this.searchTimer || !this.isConnected || document.hidden || this.loading || !!this.overlay || this.stateSaving || this.contains(document.activeElement) || !!this.querySelector("details[open]");
    if (e()) return;
    const t = { ...v.filters };
    if (!t.store) return;
    const r = JSON.stringify([t, this.page]), i = await this.pollGate.unchanged(r);
    if (e() || r !== JSON.stringify([v.filters, this.page])) return;
    if (i && !this.error) {
      this.flashPolled();
      return;
    }
    const o = this.beginOrderRequest();
    this.loading = !0;
    try {
      const a = q.map((h) => h.key), n = await this.api.searchOrders(t, this.page, 20, a, o);
      if (o.aborted || !this.pollingSeconds || !this.isConnected || this.overlay || this.contains(document.activeElement)) return;
      const l = { ...n, orders: n.orders || [] };
      if (this.leaveEmptyNeedsReview(t, n.count)) {
        await this.loadOrders();
        return;
      }
      {
        const h = {};
        try {
          for (const c of n.viewCounts ?? await this.api.orderViewCounts(t, a, o)) h[c.view] = c.count;
        } catch {
        }
        if (o.aborted || !this.pollingSeconds || !this.isConnected || this.overlay || this.contains(document.activeElement)) return;
        (JSON.stringify(l) !== JSON.stringify(this.result) || q.some((c) => h[c.key] !== this.viewCounts[c.key])) && (this.result = l, this.viewCounts = h, this.loading = !1, this.render());
      }
      this.pollGate.refreshed(r), this.flashPolled();
    } catch {
    } finally {
      o.aborted || (this.loading = !1);
    }
  }
  async initialize() {
    var t;
    this.api.printingEnabled().then((r) => {
      v.printingEnabled = r, this.isConnected && this.render();
    });
    const e = new URLSearchParams(location.search);
    if (e.get("analyticsDrill") === "1") {
      history.replaceState(history.state, "", location.pathname), v.filters.store = e.get("store") || "", v.filters.currency = e.get("currency") || "", v.filters.dateFrom = e.get("start") || v.filters.dateFrom, v.filters.dateTo = e.get("end") || v.filters.dateTo, v.filters.orderStatus = X;
      for (const r of ["query", "paymentStatus", "fulfillmentStatus", "paymentProvider", "shippingProvider", "couponCode", "giftcardCode", "productSku", "trackingSource", "trackingMedium", "trackingCampaign", "trackingTerm", "trackingContent", "trackingClickId"]) v.filters[r] = "";
    }
    try {
      const [r, i] = await Promise.all([
        this.api.statusList(),
        this.api.stores(),
        this.loadConfig()
      ]);
      if (v.statusList = r || [], v.stores = i || [], !v.filters.store && v.stores.length && (v.filters.store = v.stores[0].alias), this.hasAttribute("classic") || Oe(), await this.loadFilterProviders(), await this.loadOrders(), (t = v).pendingOrderId || (t.pendingOrderId = new URLSearchParams(location.search).get("orderId") || void 0), v.pendingOrderId) {
        const o = v.pendingOrderId;
        v.pendingOrderId = void 0, await this.openOrder(o);
      }
    } catch (r) {
      this.error = O(r, "Error loading Ekom Manager."), this.loading = !1, this.render();
    }
  }
  async loadConfig() {
    this.config = void 0, this.configError = "";
    try {
      this.config = await this.api.config();
    } catch {
      this.configError = "Unable to load Ekom configuration. Order status updates are disabled. Reload to try again.";
    }
    this.render();
  }
  get notifyOrderStatus() {
    var e;
    return this.notifyOrderStatusOverride ?? ((e = this.config) == null ? void 0 : e.managerOrderStatusFireEventsByDefault) ?? !1;
  }
  async loadFilterProviders(e = !1) {
    const t = ++this.filterProvidersRequestId, r = v.filters.store;
    if ((e || !r) && (v.filters.paymentProvider = "", v.filters.shippingProvider = ""), v.paymentProviders = [], v.shippingFilterProviders = [], !r) {
      this.filterProvidersLoading = !1;
      return;
    }
    this.filterProvidersLoading = !0, this.render();
    const [i, o] = await Promise.allSettled([
      this.api.paymentProviders(r),
      this.api.shippingProviders(r)
    ]);
    if (t !== this.filterProvidersRequestId || r !== v.filters.store)
      return;
    const a = i.status === "fulfilled" ? i.value : [], n = o.status === "fulfilled" ? o.value : [];
    v.paymentProviders = a, v.shippingFilterProviders = n, this.filterProvidersLoading = !1, (i.status === "rejected" || o.status === "rejected") && this.showNotification(
      "warning",
      "Filter options unavailable",
      "Some provider options could not be loaded. Orders can still be searched; reload to try again."
    ), v.filters.paymentProvider && (v.paymentProviders.some((h) => h.key === v.filters.paymentProvider) || (v.filters.paymentProvider = "")), v.filters.shippingProvider && !n.some((l) => l.key === v.filters.shippingProvider) && (v.filters.shippingProvider = ""), this.render();
  }
  /**
   * The Needs review view is hidden while no order needs review. When the last one is resolved,
   * the list moves on to Open. A search or a column filter that finds nothing leaves the view as it is.
   */
  leaveEmptyNeedsReview(e, t) {
    return e.orderStatus !== "NeedsReview" || t !== 0 || G(e) || e.paymentStatus || e.fulfillmentStatus ? !1 : (v.filters.orderStatus = q[0].key, this.page = 1, !0);
  }
  async loadOrders() {
    this.searchTimer && (window.clearTimeout(this.searchTimer), this.searchTimer = 0);
    const e = this.beginOrderRequest();
    if (!v.filters.store) {
      this.loading = !1, this.result = { orders: [], count: 0, totalPages: 0 }, this.stateSaving || this.render();
      return;
    }
    const t = { ...v.filters }, r = this.pendingListKey = JSON.stringify([t, this.page]);
    this.loading = !0, this.error = "", this.stateSaving || this.render();
    try {
      const i = q.map((a) => a.key), o = await this.api.searchOrders(t, this.page, 20, i, e);
      if (e.aborted) return;
      if (this.shownListKey = r, this.leaveEmptyNeedsReview(t, o.count)) {
        await this.loadOrders();
        return;
      }
      (o.viewCounts ? Promise.resolve(o.viewCounts) : this.api.orderViewCounts(t, i, e).catch(() => [])).then((a) => {
        e.aborted || (i.forEach((n) => delete this.viewCounts[n]), a.forEach((n) => {
          this.viewCounts[n.view] = n.count;
        }));
      }).then(() => {
        e.aborted || !this.isConnected || this.querySelectorAll('.ekom-order-views [data-action="select-order-view"]').forEach((a) => {
          const n = this.viewCounts[a.dataset.view || ""];
          a.dataset.view === "NeedsReview" && (a.hidden = !(n && n > 0));
          let l = a.querySelector("span");
          if (n === void 0) {
            l == null || l.remove();
            return;
          }
          l || (l = document.createElement("span"), a.appendChild(l)), l.textContent = String(n);
        });
      }), this.result = {
        ...o,
        orders: o.orders || []
      };
    } catch (i) {
      if (e.aborted) return;
      this.error = O(i, "Error searching orders.");
    } finally {
      e.aborted || (this.loading = !1, this.stateSaving || this.render());
    }
  }
  render() {
    var n, l, h, c;
    if (this.orderOpening && ((n = this.querySelector("[data-order-opening]")) == null ? void 0 : n.dataset.orderOpening) === this.returnFocusOrderId) return;
    const e = this.overlay ? "[data-review-comment]" : '[data-field="query"]', t = this.querySelector(`${e}:focus`), r = (t == null ? void 0 : t.selectionStart) != null ? { start: t.selectionStart, end: t.selectionEnd, direction: t.selectionDirection } : void 0, i = Array.from(this.querySelectorAll(".ekmOverlay, .ekmOverlay__content, .ekmCustomerInformationModal .ekmOverlay__content")).map((m) => m.scrollTop), o = this.querySelector("[data-column-status]:focus"), a = (l = o == null ? void 0 : o.dataset) != null && l.columnStatus ? `[data-column-status="${o.dataset.columnStatus}"][value="${o.value}"]` : "";
    if (Ee(this, `
      <style>${Le}</style>
      <link rel="stylesheet" href="/App_Plugins/Ekom/dist/manager-layout.css?v=20261216-order-status-tabs">
      <section class="ekmManager ekom-design">
        <div class="ekmManager__body">
          ${this.configError ? `<p class="status status--error" role="alert">${d(this.configError)}</p>` : ""}
          ${Ce("orders")}
          ${this.renderOrders()}
        </div>
      </section>
      ${this.renderOverlay()}
    `), this.bindEvents(), a && ((h = this.querySelector(a)) == null || h.focus({ preventScroll: !0 })), r) {
      const m = this.querySelector(e);
      m == null || m.focus({ preventScroll: !0 }), m == null || m.setSelectionRange(r.start, r.end, r.direction ?? void 0);
    }
    if (this.isConnected && this.overlay === "order" && !this.querySelector(":focus") && ((c = this.querySelector('[data-action="close-overlay"]')) == null || c.focus({ preventScroll: !0 })), this.querySelectorAll(".ekmOverlay, .ekmOverlay__content, .ekmCustomerInformationModal .ekmOverlay__content").forEach((m, g) => {
      m.scrollTop = i[g] ?? 0;
    }), this.recoveryScrollTop !== void 0) {
      const m = this.querySelector(".ekmOverlay");
      m && (m.scrollTop = this.recoveryScrollTop);
    }
    if (this.orderListScroll) {
      const { section: m, top: g } = this.orderListScroll;
      m.scrollTop !== g && (m.scrollTop = g), this.overlay !== "order" && (this.orderListScroll = void 0);
    }
  }
  renderOrders() {
    const e = v.filters;
    return `${this.renderToolbar()}<section class="ekom-order-list" aria-label="Orders" aria-busy="${this.loading}">
      <div class="ekom-list-toolbar">${this.renderOrderViews()}<div class="ekom-list-search"><label class="ekom-search-field"><svg aria-hidden="true" width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round"><circle cx="11" cy="11" r="7"></circle><path d="M20 20l-3.5-3.5"></path></svg><input type="search" data-field="query" value="${d(e.query)}" placeholder="Search orders" aria-label="Search orders"></label><button type="button" data-action="open-filter"><svg aria-hidden="true" width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round"><path d="M4 6h16M7 12h10M10 18h4"></path></svg>Filter${this.activeFilterCount() ? `<span aria-label="${this.activeFilterCount()} active">${this.activeFilterCount()}</span>` : ""}</button></div></div>
      ${this.renderOrderScope()}
      <div class="ekom-inline-totals"><div><span>Orders</span><strong>${d(this.result.count || 0)}</strong></div><div><span>Order amount</span><strong>${d(this.result.grandTotal || "0")}</strong></div><div><span>Average</span><strong>${d(this.result.averageAmount || "0")}</strong></div></div>
      ${this.error ? `<p class="status status--error" role="alert">${d(this.error)}</p>` : ""}
      ${this.showOrdersLoading ? this.renderOrderTableHead() + Ie() + "</div>" : this.renderOrderTable()}
      ${this.renderPagination()}
    </section>`;
  }
  renderOrderViews() {
    const e = v.filters, t = G(e);
    return `<nav class="ekom-order-views${t ? " is-searching" : ""}" aria-label="Order views">${q.map((r) => `${r.separated ? '<span class="ekom-order-views-divider" aria-hidden="true"></span>' : ""}<button type="button" data-action="select-order-view" data-view="${d(r.key)}" ${r.key === "NeedsReview" && !(this.viewCounts[r.key] > 0) ? "hidden" : ""} aria-pressed="${!t && e.orderStatus === r.key}">${r.label}${this.viewCounts[r.key] === void 0 ? "" : `<span>${this.viewCounts[r.key]}</span>`}</button>`).join("")}</nav>`;
  }
  /** Says which statuses are listed when it is not the selected view: during a search, and for a figure opened from Analytics. */
  renderOrderScope() {
    const e = v.filters, t = G(e) ? "Searching Open, Closed, Cancelled and Drafts." : e.orderStatus === X ? "Showing Open and Closed orders." : "";
    if (!t) return "";
    const r = q.find((i) => i.key === e.orderStatus) ?? q[0];
    return `<p class="ekom-order-scope">${t} <button type="button" data-action="select-order-view" data-view="${d(r.key)}">Back to ${r.label}</button></p>`;
  }
  renderColumnFilter(e) {
    const t = e === "payment" ? "Payment" : "Fulfillment", r = v.filters[e === "payment" ? "paymentStatus" : "fulfillmentStatus"].split(",").filter(Boolean), i = e === "payment" ? this.result.paymentCounts : this.result.fulfillmentCounts, o = (l) => {
      var h;
      return ((h = i == null ? void 0 : i.find((c) => c.status === l)) == null ? void 0 : h.count) ?? 0;
    }, n = (e === "payment" ? z : B).filter((l) => !i || r.includes(l) || o(l) > 0).map((l) => `<label><input type="checkbox" data-column-status="${e}" value="${l}" ${r.includes(l) ? "checked" : ""}><span>${l.replace(/([a-z])([A-Z])/g, "$1 $2")}</span>${i ? `<small>${o(l)}</small>` : ""}</label>`).join("");
    return `<details class="ekom-column-filter" data-column-filter="${e}" ${this.openColumnFilter === e ? "open" : ""}><summary aria-label="Filter by ${t.toLowerCase()} status${r.length ? `, ${r.length} selected` : ""}">${t}<svg aria-hidden="true" width="11" height="11" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.6" stroke-linecap="round"><path d="M4 6h16M7 12h10M10 18h4"></path></svg>${r.length ? `<span>${r.length}</span>` : ""}</summary><div class="ekom-column-filter-menu">${n || "<p>No orders to filter</p>"}${r.length ? `<button type="button" data-action="clear-column-filter" data-column="${e}">Clear</button>` : ""}</div></details>`;
  }
  async setColumnFilter(e, t) {
    v.filters[e === "payment" ? "paymentStatus" : "fulfillmentStatus"] = t.join(","), this.page = 1, await this.loadOrders();
  }
  renderToolbar() {
    return `<div class="ekom-shared-filters">${Ae()}<div class="ekom-shared-filter-actions"><details class="ekom-polling${this.pollingSeconds ? " is-active" : ""}"><summary aria-label="Order polling"><svg aria-hidden="true" width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M21 12a9 9 0 1 1-3-6.7"></path><path d="M21 3v6h-6"></path></svg><span>${this.pollingSeconds ? `Polling every ${this.pollingSeconds}s` : "Polling off"}</span><span aria-hidden="true">⌄</span></summary><div class="ekom-poll-options" role="group" aria-label="Polling interval">${[0, 2, 5, 10, 20, 30].map((e) => `<button type="button" data-poll-seconds="${e}" aria-pressed="${e === this.pollingSeconds}"><span aria-hidden="true">•</span>${e ? `Every ${e} seconds` : "Off"}</button>`).join("")}</div></details><button type="button" data-action="open-export">Export</button></div></div>`;
  }
  renderOrderTable() {
    if (!this.result.orders.length) {
      const e = '<div class="ekom-list-message"><h3>No orders match these filters</h3><p>Try a wider date range, another view, or clear the filters.</p><button type="button" data-action="clear-order-filters">Clear filters</button></div>';
      return v.filters.paymentStatus || v.filters.fulfillmentStatus ? `${this.renderOrderTableHead()}</div>${e}` : e;
    }
    return `${this.renderOrderTableHead()}${this.result.orders.map((e) => this.renderOrderRow(e)).join("")}</div>`;
  }
  /** Opens the orders table; the caller closes it after the rows. */
  renderOrderTableHead() {
    return `<div class="ekom-list-table" role="table" aria-label="Orders"><div class="ekom-list-row ekom-list-head" role="row"><span role="columnheader">Order</span><span role="columnheader">Date</span><span role="columnheader">Customer</span><span role="columnheader" class="ekom-align-right">Total</span><span role="columnheader">${this.renderColumnFilter("payment")}</span><span role="columnheader">${this.renderColumnFilter("fulfillment")}</span><span role="columnheader"><span class="ekom-sr-only">Open order</span></span></div>`;
  }
  /** Placeholder rows while a different list is on its way; a refresh of the list on screen keeps its rows. */
  get showOrdersLoading() {
    return this.loading && this.pendingListKey !== this.shownListKey;
  }
  renderOrderRow(e) {
    const t = e.status;
    return `<div class="ekom-list-row" role="row">
      <div role="cell" class="ekom-order-number"><span class="ekom-order-reference"><button type="button" data-action="view-order" data-order-id="${d(e.uniqueId)}" aria-label="Open order ${d(e.orderNumber || e.referenceId)}">#${d(e.orderNumber || e.referenceId)}</button>${e.needsReview ? '<span class="ekom-review-icon" role="img" aria-label="Needs review" title="Needs review">!</span>' : ""}</span><small>${d((t == null ? void 0 : t.orderStatus) || "Needs review")}</small></div>
      <span role="cell" class="ekom-row-date">${d($(e.createDate))}</span>
      <div role="cell" class="ekom-row-customer"><strong>${R(e.customerName)}</strong><span>${R(e.customerEmail)}</span></div>
      <strong role="cell" class="ekom-align-right">${d(e.formattedTotal)}</strong>
      <div role="cell">${this.renderPaymentMenu(e)}</div>
      <div role="cell">${this.renderRowFulfillment(e)}</div>
      <button role="cell" type="button" class="ekom-row-open" data-action="view-order" data-order-id="${d(e.uniqueId)}" aria-label="Open order ${d(e.orderNumber || e.referenceId)}">›</button>
    </div>`;
  }
  renderPagination() {
    const e = this.result.count || 0, t = Math.max(1, this.result.totalPages);
    return `<footer class="ekom-list-footer"><span>${e ? (this.page - 1) * 20 + 1 : 0}–${Math.min(this.page * 20, e)} of ${e}</span><div><span>20 per page</span><button type="button" data-action="set-page" data-page="${this.page - 1}" ${this.page <= 1 || this.loading ? "disabled" : ""} aria-label="Previous page">‹</button><strong>${this.page} / ${t}</strong><button type="button" data-action="set-page" data-page="${this.page + 1}" ${this.page >= t || this.loading ? "disabled" : ""} aria-label="Next page">›</button></div></footer>`;
  }
  renderOverlay() {
    return this.overlay === "filter" ? this.renderFilterOverlay() : this.overlay === "export" ? this.renderExportOverlay() : this.overlay === "order" && this.orderOpening ? this.renderOrderOpening() : this.overlay === "order" && this.selectedOrder ? this.renderOrderOverlay(this.selectedOrder) : "";
  }
  /** How many of the filter dialog's fields are set. */
  activeFilterCount() {
    const e = v.filters;
    return ["paymentProvider", "shippingProvider", "giftcardCode", "productSku", "couponCode", "trackingSource", "trackingMedium", "trackingCampaign", "trackingTerm", "trackingContent", "trackingClickId"].filter((r) => e[r]).length;
  }
  renderFilterOverlay() {
    const e = v.filters;
    return `
      <div class="ekmOverlay ekom-filter-overlay">
        <div class="ekmOverlay__panel ekom-filter-panel" role="dialog" aria-modal="true" aria-label="Filter orders">
          <div class="ekmOverlay__header"><div><h2>Filter orders</h2></div><button class="btn-reset" type="button" data-action="close-overlay" aria-label="Close filters">&times;</button></div>
          <div class="ekmOverlay__content">
            <h3>Payment &amp; shipping</h3><div class="ekom-filter-fields">
            <label class="control-group">Payment provider
              <select data-filter-field="paymentProvider" ${this.filterProvidersLoading ? "disabled" : ""}>
                <option value="">Select payment provider</option>
                ${v.paymentProviders.map((t) => `<option value="${d(t.key)}" ${e.paymentProvider === t.key ? "selected" : ""}>${d(t.title)}</option>`).join("")}
              </select>
            </label>
            <label class="control-group">Shipping provider
              <select data-filter-field="shippingProvider" ${this.filterProvidersLoading ? "disabled" : ""}>
                <option value="">All shipping providers</option>
                ${v.shippingFilterProviders.map((t) => `<option value="${d(t.key)}" ${e.shippingProvider === t.key ? "selected" : ""}>${d(t.title)}</option>`).join("")}
              </select>
            </label>
            ${this.renderFilterInput("giftcardCode", "Gift card number:", "Full gift card number")}</div><h3>Order contents <small>Exact match</small></h3><div class="ekom-filter-fields ekom-filter-two">${this.renderFilterInput("productSku", "Product SKU", "Exact SKU")}${this.renderFilterInput("couponCode", "Coupon code", "Exact order-level coupon code")}</div><h3>Tracking</h3><div class="ekom-filter-fields ekom-filter-two">
            ${this.renderFilterInput("trackingSource", "Tracking source:", "facebook")}
            ${this.renderFilterInput("trackingMedium", "Tracking medium:", "paid-social")}
            ${this.renderFilterInput("trackingCampaign", "Tracking campaign:", "summer_2026")}
            ${this.renderFilterInput("trackingTerm", "Tracking term:", "running shoes")}
            ${this.renderFilterInput("trackingContent", "Tracking content:", "hero_banner")}
            ${this.renderFilterInput("trackingClickId", "Tracking click id:", "gclid or fbclid")}
            </div></div><div class="ekom-filter-footer"><button type="button" class="btn-success" data-action="apply-filter" ${this.filterProvidersLoading ? "disabled" : ""}>Apply</button><button type="button" class="btn-outline" data-action="close-overlay">Cancel</button></div>
        </div>
      </div>
    `;
  }
  /** The events switch shown at the bottom of each status menu in the order drawer. One setting, shared by the menus. */
  renderStatusEventsToggle() {
    return `<label class="ekom-menu-events"><input type="checkbox" data-field="notifyOrderStatus" ${this.notifyOrderStatus ? "checked" : ""}><span><strong>Trigger status events</strong><small>Runs any handlers set up for this status</small></span></label>`;
  }
  renderPaymentMenu(e, t = !1) {
    const r = e.status;
    if (!this.config || this.configError || !r || r.requiresReview) return T(r == null ? void 0 : r.paymentStatus);
    const i = this.stateSaving || t && this.statusEditBlocked();
    return `<details class="ekom-row-fulfillment ekom-payment-menu" name="ekom-row-fulfillment"><summary aria-label="Set payment for order ${d(e.referenceId)}">${T(r.paymentStatus)}<span aria-hidden="true">▾</span></summary><div class="ekom-row-fulfillment-menu"><h4>Set payment</h4>${z.map((o) => `<button type="button" data-action="set-payment" data-detail="${t}" data-order-id="${d(e.uniqueId)}" data-value="${o}" aria-pressed="${r.paymentStatus === o}" ${i ? "disabled" : ""}>${this.renderStateDot(o)}${o.replace(/([a-z])([A-Z])/g, "$1 $2")}<span class="ekom-status-check">${r.paymentStatus === o ? "✓" : ""}</span></button>`).join("")}<p class="ekom-payment-note">Updates the recorded status immediately. Does not move money through the payment provider.</p>${t ? this.renderStatusEventsToggle() : `<label><input type="checkbox" data-row-events ${this.config.managerOrderStatusFireEventsByDefault ?? !0 ? "checked" : ""}><span><strong>Trigger status events</strong><small>Runs any handlers set up for this status</small></span></label>`}</div></details>`;
  }
  async changePayment(e) {
    var n;
    const t = e.dataset.detail === "true", r = t ? this.selectedOrder : this.result.orders.find((l) => l.uniqueId === e.dataset.orderId), i = e.dataset.value || "";
    if (e.disabled || this.stateSaving || !this.config || this.configError || !(r != null && r.status) || r.status.requiresReview || !z.includes(i)) return;
    const o = e.closest("details");
    if (r.status.paymentStatus === i) {
      o == null || o.removeAttribute("open");
      return;
    }
    if (t) {
      o == null || o.removeAttribute("open"), await this.changeState(`Payment${i}`);
      return;
    }
    const a = ((n = o == null ? void 0 : o.querySelector("[data-row-events]")) == null ? void 0 : n.checked) ?? this.config.managerOrderStatusFireEventsByDefault ?? !0;
    this.stateSaving = !0, o == null || o.querySelectorAll("button").forEach((l) => {
      l.disabled = !0;
    });
    try {
      const l = await this.api.changeOrderStates(r.uniqueId, r.status.revision, `Payment${i}`, a);
      this.showStatusResult(l, "Payment status updated.");
    } catch (l) {
      this.showError(O(l, "Error updating payment status."));
    } finally {
      await this.loadOrders(), this.stateSaving = !1, this.render();
    }
  }
  renderRowFulfillment(e) {
    const t = e.status;
    return !this.config || this.configError || !t || t.requiresReview ? T(t == null ? void 0 : t.fulfillmentStatus) : `<details class="ekom-row-fulfillment" name="ekom-row-fulfillment"><summary aria-label="Set fulfillment for order ${d(e.referenceId)}">${T(t.fulfillmentStatus)}<span aria-hidden="true">▾</span></summary><div class="ekom-row-fulfillment-menu"><h4>Set fulfillment</h4>${B.map((r) => `<button type="button" data-action="set-row-fulfillment" data-order-id="${d(e.uniqueId)}" data-value="${r}" aria-pressed="${t.fulfillmentStatus === r}" ${this.stateSaving ? "disabled" : ""}>${this.renderStateDot(r)}${r.replace(/([a-z])([A-Z])/g, "$1 $2")}<span class="ekom-status-check">${t.fulfillmentStatus === r ? "✓" : ""}</span></button>`).join("")}<label><input type="checkbox" data-row-events ${this.config.managerOrderStatusFireEventsByDefault ?? !0 ? "checked" : ""}><span><strong>Trigger status events</strong><small>Runs any handlers set up for this status</small></span></label></div></details>`;
  }
  async changeRowFulfillment(e) {
    var a;
    const t = this.result.orders.find((n) => n.uniqueId === e.dataset.orderId), r = e.dataset.value || "";
    if (e.disabled || this.stateSaving || !this.config || this.configError || !(t != null && t.status) || t.status.requiresReview || !B.includes(r)) return;
    const i = e.closest("details");
    if (t.status.fulfillmentStatus === r) {
      i == null || i.removeAttribute("open");
      return;
    }
    const o = ((a = i == null ? void 0 : i.querySelector("[data-row-events]")) == null ? void 0 : a.checked) ?? this.config.managerOrderStatusFireEventsByDefault ?? !0;
    this.stateSaving = !0, i == null || i.querySelectorAll("button").forEach((n) => {
      n.disabled = !0;
    });
    try {
      const n = await this.api.changeOrderStates(t.uniqueId, t.status.revision, r === "Fulfilled" ? "Fulfill" : r, o), l = t.status.orderStatus === "Open" && n.orderStatus === "Closed";
      this.showStatusResult(n, l ? "Order fulfilled and closed automatically." : "Fulfillment status updated.");
    } catch (n) {
      this.showError(O(n, "Error updating fulfillment status."));
    } finally {
      await this.loadOrders(), this.stateSaving = !1, this.render();
    }
  }
  renderFilterInput(e, t, r) {
    return `
      <label class="control-group">${d(t)}
        <input type="text" data-filter-field="${d(e)}" value="${d(v.filters[e])}" placeholder="${d(r)}">
      </label>
    `;
  }
  renderExportOverlay() {
    return `<div class="ekmOverlay ekom-export-overlay"><div class="ekmOverlay__panel ekom-export-panel" role="dialog" aria-modal="true" aria-label="Export orders">
      <div class="ekmOverlay__header"><h2>Export orders</h2><button class="btn-reset" type="button" data-action="close-overlay" aria-label="Close export" ${this.exporting ? "disabled" : ""}>&times;</button></div>
      <div class="ekmOverlay__content"><p>Export the <strong>${this.result.count || 0}</strong> orders matching the current filters as CSV.</p>
        <label class="ekom-export-option"><input type="checkbox" data-field="includeOrderLines" ${this.exportIncludeOrderLines ? "checked" : ""} ${this.exporting ? "disabled" : ""}><span><strong>Include order lines</strong><small>Include product, variant, SKU, quantity and price details in the CSV.</small></span></label>
        ${this.exportIncludeOrderLines ? '<p class="ekom-export-note">Including order lines can take longer because each matching order needs to be loaded before the CSV is created.</p>' : ""}
        ${this.exporting ? '<p role="status">Exporting orders. This may take a while...</p>' : ""}
      </div><div class="ekom-filter-footer"><button type="button" class="btn-outline" data-action="close-overlay" ${this.exporting ? "disabled" : ""}>Cancel</button><button type="button" class="btn-success" data-action="export-orders" ${this.exporting ? "disabled" : ""}>Export</button></div>
    </div></div>`;
  }
  /** The order drawer while everything it shows is still being fetched. */
  renderOrderOpening() {
    var t;
    const e = (t = this.result.orders.find((r) => r.uniqueId === this.returnFocusOrderId)) == null ? void 0 : t.referenceId;
    return `<div class="ekmOverlay ekom-order-drawer ekom-design-drawer" role="dialog" aria-modal="true" aria-label="Order details" aria-busy="true" data-order-opening="${d(this.returnFocusOrderId)}"><div class="ekmOverlay__panel ekmOrderOverlay__panel"><header class="ekom-panel-heading"><div class="ekom-order-heading-copy"><h2>${e ? `#${d(e)}` : "Order"}</h2>${Pe("Loading order…")}</div>${ee('<button type="button" data-action="close-overlay" aria-label="Close order">×</button>')}</header><div class="ekmOverlay__content ekmOrder">${Re()}</div></div></div>`;
  }
  renderOrderOverlay(e) {
    var i, o, a, n, l, h;
    const t = this.result.orders.findIndex((c) => c.uniqueId === e.uniqueId);
    return `<div class="ekmOverlay ekom-order-drawer ekom-design-drawer" role="dialog" aria-modal="true" aria-label="Order details"><div class="ekmOverlay__panel ekmOrderOverlay__panel"><header class="ekom-panel-heading"><nav class="ekom-order-navigation" aria-label="Order navigation">${[-1, 1].map((c) => {
      const m = t >= 0 ? this.result.orders[t + c] : void 0, g = c < 0 ? "Previous order" : "Next order";
      return `<button type="button" data-action="view-order" data-order-id="${d((m == null ? void 0 : m.uniqueId) || "")}" aria-label="${g}" title="${g} on this page (${c < 0 ? "← / ↑" : "→ / ↓"})" ${!m || this.stateSaving || this.executingActionKey ? "disabled" : ""}>${c < 0 ? "‹" : "›"}</button>`;
    }).join("")}</nav><div class="ekom-order-heading-copy"><h2>#${d(e.referenceId)} ${T((i = e.status) == null ? void 0 : i.paymentStatus)} ${T((o = e.status) == null ? void 0 : o.fulfillmentStatus)} ${T((a = e.status) == null ? void 0 : a.orderStatus)}</h2><p>${R((l = (n = e.customerInformation) == null ? void 0 : n.customer) == null ? void 0 : l.name)} · ${d($(e.createDate))} · ${d(((h = e.storeInfo) == null ? void 0 : h.alias) || e.storeAlias)} · <span class="ekom-heading-order-id"><span>${d(e.uniqueId)}</span><button type="button" class="ekom-copy-order-id" data-action="copy-order-id" aria-label="Copy order ID" title="Copy order ID"><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect x="8" y="8" width="12" height="12" rx="2"/><path d="M16 8V4H4v12h4"/></svg></button></span></p></div>${ee('<button type="button" data-action="close-overlay" aria-label="Close order">×</button>')}</header><div class="ekmOverlay__content ekmOrder">${this.renderOrderDetails(e)}</div></div></div>${this.customerEditorOpen ? this.renderCustomerEditor() : ""}${this.orderLineEditorOpen ? this.renderOrderLineEditor() : ""}${this.shippingProviderEditorOpen ? this.renderShippingProviderEditor() : ""}${this.shipmentTrackingEditorOpen ? this.renderShipmentTrackingEditor() : ""}${this.activeReview ? this.renderReviewDialog() : ""}`;
  }
  statusEditBlocked(e = !1) {
    var r, i;
    const t = (r = this.orderLockStatus) == null ? void 0 : r.attemptState;
    return !!((i = this.orderLockStatus) != null && i.hasLock || this.orderLockLoading || this.orderLockError || t && t !== "Completed" && t !== "Released" && !(e && t === "CompletionPending"));
  }
  renderOrderDetails(e) {
    var w, C, I, E, A;
    const t = ((w = e.customerInformation) == null ? void 0 : w.customer) || {}, r = ((C = e.customerInformation) == null ? void 0 : C.shipping) || {}, i = e.status, o = [{ key: "order", label: "Order" }, { key: "activity", label: "Activity log" }, { key: "tracking", label: "Tracking & consent" }], a = !this.config || !!this.configError || this.stateSaving || !i || i.requiresReview, n = (b, x) => `<section id="ekom-order-panel-${b}" role="tabpanel" aria-labelledby="ekom-order-tab-${b}" ${this.orderTab === b ? "" : "hidden"}>${x}</section>`, l = `<div class="ekom-order-columns"><main class="ekom-order-main">
      <section class="ekom-detail-card">${this.renderDesignOrderLines(e)}</section>
      ${this.renderPaymentCard(e)}
      ${this.renderShipment(e)}
      ${Object.keys(e.customData || {}).length ? `<section class="ekom-detail-card"><h3>Notes</h3>${this.renderOrderCustomData(e)}</section>` : ""}
    </main><aside class="ekom-customer-sidebar"><section class="ekom-detail-card"><div class="ekom-card-heading"><h3>Customer</h3>${t.email || t.userName ? '<button type="button" class="ekom-customer-open" data-action="open-customer">Open customer</button>' : ""}</div>${t.email || t.userName ? `<button type="button" class="ekom-customer-open ekom-customer-name" data-action="open-customer">${R(t.name || t.email || t.userName)}</button>` : `<strong>${R(t.name)}</strong>`}<div class="ekom-card-heading"><h4>Contact information</h4><button type="button" class="btn-reset" data-action="open-customer-editor">Edit</button></div><p>${R(t.email)}</p><p>${R(t.phone)}</p><h4>Shipping address</h4>${W(r) ? `${this.renderAddress(r)}${this.renderExtraProperties(r.properties, "shipping")}` : "<p>Same as billing address</p>"}<h4>Billing address</h4>${this.renderAddress(t)}${this.renderExtraProperties(t.properties, "customer")}</section></aside></div>`, h = this.renderStatusEventsToggle(), c = (b) => d((b || "Needs review").replace(/([a-z])([A-Z])/g, "$1 $2")), m = (i == null ? void 0 : i.orderStatus) === "Draft", g = [
      ["Draft", "Draft", "Move to draft"],
      m ? ["Open", "Open", "Open order"] : ["Open", "Reopen", "Reopen order"],
      ["Closed", "Close", "Close order"],
      ["Cancelled", "Cancel", "Cancel order"]
    ].filter(([b]) => b !== (i == null ? void 0 : i.orderStatus)), k = i ? `<details class="ekom-lifecycle-menu"><summary aria-label="Order status">${this.renderStateDot(i.orderStatus)}${c(i.orderStatus)} ▾</summary><div>${g.map(([, b, x]) => `<button type="button" data-action="order-state-command" data-command="${b}" ${a || this.statusEditBlocked(b === "Open") ? "disabled" : ""}>${x}</button>`).join("")}${h}</div></details>` : T(null), f = a || this.statusEditBlocked(), y = this.statusEditBlocked() && !((I = this.orderLockStatus) != null && I.hasLock) && !this.orderLockLoading && !this.orderLockError ? ((E = this.orderLockStatus) == null ? void 0 : E.attemptState) === "CompletionPending" && m ? "Checkout completion is pending. Check the capture in Payment attempts before choosing Open order. Other status changes are paused." : "A checkout attempt is still active. Review Payment attempts and the activity log before changing statuses." : ie(i);
    return `<div class="ekom-status-controls"><div class="ekom-order-control"><span>Order</span>${k}</div><div class="ekom-payment-control"><span>Payment</span>${this.renderPaymentMenu(e, !0)}</div><div class="ekom-fulfillment-control"><span>Fulfillment</span><details class="ekom-lifecycle-menu ekom-fulfillment-menu"><summary aria-label="Fulfillment status" ${f ? 'aria-disabled="true"' : ""}>${this.renderStateDot(i == null ? void 0 : i.fulfillmentStatus)}<span data-fulfillment-label>${c(i == null ? void 0 : i.fulfillmentStatus)}</span><span class="ekom-status-chevron">▾</span></summary><div>${B.map((b) => `<button type="button" data-action="choose-fulfillment" data-value="${b}" aria-pressed="${(i == null ? void 0 : i.fulfillmentStatus) === b}" ${f ? "disabled" : ""}>${this.renderStateDot(b)}${c(b)}<span class="ekom-status-check">${(i == null ? void 0 : i.fulfillmentStatus) === b ? "✓" : ""}</span></button>`).join("")}${h}</div></details></div>${this.stateSaving ? '<span class="ekom-status-saving" role="status">Saving...</span>' : ""}</div>
      ${y ? `<p class="status" role="status">${y}</p>` : ""}
      ${i != null && i.requiresReview ? '<p class="status" role="status">Historical payment or fulfillment needs review before updating this order.</p>' : ""}
      ${this.configError ? `<p class="status status--error" role="alert">${d(this.configError)}</p>` : ""}
      <span class="ekom-sr-only">Payment: ${d((A = e.chargedAmount) == null ? void 0 : A.currencyString)}</span>${this.renderOrderLockStatus()}${this.renderOrderActions()}${this.renderGiftcardRecovery()}${this.renderReviews()}
      <div class="ekom-order-tabs" role="tablist" aria-label="Order sections">${o.map((b) => `<button type="button" id="ekom-order-tab-${b.key}" role="tab" aria-selected="${this.orderTab === b.key}" aria-controls="ekom-order-panel-${b.key}" tabindex="${this.orderTab === b.key ? 0 : -1}" data-action="select-order-tab" data-tab="${b.key}">${b.label}</button>`).join("")}</div>
      ${n("order", l)}${n("activity", this.renderActivityLogs())}${n("tracking", this.renderTracking(e) + this.renderConsent(e))}`;
  }
  selectOrderTab(e) {
    ["order", "activity", "tracking"].includes(e) && (this.orderTab = e, this.querySelectorAll('[role="tabpanel"]').forEach((t) => {
      t.hidden = t.id !== `ekom-order-panel-${e}`;
    }), this.querySelectorAll('[data-action="select-order-tab"]').forEach((t) => {
      const r = t.dataset.tab === e;
      t.setAttribute("aria-selected", String(r)), t.tabIndex = r ? 0 : -1, r && t.focus();
    }));
  }
  async changeState(e) {
    var r;
    const t = this.selectedOrder;
    if (!(!(t != null && t.status) || t.status.requiresReview || this.stateSaving || !this.config || this.configError || this.statusEditBlocked(e === "Open")) && !(e === "Open" && !window.confirm("Open this draft without charging again or retrying checkout? This ends any pending checkout completion. Check the payment, stock, coupons and delivery manually.")) && !(e === "Draft" && !window.confirm("Move this order to Draft? It will leave the regular order list. Payment, fulfillment and reservations stay unchanged.")) && !(e === "Cancel" && !window.confirm("Cancel this order? This does not refund payments or reverse fulfillment."))) {
      this.stateSaving = !0, this.render();
      try {
        const i = await this.api.changeOrderStates(t.uniqueId, t.status.revision, e, this.notifyOrderStatus);
        if (((r = this.selectedOrder) == null ? void 0 : r.uniqueId) !== t.uniqueId) return;
        e === "Fulfill" && t.status.orderStatus === "Open" && i.orderStatus === "Closed" && this.showSuccess("Order fulfilled and closed automatically."), t.status = i, this.selectedOrder = await this.api.orderInfo(t.uniqueId), await Promise.all([
          this.loadOrderLogs(t.uniqueId),
          this.loadOrderActions(t.uniqueId),
          e === "Open" && this.loadOrderLockStatus(t.uniqueId)
        ]), await this.loadOrders();
      } catch (i) {
        this.showError(O(i, "Could not update the order. Reload it before trying again."));
      } finally {
        this.stateSaving = !1, this.render();
      }
    }
  }
  renderOrderCustomData(e) {
    const t = Object.entries(e.customData || {}).filter(([r, i]) => r.trim() && typeof i == "string" && i.trim());
    return t.length ? `<dl class="ekmOrderCustomData" aria-label="Order custom data">${t.map(([r, i]) => `
      <div class="ekmOrderCustomData__item">
        <dt class="ekmOrderCustomData__key">${d(le(r))}</dt>
        <dd class="ekmOrderCustomData__value">${R(i)}</dd>
      </div>`).join("")}</dl>` : "";
  }
  renderPaymentCard(e) {
    var a, n, l, h, c, m, g, k, f, y, w, C, I;
    const t = (e.orderLines || []).reduce((E, A) => E + (Number(A.quantity) || 0), 0), r = ((a = e.shippingProvider) == null ? void 0 : a.title) || ((l = (n = e.shippingProvider) == null ? void 0 : n.properties) == null ? void 0 : l.nodeName) || "", i = this.giftcardEligibleValue(e), o = (E, A, b, x = !1) => `<div${x ? ' class="ekom-money-total"' : ""}><dt>${d(E)}</dt><dd class="ekom-money-description">${d(A)}</dd><dd>${d(b || "—")}</dd></div>`;
    return `<section class="ekom-detail-card ekom-payment-card"><h3>Payment ${T((h = e.status) == null ? void 0 : h.paymentStatus)}</h3><dl class="ekom-money-summary">${o("Subtotal", `${t} ${t === 1 ? "item" : "items"}`, (m = (c = e.subTotal) == null ? void 0 : c.withVat) == null ? void 0 : m.currencyString)}${o("Discount", e.coupon || "—", (g = e.discountAmount) != null && g.currencyString ? `${Number(e.discountAmount.value) ? "-" : ""}${e.discountAmount.currencyString}` : "")}${o("Shipping", r, (y = (f = (k = e.shippingProvider) == null ? void 0 : k.price) == null ? void 0 : f.withVat) == null ? void 0 : y.currencyString)}${i ? o("Gift cards", "Eligible value, already applied to the total", this.formatGiftcardAmount(i, e)) : ""}${o("Tax", "Included in total", (w = e.chargedVat) == null ? void 0 : w.currencyString)}${o("Total", "", (C = e.chargedAmount) == null ? void 0 : C.currencyString, !0)}</dl>${(I = e.giftcards) != null && I.length ? `<div class="ekom-payment-breakdown">${this.renderGiftcards(e)}</div>` : ""}${this.renderPaymentDetails(e)}</section>`;
  }
  renderPaymentDetails(e) {
    var o, a, n, l, h, c, m, g;
    const t = (k) => `<dl>${k.map((f) => `<div><dt>${d(f.label)}</dt><dd><span>${d(f.value)}</span>${!["Currency", "Paid date", "Authorised", "Captured"].includes(f.label) && f.value && f.value !== "Not recorded" && f.value !== "—" ? `<button type="button" class="ekom-payment-copy" data-action="copy-provider-value" data-copy="${d(f.value)}" aria-label="Copy ${d(f.label)}" title="Copy ${d(f.label)}"><svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" aria-hidden="true"><rect x="8" y="8" width="12" height="12" rx="2"/><path d="M16 8V4H4v12h4"/></svg></button>` : ""}</dd></div>`).join("")}</dl>`, r = (o = this.orderPayments) == null ? void 0 : o.current, i = r ? this.paymentFields(r, e) : [];
    return i.push(...j((a = e.paymentProvider) == null ? void 0 : a.customData, "custompayment").map(([k, f]) => ({ label: H(D(k)), value: f }))), r || i.push({ label: "Paid date", value: e.paidDate ? $(e.paidDate) : "Not recorded" }), i.push({ label: "Currency", value: (r == null ? void 0 : r.currency) || e.currency || ((l = (n = e.storeInfo) == null ? void 0 : n.currency) == null ? void 0 : l.isoCurrencySymbol) || "Not recorded" }), `<section class="ekom-payment-details" aria-label="Payment details"><div class="ekom-payment-detail-grid"><section class="ekom-payment-detail-box"><header><span class="ekom-payment-kind">Payment</span><h4>${d(((h = e.paymentProvider) == null ? void 0 : h.title) || ((m = (c = e.paymentProvider) == null ? void 0 : c.properties) == null ? void 0 : m.nodeName) || "Not recorded")}</h4>${T((g = e.status) == null ? void 0 : g.paymentStatus)}</header>${t(i)}</section>${(e.giftcards || []).map((k) => {
      const f = oe(k).filter((y) => y.label !== V("code")).map((y) => y.label === V("amount") ? { ...y, value: this.formatGiftcardAmount(k.amount, e) } : y);
      return `<section class="ekom-payment-detail-box"><header><span class="ekom-payment-kind ekom-payment-kind-gift">Gift card</span><h4>${d(k.code)}</h4><span class="ekom-gift-state">${d(ne(k).status)}</span></header>${t(f)}</section>`;
    }).join("")}</div>${this.renderPaymentAttempts(e)}</section>`;
  }
  /** The rows of the payment card that come from the order's recorded payment. */
  paymentFields(e, t) {
    return [
      { label: "Transaction ID", value: e.transactionId || "Not recorded" },
      { label: "Authorised", value: e.authorizedUtc ? $(e.authorizedUtc) : "" },
      { label: "Captured", value: e.capturedUtc ? $(e.capturedUtc) : "Not captured" },
      { label: "Amount", value: this.formatPaymentAmount(e.amount, e.currency, t) },
      { label: "Authorization code", value: e.authorizationCode || "" },
      { label: "Card", value: [e.cardBrand, e.maskedCardNumber].filter(Boolean).join(" ") },
      { label: "Payment method", value: e.paymentMethod || "" },
      ...(e.details || []).map((i) => ({ label: i.label, value: i.value || "" }))
    ].filter((i) => i.value);
  }
  formatPaymentAmount(e, t, r) {
    var o, a, n, l;
    const i = ((a = (o = r.storeInfo) == null ? void 0 : o.currency) == null ? void 0 : a.currencyValue) || "en-US";
    try {
      return new Intl.NumberFormat(i, { style: "currency", currency: t || ((l = (n = r.storeInfo) == null ? void 0 : n.currency) == null ? void 0 : l.isoCurrencySymbol) }).format(e);
    } catch {
      return [e, t].filter((h) => h != null && h !== "").join(" ");
    }
  }
  /** Every payment attempt of the order and manual payment status changes, collapsed by default. */
  renderPaymentAttempts(e) {
    var l, h;
    const t = ((l = this.orderPayments) == null ? void 0 : l.attempts) || [], r = ((h = this.orderPayments) == null ? void 0 : h.manualChanges) || [];
    if (!t.length && !r.length) return "";
    const i = (c, m) => `<button type="button" class="ekom-payment-copy" data-action="copy-provider-value" data-copy="${d(c)}" aria-label="Copy ${d(m)}" title="Copy ${d(m)}"><svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" aria-hidden="true"><rect x="8" y="8" width="12" height="12" rx="2"/><path d="M16 8V4H4v12h4"/></svg></button>`, o = (c) => `<table class="ekom-log-table"><thead><tr><th>Date</th><th>Event</th><th>Amount</th><th>By</th><th>Message</th></tr></thead><tbody>${c.map((m) => `<tr><td>${d($(m.occurredUtc))}</td><td>${d(m.type)}</td><td>${d(m.type === "Manual" ? "" : this.formatPaymentAmount(m.amount, m.currency, e))}</td><td>${d(m.actor)}</td><td>${d(m.message)}</td></tr>`).join("")}</tbody></table>`, a = t.map((c) => `<li class="ekom-payment-attempt"><div class="ekom-payment-attempt-head"><span>${d($(c.createdUtc))}</span><strong>${d(c.provider || "Not recorded")}</strong>${T(c.status)}<span class="ekom-payment-attempt-amount">${d(this.formatPaymentAmount(c.amount, c.currency, e))}</span></div>${c.message ? `<p class="ekom-payment-attempt-message">${d(c.message)}</p>` : ""}<details><summary>Events and technical details</summary>${o(c.events || [])}<dl class="ekom-payment-attempt-ids">${c.transactionId ? `<div><dt>Transaction ID</dt><dd><span>${d(c.transactionId)}</span>${i(c.transactionId, "Transaction ID")}</dd></div>` : ""}${c.paymentId ? `<div><dt>Payment ID</dt><dd><span>${d(c.paymentId)}</span>${i(c.paymentId, "Payment ID")}</dd></div>` : ""}${c.attemptId ? `<div><dt>Checkout attempt ID</dt><dd><span>${d(c.attemptId)}</span>${i(c.attemptId, "Checkout attempt ID")}</dd></div>` : ""}</dl></details></li>`).join(""), n = r.length ? `<h5>Manual status changes</h5><ul class="ekom-payment-manual">${r.map((c) => `<li>${d($(c.occurredUtc))} · Set to ${T(c.manualStatus)} by ${d(c.actor || "Unknown user")}</li>`).join("")}</ul>` : "";
    return `<details class="ekom-payment-attempts"><summary>Payment attempts (${t.length})</summary>${t.length ? `<ul>${a}</ul>` : ""}${n}</details>`;
  }
  renderShipment(e) {
    var E, A, b, x, F, M, N, U;
    const t = e.shippingProvider, r = (t == null ? void 0 : t.title) || ((E = t == null ? void 0 : t.properties) == null ? void 0 : E.nodeName) || "No shipping provider", i = ((A = this.orderShipments) == null ? void 0 : A.current) || null, o = j(t == null ? void 0 : t.customData, "customshipping"), a = (P) => {
      var L;
      return ((L = o.find(([be]) => D(be).replace(/[_ -]/g, "").toLowerCase() === P.toLowerCase())) == null ? void 0 : L[1]) || "";
    }, n = i ? i.trackingNumber || "" : a("TrackingNumber"), l = i ? i.state : a("ShipmentState"), h = i ? i.trackingUrl || "" : a("TrackingUrl"), c = /^https?:\/\//i.test(h) ? h : "", m = Q(i == null ? void 0 : i.carrierAlias) || r, g = ((b = e.customerInformation) == null ? void 0 : b.customer) || {}, k = ((x = e.customerInformation) == null ? void 0 : x.shipping) || {}, f = W(k) ? k : g, y = (P, L) => `<button type="button" class="ekom-shipment-copy" data-action="copy-provider-value" data-copy="${d(P)}" aria-label="Copy ${d(L)}" title="Copy ${d(L)}"><svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" aria-hidden="true"><rect x="8" y="8" width="12" height="12" rx="2"/><path d="M16 8V4H4v12h4"/></svg></button>`, w = l ? ` ekom-shipment-state--${de(l)}` : "", C = i ? Ke(i).map(([P, L]) => `<div><dt>${d(P)}</dt><dd>${d(L)}</dd></div>`).join("") : "", I = i ? [...Ge(i, (M = (F = t == null ? void 0 : t.price) == null ? void 0 : F.withVat) == null ? void 0 : M.currencyString), ...o.filter(([P]) => !Be.has(D(P).toLowerCase())).map(([P, L]) => [le(D(P)), L])] : o.map(([P, L]) => [H(D(P)), L]);
    return `<section class="ekom-detail-card ekom-shipment"><div class="ekom-shipment-grid"><section class="ekom-shipment-box"><div class="ekom-shipment-heading"><h4>Shipment</h4>${l ? `<span class="ekom-shipment-state${w}">${d(K(l))}</span>` : ""}</div><div class="ekom-shipment-tracking"><span>Tracking number</span><div><strong>${d(n || "Not available")}</strong>${n ? y(n, "tracking number") : ""}${t ? '<button type="button" class="ekom-shipment-copy" data-action="open-shipment-tracking-editor" aria-label="Edit tracking number" title="Edit tracking number"><svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" aria-hidden="true"><path d="M12 20h9M16 3l5 5L7 22l-5 1 1-5Z"/></svg></button>' : ""}${c ? `<a href="${d(c)}" target="_blank" rel="noopener noreferrer">Track at ${d(m)} ↗</a>` : ""}</div></div>${i != null && i.lastError ? `<p class="ekom-shipment-error" role="alert">${d(i.lastError)}</p>` : ""}${C ? `<dl class="ekom-shipment-facts">${C}</dl>` : ""}</section><section class="ekom-shipment-box"><div class="ekom-shipment-heading"><h4>Method</h4><strong>${d(((U = (N = t == null ? void 0 : t.price) == null ? void 0 : N.withVat) == null ? void 0 : U.currencyString) || "—")}</strong></div><h3>${d(r)}</h3><div class="ekom-shipment-address"><span>Deliver to</span><strong>${R([f.address, f.apartment].filter(Boolean).join(", ") || "No address recorded")}</strong><span>${R([f.zipCode, f.city].filter(Boolean).join(" "))}</span><span>${R(f.country)}</span></div><div><button type="button" data-action="open-shipping-provider-editor">${t ? "Change shipping provider" : "Add shipping provider"}</button></div></section></div>${I.length ? `<details class="ekom-shipment-data" open><summary><strong>Provider data</strong><span>${I.length} fields from ${d(r)}</span><span class="ekom-shipment-hide">Hide ▴</span><span class="ekom-shipment-show">Show ▾</span></summary><dl>${I.map(([P, L]) => `<div><dt>${d(P)}</dt><dd><span>${d(L || "—")}</span>${L ? y(L, P) : ""}</dd></div>`).join("")}</dl></details>` : ""}${this.renderShipmentHistory()}</section>`;
  }
  /** What happened to the current shipment, and the shipments before it. */
  renderShipmentHistory() {
    const e = this.orderShipments, t = e == null ? void 0 : e.current;
    if (!e || !t) return "";
    const r = e.shipments.filter((a) => a.shipmentId !== t.shipmentId), i = (a) => a.events.length ? `<ul class="ekom-shipment-events">${a.events.map((n) => `<li><span>${d($(n.occurredUtc))}</span><strong>${d(Ve(n))}</strong><span>${d(n.actor || "")}</span>${n.message ? `<p>${d(n.message)}</p>` : ""}</li>`).join("")}</ul>` : "", o = r.length ? `<h5>Earlier shipments</h5><ul class="ekom-shipment-earlier">${r.map((a) => `<li><div><span>${d($(a.createdUtc))}</span><span class="ekom-shipment-state ekom-shipment-state--${de(a.state)}">${d(K(a.state))}</span><strong>${d(a.trackingNumber || "No tracking number")}</strong><span>${d(Q(a.carrierAlias) || a.provider || "")}</span></div><details><summary>Events</summary>${i(a)}</details></li>`).join("")}</ul>` : "";
    return `<details class="ekom-shipment-history"><summary>Shipment history (${t.events.length})</summary>${i(t)}${o}</details>`;
  }
  renderShipmentTrackingEditor() {
    const e = this.shipmentTrackingSaving ? "disabled" : "";
    return `<div class="ekmCustomerInformationModal"><div class="ekmCustomerInformationModal__panel ekom-editor-shipment-tracking" role="dialog" aria-modal="true" aria-label="Tracking number"><div class="ekmOverlay__header"><h3>Tracking number</h3><button class="btn-reset" type="button" aria-label="Close tracking number" data-action="close-shipment-tracking-editor" ${e}>&times;</button></div><div class="ekmOverlay__content"><label class="control-group">Tracking number<input type="text" data-field="shipmentTrackingNumber" value="${d(this.shipmentTrackingNumber)}" maxlength="200" ${e}></label><label class="control-group">Tracking link<input type="url" data-field="shipmentTrackingUrl" value="${d(this.shipmentTrackingUrl)}" placeholder="https://" maxlength="2000" ${e}></label><p>The change is added to the shipment history and the activity log.</p></div><div class="ekmOverlay__footer"><button type="button" data-action="close-shipment-tracking-editor" ${e}>Cancel</button><button type="button" class="btn-primary" data-action="save-shipment-tracking" ${e}>${this.shipmentTrackingSaving ? "Saving…" : "Save"}</button></div></div></div>`;
  }
  async saveShipmentTracking() {
    var i, o, a, n;
    if (!((i = this.selectedOrder) != null && i.uniqueId) || this.shipmentTrackingSaving)
      return;
    const e = (((o = this.querySelector('[data-field="shipmentTrackingNumber"]')) == null ? void 0 : o.value) || "").trim(), t = (((a = this.querySelector('[data-field="shipmentTrackingUrl"]')) == null ? void 0 : a.value) || "").trim();
    if (this.shipmentTrackingNumber = e, this.shipmentTrackingUrl = t, !e && !((n = this.orderShipments) != null && n.current)) {
      this.showError("Enter a tracking number.");
      return;
    }
    if (t && !/^https?:\/\//i.test(t)) {
      this.showError("The tracking link must start with http:// or https://.");
      return;
    }
    const r = this.selectedOrder.uniqueId;
    this.shipmentTrackingSaving = !0, this.render();
    try {
      this.orderShipments = await this.api.updateShipmentTracking(r, e, t), this.shipmentTrackingEditorOpen = !1, this.showSuccess("Tracking number updated."), await this.loadOrderLogs(r);
    } catch (l) {
      this.showError(O(l, "Error updating the tracking number."));
    } finally {
      this.shipmentTrackingSaving = !1, this.render();
    }
  }
  renderPrintableOrder(e) {
    var a, n, l, h, c, m;
    const t = ((a = e.customerInformation) == null ? void 0 : a.customer) || {}, r = ((n = e.customerInformation) == null ? void 0 : n.shipping) || {}, i = this.getOrderStatusValue(e.orderStatus), o = ((l = v.statusList.find((g) => te(g) === i)) == null ? void 0 : l.label) || i;
    return `
      <main class="ekmOrder">
        <h1>Order number: ${d(e.referenceId)}</h1>
        <p>Order status: ${d(((h = e.status) == null ? void 0 : h.orderStatus) || o)}</p>
        ${e.status ? `<p>Payment status: ${d(e.status.paymentStatus.replace(/([a-z])([A-Z])/g, "$1 $2"))} · Fulfillment: ${d(e.status.fulfillmentStatus.replace(/([a-z])([A-Z])/g, "$1 $2"))}</p>` : ""}
        <p>UniqueId: ${d(e.uniqueId)}</p>
        <p>Created date: ${d($(e.createDate))}</p>
        <p>Paid date: ${d($(e.paidDate))}</p>
        <p>Store: ${d(((c = e.storeInfo) == null ? void 0 : c.alias) || e.storeAlias)}</p>
        <p>Payment: <strong>${d((m = e.chargedAmount) == null ? void 0 : m.currencyString)}</strong></p>
        ${this.renderOrderCustomData(e)}
        <section class="ekmSplit">
          <div class="ekmSplit__column"><h4>Billing</h4>${this.renderAddress(t)}${this.renderExtraProperties(t.properties, "customer")}</div>
          <div class="ekmSplit__column"><h4>Shipping</h4>${W(r) ? `${this.renderAddress(r)}${this.renderExtraProperties(r.properties, "shipping")}` : "<p>Same as billing address</p>"}</div>
        </section>
        <section class="ekmSplit">
          <div class="ekmSplit__column">${this.renderProvider("Payment Method", e.paymentProvider, "custompayment")}</div>
          <div class="ekmSplit__column">${this.renderProvider("Shipping Method", e.shippingProvider, "customshipping")}</div>
        </section>
        ${this.renderGiftcards(e)}
        ${this.renderOrderLines(e)}
      </main>`;
  }
  renderAddress(e) {
    return ["name", "email", "address", "apartment", "city", "country", "zipCode", "phone"].filter((t) => e[t]).map((t) => `<p>${H(t)}: ${R(e[t])}</p>`).join("");
  }
  renderExtraProperties(e, t) {
    const r = j(e, t);
    return r.length ? `<h5 style="margin-top:20px; font-weight:bold;">${t === "customshipping" ? "Shipping Provider Custom" : `Extra ${t === "shipping" ? "Shipping" : "Customer"}`} Data</h5><ul>${r.map(([i, o]) => `<li><strong>${d(D(i))}</strong>: ${d(o)}</li>`).join("")}</ul>` : "";
  }
  renderProvider(e, t, r) {
    var o, a;
    if (!t)
      return "";
    const i = typeof t.title == "string" && t.title.trim() ? t.title : (o = t.properties) == null ? void 0 : o.nodeName;
    return `<h4>${d(e)}</h4><h4><strong>${d(i)}</strong></h4>${t.price ? `<p>Price: ${d((a = t.price.withVat) == null ? void 0 : a.currencyString)}</p>` : ""}${this.renderExtraProperties(t.customData, r)}`;
  }
  renderGiftcards(e) {
    const t = Array.isArray(e.giftcards) ? e.giftcards : [];
    return t.length ? `<div class="ekmOrderGiftcards"><h4>Gift cards</h4><ul class="ekmOrderGiftcards__list">${t.map((r) => {
      const i = ne(r), o = oe(r);
      return `<li><div class="ekmOrderGiftcards__summary"><strong>${d(r.code)}</strong><strong>${d(this.formatGiftcardAmount(r.amount, e))}</strong><span>${d(i.status)}</span></div>
        <p>${d(i.expiryLabel)}: ${d(i.expiry)}</p>
        ${i.warning ? `<p role="alert">${d(i.warning)}</p>` : ""}
        <div class="ekmOrderGiftcards__actions">${this.orderActions.filter((a) => a.giftcardCode != null && a.giftcardCode === r.code).map((a) => this.renderAction(a)).join("")}</div>
        <details><summary>More details</summary><dl>${o.map((a) => `<dt>${d(a.label)}</dt><dd>${d(a.value)}</dd>`).join("")}</dl></details></li>`;
    }).join("")}</ul></div>` : "";
  }
  formatGiftcardAmount(e, t) {
    var o, a, n, l;
    const r = ((a = (o = t.storeInfo) == null ? void 0 : o.currency) == null ? void 0 : a.currencyValue) || "en-US", i = ((l = (n = t.storeInfo) == null ? void 0 : n.currency) == null ? void 0 : l.isoCurrencySymbol) || t.currency;
    try {
      return new Intl.NumberFormat(r, { style: "currency", currency: i }).format(e);
    } catch {
      return String(e);
    }
  }
  get recoveryBusy() {
    return !!this.recoveryOperation || this.recoveryLoading || this.recoveryError || this.recoveryRefreshError || !!this.executingActionKey || this.releasingOrderLock || this.orderLockLoading || this.orderLockError || this.orderActionsLoading || this.orderActionsError;
  }
  renderGiftcardRecovery() {
    var t;
    if (((t = this.recoveryAttempts) == null ? void 0 : t.length) === 0 && !this.recoveryLoading && !this.recoveryError && !this.recoveryOperation && !this.recoveryMessage && !this.recoveryActionError && !this.recoveryRefreshError && !this.orderActionsError)
      return "";
    const e = (r, i) => `<dt>${d(r)}</dt><dd>${d(i ?? "Not recorded")}</dd>`;
    return `<section class="ekmOrderTracking ekmGiftcardRecovery"><h4>Failed gift-card preparation</h4>
      <p>Recovery history for failed checkout preparation, not accepted payment. These actions do not refund a payment or retry checkout.</p>
      ${this.recoveryMessage ? `<p role="status">${d(this.recoveryMessage)}</p>` : ""}
      ${this.recoveryActionError ? `<p role="alert">${d(this.recoveryActionError)}</p>` : ""}
      ${this.recoveryRefreshError ? '<p role="alert">We could not refresh all order details. Reopen the order before taking another recovery action.</p>' : ""}
      ${this.orderActionsError ? '<p role="alert">We could not refresh order actions. Recovery actions are unavailable. Reopen the order to try again.</p>' : ""}
      ${this.recoveryLoading ? "<p>Loading recovery history...</p>" : ""}
      ${this.recoveryError ? '<p role="alert">We could not load gift-card recovery history. Recovery actions are unavailable. Reopen the order to try again.</p>' : ""}
      ${this.recoveryAttempts === void 0 && !this.recoveryLoading && !this.recoveryError ? "<p>Recovery history has not been checked. Recovery actions are unavailable.</p>" : ""}
      ${(this.recoveryAttempts || []).map((r) => {
      const i = r.canReconcile && !!r.reconcileToken;
      return `<article><h5>Preparation attempt: ${d(r.attemptId)}</h5>
          <dl>${e("Created", $(r.createdUtc))}${e("Recovery state", r.state)}${e("Reason", r.reason)}</dl>
          ${r.hasUnknownEffects ? '<p role="alert">Unknown provider effects need reconciliation. A missing claim reference is not evidence that no hold exists. Do not release by card number or amount.</p>' : ""}
          ${r.claims.map((o) => {
        const a = o.canRelease && !!o.releaseToken;
        return `<div class="ekmGiftcardRecovery__claim"><dl>${e("Masked card", o.cardReference)}${e("Claim reference", o.claimReference)}${e("Provider", o.provider)}${e("Account", o.account)}${e("Requested amount", `${o.requestedAmount} ${o.currency}`)}${e("Raw returned amount", o.rawReturnedAmount)}${e("Returned amount type", o.returnedAmountType)}${e("Raw expiry", o.rawExpiry)}${e("Cleanup status", o.cleanupState)}</dl>
              ${o.claimReference ? `<button type="button" class="btn-outline" data-action="release-giftcard-recovery" data-attempt-id="${d(r.attemptId)}" data-claim-id="${d(o.id)}" ${!a || this.recoveryBusy ? "disabled" : ""}>Release failed-preparation hold${this.recoveryOperation === `release:${r.attemptId}:${o.id}` ? " (Working...)" : ""}</button>` : "<p>Missing claim reference: needs reconciliation. No release action is available.</p>"}
              <p>${d(a && o.claimReference ? "Release allowed after confirmation." : o.unavailableReason || "Release unavailable; check reconciliation requirements.")}</p></div>`;
      }).join("")}
          ${!r.claims.length && r.hasUnknownEffects ? "<p>No known claim to release. Reconcile unknown provider effects.</p>" : ""}
          <button type="button" class="btn-outline" data-action="reconcile-giftcard-recovery" data-attempt-id="${d(r.attemptId)}" ${!i || this.recoveryBusy ? "disabled" : ""}>Reconcile failed preparation${this.recoveryOperation === `reconcile:${r.attemptId}` ? " (Working...)" : ""}</button>
          <p>${d(i ? "Reconciliation allowed after confirmation." : r.unavailableReason || "Reconciliation unavailable.")}</p>
        </article>`;
    }).join("")}</section>`;
  }
  renderDesignOrderLines(e) {
    const t = Array.isArray(e.orderLines) ? e.orderLines : [], r = t.reduce((i, o) => i + (Number(o.quantity) || 0), 0);
    return `<div class="ekom-card-heading ekom-lines-heading"><h3>Order lines</h3><span>${t.length} ${t.length === 1 ? "line" : "lines"} · ${r} ${r === 1 ? "item" : "items"}</span><button type="button" data-action="open-order-line-editor">Add order line</button></div><div class="ekom-lines-scroll"><table class="ekom-design-lines"><thead><tr><th>Product</th><th>Quantity</th><th>Unit price</th><th>VAT</th><th>Discount</th><th>Total</th><th><span class="ekom-sr-only">Actions</span></th></tr></thead><tbody>${t.map((i) => {
      var o, a, n, l, h, c, m, g, k, f, y, w;
      return `<tr><td><div class="ekmOrderLineProduct">${ce(i)}<div>${ue(i.product)}<small>${d((o = i.product) == null ? void 0 : o.sku)}</small>${i.variant ? `<small>${d(i.variant.title)}${typeof i.variant.sku == "string" && i.variant.sku.trim() ? ` (${d(i.variant.sku)})` : ""}</small>` : ""}${he(i)}</div></div></td><td>${d(i.quantity)}</td><td>${d((l = (n = (a = i.product) == null ? void 0 : a.price) == null ? void 0 : n.withVat) == null ? void 0 : l.currencyString)}</td><td>${d((c = (h = i.amount) == null ? void 0 : h.vat) == null ? void 0 : c.currencyString)}</td><td>${d((g = (m = i.amount) == null ? void 0 : m.discountAmount) == null ? void 0 : g.currencyString)}</td><td><strong>${d((f = (k = i.amount) == null ? void 0 : k.withVat) == null ? void 0 : f.currencyString)}</strong></td><td><button type="button" class="btn-reset" data-action="remove-order-line" data-order-line-id="${d(i.key)}" data-product-title="${d((y = i.product) == null ? void 0 : y.title)}" ${this.removingOrderLineId === i.key ? "disabled" : ""} aria-label="Remove ${d((w = i.product) == null ? void 0 : w.title)}">×</button></td></tr>`;
    }).join("")}</tbody></table></div>`;
  }
  renderOrderLines(e) {
    var o, a, n, l, h, c, m;
    const t = Array.isArray(e.orderLines) ? e.orderLines : [], r = typeof e.coupon == "string" ? e.coupon.trim() : "", i = r ? `Discount (${r})` : "Discount";
    return `
      <div style="align-items:center; display:flex; gap:10px; justify-content:space-between;"><h4>Order Details</h4><button type="button" class="btn-outline" data-action="open-order-line-editor">Add order line</button></div>
      <div class="umb-table">
        <div class="umb-table-head"><div class="umb-table-row"><div class="umb-table-cell"></div><div class="umb-table-cell not-fixed">Product</div><div class="umb-table-cell">Quantity</div><div class="umb-table-cell">Unit Price (inc VAT)</div><div class="umb-table-cell">Vat</div><div class="umb-table-cell">Discount</div><div class="umb-table-cell">Total (inc VAT)</div></div></div>
        <div class="umb-table-body">
          ${t.map((g) => {
      var k, f, y, w, C, I, E, A, b, x, F, M, N, U;
      return `<div class="umb-table-row"><div class="umb-table-cell"><button type="button" class="btn-reset" data-action="remove-order-line" data-order-line-id="${d(g.key)}" data-product-title="${d((k = g.product) == null ? void 0 : k.title)}" ${this.removingOrderLineId === g.key ? "disabled" : ""} aria-label="Remove ${d((f = g.product) == null ? void 0 : f.title)}" title="Remove order line">&#128465;</button></div><div class="umb-table-cell not-fixed"><div class="ekmOrderLineProduct">${ce(g)}<div class="ekmOrderLineProduct__details"><span>${ue(g.product)}${(w = (y = g.product) == null ? void 0 : y.sku) != null && w.trim() ? ` (${d(g.product.sku)})` : ""}</span>${g.variant ? `<small style="display:block; margin-top:3px;">${d(g.variant.title)} ${(C = g.variant.sku) != null && C.trim() ? `(${d(g.variant.sku)})` : ""}</small>` : ""}${he(g)}</div></div></div><div class="umb-table-cell">${d(g.quantity)}</div><div class="umb-table-cell">${d((A = (E = (I = g.product) == null ? void 0 : I.price) == null ? void 0 : E.withVat) == null ? void 0 : A.currencyString)}</div><div class="umb-table-cell">${d((x = (b = g.amount) == null ? void 0 : b.vat) == null ? void 0 : x.currencyString)}</div><div class="umb-table-cell">-${d((M = (F = g.amount) == null ? void 0 : F.discountAmount) == null ? void 0 : M.currencyString)}</div><div class="umb-table-cell"><strong>${d((U = (N = g.amount) == null ? void 0 : N.withVat) == null ? void 0 : U.currencyString)}</strong></div></div>`;
    }).join("")}
        </div>
        <div class="umb-table-footer">
          <div class="umb-table-row"><div class="umb-table-cell"></div><div class="umb-table-cell not-fixed"></div><div class="umb-table-cell"></div><div class="umb-table-cell"></div><div class="umb-table-cell"></div><div class="umb-table-cell">Sub Total (inc VAT)</div><div class="umb-table-cell">${d((a = (o = e.subTotal) == null ? void 0 : o.withVat) == null ? void 0 : a.currencyString)}</div></div>
          <div class="umb-table-row"><div class="umb-table-cell"></div><div class="umb-table-cell not-fixed"></div><div class="umb-table-cell"></div><div class="umb-table-cell"></div><div class="umb-table-cell"></div><div class="umb-table-cell">${d(i)}</div><div class="umb-table-cell">-${d((n = e.discountAmount) == null ? void 0 : n.currencyString)}</div></div>
          ${e.shippingProvider ? `<div class="umb-table-row"><div class="umb-table-cell"></div><div class="umb-table-cell not-fixed"></div><div class="umb-table-cell"></div><div class="umb-table-cell"></div><div class="umb-table-cell"></div><div class="umb-table-cell">Shipping Total</div><div class="umb-table-cell">${d((h = (l = e.shippingProvider.price) == null ? void 0 : l.withVat) == null ? void 0 : h.currencyString)}</div></div>` : ""}
          ${this.renderGiftcardTotal(e)}
          <div class="umb-table-row"><div class="umb-table-cell"></div><div class="umb-table-cell not-fixed"></div><div class="umb-table-cell"></div><div class="umb-table-cell"></div><div class="umb-table-cell"></div><div class="umb-table-cell">Vat</div><div class="umb-table-cell">${d((c = e.chargedVat) == null ? void 0 : c.currencyString)}</div></div>
          <div class="umb-table-row"><div class="umb-table-cell"></div><div class="umb-table-cell not-fixed"></div><div class="umb-table-cell"></div><div class="umb-table-cell"></div><div class="umb-table-cell"></div><div class="umb-table-cell">Total</div><div class="umb-table-cell"><strong>${d((m = e.chargedAmount) == null ? void 0 : m.currencyString)}</strong></div></div>
        </div>
      </div>
    `;
  }
  /** Value of the order's gift cards that are claimed or have not expired. */
  giftcardEligibleValue(e) {
    return (Array.isArray(e.giftcards) ? e.giftcards : []).reduce((r, i) => r + (i.amount > 0 && (i.claimed || !i.validUntil || Date.parse(i.validUntil) > Date.now()) ? i.amount : 0), 0);
  }
  renderGiftcardTotal(e) {
    const t = this.giftcardEligibleValue(e);
    return t ? `<div class="umb-table-row"><div class="umb-table-cell"></div><div class="umb-table-cell not-fixed"></div><div class="umb-table-cell"></div><div class="umb-table-cell"></div><div class="umb-table-cell"></div><div class="umb-table-cell" title="Payable total already includes applicable gift cards; eligible value may exceed the order total.">Gift cards (eligible value)</div><div class="umb-table-cell">${d(this.formatGiftcardAmount(t, e))}</div></div>` : "";
  }
  renderTracking(e) {
    const t = e.tracking;
    return We(t) ? `<div class="ekmOrderTracking"><h4>Tracking</h4>${Ze(t)}</div>` : '<div class="ekmOrderTracking"><h4>Tracking</h4><p>No tracking data was captured for this order.</p></div>';
  }
  renderConsent(e) {
    const t = e.consent;
    return Je(t) ? `<div class="ekmOrderTracking"><h4>Consent</h4>${S("Resolved", $(t.resolvedAtUtc))}${S("Source", t.source)}${S("Analytics", me(t.analytics))}${S("Marketing", me(t.marketing))}</div>` : '<div class="ekmOrderTracking"><h4>Consent</h4><p>No consent data was captured for this order.</p></div>';
  }
  renderActivityLogs() {
    return this.orderLogsLoading ? '<div class="ekmOrderActivityLog"><h4>Activity log</h4><p>Loading activity...</p></div>' : this.orderLogsError ? '<div class="ekmOrderActivityLog"><h4>Activity log</h4><p>Unable to load activity log.</p></div>' : this.orderLogs.length ? `<div class="ekmOrderActivityLog"><h4>Activity log</h4><div class="ekom-log-scroll"><table class="ekom-log-table"><thead><tr><th>Date</th><th>Type</th><th class="ekom-log-actor">Actor</th><th>Message</th></tr></thead><tbody>${this.orderLogs.map((t, r) => {
      var n;
      const i = t.message ?? "", o = this.activityLogExpandedIndexes.has(r), a = this.canExpandActivityLog(i) ? `<button type="button" class="btn-reset ekmOrderActivityLog__toggle" data-action="toggle-activity-log" data-log-index="${r}">${o ? "Show less" : "Show more"}</button>` : "";
      return `<tr><td class="ekmOrderActivityLog__date">${d($(t.date))}</td><td><span class="ekom-log-type ${this.getActivityLogTypeClass(t)}">${t.logType === se ? "Success" : t.logType === ae ? "Alert" : "Info"}</span></td><td class="ekom-log-actor">${d(((n = t.userName) == null ? void 0 : n.trim()) || "Unknown")}</td><td><div class="ekmOrderActivityLog__message${o ? " ekmOrderActivityLog__message--expanded" : ""}">${d(i)}</div>${a}</td></tr>`;
    }).join("")}</tbody></table></div></div>` : '<div class="ekmOrderActivityLog"><h4>Activity log</h4><p>No activity yet.</p></div>';
  }
  getActivityLogTypeClass(e) {
    switch (e.logType) {
      case se:
        return "ekmOrderActivityLog__icon--success";
      case ae:
        return "ekmOrderActivityLog__icon--alert";
      default:
        return "ekmOrderActivityLog__icon--info";
    }
  }
  canExpandActivityLog(e) {
    return e.length > Ue;
  }
  renderStateDot(e) {
    return `<span class="ekom-state-dot" data-state="${d(e || "")}" aria-hidden="true"></span>`;
  }
  renderOrderActions() {
    const e = this.orderActions.filter((t) => t.giftcardCode == null);
    return `<div class="ekom-detail-actions"><button type="button" data-action="print-order" class="ekom-print-button" aria-label="Print order" title="Print order"><svg aria-hidden="true" width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M6 9V3h12v6"></path><rect x="3" y="9" width="18" height="8" rx="2"></rect><path d="M6 14h12v7H6z"></path></svg></button>${e.length ? '<span class="ekom-action-divider" aria-hidden="true"></span>' : ""}${e.map((t) => this.renderAction(t)).join("")}${this.orderActionsLoading ? '<span role="status">Loading actions...</span>' : ""}</div>`;
  }
  renderAction(e) {
    const t = this.executingActionKey === e.key;
    return `<span style="display:inline-block; margin:4px;"><button type="button" class="${e.look === "primary" ? "btn-success" : "btn-outline"}" data-action="execute-order-action" data-action-key="${d(e.key)}" ${e.enabled === !1 || this.executingActionKey || this.releasingOrderLock || this.recoveryOperation ? "disabled" : ""}>${d(e.label)}${t ? " (Working...)" : ""}</button>${e.enabled === !1 && e.disabledReason ? `<small style="display:block;">${d(e.disabledReason)}</small>` : ""}</span>`;
  }
  renderOrderLockStatus() {
    const e = this.orderLockStatus, t = this.orderLockWarning ? `<p role="alert">${d(this.orderLockWarning)}</p>` : "", r = this.orderLockError ? '<p role="alert">We could not check whether checkout is locked. Reopen the order to try again.</p>' : "", i = this.orderLockReleaseError ? `<p role="alert">${d(this.orderLockReleaseError)}</p>` : "";
    if (!(e != null && e.hasLock))
      return `${t}${r}${i}${this.orderLockLoading ? "<p>Checking checkout...</p>" : ""}`;
    const o = !e.canRelease || !e.releaseToken ? e.releaseUnavailableReason || "This checkout lock cannot be released right now." : "";
    return `<section class="ekmOrderTracking"><h4>Checkout is locked</h4>${t}${r}${i}<p>${e.reconciliationRequired && !e.paymentOperationLocked && !e.preparationLocked ? "The previous payment needs checking before the customer can pay or edit their basket." : "A previous checkout did not finish. This prevents the customer from paying or editing their basket."}</p><p>If you have checked that no payment is being processed, Release Lock resets checkout and lets the customer try again.</p><button type="button" class="btn-outline" data-action="release-order-lock" ${o || this.orderLockLoading || this.orderLockError || this.releasingOrderLock || this.executingActionKey || this.recoveryOperation ? "disabled" : ""}>Release Lock</button>${o ? `<p>${d(o)}</p>` : ""}<details><summary>Technical details</summary><ul>${e.paymentOperationLocked ? "<li>Payment operation ownership retained.</li>" : ""}${e.preparationLocked ? "<li>Checkout preparation ownership retained.</li>" : ""}${e.reconciliationRequired ? "<li>Reconciliation required.</li>" : ""}</ul><p>Attempt ID: ${d(e.attemptId || "Not available")}</p><p>Attempt state: ${d(e.attemptState || "Not available")}</p></details></section>`;
  }
  renderCustomerEditor() {
    const e = this.customerEditModel;
    return e ? `<div class="ekmCustomerInformationModal"><div class="ekmCustomerInformationModal__panel ekom-editor-customer" role="dialog" aria-modal="true" aria-label="Edit customer information"><div class="ekmOverlay__header"><h3>Edit customer information</h3><button class="btn-reset" type="button" aria-label="Close edit customer information" data-action="close-customer-editor" ${this.customerSaving ? "disabled" : ""}>&times;</button></div><div class="ekmOverlay__content"><div class="ekmSplit"><div class="ekmSplit__column"><h4>Billing</h4>${this.renderCustomerFields(e.customer, "customer")}</div><div class="ekmSplit__column"><h4>Shipping</h4>${this.renderCustomerFields(e.shipping, "shipping")}</div></div></div><div class="ekom-editor-footer"><button class="btn-outline" type="button" data-action="close-customer-editor" ${this.customerSaving ? "disabled" : ""}>Cancel</button><button class="btn-success" type="button" data-action="save-customer-information" ${this.customerSaving ? "disabled" : ""}>${this.customerSaving ? "Saving..." : "Save customer information"}</button></div></div></div>` : "";
  }
  renderCustomerFields(e, t) {
    return e.map((r) => `<label class="control-group">${d(r.label)} ${r.isExtra ? `<small>(${d(r.key)})</small>` : ""}<input type="text" data-customer-group="${t}" data-customer-key="${d(r.key)}" value="${d(r.value)}" ${this.customerSaving ? "disabled" : ""}></label>`).join("");
  }
  renderOrderLineEditor() {
    const e = this.orderLineEditModel;
    return e ? `<div class="ekmCustomerInformationModal"><div class="ekmCustomerInformationModal__panel ekom-editor-order-line" role="dialog" aria-modal="true" aria-label="Add order line"><div class="ekmOverlay__header"><h3>Add order line</h3><button class="btn-reset" type="button" aria-label="Close add order line" data-action="close-order-line-editor" ${this.orderLineSaving ? "disabled" : ""}>&times;</button></div><div class="ekmOverlay__content"><label class="control-group">Product ID<input type="text" data-order-line-field="productId" value="${d(e.productId)}" required ${this.orderLineSaving ? "disabled" : ""}></label><label class="control-group">Variant ID<input type="text" data-order-line-field="variantId" value="${d(e.variantId)}" ${this.orderLineSaving ? "disabled" : ""}></label><label class="control-group" style="padding-bottom:20px;">Quantity<input type="number" min="0.000001" step="any" data-order-line-field="quantity" value="${d(e.quantity)}" required ${this.orderLineSaving ? "disabled" : ""}></label></div><div class="ekom-editor-footer"><button class="btn-outline" type="button" data-action="close-order-line-editor" ${this.orderLineSaving ? "disabled" : ""}>Cancel</button><button class="btn-success" type="button" data-action="save-order-line" ${this.orderLineSaving ? "disabled" : ""}>${this.orderLineSaving ? "Adding..." : "Add order line"}</button></div></div></div>` : "";
  }
  renderShippingProviderEditor() {
    var e;
    return `<div class="ekmCustomerInformationModal"><div class="ekmCustomerInformationModal__panel ekom-editor-shipping-provider" role="dialog" aria-modal="true" aria-label="Shipping provider"><div class="ekmOverlay__header"><h3>${(e = this.selectedOrder) != null && e.shippingProvider ? "Change shipping provider" : "Add shipping provider"}</h3><button class="btn-reset" type="button" aria-label="Close shipping provider" data-action="close-shipping-provider-editor" ${this.shippingProviderSaving ? "disabled" : ""}>&times;</button></div><div class="ekmOverlay__content"><label class="control-group">Shipping provider<select data-field="shippingProviderId" ${this.shippingProviderSaving ? "disabled" : ""}><option value="">Select a provider</option>${this.shippingProviders.map((t) => `<option value="${d(t.key)}" ${this.shippingProviderId === t.key ? "selected" : ""}>${d(t.title)}</option>`).join("")}</select></label>${this.shippingProviders.length ? "" : "<p>No shipping providers available for this store.</p>"}<div class="ekom-provider-data-heading"><h4>Provider data</h4><p>Stored on the order. Keys are kept as-is; new keys are prefixed <code>customshipping</code>.</p></div><div class="ekom-provider-field-labels" aria-hidden="true"><span>Key</span><span>Value</span></div><div class="ekom-provider-fields">${this.shippingCustomFields.map((t, r) => `<div class="ekom-provider-field-row"><input aria-label="Key ${r + 1}" type="text" data-shipping-key="${r}" value="${d(t.key)}" ${t.existing ? "readonly" : ""} ${this.shippingProviderSaving ? "disabled" : ""} placeholder="TrackingNumber" maxlength="100"><input aria-label="Value ${r + 1}" type="text" data-shipping-value="${r}" value="${d(t.value)}" ${this.shippingProviderSaving ? "disabled" : ""} maxlength="4096"></div>`).join("")}</div><button class="btn-outline" type="button" data-action="add-shipping-custom-field" ${this.shippingProviderSaving ? "disabled" : ""}>Add custom field</button></div><div class="ekom-editor-footer"><p>Changes apply to this order only.</p><button class="btn-outline" type="button" data-action="close-shipping-provider-editor" ${this.shippingProviderSaving ? "disabled" : ""}>Cancel</button><button class="btn-success" type="button" data-action="save-shipping-provider" ${this.shippingProviderSaving || !this.shippingProviders.length ? "disabled" : ""}>${this.shippingProviderSaving ? "Saving..." : "Save shipping provider"}</button></div></div></div>`;
  }
  readShippingCustomFields() {
    this.shippingCustomFields = this.shippingCustomFields.map((e, t) => {
      var r, i;
      return {
        key: e.existing ? e.key : ((r = this.querySelector(`[data-shipping-key="${t}"]`)) == null ? void 0 : r.value) || "",
        value: ((i = this.querySelector(`[data-shipping-value="${t}"]`)) == null ? void 0 : i.value) || "",
        existing: e.existing
      };
    });
  }
  bindEvents() {
    var e, t, r, i, o;
    this.querySelectorAll("[data-column-filter]").forEach((a) => {
      a.addEventListener("toggle", () => {
        const n = a.dataset.columnFilter || "";
        a.open ? (this.openColumnFilter = n, this.querySelectorAll("[data-column-filter][open]").forEach((l) => {
          l !== a && (l.open = !1);
        })) : this.openColumnFilter === n && (this.openColumnFilter = "");
      }), a.addEventListener("keydown", (n) => {
        var l;
        n.key === "Escape" && (n.preventDefault(), n.stopPropagation(), a.open = !1, (l = a.querySelector("summary")) == null || l.focus());
      });
    }), this.querySelectorAll("[data-column-status]").forEach((a) => a.addEventListener("change", () => {
      const n = a.dataset.columnStatus || "";
      this.setColumnFilter(n, Array.from(this.querySelectorAll(`[data-column-status="${n}"]:checked`), (l) => l.value));
    })), (e = this.querySelector("[data-review-comment]")) == null || e.addEventListener("input", (a) => {
      this.reviewComment = a.target.value;
    }), (t = this.querySelector(".ekom-review-overlay")) == null || t.addEventListener("click", (a) => {
      a.target === a.currentTarget && !this.reviewSaving && (this.activeReview = void 0, this.render());
    }), (r = this.querySelector("[data-review-resolved]")) == null || r.addEventListener("change", (a) => {
      var l;
      this.reviewResolved = a.target.checked, this.reviewComment = ((l = this.querySelector("[data-review-comment]")) == null ? void 0 : l.value) || "";
      const n = this.querySelector('[data-action="save-review"]');
      n && (n.textContent = this.reviewResolved ? "Mark as reviewed" : "Save note");
    }), this.querySelectorAll(".ekom-row-fulfillment").forEach((a) => {
      a.addEventListener("toggle", () => {
        if (!a.open) return;
        const n = a.querySelector(".ekom-row-fulfillment-menu");
        n.style.top = "", n.style.bottom = "", n.style.maxHeight = "", n.style.overflowY = "auto";
        const l = a.getBoundingClientRect(), h = window.innerHeight - l.bottom - 22, c = l.top - 86;
        n.offsetHeight > h && c > h ? (n.style.top = "auto", n.style.bottom = "calc(100% + 6px)", n.style.maxHeight = `${Math.max(120, c)}px`) : n.style.maxHeight = `${Math.max(120, h)}px`;
      }), a.addEventListener("keydown", (n) => {
        var l;
        n.key === "Escape" && (n.preventDefault(), n.stopPropagation(), a.open = !1, (l = a.querySelector("summary")) == null || l.focus());
      });
    }), this.querySelectorAll("[data-poll-seconds]").forEach((a) => a.addEventListener("click", () => this.setPolling(Number(a.dataset.pollSeconds)))), (i = this.querySelector(".ekom-polling")) == null || i.addEventListener("keydown", (a) => {
      var l;
      if (a.key !== "Escape") return;
      const n = a.currentTarget;
      n.open = !1, (l = n.querySelector("summary")) == null || l.focus(), a.stopPropagation();
    }), Te(this, () => {
      this.page = 1, this.loadOrders();
    }), this.querySelectorAll('[data-action="select-order-tab"]').forEach((a) => {
      a.addEventListener("keydown", (n) => {
        if (!["ArrowLeft", "ArrowRight", "Home", "End"].includes(n.key)) return;
        n.preventDefault();
        const l = ["order", "activity", "tracking"], h = l.indexOf(this.orderTab), c = n.key === "Home" ? 0 : n.key === "End" ? l.length - 1 : (h + (n.key === "ArrowRight" ? 1 : -1) + l.length) % l.length;
        this.selectOrderTab(l[c]);
      });
    }), this.querySelectorAll(".ekmOrderLineThumbnail img").forEach((a) => {
      const n = () => {
        a.hidden = !0;
      };
      a.addEventListener("error", n, { once: !0 }), a.complete && a.naturalWidth === 0 && n();
    }), this.overlay === "order" && ((o = this.querySelector(".ekmOverlay")) == null || o.addEventListener("click", (a) => {
      a.target === a.currentTarget && !this.customerEditorOpen && !this.orderLineEditorOpen && !this.shippingProviderEditorOpen && !this.activeReview && this.closeOverlay();
    })), this.querySelectorAll("[data-action]").forEach((a) => {
      a instanceof HTMLSelectElement ? a.addEventListener("change", (n) => void this.handleAction(n)) : a.addEventListener("click", (n) => void this.handleAction(n));
    }), this.querySelectorAll("[data-field]").forEach((a) => {
      a.addEventListener("change", (n) => void this.handleFieldChange(n)), a.dataset.field === "query" && (a.addEventListener("input", (n) => this.handleSearchInput(n)), a.addEventListener("keydown", (n) => {
        n.key === "Enter" && !n.isComposing && this.searchTimer && (n.preventDefault(), this.loadOrders());
      }));
    });
  }
  async handleAction(e) {
    var i, o, a, n, l, h, c, m, g, k, f;
    const t = e.currentTarget, r = t.dataset.action;
    if (r === "open-review") {
      this.activeReview = this.reviews.find((y) => y.id === t.dataset.reviewId), this.reviewComment = "", this.reviewResolved = !0, this.reviewError = "", this.render(), (i = this.querySelector("[data-review-comment]")) == null || i.focus();
      return;
    }
    if (r === "close-review") {
      this.reviewSaving || (this.activeReview = void 0, this.render());
      return;
    }
    if (r === "save-review") {
      await this.saveReview();
      return;
    }
    if (r === "select-order-view") {
      v.filters.orderStatus = t.dataset.view || q[0].key, v.filters.query = "", this.page = 1, await this.loadOrders();
      return;
    }
    if (r === "clear-order-filters") {
      Object.assign(v.filters, { query: "", paymentStatus: "", fulfillmentStatus: "" }), this.page = 1, await this.loadOrders();
      return;
    }
    if (r === "clear-column-filter") {
      await this.setColumnFilter(t.dataset.column || "", []);
      return;
    }
    if (r === "order-state-command") {
      await this.changeState(t.dataset.command || "");
      return;
    }
    if (r === "copy-provider-value") {
      try {
        await navigator.clipboard.writeText(t.dataset.copy || ""), this.showSuccess("Copied to clipboard.");
      } catch {
        this.showError("Could not copy this value. Select the text to copy it manually.");
      }
      return;
    }
    if (r === "copy-order-id") {
      const y = (o = this.selectedOrder) == null ? void 0 : o.uniqueId;
      if (!y) return;
      try {
        await navigator.clipboard.writeText(y), this.showNotification("positive", "Copied", "Order ID copied to clipboard.");
      } catch {
        this.showError("Could not copy the order ID. You can select and copy it from the heading.");
      }
      return;
    }
    if (r === "set-payment") {
      await this.changePayment(t);
      return;
    }
    if (r === "set-row-fulfillment") {
      await this.changeRowFulfillment(t);
      return;
    }
    if (r === "choose-fulfillment") {
      if (t.disabled) return;
      const y = t.dataset.value || "";
      (a = t.closest("details")) == null || a.removeAttribute("open"), y && y !== ((l = (n = this.selectedOrder) == null ? void 0 : n.status) == null ? void 0 : l.fulfillmentStatus) && await this.changeState(y === "Fulfilled" ? "Fulfill" : y);
      return;
    }
    if (r === "select-order-tab") {
      this.selectOrderTab(t.dataset.tab || "order");
      return;
    }
    if (r === "open-customer") {
      const y = (c = (h = this.selectedOrder) == null ? void 0 : h.customerInformation) == null ? void 0 : c.customer;
      v.pendingCustomer = { email: (y == null ? void 0 : y.email) || "", username: (y == null ? void 0 : y.userName) || "" };
      const w = document.createElement("a");
      w.href = location.pathname.replace(/\/orders\/?$/, "/customers"), this.appendChild(w), w.click(), w.remove();
      return;
    }
    if (r === "set-page") {
      this.page = Number(t.dataset.page || 1), await this.loadOrders();
      return;
    }
    if (r === "open-filter" || r === "open-export") {
      this.overlay = r === "open-filter" ? "filter" : "export", this.render();
      return;
    }
    if (r === "close-overlay") {
      this.closeOverlay();
      return;
    }
    if (r === "apply-filter") {
      this.applyFilterOverlay(), this.overlay = "", this.page = 1, await this.loadOrders();
      return;
    }
    if (r === "export-orders") {
      await this.exportOrders();
      return;
    }
    if (r === "view-order") {
      await this.openOrder(t.dataset.orderId || "");
      return;
    }
    if (r === "save-overlay-status") {
      await this.saveOverlayStatus();
      return;
    }
    if (r === "change-row-status") {
      await this.changeRowStatus(t);
      return;
    }
    if (r === "print-order") {
      if (this.selectedOrder)
        try {
          await xe(this.renderPrintableOrder(this.selectedOrder), `Order ${this.selectedOrder.referenceId}`);
        } catch {
          this.showError("Unable to prepare the order for printing. Please try again.");
        }
      return;
    }
    if (r === "toggle-activity-log") {
      const y = Number(t.dataset.logIndex);
      this.activityLogExpandedIndexes.has(y) ? this.activityLogExpandedIndexes.delete(y) : this.activityLogExpandedIndexes.add(y), this.renderPreservingOverlayScroll();
      return;
    }
    if (r === "release-order-lock") {
      await this.releaseOrderLock();
      return;
    }
    if (r === "release-giftcard-recovery" || r === "reconcile-giftcard-recovery") {
      await this.executeGiftcardRecovery(t.dataset.attemptId || "", r === "release-giftcard-recovery" ? t.dataset.claimId || "" : void 0);
      return;
    }
    if (r === "execute-order-action") {
      await this.executeOrderAction(t.dataset.actionKey || "");
      return;
    }
    if (r === "open-customer-editor") {
      this.openCustomerEditor();
      return;
    }
    if (r === "close-customer-editor") {
      this.customerEditorOpen = !1, this.customerEditModel = void 0, this.render();
      return;
    }
    if (r === "save-customer-information") {
      await this.saveCustomerInformation();
      return;
    }
    if (r === "open-order-line-editor") {
      this.orderLineEditModel = { productId: "", variantId: "", quantity: "1" }, this.orderLineEditorOpen = !0, this.render();
      return;
    }
    if (r === "close-order-line-editor") {
      this.orderLineSaving || (this.orderLineEditorOpen = !1, this.orderLineEditModel = void 0, this.render());
      return;
    }
    if (r === "save-order-line") {
      await this.saveOrderLine();
      return;
    }
    if (r === "open-shipping-provider-editor") {
      await this.openShippingProviderEditor();
      return;
    }
    if (r === "close-shipping-provider-editor") {
      this.shippingProviderSaving || (this.shippingProviderEditorOpen = !1, this.render());
      return;
    }
    if (r === "open-shipment-tracking-editor") {
      const y = (m = this.orderShipments) == null ? void 0 : m.current, w = j((k = (g = this.selectedOrder) == null ? void 0 : g.shippingProvider) == null ? void 0 : k.customData, "customshipping"), C = (I) => {
        var E;
        return ((E = w.find(([A]) => D(A).toLowerCase() === I)) == null ? void 0 : E[1]) || "";
      };
      this.shipmentTrackingNumber = y ? y.trackingNumber || "" : C("trackingnumber"), this.shipmentTrackingUrl = y ? y.trackingUrl || "" : C("trackingurl"), this.shipmentTrackingEditorOpen = !0, this.render();
      return;
    }
    if (r === "close-shipment-tracking-editor") {
      this.shipmentTrackingSaving || (this.shipmentTrackingEditorOpen = !1, this.render());
      return;
    }
    if (r === "save-shipment-tracking") {
      await this.saveShipmentTracking();
      return;
    }
    if (r === "save-shipping-provider") {
      await this.saveShippingProvider();
      return;
    }
    if (r === "add-shipping-custom-field") {
      this.readShippingCustomFields(), this.shippingProviderId = ((f = this.querySelector('[data-field="shippingProviderId"]')) == null ? void 0 : f.value) || "", this.shippingCustomFields.push({ key: "", value: "", existing: !1 }), this.render();
      return;
    }
    r === "remove-order-line" && await this.removeOrderLine(t.dataset.orderLineId || "", t.dataset.productTitle || "this order line");
  }
  async handleFieldChange(e) {
    var i;
    const t = e.currentTarget, r = t.dataset.field;
    if (r === "includeOrderLines") {
      this.exportIncludeOrderLines = t.checked, this.render();
      return;
    }
    if (r === "notifyOrderStatus") {
      const o = t.checked;
      this.notifyOrderStatusOverride = o, (i = this.querySelectorAll) == null || i.call(this, '[data-field="notifyOrderStatus"]').forEach((a) => {
        a.checked = o;
      });
      return;
    }
    r === "orderStatusOverlay" || r === "query" || !r || !(r in v.filters) || (v.filters[r] = t.value, this.page = 1, r === "store" && await this.loadFilterProviders(!0), await this.loadOrders());
  }
  handleSearchInput(e) {
    var r;
    const t = e.currentTarget;
    v.filters.query = t.value, this.page = 1, (r = this.orderListRequest) == null || r.abort(), window.clearTimeout(this.searchTimer), this.searchTimer = window.setTimeout(() => void this.loadOrders(), 300);
  }
  applyFilterOverlay() {
    this.querySelectorAll("[data-filter-field]").forEach((e) => {
      const t = e.dataset.filterField;
      t && t in v.filters && (v.filters[t] = t === "giftcardCode" ? e.value.trim() : e.value);
    });
  }
  async exportOrders() {
    if (this.result.count) {
      this.exporting = !0, this.render();
      try {
        const e = await this.api.exportOrders(v.filters, this.result.count, this.exportIncludeOrderLines);
        qe(e, this.exportIncludeOrderLines ? "orders-with-orderlines.csv" : "orders.csv"), this.overlay = "";
      } catch (e) {
        this.showError(O(e, "Error exporting orders."));
      } finally {
        this.exporting = !1, this.render();
      }
    }
  }
  async openOrder(e) {
    var i, o, a;
    if (!e)
      return;
    if (this.overlay !== "order") {
      const n = (i = this.getRootNode) == null ? void 0 : i.call(this), l = n && "host" in n ? n.host : (o = this.closest) == null ? void 0 : o.call(this, "ekom-manager-section");
      l && (this.orderListScroll = { section: l, top: l.scrollTop });
    }
    this.returnFocusOrderId = e, (a = this.hasAttribute) != null && a.call(this, "classic") || re({ orderId: e }), this.orderTab = "order";
    const t = ++this.orderRequestId;
    ++this.lockRequestId, ++this.recoveryRequestId, this.recoveryAttempts = void 0, this.recoveryLoading = !1, this.recoveryError = !1, this.recoveryOperation = "", this.recoveryMessage = "", this.recoveryActionError = "", this.recoveryRefreshError = !1, this.recoveryScrollTop = void 0, this.notifyOrderStatusOverride = void 0, this.selectedOrder = void 0, this.orderActions = [], this.orderActionsError = !1, this.executingActionKey = "", this.orderLockStatus = void 0, this.releasingOrderLock = !1, this.orderLockWarning = "", this.orderLockReleaseError = "", this.orderLockError = !1, this.orderLockLoading = !1;
    const r = this.overlay;
    this.orderOpening = !0, this.overlay = "order", this.render();
    try {
      const n = await this.api.orderDrawer(e);
      if (t !== this.orderRequestId) return;
      const l = n.giftcardRecovery, h = Array.isArray(l) && l.every((c) => Array.isArray(c.claims));
      this.selectedOrder = n.order, this.reviews = n.reviews || [], this.activeReview = void 0, this.reviewError = n.reviews ? "" : "Could not load order reviews.", this.orderLogs = n.logs || [], this.orderPayments = n.payments || null, this.orderShipments = n.shipments || null, this.orderLogsLoading = !1, this.orderLogsError = !n.logs, this.activityLogExpandedIndexes.clear(), this.orderActions = n.actions || [], this.orderActionsLoading = !1, this.orderActionsError = !n.actions, this.orderLockStatus = n.lockStatus || void 0, this.orderLockError = !n.lockStatus, this.recoveryAttempts = h ? l : void 0, this.recoveryError = !h;
    } catch (n) {
      if (t !== this.orderRequestId) return;
      this.selectedOrder || (this.overlay = r === "order" ? "" : r), this.showError(O(n, "Error on getting orderInfo."));
    } finally {
      t === this.orderRequestId && (this.orderOpening = !1, this.render());
    }
  }
  async loadOrderReviews(e) {
    var t, r;
    try {
      const i = await this.api.orderReviews(e);
      if (((t = this.selectedOrder) == null ? void 0 : t.uniqueId) !== e) return;
      this.reviews = i, this.render();
    } catch (i) {
      if (((r = this.selectedOrder) == null ? void 0 : r.uniqueId) !== e) return;
      this.reviewError = `Could not load order reviews: ${String(i)}`, this.render();
    }
  }
  renderReviewAlert(e, t = !1) {
    return `<div class="ekom-review-alert"><span class="ekom-review-icon" aria-hidden="true">!</span><div><strong>${d(e.title)}</strong><small>${d(e.source)} · ${d($(e.createdUtc))}</small><p>${d(e.message)}</p></div>${t ? `<button type="button" data-action="open-review" data-review-id="${d(e.id)}">Review</button>` : ""}</div>`;
  }
  renderReviews() {
    return `${this.reviewError && !this.activeReview ? `<p role="alert">${d(this.reviewError)}</p>` : ""}${this.reviews.map((e) => this.renderReviewAlert(e, !0)).join("")}`;
  }
  renderReviewDialog() {
    var e;
    return `<div class="ekmCustomerInformationModal ekom-review-overlay"><section class="ekmCustomerInformationModal__panel ekom-review-panel" role="dialog" aria-modal="true" aria-label="Review alert">
      <header><h2>Review alert · Order #${d((e = this.selectedOrder) == null ? void 0 : e.referenceId)}</h2><button type="button" data-action="close-review" aria-label="Close review" ${this.reviewSaving ? "disabled" : ""}>×</button></header>
      <div class="ekom-review-body">${this.renderReviewAlert(this.activeReview)}
      <label for="ekom-review-comment">What was done</label><textarea id="ekom-review-comment" data-review-comment maxlength="4000" rows="4" placeholder="Describe how this was resolved or what was checked." ${this.reviewSaving ? "disabled" : ""}>${d(this.reviewComment)}</textarea>
      <p class="ekom-muted">Saved to the activity log with your name and the time.</p>
      <label class="ekom-review-checkbox"><input type="checkbox" data-review-resolved ${this.reviewResolved ? "checked" : ""} ${this.reviewSaving ? "disabled" : ""}><span>Problem is resolved <small>— untick to log a note but keep the alert open</small></span></label>
      ${this.reviewError ? `<p role="alert">${d(this.reviewError)}</p>` : ""}</div>
      <footer><button type="button" data-action="close-review" ${this.reviewSaving ? "disabled" : ""}>Cancel</button><button class="btn-success" type="button" data-action="save-review" ${this.reviewSaving ? "disabled" : ""}>${this.reviewSaving ? "Saving..." : this.reviewResolved ? "Mark as reviewed" : "Save note"}</button></footer>
    </section></div>`;
  }
  async saveReview() {
    var t, r;
    if (!this.activeReview || !this.selectedOrder || this.reviewSaving) return;
    const e = this.selectedOrder.uniqueId;
    if (this.reviewComment = ((t = this.querySelector("[data-review-comment]")) == null ? void 0 : t.value) || "", this.reviewResolved = ((r = this.querySelector("[data-review-resolved]")) == null ? void 0 : r.checked) ?? !0, !this.reviewResolved && !this.reviewComment.trim()) {
      this.reviewError = "Describe what was done before saving a note.", this.render();
      return;
    }
    this.reviewSaving = !0, this.reviewError = "", this.render();
    try {
      await this.api.reviewOrder(e, this.activeReview.id, this.reviewComment, this.reviewResolved), this.activeReview = void 0, await Promise.all([this.loadOrderReviews(e), this.loadOrderLogs(e), this.loadOrders()]);
    } catch (i) {
      this.reviewError = String(i);
    } finally {
      this.reviewSaving = !1, this.render();
    }
  }
  async loadOrderLogs(e) {
    const t = this.orderRequestId;
    this.orderLogsLoading = !0, this.orderLogsError = !1, this.stateSaving || this.render();
    try {
      const [r, i, o] = await Promise.all([this.api.orderLogs(e), this.api.orderPayments(e).catch(() => this.orderPayments), this.api.orderShipments(e).catch(() => this.orderShipments)]);
      if (t !== this.orderRequestId) return;
      this.orderLogs = r, this.orderPayments = i, this.orderShipments = o;
    } catch {
      if (t !== this.orderRequestId) return;
      this.orderLogs = [], this.orderLogsError = !0;
    } finally {
      if (t !== this.orderRequestId) return;
      this.orderLogsLoading = !1, this.stateSaving || this.render();
    }
  }
  async loadOrderActions(e) {
    const t = this.orderRequestId;
    this.orderActionsLoading = !0, this.orderActionsError = !1, this.stateSaving || this.render();
    try {
      const r = await this.api.orderActions(e);
      if (t !== this.orderRequestId) return;
      this.orderActions = r;
    } catch {
      if (t !== this.orderRequestId) return;
      this.orderActions = [], this.orderActionsError = !0;
    } finally {
      if (t !== this.orderRequestId) return;
      this.orderActionsLoading = !1, this.stateSaving || this.render();
    }
  }
  async loadOrderLockStatus(e) {
    const t = ++this.lockRequestId, r = this.orderRequestId, i = () => {
      var o;
      return t === this.lockRequestId && r === this.orderRequestId && e === ((o = this.selectedOrder) == null ? void 0 : o.uniqueId);
    };
    this.orderLockLoading = !0, this.orderLockError = !1, this.render();
    try {
      const o = await this.api.orderLockStatus(e);
      i() && (this.orderLockStatus = o);
    } catch {
      i() && (this.orderLockError = !0);
    } finally {
      i() && (this.orderLockLoading = !1, this.render());
    }
  }
  async loadGiftcardRecovery(e) {
    const t = ++this.recoveryRequestId, r = this.orderRequestId, i = () => {
      var o;
      return t === this.recoveryRequestId && r === this.orderRequestId && e === ((o = this.selectedOrder) == null ? void 0 : o.uniqueId);
    };
    this.recoveryLoading = !0, this.recoveryError = !1, this.render();
    try {
      const o = await this.api.giftcardRecovery(e);
      if (!Array.isArray(o) || o.some((a) => !Array.isArray(a.claims)))
        throw new Error("Invalid recovery history response.");
      i() && (this.recoveryAttempts = o);
    } catch {
      i() && (this.recoveryError = !0);
    } finally {
      i() && (this.recoveryLoading = !1, this.render());
    }
  }
  async executeGiftcardRecovery(e, t) {
    var m, g, k;
    const r = (m = this.selectedOrder) == null ? void 0 : m.uniqueId, i = (g = this.recoveryAttempts) == null ? void 0 : g.find((f) => f.attemptId === e);
    if (!r || !i || this.recoveryBusy) return;
    const o = t !== void 0, a = o ? i.claims.find((f) => f.id === t) : void 0, n = o ? a == null ? void 0 : a.releaseToken : i.reconcileToken;
    if (!n || (o ? !(a != null && a.canRelease) || !a.claimReference : !i.canReconcile)) return;
    const l = o ? `Release the failed-preparation hold for masked card ${a.cardReference}, claim ${a.claimReference}? This calls the provider through audited recovery. It does not refund an accepted payment or retry payment or checkout. Unknown effects may still need reconciliation.` : "Reconcile this failed gift-card preparation? The audited backend will check known claims and unknown provider effects. This does not refund an accepted payment or retry payment or checkout. Unresolved effects may remain blocked.";
    if (!window.confirm(l)) return;
    const h = this.orderRequestId, c = () => {
      var f;
      return h === this.orderRequestId && r === ((f = this.selectedOrder) == null ? void 0 : f.uniqueId);
    };
    this.recoveryOperation = o ? `release:${e}:${t}` : `reconcile:${e}`, this.recoveryScrollTop = (k = this.querySelector(".ekmOverlay")) == null ? void 0 : k.scrollTop, this.recoveryMessage = "", this.recoveryActionError = "", this.render();
    try {
      const f = o ? await this.api.releaseGiftcardRecovery(r, e, a.id, n) : await this.api.reconcileGiftcardRecovery(r, e, n);
      if (!c()) return;
      this.recoveryMessage = `${f.message} ${f.resolved ? "Failed preparation resolved." : "Recovery remains unresolved; check the updated history."}`;
    } catch (f) {
      if (!c()) return;
      this.recoveryActionError = O(f, "Recovery could not be confirmed. Check the updated history before trying again.");
    } finally {
      c() && (await Promise.all([
        this.loadGiftcardRecovery(r),
        this.loadOrderLockStatus(r),
        this.loadOrderActions(r),
        this.loadOrderLogs(r),
        this.api.orderInfo(r).then((f) => {
          c() && (this.selectedOrder = f);
        }).catch(() => {
          c() && (this.recoveryRefreshError = !0);
        })
      ]), c() && (this.recoveryOperation = "", this.render(), this.recoveryScrollTop = void 0));
    }
  }
  async releaseOrderLock() {
    var a;
    const e = (a = this.selectedOrder) == null ? void 0 : a.uniqueId, t = this.orderLockStatus;
    if (!e || !(t != null && t.hasLock) || !t.canRelease || !t.releaseToken || this.orderLockLoading || this.orderLockError || this.releasingOrderLock || this.executingActionKey || this.recoveryOperation || !window.confirm("Release this checkout lock? Confirm that no payment is currently being processed and the previous checkout has stopped. The customer's basket will be kept, and they can try checkout again. This does not cancel or refund a payment. Any gift-card hold that cannot be released must be checked separately.")) return;
    const r = this.orderRequestId, i = () => {
      var n;
      return r === this.orderRequestId && e === ((n = this.selectedOrder) == null ? void 0 : n.uniqueId);
    };
    this.releasingOrderLock = !0, this.orderLockReleaseError = "";
    let o = !1;
    this.render();
    try {
      const n = await this.api.releaseOrderLock(e, t.releaseToken);
      if (!i()) return;
      o = !0, this.orderLockWarning = n.warning || "", this.showSuccess(n.message);
      const [l] = await Promise.all([this.api.orderInfo(e), this.loadOrderLogs(e), this.loadOrderActions(e), this.loadOrderLockStatus(e), this.loadGiftcardRecovery(e), this.loadOrderReviews(e)]);
      i() && (this.selectedOrder = l);
    } catch (n) {
      if (!i()) return;
      this.orderLockReleaseError = o ? "Checkout was unlocked, but we could not refresh all order details. Reopen the order to check them." : O(n, "We could not confirm the checkout reset. Check the updated order before trying again."), await Promise.all([
        this.loadOrderLogs(e),
        this.loadOrderActions(e),
        this.loadOrderLockStatus(e),
        this.loadGiftcardRecovery(e),
        this.loadOrderReviews(e),
        this.api.orderInfo(e).then((l) => {
          i() && (this.selectedOrder = l);
        }).catch(() => {
        })
      ]);
    } finally {
      i() && (this.releasingOrderLock = !1, this.render());
    }
  }
  async saveOverlayStatus() {
    var i, o;
    if (!this.config || !((i = this.selectedOrder) != null && i.uniqueId))
      return;
    const e = this.querySelector('[data-field="orderStatusOverlay"]'), t = (e == null ? void 0 : e.value) || "", r = this.notifyOrderStatus;
    try {
      await this.api.changeOrderStatus(this.selectedOrder.uniqueId, t, r), this.selectedOrder.orderStatus = t, this.showSuccess("Order status updated."), await this.loadOrders(), await this.loadOrderLogs(this.selectedOrder.uniqueId);
    } catch (a) {
      e && (e.value = this.getOrderStatusValue((o = this.selectedOrder) == null ? void 0 : o.orderStatus)), this.showError(O(a, "Error updating order status."));
    }
  }
  showStatusResult(e, t) {
    const r = ie(e);
    r ? this.showNotification("warning", t, r) : this.showSuccess(t);
  }
  showSuccess(e) {
    this.showNotification("positive", "Success", e);
  }
  showError(e) {
    this.showNotification("danger", "Error", e);
  }
  showNotification(e, t, r) {
    if (this.notificationContext) {
      this.notificationContext.peek(e, {
        data: {
          headline: t,
          message: r
        }
      });
      return;
    }
    e === "danger" && console.error(`${t}: ${r}`);
  }
  renderPreservingOverlayScroll() {
    const e = this.querySelector(".ekmOverlay"), t = (e == null ? void 0 : e.scrollTop) ?? 0;
    this.render(), requestAnimationFrame(() => {
      const r = this.querySelector(".ekmOverlay");
      r && (r.scrollTop = t);
    });
  }
  closeOverlay() {
    var t;
    (t = this.hasAttribute) != null && t.call(this, "classic") || re({ orderId: void 0 }), this.orderOpening = !1, ++this.orderRequestId, ++this.lockRequestId, ++this.recoveryRequestId, this.recoveryOperation = "", this.recoveryScrollTop = void 0, this.overlay = "", this.selectedOrder = void 0, this.customerEditorOpen = !1, this.customerEditModel = void 0, this.orderLineEditorOpen = !1, this.orderLineEditModel = void 0, this.shippingProviderEditorOpen = !1, this.render();
    const e = Array.from(this.querySelectorAll('[data-action="view-order"]')).find((r) => r.dataset.orderId === this.returnFocusOrderId);
    e == null || e.focus(), this.returnFocusOrderId = void 0;
  }
  getOrderStatusValue(e) {
    const t = String(e ?? ""), r = v.statusList.find((i) => String(i.value ?? "") === t || String(i.enumValue ?? "") === t);
    return r ? te(r) : t;
  }
  async changeRowStatus(e) {
    const t = e.dataset.orderId || "";
    if (!(!this.config || !t))
      try {
        await this.api.changeOrderStatus(t, e.value, this.config.managerOrderStatusFireEventsByDefault ?? !0);
        const r = this.result.orders.find((i) => i.uniqueId === t);
        r && (r.orderStatusCol = e.value), this.showSuccess("Order status updated.");
      } catch (r) {
        this.showError(O(r, "Error updating order status.")), await this.loadOrders();
      }
  }
  async executeOrderAction(e) {
    var o;
    if (!((o = this.selectedOrder) != null && o.uniqueId) || !e || this.executingActionKey || this.releasingOrderLock || this.recoveryOperation)
      return;
    const t = this.orderActions.find((a) => a.key === e);
    if (!t || t.enabled === !1) return;
    const r = this.selectedOrder.uniqueId, i = this.orderRequestId;
    if (!(t != null && t.confirmMessage && !window.confirm(t.confirmMessage))) {
      this.executingActionKey = e, this.render();
      try {
        const a = await this.api.executeOrderAction(r, e), n = await a.blob(), l = a.headers.get("content-disposition") || "", h = a.headers.get("content-type") || "";
        if (l.toLowerCase().includes("filename=") || h.startsWith("application/pdf") || h.startsWith("application/octet-stream") || h.startsWith("image/"))
          window.open(URL.createObjectURL(n), "_blank");
        else {
          const m = await n.text();
          this.showSuccess(Qe(m));
        }
        if (i !== this.orderRequestId) return;
        const [c] = await Promise.all([this.api.orderInfo(r), this.loadOrderLockStatus(r), this.loadGiftcardRecovery(r)]);
        if (i !== this.orderRequestId) return;
        this.selectedOrder = c, await Promise.all([this.loadOrderLogs(r), this.loadOrderActions(r)]);
      } catch (a) {
        if (i !== this.orderRequestId) return;
        this.showError(O(a, "Order action failed."));
      } finally {
        if (i !== this.orderRequestId) return;
        this.executingActionKey = "", this.render();
      }
    }
  }
  openCustomerEditor() {
    var i, o;
    const e = this.selectedOrder;
    if (!e)
      return;
    const t = ((i = e.customerInformation) == null ? void 0 : i.customer) || {}, r = ((o = e.customerInformation) == null ? void 0 : o.shipping) || {};
    this.customerEditModel = {
      customer: ve(t, Me).concat(fe(t.properties, "customer")),
      shipping: ve(r, Ne).concat(fe(r.properties, "shipping"))
    }, this.customerEditorOpen = !0, this.render();
  }
  async saveCustomerInformation() {
    var e;
    if (!(!((e = this.selectedOrder) != null && e.uniqueId) || !this.customerEditModel || this.customerSaving)) {
      this.querySelectorAll("[data-customer-group]").forEach((t) => {
        var a;
        const r = t.dataset.customerGroup, i = t.dataset.customerKey, o = (a = this.customerEditModel) == null ? void 0 : a[r].find((n) => n.key === i);
        o && (o.value = t.value);
      }), this.customerSaving = !0, this.render();
      try {
        this.selectedOrder = await this.api.updateCustomerInformation(
          this.selectedOrder.uniqueId,
          ge(this.customerEditModel.customer),
          ge(this.customerEditModel.shipping)
        ), this.customerEditorOpen = !1, this.customerEditModel = void 0, this.showSuccess("Customer information updated."), await this.loadOrders();
      } catch (t) {
        this.showError(O(t, "Error updating customer information."));
      } finally {
        this.customerSaving = !1, this.render();
      }
    }
  }
  async saveOrderLine() {
    var o;
    if (!((o = this.selectedOrder) != null && o.uniqueId) || !this.orderLineEditModel || this.orderLineSaving)
      return;
    this.querySelectorAll("[data-order-line-field]").forEach((a) => {
      const n = a.dataset.orderLineField;
      n && (this.orderLineEditModel[n] = a.value);
    });
    const { productId: e, variantId: t, quantity: r } = this.orderLineEditModel, i = Number(r);
    if (!e.trim() || !Number.isFinite(i) || i <= 0) {
      this.showError("Product ID and a positive quantity are required.");
      return;
    }
    this.orderLineSaving = !0, this.render();
    try {
      this.selectedOrder = await this.api.addOrderLine(this.selectedOrder.uniqueId, e.trim(), t.trim() || void 0, i), this.orderLineEditorOpen = !1, this.orderLineEditModel = void 0, this.showSuccess("Order line added."), await this.refreshOrderAfterLineChange();
    } catch (a) {
      this.showError(O(a, "Error adding order line."));
    } finally {
      this.orderLineSaving = !1, this.render();
    }
  }
  async openShippingProviderEditor() {
    var e, t, r;
    if (this.selectedOrder)
      try {
        const i = ((e = this.selectedOrder.storeInfo) == null ? void 0 : e.alias) || this.selectedOrder.storeAlias;
        this.shippingProviders = await this.api.shippingProviders(i), this.shippingProviderId = ((t = this.selectedOrder.shippingProvider) == null ? void 0 : t.key) || "", this.shippingCustomFields = Object.entries(((r = this.selectedOrder.shippingProvider) == null ? void 0 : r.customData) || {}).filter(([o]) => o.toLowerCase().startsWith("customshipping")).map(([o, a]) => ({ key: o, value: Y(a), existing: !0 })), this.shippingProviderEditorOpen = !0, this.render();
      } catch (i) {
        this.showError(O(i, "Error loading shipping providers."));
      }
  }
  async saveShippingProvider() {
    var i, o;
    if (!((i = this.selectedOrder) != null && i.uniqueId) || this.shippingProviderSaving)
      return;
    const e = ((o = this.querySelector('[data-field="shippingProviderId"]')) == null ? void 0 : o.value) || "";
    if (!this.shippingProviders.some((a) => a.key === e)) {
      this.showError("Select a shipping provider.");
      return;
    }
    this.readShippingCustomFields();
    const t = {}, r = /* @__PURE__ */ new Set();
    for (const a of this.shippingCustomFields) {
      const n = a.existing ? a.key : `customshipping${a.key.trim()}`;
      if (!n.slice(14).trim() || n.length > 100 || a.value.length > 4096 || r.has(n.toLowerCase())) {
        this.showError("Enter unique shipping custom data keys and valid values.");
        return;
      }
      r.add(n.toLowerCase()), t[n] = a.value;
    }
    this.shippingProviderSaving = !0, this.render();
    try {
      this.selectedOrder = await this.api.updateShippingProvider(this.selectedOrder.uniqueId, e, t), this.shippingProviderEditorOpen = !1, this.showSuccess("Shipping provider updated."), await this.refreshOrderAfterLineChange();
    } catch (a) {
      this.showError(O(a, "Error updating shipping provider."));
    } finally {
      this.shippingProviderSaving = !1, this.render();
    }
  }
  async removeOrderLine(e, t) {
    var r;
    if (!(!((r = this.selectedOrder) != null && r.uniqueId) || !e || this.removingOrderLineId || !window.confirm(`Remove ${t} from this order?`))) {
      this.removingOrderLineId = e, this.render();
      try {
        this.selectedOrder = await this.api.removeOrderLine(this.selectedOrder.uniqueId, e), this.showSuccess("Order line removed."), await this.refreshOrderAfterLineChange();
      } catch (i) {
        this.showError(O(i, "Error removing order line."));
      } finally {
        this.removingOrderLineId = "", this.render();
      }
    }
  }
  async refreshOrderAfterLineChange() {
    var t;
    if (!((t = this.selectedOrder) != null && t.uniqueId))
      return;
    const e = this.selectedOrder.uniqueId;
    await Promise.all([this.loadOrders(), this.loadOrderLogs(e), this.loadOrderActions(e)]);
  }
}
function O(s, p) {
  return s instanceof Error ? s.message : p;
}
function _(s) {
  return s != null && (typeof s != "string" || s.trim() !== "");
}
function V(s) {
  if (s === "code") return "Gift-card number";
  if (s === "claimId") return "Reservation reference";
  if (s === "transactionId") return "Transaction reference";
  if (s === "usedDate") return "Used on";
  if (s === "validUntil") return "Saved expiry";
  if (s === "claimDate") return "Payment claim date";
  const p = s.replace(/([a-z0-9])([A-Z])/g, "$1 $2").replace(/[_-]+/g, " ");
  return p.charAt(0).toUpperCase() + p.slice(1).toLowerCase().replace(/\bid\b/g, "ID");
}
function J(s) {
  if (!_(s)) return "Not recorded";
  if (typeof s == "boolean") return s ? "Yes" : "No";
  if (Array.isArray(s)) return s.length ? s.map(J).join("; ") : "Empty list";
  if (typeof s == "object") {
    const p = Object.entries(s);
    return p.length ? p.map(([e, t]) => `${V(e)}: ${J(t)}`).join("; ") : "Empty object";
  }
  return String(s);
}
function oe(s) {
  const p = ["code", "amount", "claimId", "claimDate", "transactionId", "usedDate", "claimed", "validUntil"];
  return [...p, ...Object.keys(s).filter((e) => !p.includes(e))].map((e) => ({ label: V(e), value: J(s[e]) }));
}
function ne(s, p = Date.now()) {
  const e = _(s.claimId), t = _(s.validUntil), r = t ? Date.parse(String(s.validUntil)) : NaN, i = r > p, o = s.claimed === !0 || _(s.transactionId) || _(s.claimDate) || _(s.usedDate), a = o ? "Used" : e && i ? "Reserved" : e && r <= p ? "Reservation expired" : e || t ? "Needs checking" : "Selected";
  let n = "";
  !o && !e && t ? n = "An expiry time is saved, but the reservation reference is missing. Check the gift-card provider if an amount is still held." : !o && e && r <= p ? n = "The saved reservation expiry has passed. This does not confirm that the provider has released the hold." : !o && e && !t && (n = "No expiry time is saved. Check the gift-card provider if an amount is still held."), t && !Number.isFinite(r) && (n += `${n ? " " : ""}The saved expiry time could not be read. Check the gift-card provider.`);
  let l = "Not recorded";
  if (t && (l = Number.isFinite(r) ? De() ? $(new Date(r)) : new Intl.DateTimeFormat(void 0, { dateStyle: "medium", timeStyle: "long" }).format(new Date(r)) : String(s.validUntil), i)) {
    const h = Math.ceil((r - p) / 6e4), c = h < 60 ? h : h < 1440 ? Math.ceil(h / 60) : Math.ceil(h / 1440), m = h < 60 ? "minute" : h < 1440 ? "hour" : "day";
    l += ` (in about ${c} ${m}${c === 1 ? "" : "s"})`;
  }
  return { status: a, warning: n, expiryLabel: !o && e ? "Reservation ends" : "Saved expiry", expiry: l };
}
const Be = /* @__PURE__ */ new Set(["shipmentstate", "shipmentattempts", "shipmentreference", "shipmentid", "trackingnumber", "trackingurl", "shipmentdocuments", "shipmentlasterror", "shipmentupdatedutc", "carrieralias", "accountreference", "serviceid", "servicename", "pickuplocationid", "pickuplocationname", "pickuplocationaddress", "pickuplocationpostalcode", "pickuplocationcity"]);
function Q(s) {
  return (s || "").split(/[-_ ]+/).filter(Boolean).map((p) => p.length <= 3 ? p.toUpperCase() : p.charAt(0).toUpperCase() + p.slice(1)).join(" ");
}
function K(s) {
  return { OutcomeUnknown: "Outcome unknown", DeleteOutcomeUnknown: "Deletion outcome unknown" }[s] || s;
}
function de(s) {
  return s === "Failed" || s === "OutcomeUnknown" || s === "DeleteOutcomeUnknown" ? "alert" : s === "Deleted" || s === "Deleting" ? "muted" : s === "Created" ? "ok" : "progress";
}
function Ve(s) {
  return s.type === "Tracking" ? [s.carrierStatus, s.location].filter(Boolean).join(" · ") || "Carrier update" : s.type === "Manual" ? "Changed by hand" : s.type === "Note" ? "Note" : K(s.state || "Updated");
}
function Ke(s) {
  const p = [s.pickupLocationName, s.pickupLocationAddress, [s.pickupLocationPostalCode, s.pickupLocationCity].filter(Boolean).join(" ")].filter(Boolean).join(", ");
  return [
    ["Carrier", Q(s.carrierAlias)],
    ["Service", s.serviceName || s.serviceId],
    ["Pickup point", p],
    ["Carrier status", s.carrierStatusText || s.carrierStatus],
    ["Shipped", s.shippedUtc ? $(s.shippedUtc) : ""],
    ["Estimated delivery", s.estimatedDeliveryUtc && !s.deliveredUtc ? $(s.estimatedDeliveryUtc) : ""],
    ["Delivered", s.deliveredUtc ? $(s.deliveredUtc) : ""],
    ["Attempts", s.attempts > 1 ? String(s.attempts) : ""]
  ].filter((t) => !!t[1]);
}
function Ge(s, p) {
  return [
    ["Service name", s.serviceName],
    ["Service ID", s.serviceId],
    ["Shipment ID", s.carrierShipmentId],
    ["Tracking number", s.trackingNumber],
    ["Shipment reference", s.shipmentReference],
    ["Carrier alias", s.carrierAlias],
    ["Account reference", s.accountReference],
    ["Shipment state", K(s.state)],
    ["Shipment updated", $(s.updatedUtc)],
    ["Price", p],
    ...s.details.map((t) => [t.label, t.value])
  ].filter((t) => !!t[1]);
}
function H(s) {
  return s === "zipCode" ? "Zipcode" : s.charAt(0).toUpperCase() + s.slice(1);
}
function ze(s) {
  return (/* @__PURE__ */ new Set(["shippingname", "shippingaddress", "shippingcity", "shippingcountry", "shippingemail", "shippingapartment", "shippingzipcode", "shippingphone", "customeremail", "customername", "customeraddress", "customerapartment", "customercity", "customercountry", "customerzipcode", "customerphone"])).has(s.toLowerCase());
}
function D(s) {
  return s.replace(/^customshipping/i, "").replace(/^custompayment/i, "").replace(/^shipping/i, "").replace(/^customer/i, "");
}
function j(s, p) {
  return Object.entries(s || {}).filter(([e, t]) => (!!t || p === "customshipping" && t === "") && e.toLowerCase().startsWith(p) && !ze(e)).map(([e, t]) => [e, Y(t)]);
}
function W(s) {
  return !!(s != null && s.name || s != null && s.email || s != null && s.address || s != null && s.apartment || s != null && s.city || s != null && s.country || s != null && s.zipCode || s != null && s.phone);
}
function le(s) {
  return s.replace(/([a-z0-9])([A-Z])/g, "$1 $2").replace(/([A-Z])([A-Z][a-z])/g, "$1 $2").replace(/[_-]+/g, " ").trim().replace(/\b[a-z]/g, (p) => p.toUpperCase());
}
function Z(s, p) {
  const e = s.indexOf("#"), t = e >= 0 ? s.slice(e) : "", r = e >= 0 ? s.slice(0, e) : s, i = r.indexOf("?"), o = i >= 0 ? r.slice(0, i) : r, a = new URLSearchParams(i >= 0 ? r.slice(i + 1) : "");
  return a.set("width", String(p)), a.set("format", "webp"), a.set("rmode", "pad"), a.set("rcolor", "ffffff"), `${o}?${a}${t}`.replace(/,/g, "%2C").replace(/ /g, "%20");
}
function ce(s) {
  var t, r;
  const e = [(t = s.variant) == null ? void 0 : t.images, (r = s.product) == null ? void 0 : r.images].flatMap((i) => Array.isArray(i) ? i : []).map((i) => {
    if (typeof (i == null ? void 0 : i.url) != "string" || !i.url.trim()) return "";
    try {
      const o = i.url.trim();
      return ["http:", "https:"].includes(new URL(o, "https://ekom.invalid/").protocol) ? o : "";
    } catch {
      return "";
    }
  }).find(Boolean);
  return `<span class="ekmOrderLineThumbnail" aria-hidden="true"><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5" aria-hidden="true"><rect x="3" y="3" width="18" height="18" rx="2"/><circle cx="8" cy="8" r="1.5"/><path d="m3 17 6-6 4 4 3-3 5 5"/></svg>${e ? `<picture><source srcset="${d(Z(e, 56))} 1x, ${d(Z(e, 112))} 2x"><img src="${d(Z(e, 56))}" width="56" height="56" alt="" loading="lazy" decoding="async"></picture>` : ""}</span>`;
}
function ue(s) {
  const p = d(s == null ? void 0 : s.title), e = typeof (s == null ? void 0 : s.url) == "string" ? s.url.trim() : "";
  if (!e) return p;
  try {
    const t = new URL(e, "https://ekom.invalid/").protocol;
    if (t !== "http:" && t !== "https:") return p;
  } catch {
    return p;
  }
  return `<a href="${d(e)}" target="_blank" rel="noopener noreferrer">${p}</a>`;
}
function he(s) {
  var e;
  const p = ((e = s.orderLineInfo) == null ? void 0 : e.properties) || {};
  return Object.entries(p).filter(([, t]) => !!t).map(([t, r]) => `<small style="display:block; margin-top:3px;"><strong>${d(He(t))}</strong>: ${R(r)}</small>`).join("");
}
function He(s) {
  const p = s.replace(/^orderline/i, "").replace(/([a-z0-9])([A-Z])/g, "$1 $2").replace(/[_-]+/g, " ").trim();
  return p ? p.charAt(0).toUpperCase() + p.slice(1) : s;
}
function We(s) {
  var p, e, t, r;
  return !!(s && (s.source || s.medium || s.campaign || s.term || s.content || s.clickId || s.clickIdType || s.landingUrl || s.referrer || s.captureMethod || s.capturedAtUtc || s.hasCookieSupport !== null && s.hasCookieSupport !== void 0 || (p = s.ga4) != null && p.clientId || (e = s.ga4) != null && e.sessionId || (t = s.meta) != null && t.fbp || (r = s.meta) != null && r.fbc || ye(s.algolia)));
}
function Ze(s) {
  var o, a, n, l, h, c;
  const p = Object.entries(((o = s.ga4) == null ? void 0 : o.data) || {}), e = Object.entries(((a = s.meta) == null ? void 0 : a.data) || {}), t = s.algolia, r = Array.isArray(t == null ? void 0 : t.lines) ? t.lines : [], i = ye(t) ? `<div class="ekmOrderTracking__provider"><h5>Algolia</h5>${S("User token", t.userToken)}${r.length ? `<ul>${r.map((m) => `<li class="ekmOrderTracking__wrap"><strong>Order line key</strong>: ${d(m.orderLineKey)}<br><strong>Query ID</strong>: ${d(m.queryId)}</li>`).join("")}</ul>` : ""}</div>` : "";
  return `<div class="ekmSplit"><div class="ekmSplit__column">${S("Captured", $(s.capturedAtUtc))}${S("Capture method", s.captureMethod)}${s.hasCookieSupport !== null && s.hasCookieSupport !== void 0 ? `<p>Cookie support: ${s.hasCookieSupport ? "Yes" : "No"}</p>` : ""}${S("Source", s.source)}${S("Medium", s.medium)}${S("Campaign", s.campaign)}${S("Term", s.term)}${S("Content", s.content)}${S("Click ID", s.clickId)}${S("Click ID Type", s.clickIdType)}${S("Landing URL", s.landingUrl)}${S("Referrer", s.referrer)}</div><div class="ekmSplit__column"><h5>GA4</h5>${S("Client ID", (n = s.ga4) == null ? void 0 : n.clientId)}${S("Session ID", (l = s.ga4) == null ? void 0 : l.sessionId)}${pe(p)}<h5>Meta</h5>${S("FBP", (h = s.meta) == null ? void 0 : h.fbp)}${S("FBC", (c = s.meta) == null ? void 0 : c.fbc)}${pe(e)}${i}</div></div>`;
}
function ye(s) {
  return !!(s && (s.userToken || Array.isArray(s.lines) && s.lines.length));
}
function S(s, p) {
  return p ? `<p class="ekmOrderTracking__wrap ekom-tracking-field"><span>${d(s)}</span><strong>${d(p)}</strong></p>` : "";
}
function pe(s) {
  return s.length ? `<ul>${s.map(([p, e]) => `<li><strong>${d(p)}</strong>: ${d(e)}</li>`).join("")}</ul>` : "";
}
function Je(s) {
  return !!(s && (s.resolvedAtUtc || s.source || s.analytics !== null && s.analytics !== void 0 || s.marketing !== null && s.marketing !== void 0));
}
function me(s) {
  return s === !0 ? "Yes" : s === !1 ? "No" : "Unknown";
}
function ve(s, p) {
  return p.map((e) => {
    var t;
    return {
      key: e.key,
      label: e.label,
      value: Y(s[e.property] || ((t = s.properties) == null ? void 0 : t[e.key]) || ""),
      isExtra: !1
    };
  });
}
function fe(s, p) {
  return j(s, p).map(([e, t]) => ({
    key: e,
    label: D(e).replace(/([a-z0-9])([A-Z])/g, "$1 $2").replace(/[_-]+/g, " ").trim() || e,
    value: t,
    isExtra: !0
  }));
}
function ge(s) {
  return Object.fromEntries(s.map((p) => [p.key, p.value || ""]));
}
function Qe(s) {
  try {
    return JSON.parse(s).message || s;
  } catch {
    return s;
  }
}
customElements.define("ekom-orders-section-view", je);
export {
  je as EkomOrdersSectionViewElement,
  je as default
};
