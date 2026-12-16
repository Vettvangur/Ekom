import { UmbImagingRepository as m } from "@umbraco-cms/backoffice/imaging";
async function f(s, r, c) {
  const n = await fetch("/ekom/backoffice/CatalogPicker/details", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ keys: r, documentKey: c })
  });
  if (!n.ok) return /* @__PURE__ */ new Map();
  const o = await n.json(), i = [...new Set(o.map((e) => e.image).filter(Boolean))];
  if (i.length) {
    const e = new m(s);
    try {
      const { data: a } = await e.requestResizedItems(i, { width: 88, height: 88, mode: "Max" }), l = new Map(a == null ? void 0 : a.map((t) => [t.unique, t.url]));
      for (const t of o) t.thumbnail = l.get(t.image) ?? void 0;
    } catch {
    } finally {
      e.destroy();
    }
  }
  return new Map(o.map((e) => [e.key, e]));
}
export {
  f as l
};
