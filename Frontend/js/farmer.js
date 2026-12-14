"use strict";
const S = requireSession("farmer");
const U = S.user || {};
const F = (path, opts) => api("farmer", path, opts);
const E = {
  req: ["Submitted", "UnderVerification", "Approved", "Rejected", "OrderConfirmed", "Cancelled"],
  sync: ["NotSent", "Sent", "Failed"],
  order: ["Confirmed", "InTransit", "Delivered", "Cancelled"],
  listing: ["Active", "Sold", "Withdrawn"],
  inquiry: ["New", "Read", "Replied"]
};
const UNITS = ["kg", "g", "ton", "litre", "bunch", "piece"];

layout({
  title: "Farmer",
  user: { name: U.fullName || "Farmer", sub: U.region },
  nav: [
    { path: "/dashboard", label: "Dashboard" }, { path: "/requests", label: "Supply requests" },
    { path: "/orders", label: "Orders" }, { path: "/listings", label: "Crop listings" },
    { path: "/inquiries", label: "Inquiries" }, { path: "/recommendations", label: "Recommendations" },
    { path: "/profile", label: "Profile" }
  ]
});

async function dashboard(view) {
  const d = await F("/api/Dashboard");
  const r = d.requests, o = d.orders, l = d.listings;
  view.innerHTML = pageHeader(`Welcome, ${d.farmerName}`, `${d.region} district`) +
    `<div class="stats">${stat("Supply requests", r.total, `${r.underVerification} under verification`)}
      ${stat("Approved, awaiting your choice", r.approved)}${stat("Active orders", o.confirmed + o.inTransit, `${o.delivered} delivered`)}
      ${stat("Total order value", fmt.money(o.totalValue))}${stat("Active listings", l.active, `${l.newInquiries} new inquiries`)}</div>` +
    (r.failedToSend ? `<div class="alert warn">${r.failedToSend} request(s) could not be sent to the officer. <a href="#/requests">Review them</a>.</div>` : "") +
    `<div class="grid-2"><section class="card"><h2>Needs your attention</h2>${d.actionNeeded.length ? dataTable(["Reference", "Item", "Status", ""], d.actionNeeded.map((x) => [esc(x.referenceNumber), esc(x.itemName), badge(en(E.req, x.status)), `<a href="#/requests/${x.id}">Open</a>`])) : empty("All caught up.")}</section>
      <section class="card"><h2>Active orders</h2>${d.activeOrders.length ? dataTable(["Order", "Item", "Supplier", "Status"], d.activeOrders.map((x) => [esc(x.orderNumber), esc(x.itemName), esc(x.supplierName), badge(en(E.order, x.status))])) : empty("No active orders.")}</section></div>
     <section class="card"><h2>Latest officer recommendations</h2>${d.latestRecommendations.length ? d.latestRecommendations.map((x) => `<p><strong>${esc(x.title)}</strong> ${badge(x.priority)}<br><span class="muted">${esc(x.details)}</span></p>`).join("") : empty("No recommendations yet.")}</section>`;
}

function requestForm(v = {}) {
  return f.input({ label: "Item needed", name: "itemName", required: true, value: v.itemName, placeholder: "e.g. Urea fertilizer" }) +
    f.row(f.input({ label: "Quantity", name: "quantity", type: "number", step: "0.01", min: "0.01", required: true, value: v.quantity }),
      f.input({ label: "Preferred delivery date", name: "preferredDate", type: "date", required: true, value: dateValue(v.preferredDate) })) +
    f.input({ label: "Delivery location", name: "deliveryLocation", required: true, value: v.deliveryLocation }) +
    f.select({ label: "District", name: "region", options: DISTRICTS, value: v.region || U.region, blank: "My district" }) +
    f.textarea({ label: "Notes", name: "notes", value: v.notes });
}
const requestBody = (v) => ({ itemName: v.itemName, quantity: Number(v.quantity), deliveryLocation: v.deliveryLocation, region: v.region || null, preferredDate: isoDate(v.preferredDate), notes: v.notes || null });

function requests(view) {
  listPage(view, {
    title: "Supply requests", sub: "Ask for items, then compare the officer-approved quotations.",
    actions: btn("new", "New request", {}, "btn-primary"),
    filters: f.filter(f.select({ label: "Status", name: "status", options: E.req, blank: "All" })),
    load: (q) => F("/api/supply-requests", { query: q }),
    render: (rows) => rows.length ? dataTable(["Reference", "Item", "Qty", "District", "Preferred", "Status", ""], rows.map((r) => {
      const st = en(E.req, r.status);
      return [esc(r.referenceNumber), esc(r.itemName), fmt.num(r.quantity), esc(r.region), fmt.date(r.preferredDate), badge(st),
        `<div class="actions"><a class="btn btn-sm" href="#/requests/${r.id}">View</a>${["Submitted", "UnderVerification", "Approved"].includes(st) ? btn("cancel", "Cancel", { id: r.id }, "btn-danger") : ""}${en(E.sync, r.officerSyncStatus) === "Failed" ? btn("resend", "Resend", { id: r.id }) : ""}</div>`];
    })) : empty("No supply requests yet."),
    handlers: {
      new: (d, el, reload) => modal({ title: "New supply request", body: requestForm(), submitText: "Submit request", onSubmit: async (v) => { await F("/api/supply-requests", { method: "POST", body: requestBody(v) }); toast("Request submitted."); reload(); } }),
      cancel: async (d, el, reload) => { if (await ask("Cancel request", "Cancel this supply request?", { danger: true, confirmText: "Cancel request" })) { await F(`/api/supply-requests/${d.id}/cancel`, { method: "PATCH" }); toast("Request cancelled."); reload(); } },
      resend: async (d, el, reload) => { await F(`/api/supply-requests/${d.id}/resend`, { method: "POST" }); toast("Request resent."); reload(); }
    }
  });
}

async function requestDetail(view, { id }) {
  const render = async () => {
    const r = await F(`/api/supply-requests/${id}`);
    const st = en(E.req, r.status);
    const canConfirm = st === "Approved";
    view.innerHTML = pageHeader(`Request ${r.referenceNumber}`, r.itemName, `<a class="btn" href="#/requests">Back</a>`) +
      `<div class="grid-2"><section class="card"><h2>Details</h2>${kv([["Status", badge(st)], ["Item", esc(r.itemName)], ["Quantity", fmt.num(r.quantity)], ["District", esc(r.region)], ["Delivery location", esc(r.deliveryLocation)], ["Preferred date", fmt.date(r.preferredDate)], ["Notes", esc(r.notes || "—")]])}</section>
      <section class="card"><h2>Officer verification</h2>${kv([["Reference", esc(r.verificationReference || "—")], ["Officer", esc(r.verifiedByOfficerName || "Not assigned yet")], ["Decision on", fmt.dt(r.verificationDecidedAt)], ["Remarks", esc(r.verificationRemarks || "—")], ["Sent to officer", badge(en(E.sync, r.officerSyncStatus))]])}
      ${r.lastOfficerSyncError ? `<div class="alert bad">${esc(r.lastOfficerSyncError)}</div>` : ""}</section></div>
      <section class="card"><h2>Approved quotations</h2>${st === "Rejected" ? `<div class="alert bad">The officer rejected this request.</div>` : ""}
      ${(r.quotations || []).length ? dataTable(["Supplier", "Unit price", "Total", "Stock", "Delivery by", "On time?", "Suitability", ""], r.quotations.map((q) => [esc(q.supplierName), fmt.money(q.unitPrice), `<strong>${fmt.money(q.totalPrice)}</strong>`, fmt.num(q.stockQuantity), fmt.date(q.estimatedDeliveryDate), q.deliversByPreferredDate ? badge("Yes", "good") : badge("Late", "warn"), badge(q.suitability) + (q.suitabilityNotes ? `<br><small class="muted">${esc(q.suitabilityNotes)}</small>` : ""), q.isSelected ? badge("Selected", "good") : canConfirm ? btn("pick", "Choose", { id: q.id, name: q.supplierName }, "btn-primary") : ""])) : empty(st === "UnderVerification" ? "Waiting for suppliers to quote and the officer to approve." : "No approved quotations.")}</section>`;
    bindActions(view, {
      pick: (d) => modal({ title: `Order from ${d.name}`, submitText: "Confirm order", body: f.textarea({ label: "Delivery instructions (optional)", name: "deliveryInstructions" }), onSubmit: async (v) => { await F(`/api/supply-requests/${id}/confirm-order`, { method: "POST", body: { approvedQuotationId: Number(d.id), deliveryInstructions: v.deliveryInstructions || null } }); toast("Order confirmed."); location.hash = "#/orders"; } })
    });
  };
  await render();
}

function orders(view) {
  listPage(view, {
    title: "Orders", filters: f.filter(f.select({ label: "Status", name: "status", options: E.order, blank: "All" })),
    load: (q) => F("/api/orders", { query: q }),
    render: (rows) => rows.length ? dataTable(["Order", "Item", "Supplier", "Qty", "Total", "Expected", "Status", ""], rows.map((o) => {
      const st = en(E.order, o.status);
      return [esc(o.orderNumber), esc(o.itemName), esc(o.supplierName), fmt.num(o.quantity), fmt.money(o.totalPrice), fmt.date(o.expectedDeliveryDate), badge(st) + (o.deliveryNotes ? `<br><small class="muted">${esc(o.deliveryNotes)}</small>` : ""),
        `<div class="actions">${st === "Confirmed" ? btn("cancel", "Cancel", { id: o.id }, "btn-danger") : ""}${en(E.sync, o.supplierSyncStatus) === "Failed" ? btn("resend", "Resend to supplier", { id: o.id }) : ""}</div>`];
    })) : empty("No orders yet."),
    handlers: {
      cancel: async (d, el, reload) => { if (await ask("Cancel order", "Cancel this order?", { danger: true })) { await F(`/api/orders/${d.id}/cancel`, { method: "PATCH" }); toast("Order cancelled."); reload(); } },
      resend: async (d, el, reload) => { await F(`/api/orders/${d.id}/resend-to-supplier`, { method: "POST" }); toast("Order resent."); reload(); }
    }
  });
}

function listingForm(v = {}) {
  return f.row(f.input({ label: "Crop", name: "cropName", required: true, value: v.cropName }), f.input({ label: "Variety", name: "variety", value: v.variety })) +
    f.row(f.input({ label: "Quantity", name: "quantity", type: "number", step: "0.01", min: "0.01", required: true, value: v.quantity }), f.select({ label: "Unit", name: "unit", options: UNITS, value: v.unit || "kg", required: true, blank: false }),
      f.input({ label: "Price per unit", name: "pricePerUnit", type: "number", step: "0.01", min: "0.01", required: true, value: v.pricePerUnit })) +
    f.row(f.input({ label: "Harvest date", name: "harvestDate", type: "date", required: true, value: dateValue(v.harvestDate) }), f.input({ label: "Available until", name: "availableUntil", type: "date", value: dateValue(v.availableUntil) })) +
    f.row(f.select({ label: "District", name: "region", options: DISTRICTS, value: v.region || U.region, blank: "My district" }), f.input({ label: "Pickup location", name: "pickupLocation", value: v.pickupLocation })) +
    f.textarea({ label: "Description", name: "description", value: v.description });
}
const listingBody = (v) => ({ cropName: v.cropName, variety: v.variety || null, quantity: Number(v.quantity), unit: v.unit, pricePerUnit: Number(v.pricePerUnit), harvestDate: isoDate(v.harvestDate), availableUntil: isoDate(v.availableUntil), region: v.region || null, pickupLocation: v.pickupLocation || null, description: v.description || null });

function listings(view) {
  let cache = [];
  listPage(view, {
    title: "Crop listings", sub: "Advertise your harvest to buyers.", actions: btn("new", "New listing", {}, "btn-primary"),
    filters: f.filter(f.select({ label: "Status", name: "status", options: E.listing, blank: "All" })),
    load: async (q) => (cache = await F("/api/crop-listings", { query: q })),
    render: (rows) => rows.length ? dataTable(["Crop", "Quantity", "Price", "Harvest", "District", "Status", "Inquiries", ""], rows.map((l) => {
      const st = en(E.listing, l.status);
      return [`<strong>${esc(l.cropName)}</strong>${l.variety ? `<br><small class="muted">${esc(l.variety)}</small>` : ""}`, `${fmt.num(l.quantity)} ${esc(l.unit)}`, `${fmt.money(l.pricePerUnit)} / ${esc(l.unit)}`, fmt.date(l.harvestDate), esc(l.region), badge(st), l.inquiryCount + (l.newInquiryCount ? ` ${badge(l.newInquiryCount + " new", "warn")}` : ""),
        `<div class="actions">${btn("edit", "Edit", { id: l.id })}${st === "Active" ? btn("status", "Mark sold", { id: l.id, to: 1 }) + btn("status", "Withdraw", { id: l.id, to: 2 }) : btn("status", "Reactivate", { id: l.id, to: 0 })}${btn("del", "Delete", { id: l.id }, "btn-danger")}</div>`];
    })) : empty("No listings yet."),
    handlers: {
      new: (d, el, reload) => modal({ title: "New crop listing", wide: true, body: listingForm(), onSubmit: async (v) => { await F("/api/crop-listings", { method: "POST", body: listingBody(v) }); toast("Listing created."); reload(); } }),
      edit: (d, el, reload) => modal({ title: "Edit listing", wide: true, body: listingForm(cache.find((x) => x.id == d.id)), onSubmit: async (v) => { await F(`/api/crop-listings/${d.id}`, { method: "PUT", body: listingBody(v) }); toast("Listing updated."); reload(); } }),
      status: async (d, el, reload) => { await F(`/api/crop-listings/${d.id}/status`, { method: "PATCH", body: { status: Number(d.to) } }); toast("Status updated."); reload(); },
      del: async (d, el, reload) => { if (await ask("Delete listing", "Delete this listing permanently?", { danger: true })) { await F(`/api/crop-listings/${d.id}`, { method: "DELETE" }); toast("Listing deleted."); reload(); } }
    }
  });
}

function inquiries(view) {
  listPage(view, {
    title: "Buyer inquiries", filters: f.filter(f.select({ label: "Status", name: "status", options: E.inquiry, blank: "All" })),
    load: (q) => F("/api/Inquiries", { query: q }),
    render: (rows) => rows.length ? rows.map((i) => {
      const st = en(E.inquiry, i.status);
      return `<div class="card" style="margin-bottom:12px"><div class="page-head" style="margin-bottom:6px"><div><strong>${esc(i.inquirerName)}</strong> <span class="muted">on ${esc(i.cropName)}</span> ${badge(st)}</div><small class="muted">${fmt.dt(i.createdAt)}</small></div>
        <p style="margin:4px 0">${esc(i.message)}</p><small class="muted">${esc([i.inquirerEmail, i.inquirerPhone].filter(Boolean).join(" · "))}${i.offeredPrice ? ` · Offer ${fmt.money(i.offeredPrice)}` : ""}</small>
        ${i.farmerReply ? `<p class="alert info" style="margin-top:8px"><strong>Your reply:</strong> ${esc(i.farmerReply)}</p>` : ""}
        <div class="actions" style="margin-top:8px">${st === "New" ? btn("read", "Mark read", { id: i.id }) : ""}${st !== "Replied" ? btn("reply", "Reply", { id: i.id }, "btn-primary") : ""}</div></div>`;
    }).join("") : empty("No inquiries yet."),
    handlers: {
      read: async (d, el, reload) => { await F(`/api/Inquiries/${d.id}/read`, { method: "PATCH" }); reload(); },
      reply: (d, el, reload) => modal({ title: "Reply to inquiry", submitText: "Send reply", body: f.textarea({ label: "Your reply", name: "reply", required: true, maxlength: 2000 }), onSubmit: async (v) => { await F(`/api/Inquiries/${d.id}/reply`, { method: "POST", body: { reply: v.reply } }); toast("Reply sent."); reload(); } })
    }
  });
}

function recommendations(view) {
  listPage(view, {
    title: "Officer recommendations", sub: "Advice from the agriculture officers in your area.", load: () => F("/api/Recommendations"),
    render: (rows) => rows.length ? rows.map((r) => `<div style="padding:10px 0;border-bottom:1px solid var(--border)"><strong>${esc(r.title)}</strong> ${badge(r.priority)}<br>${esc(r.details)}<br><small class="muted">${esc(r.officerName)} · ${fmt.date(r.createdAt)}</small></div>`).join("") : empty("No recommendations yet.")
  });
}

async function profile(view) {
  const me = await F("/api/Auth/me");
  view.innerHTML = pageHeader("My profile") + `<section class="card"><h2>Details</h2><form id="profileForm" style="max-width:560px">
    <p class="muted">${esc(me.email)} · NIC ${esc(me.nic)}</p>
    ${f.input({ label: "Full name", name: "fullName", required: true, value: me.fullName })}${f.input({ label: "Phone", name: "phone", type: "tel", required: true, value: me.phone })}
    ${f.select({ label: "District", name: "region", options: DISTRICTS, value: me.region, required: true })}${f.input({ label: "Address", name: "address", required: true, value: me.address })}
    ${f.row(f.input({ label: "Farm size (acres)", name: "farmSizeAcres", type: "number", step: "0.01", min: "0.01", required: true, value: me.farmSizeAcres }), f.input({ label: "Main crops", name: "mainCrops", value: me.mainCrops }))}
    <div class="form-error" hidden></div><button class="btn btn-primary" type="submit">Save changes</button></form></section>` + passwordForm();
  const form = view.querySelector("#profileForm");
  form.addEventListener("submit", async (e) => {
    e.preventDefault(); const err = form.querySelector(".form-error"); err.hidden = true;
    const v = formValues(form);
    try { const u = await F(`/api/Farmers/${me.id}`, { method: "PUT", body: { ...v, farmSizeAcres: Number(v.farmSizeAcres), mainCrops: v.mainCrops || null } }); Session.set({ ...S, user: u }); toast("Profile saved."); }
    catch (ex) { err.textContent = ex.message; err.hidden = false; }
  });
  bindPasswordForm(view, "farmer", "/api/Auth/change-password");
}

startRouter({ "/dashboard": dashboard, "/requests": requests, "/requests/:id": requestDetail, "/orders": orders, "/listings": listings, "/inquiries": inquiries, "/recommendations": recommendations, "/profile": profile }, "/dashboard");
