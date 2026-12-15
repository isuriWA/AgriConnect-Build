"use strict";
const S = requireSession("supplier");
const U = S.user || {};
const P = (path, opts) => api("supplier", path, opts);
const NEXT = { Confirmed: "Processing", Processing: "Dispatched", Dispatched: "Delivered" };

layout({
  title: "Supplier", user: { name: U.companyName || "Supplier", sub: (U.districts || []).slice(0, 3).join(", ") },
  nav: [{ path: "/dashboard", label: "Dashboard" }, { path: "/requests", label: "Supply requests" }, { path: "/quotations", label: "My quotations" }, { path: "/inventory", label: "Inventory" }, { path: "/orders", label: "Orders & delivery" }, { path: "/profile", label: "Profile" }]
});

async function dashboard(view) {
  const d = await P("/api/dashboard");
  view.innerHTML = pageHeader(`Welcome, ${U.companyName || "supplier"}`) +
    `<div class="stats">${stat("Open requests in my districts", d.openRequestsInMyRegions, `${d.openRequestsNotYetQuoted} not yet quoted`)}${stat("Quotations submitted", d.quotationsByStatus.Submitted || 0)}${stat("Active orders", (d.ordersByStatus.Confirmed || 0) + (d.ordersByStatus.Processing || 0) + (d.ordersByStatus.Dispatched || 0), `${d.ordersByStatus.Delivered || 0} delivered`)}
      ${stat("Delivered revenue", fmt.money(d.deliveredRevenue))}${stat("Stock value", fmt.money(d.stockValue), `${d.activeInventoryItems} items`)}${stat("Low stock items", d.lowStockItems)}</div>` +
    (d.failedOfficerSyncs || d.failedFarmerSyncs ? `<div class="alert warn">${d.failedOfficerSyncs} quotation(s) not delivered to the officer and ${d.failedFarmerSyncs} delivery update(s) not delivered to the farmer. Use the Resend buttons.</div>` : "") +
    `<div class="grid-2"><section class="card"><h2>Recent orders</h2>${d.recentOrders.length ? dataTable(["Item", "Farmer", "Total", "Status"], d.recentOrders.map((o) => [esc(o.itemName), esc(o.farmerName), fmt.money(o.totalPrice), badge(o.status)])) : empty("No orders yet.")}</section>
    <section class="card"><h2>Low stock</h2>${d.lowStock.length ? dataTable(["Item", "In stock", "Reorder at"], d.lowStock.map((i) => [esc(i.name), `${fmt.num(i.quantityInStock)} ${esc(i.unit)}`, fmt.num(i.reorderLevel)])) : empty("Stock levels are fine.")}</section></div>` +
    `<section class="card"><h2>Crop listings in my districts</h2>${d.cropListings.length ? dataTable(["Crop", "Farmer", "Quantity", "Price", "District", "Available until"], d.cropListings.map((l) => [esc(l.variety ? `${l.cropName} (${l.variety})` : l.cropName), esc(l.farmerName), `${fmt.num(l.quantity)} ${esc(l.unit)}`, fmt.money(l.pricePerUnit), esc(l.region), fmt.date(l.availableUntil)])) : empty("No active crop listings in your districts.")}</section>`;
}

function requests(view) {
  listPage(view, {
    title: "Supply requests", sub: "Farmer requests from the districts you serve.",
    filters: f.filter(f.row(f.select({ label: "Status", name: "status", options: ["Open", "Closed", "Cancelled"], blank: "Any" }), `<div class="field"><label>&nbsp;</label><label style="font-weight:400"><input type="checkbox" name="onlyUnquoted" style="width:auto"> Not yet quoted</label></div>`)),
    load: (q) => P("/api/supply-requests", { query: q }),
    render: (rows) => rows.length ? dataTable(["Reference", "Item", "Qty", "District", "Deliver to", "Preferred", "Status", ""], rows.map((r) => [esc(r.referenceNumber), esc(r.itemName), `${fmt.num(r.quantity)} ${esc(r.unit)}`, esc(r.region), esc(r.deliveryLocation), fmt.date(r.preferredDeliveryDate), badge(r.status), r.myQuotationId ? badge("Quoted", "good") : r.status === "Open" ? btn("quote", "Quote", { id: r.id }, "btn-primary") : ""])) : empty("No requests in your districts yet."),
    handlers: {
      quote: async (d, el, reload) => {
        const [req, items] = await Promise.all([P(`/api/supply-requests/${d.id}`), P("/api/inventory")]);
        const active = items.filter((i) => i.isActive);
        modal({ title: `Quote for ${req.itemName}`, submitText: "Send quotation", body: `<p class="muted">${fmt.num(req.quantity)} ${esc(req.unit)} to ${esc(req.deliveryLocation)}, preferred ${fmt.date(req.preferredDeliveryDate)}</p>` +
          f.select({ label: "Stock item (optional)", name: "inventoryItemId", options: active.map((i) => [i.id, `${i.name} (${fmt.num(i.quantityInStock)} ${i.unit} in stock)`]), blank: "Not linked to stock" }) +
          f.row(f.input({ label: "Unit price", name: "unitPrice", type: "number", step: "0.01", min: "0.01", required: true }), f.input({ label: "Quantity offered", name: "quantityOffered", type: "number", step: "0.01", min: "0.01", required: true, value: req.quantity })) +
          f.input({ label: "Estimated delivery date", name: "estimatedDeliveryDate", type: "date", required: true, value: dateValue(req.preferredDeliveryDate) }) + f.textarea({ label: "Notes", name: "notes", maxlength: 1000 }),
          onSubmit: async (v) => { await P("/api/quotations", { method: "POST", body: { supplyRequestId: Number(d.id), inventoryItemId: numOrNull(v.inventoryItemId), unitPrice: Number(v.unitPrice), quantityOffered: Number(v.quantityOffered), estimatedDeliveryDate: isoDate(v.estimatedDeliveryDate), notes: v.notes || null } }); toast("Quotation sent."); reload(); } });
      }
    }
  });
}

function quotations(view) {
  listPage(view, {
    title: "My quotations", filters: f.filter(f.select({ label: "Status", name: "status", options: ["Submitted", "Withdrawn", "Ordered", "Cancelled"], blank: "Any" })),
    load: (q) => P("/api/quotations", { query: q }),
    render: (rows) => rows.length ? dataTable(["Request", "Item", "Unit price", "Qty", "Total", "Delivery", "Status", "Officer", ""], rows.map((q) => [esc(q.requestReference), esc(q.itemName), fmt.money(q.unitPrice), fmt.num(q.quantityOffered), fmt.money(q.totalPrice), fmt.date(q.estimatedDeliveryDate), badge(q.status), badge(q.officerSyncStatus) + (q.lastSyncError ? `<br><small class="muted">${esc(q.lastSyncError)}</small>` : ""),
      `<div class="actions">${q.status === "Submitted" && q.officerSyncStatus !== "Sent" ? btn("resend", "Resend", { id: q.id }) + btn("withdraw", "Withdraw", { id: q.id }, "btn-danger") : ""}</div>`])) : empty("You have not quoted yet."),
    handlers: {
      resend: async (d, el, reload) => { await P(`/api/quotations/${d.id}/resend`, { method: "POST" }); toast("Quotation resent."); reload(); },
      withdraw: async (d, el, reload) => { if (await ask("Withdraw quotation", "Withdraw this quotation?", { danger: true })) { await P(`/api/quotations/${d.id}/withdraw`, { method: "POST" }); reload(); } }
    }
  });
}

function itemForm(v = {}, create = true) {
  return f.row(f.input({ label: "Name", name: "name", required: true, value: v.name }), f.input({ label: "Category", name: "category", required: true, value: v.category, placeholder: "Fertilizer, Seeds…" })) +
    f.row(f.input({ label: "Unit", name: "unit", required: true, value: v.unit || "kg" }), f.input({ label: "Unit price", name: "unitPrice", type: "number", step: "0.01", min: "0.01", required: true, value: v.unitPrice }), f.input({ label: "Reorder level", name: "reorderLevel", type: "number", step: "0.01", min: "0", required: true, value: v.reorderLevel ?? 0 })) +
    (create ? f.input({ label: "Opening stock", name: "quantityInStock", type: "number", step: "0.01", min: "0", required: true, value: 0 }) : f.select({ label: "Active", name: "isActive", options: [["true", "Active"], ["false", "Inactive"]], value: String(v.isActive), blank: false }));
}
function inventory(view) {
  let cache = [];
  listPage(view, {
    title: "Inventory", actions: btn("new", "Add item", {}, "btn-primary"),
    filters: f.filter(f.row(f.input({ label: "Search", name: "search", placeholder: "Name or category" }), `<div class="field"><label>&nbsp;</label><label style="font-weight:400"><input type="checkbox" name="lowStockOnly" style="width:auto"> Low stock only</label></div>`)),
    load: async (q) => (cache = await P("/api/inventory", { query: q })),
    render: (rows) => rows.length ? dataTable(["Item", "Category", "In stock", "Unit price", "Reorder at", "Status", ""], rows.map((i) => [`<strong>${esc(i.name)}</strong>`, esc(i.category), `${fmt.num(i.quantityInStock)} ${esc(i.unit)} ${i.isLowStock ? badge("Low", "bad") : ""}`, fmt.money(i.unitPrice), fmt.num(i.reorderLevel), badge(i.isActive ? "Active" : "Inactive", i.isActive ? "good" : ""), `<div class="actions">${btn("adjust", "Adjust stock", { id: i.id })}${btn("moves", "History", { id: i.id })}${btn("edit", "Edit", { id: i.id })}</div>`])) : empty("No inventory items yet."),
    handlers: {
      new: (d, el, reload) => modal({ title: "Add inventory item", wide: true, body: itemForm(), onSubmit: async (v) => { await P("/api/inventory", { method: "POST", body: { name: v.name, category: v.category, unit: v.unit, unitPrice: Number(v.unitPrice), reorderLevel: Number(v.reorderLevel), quantityInStock: Number(v.quantityInStock) } }); toast("Item added."); reload(); } }),
      edit: (d, el, reload) => modal({ title: "Edit item", wide: true, body: itemForm(cache.find((x) => x.id == d.id), false), onSubmit: async (v) => { await P(`/api/inventory/${d.id}`, { method: "PUT", body: { name: v.name, category: v.category, unit: v.unit, unitPrice: Number(v.unitPrice), reorderLevel: Number(v.reorderLevel), isActive: v.isActive === "true" } }); toast("Saved."); reload(); } }),
      adjust: (d, el, reload) => modal({ title: "Adjust stock", body: f.input({ label: "Change (+ add, − remove)", name: "quantityChange", type: "number", step: "0.01", required: true, hint: "e.g. 100 to restock, -5 for damaged stock" }) + f.input({ label: "Reason", name: "reason", maxlength: 500 }), onSubmit: async (v) => { await P(`/api/inventory/${d.id}/adjust`, { method: "POST", body: { quantityChange: Number(v.quantityChange), reason: v.reason || null } }); toast("Stock updated."); reload(); } }),
      moves: async (d) => { const m = await P(`/api/inventory/${d.id}/movements`); modal({ title: "Stock history", wide: true, hideFooter: true, body: m.length ? dataTable(["When", "Type", "Change", "Balance", "Reason"], m.map((x) => [fmt.dt(x.createdAt), badge(x.type), (x.quantityChange > 0 ? "+" : "") + fmt.num(x.quantityChange), fmt.num(x.balanceAfter), esc(x.reason || "—")])) : empty("No movements yet.") }); }
    }
  });
}

function orders(view) {
  listPage(view, {
    title: "Orders & delivery", filters: f.filter(f.select({ label: "Status", name: "status", options: ["Confirmed", "Processing", "Dispatched", "Delivered", "Cancelled"], blank: "Any" })),
    load: (q) => P("/api/orders", { query: q }),
    render: (rows) => rows.length ? dataTable(["Order", "Farmer", "Item", "Qty", "Total", "Deliver to", "Expected", "Status", "Farmer notified", ""], rows.map((o) => [`#${o.id}`, esc(o.farmerName), esc(o.itemName), fmt.num(o.quantity), fmt.money(o.totalPrice), esc(o.deliveryLocation), fmt.date(o.expectedDeliveryDate), badge(o.status), badge(o.farmerSyncStatus),
      `<div class="actions">${NEXT[o.status] ? btn("next", `Mark ${NEXT[o.status]}`, { id: o.id, to: NEXT[o.status] }, "btn-primary") : ""}${["Confirmed", "Processing", "Dispatched"].includes(o.status) ? btn("cancel", "Cancel", { id: o.id }, "btn-danger") : ""}${o.farmerSyncStatus === "Failed" ? btn("resend", "Resend update", { id: o.id }) : ""}</div>`])) : empty("No orders yet."),
    handlers: {
      next: (d, el, reload) => modal({ title: `Mark order #${d.id} as ${d.to}`, submitText: "Update", body: f.textarea({ label: "Note for the farmer (optional)", name: "note", maxlength: 500 }), onSubmit: async (v) => { await P(`/api/orders/${d.id}/status`, { method: "PUT", body: { status: d.to, note: v.note || null } }); toast("Order updated."); reload(); } }),
      cancel: async (d, el, reload) => { const reason = await ask("Cancel order", "Cancel this order? Reserved stock is returned.", { danger: true, reason: true }); if (reason) { await P(`/api/orders/${d.id}/cancel`, { method: "POST", body: { reason } }); toast("Order cancelled."); reload(); } },
      resend: async (d, el, reload) => { await P(`/api/orders/${d.id}/resend`, { method: "POST" }); toast("Update resent."); reload(); }
    }
  });
}

async function profile(view) {
  const me = await P("/api/suppliers/me");
  view.innerHTML = pageHeader("My profile") + `<section class="card"><h2>Company details</h2><form id="profileForm" style="max-width:560px"><p class="muted">${esc(me.email)}</p>
    ${f.input({ label: "Company name", name: "companyName", required: true, value: me.companyName })}${f.row(f.input({ label: "Contact person", name: "contactName", required: true, value: me.contactName }), f.input({ label: "Phone", name: "phone", type: "tel", required: true, value: me.phone }))}${f.input({ label: "Address", name: "address", required: true, value: me.address })}
    <div class="form-error" hidden></div><button class="btn btn-primary" type="submit">Save changes</button></form></section>
    <section class="card"><h2>Districts I deliver to</h2><form id="districtForm"><div class="checks">${DISTRICTS.map((d) => `<label><input type="checkbox" name="districts" value="${d}" ${me.districts.includes(d) ? "checked" : ""}> ${d}</label>`).join("")}</div><div class="form-error" hidden></div><p><button class="btn btn-primary" type="submit">Save districts</button></p></form></section>` + passwordForm();
  const wire = (form, fn, ok) => form.addEventListener("submit", async (e) => { e.preventDefault(); const err = form.querySelector(".form-error"); err.hidden = true; try { await fn(); toast(ok); } catch (ex) { err.textContent = ex.message; err.hidden = false; } });
  const pf = view.querySelector("#profileForm"), df = view.querySelector("#districtForm");
  wire(pf, async () => { const u = await P("/api/suppliers/me", { method: "PUT", body: formValues(pf) }); Session.set({ ...S, user: u }); }, "Profile saved.");
  wire(df, async () => { const u = await P("/api/suppliers/me/districts", { method: "PUT", body: { districts: [...df.querySelectorAll("input:checked")].map((c) => c.value) } }); Session.set({ ...S, user: u }); }, "Districts saved.");
  bindPasswordForm(view, "supplier", "/api/auth/change-password");
}

startRouter({ "/dashboard": dashboard, "/requests": requests, "/quotations": quotations, "/inventory": inventory, "/orders": orders, "/profile": profile }, "/dashboard");
