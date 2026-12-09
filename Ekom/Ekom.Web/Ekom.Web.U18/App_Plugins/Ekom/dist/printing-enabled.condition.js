import { UmbConditionBase as e } from "@umbraco-cms/backoffice/extension-registry";
class c extends e {
  constructor(t, a) {
    super(t, a), this.permitted = !1, fetch("/ekom/backoffice/ManagerCapabilities", { credentials: "same-origin", headers: { Accept: "application/json" } }).then(async (i) => {
      if (!(!i.ok || (await i.json()).printingAvailable !== !0))
        return fetch("/ekom/printer/manager/capabilities", { credentials: "same-origin", headers: { Accept: "application/json" } });
    }).then(async (i) => {
      i != null && i.ok && (this.permitted = (await i.json()).enabled === !0);
    }).catch(() => {
      this.permitted = !1;
    });
  }
}
export {
  c as default
};
