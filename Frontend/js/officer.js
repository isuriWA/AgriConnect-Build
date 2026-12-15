"use strict";
const S = requireSession("officer");
const U = S.user || {};
const O = (path, opts) => api("officer", path, opts);
const STATUS = ["Pending", "UnderReview", "Approved", "Rejected"];
const SUIT = ["Suitable", "ConditionallySuitable", "NotSuitable"];
const PRIORITY = ["Low", "Medium", "High"];
const CSTATUS = ["Compliant", "UnderWatch", "NonCompliant"];

layout({
  title: "Agriculture Officer", user: { name: U.fullName || "Officer", sub: U.region },
  nav: [{ path: "/dashboard", label: "Dashboard" }, { path: "/verifications", label: "Verifications" }, { path: "/recommendations", label: "Recommendations" }, { path: "/compliance", label: "Compliance" }, { path: "/profile", label: "Profile" }]
});

async function dashboard(view) {
  const d = await O("/api/Dashboard");
  const v = d.verifications, c = d.compliance;
  view.innerHTML = pageHeader(`Welcome, ${d.officerName}`, `${d.region} district`) +
    `<div class="stats">${stat("Pending", v.pending, `${v.unassignedInMyRegion} unassigned in my district`)}${stat("Under review", v.underReview)}${stat("Overdue", v.overdue)}
      ${stat("Approved / Rejected", `${v.approved} / ${v.rejected}`, v.approvalRatePercent != null ? `${fmt.num(v.approvalRatePercent)}% approval rate` : "")}
      ${stat("Compliance reviews due", c.reviewsDue, `${c.nonCompliant} non-compliant`)}${stat("Recommendations", d.recommendations.total, `${d.recommendations.highPriority} high priority`)}</div>
    <div class="grid-2"><section class="card"><h2>Needs attention</h2>${d.needsAttention.length ? dataTable(["Reference", "Item", "Farmer", "Due", ""], d.needsAttention.map((x) => [esc(x.referenceNumber), esc(x.itemName), esc(x.farmerName), fmt.date(x.dueDate) + (x.isOverdue ? " " + badge("Overdue", "bad") : ""), `<a href="#/verifications/${x.id}">Open</a>`])) : empty("Nothing waiting.")}</section>
    <section class="card"><h2>Compliance reviews due</h2>${d.reviewsDue.length ? dataTable(["Subject", "Standard", "Status", "Review by"], d.reviewsDue.map((x) => [esc(`${x.subjectType}: ${x.subjectName}`), esc(x.standard), badge(x.status), fmt.date(x.nextReviewDate)])) : empty("No reviews due.")}</section></div>
    <section class="card"><h2>Recent farmer activity</h2>${d.recentFarmerActivity.length ? dataTable(["When", "Farmer", "Activity", "Reference", "District", "Status"], d.recentFarmerActivity.map((x) => [fmt.dt(x.createdAt), esc(x.farmerName), badge(fmt.words(x.type)), esc(x.reference), esc(x.region), badge(x.status)])) : empty("No farmer activity yet.")}</section>`;
}

function verifications(view) {
  listPage(view, {
    title: "Verification requests", sub: "Supply requests and supplier quotations for your district.",
    filters: f.filter(f.row(f.select({ label: "Show", name: "scope", options: [["mine", "Assigned to me"], ["unassigned", "Unassigned"], ["all", "All"]], value: "mine", blank: false }), f.select({ label: "Status", name: "status", options: STATUS, blank: "Any" }),
      `<div class="field"><label>&nbsp;</label><label style="font-weight:400"><input type="checkbox" name="overdueOnly" style="width:auto"> Overdue only</label></div>`)),
    load: (q) => O("/api/Verifications", { query: { mine: q.scope === "mine" ? "true" : "", unassigned: q.scope === "unassigned" ? "true" : "", status: q.status, overdueOnly: q.overdueOnly } }),
    render: (rows) => rows.length ? dataTable(["Reference", "Item", "Farmer", "District", "Quotes", "Due", "Status", ""], rows.map((r) => [esc(r.referenceNumber), esc(r.itemName), esc(r.farmerName), esc(r.region), r.quotations.length, fmt.date(r.dueDate) + (r.isOverdue ? " " + badge("Overdue", "bad") : ""), badge(r.status), `<a class="btn btn-sm" href="#/verifications/${r.id}">Review</a>`])) : empty("No requests match."),
    handlers: {}
  });
}

async function verification(view, { id }) {
  const render = async () => {
    const v = await O(`/api/Verifications/${id}`);
    const decided = ["Approved", "Rejected"].includes(v.status);
    const mine = v.assignedOfficerId === U.id;
    view.innerHTML = pageHeader(`Verification ${v.referenceNumber}`, `${v.itemName} for ${v.farmerName}`, `<a class="btn" href="#/verifications">Back</a>`) +
      `<div class="grid-2"><section class="card"><h2>Request</h2>${kv([["Status", badge(v.status)], ["Farmer", esc(v.farmerName)], ["Item", esc(v.itemName)], ["Quantity", fmt.num(v.quantity)], ["Delivery", esc(`${v.deliveryLocation} (${v.region})`)], ["Preferred date", fmt.date(v.preferredDate)], ["Due", fmt.date(v.dueDate) + (v.isOverdue ? " " + badge("Overdue", "bad") : "")], ["Officer", esc(v.assignedOfficerName || "Unassigned")]])}</section>
      <section class="card"><h2>Decision</h2>${decided ? kv([["Outcome", badge(v.status)], ["Remarks", esc(v.decisionRemarks || "—")], ["Decided", fmt.dt(v.decidedAt)], ["Sent to farmer", badge(v.callbackStatus)]]) + (v.lastCallbackError ? `<div class="alert bad">${esc(v.lastCallbackError)}</div>` : "") + (v.callbackStatus === "Failed" ? btn("resend", "Resend decision", {}, "btn-primary") : "")
        : `<div class="actions">${!v.assignedOfficerId ? btn("claim", "Claim this request", {}, "btn-primary") : ""}${mine && v.status === "Pending" ? btn("start", "Start review", {}, "btn-primary") : ""}${mine ? btn("approve", "Approve") + btn("reject", "Reject", {}, "btn-danger") : ""}</div>${!mine && v.assignedOfficerId ? `<p class="muted">Assigned to another officer.</p>` : ""}${mine ? `<p class="muted">Assess quotations and add compliance checks before deciding.</p>` : ""}`}</section></div>
      <section class="card"><h2>Supplier quotations</h2>${v.quotations.length ? dataTable(["Supplier", "Unit price", "Total", "Stock", "Delivery by", "Suitability", ""], v.quotations.map((q) => [esc(q.supplierName) + (q.notes ? `<br><small class="muted">${esc(q.notes)}</small>` : ""), fmt.money(q.unitPrice), fmt.money(q.totalPrice), fmt.num(q.stockQuantity) + " " + badge(q.stockSufficient ? "Enough" : "Short", q.stockSufficient ? "good" : "bad"), fmt.date(q.estimatedDeliveryDate) + (q.deliversByPreferredDate ? "" : " " + badge("Late", "warn")), badge(q.suitability) + (q.suitabilityNotes ? `<br><small class="muted">${esc(q.suitabilityNotes)}</small>` : ""), mine && !decided ? btn("assess", "Assess", { id: q.id, s: q.suitability }) : ""])) : empty("No quotations received yet.")}</section>
      <section class="card"><h2>Compliance checks</h2>${mine && !decided ? `<p>${btn("check", "Add check", {}, "btn-primary")}</p>` : ""}${v.checks.length ? dataTable(["Criterion", "Applies to", "Result", "Remarks", ""], v.checks.map((c) => [esc(c.criterion), c.quotationId ? esc(v.quotations.find((q) => q.id === c.quotationId)?.supplierName || "Quotation") : "Whole request", badge(c.isCompliant ? "Compliant" : "NonCompliant"), esc(c.remarks || "—"), mine && !decided ? btn("rmcheck", "Remove", { id: c.id }, "btn-danger") : ""])) : empty("No checks yet.")}</section>`;
    const act = (fn) => async (d) => { await fn(d); await render(); };
    const decide = (approve) => modal({ title: approve ? "Approve request" : "Reject request", submitText: approve ? "Approve" : "Reject", body: `<p class="muted">The farmer will be notified${approve ? " and can choose among the suitable quotations" : ""}.</p>` + f.textarea({ label: "Remarks", name: "remarks", required: !approve, maxlength: 1000 }), onSubmit: async (x) => { await O(`/api/Verifications/${id}/decision`, { method: "PATCH", body: { approve, remarks: x.remarks || null } }); toast(approve ? "Request approved." : "Request rejected."); await render(); } });
    bindActions(view, {
      claim: act(() => O(`/api/Verifications/${id}/claim`, { method: "PATCH" })),
      start: act(() => O(`/api/Verifications/${id}/start-review`, { method: "PATCH" })),
      resend: act(async () => { await O(`/api/Verifications/${id}/resend-decision`, { method: "POST" }); toast("Decision resent."); }),
      approve: () => decide(true), reject: () => decide(false),
      rmcheck: act((d) => O(`/api/Verifications/${id}/checks/${d.id}`, { method: "DELETE" })),
      assess: (d) => modal({ title: "Assess quotation", body: f.select({ label: "Suitability", name: "suitability", options: SUIT, value: d.s === "NotAssessed" ? "Suitable" : d.s, required: true, blank: false }) + f.textarea({ label: "Notes", name: "notes", maxlength: 1000 }), onSubmit: async (x) => { await O(`/api/Verifications/${id}/quotations/${d.id}/suitability`, { method: "PATCH", body: { suitability: x.suitability, notes: x.notes || null } }); await render(); } }),
      check: () => modal({ title: "Add compliance check", body: f.input({ label: "Criterion", name: "criterion", required: true, placeholder: "e.g. Supplier licence valid" }) + f.select({ label: "Applies to", name: "quotationId", options: v.quotations.map((q) => [q.id, q.supplierName]), blank: "Whole request" }) + f.select({ label: "Result", name: "isCompliant", options: [["true", "Compliant"], ["false", "Not compliant"]], blank: false }) + f.textarea({ label: "Remarks", name: "remarks" }), onSubmit: async (x) => { await O(`/api/Verifications/${id}/checks`, { method: "POST", body: { quotationId: numOrNull(x.quotationId), criterion: x.criterion, isCompliant: x.isCompliant === "true", remarks: x.remarks || null } }); await render(); } })
    });
  };
  await render();
}

function recForm(v = {}, create = true) {
  return f.input({ label: "Title", name: "title", required: true, value: v.title, maxlength: 150 }) + f.textarea({ label: "Details", name: "details", required: true, value: v.details, maxlength: 4000 }) + f.select({ label: "Priority", name: "priority", options: PRIORITY, value: v.priority || "Medium", blank: false }) +
    (create ? f.row(f.input({ label: "Farmer id", name: "targetFarmerId", type: "number", min: 1 }), f.input({ label: "Supplier id", name: "targetSupplierId", type: "number", min: 1 }), f.input({ label: "Verification id", name: "verificationRequestId", type: "number", min: 1 })) + `<small class="muted">Optional. Fill one to direct the recommendation at a farmer, supplier or request.</small>` : "");
}
function recommendations(view) {
  let cache = [];
  listPage(view, {
    title: "Recommendations", actions: btn("new", "New recommendation", {}, "btn-primary"),
    filters: f.filter(f.select({ label: "Priority", name: "priority", options: PRIORITY, blank: "Any" })),
    load: async (q) => (cache = await O("/api/Recommendations", { query: { mine: "true", priority: q.priority } })),
    render: (rows) => rows.length ? dataTable(["Title", "Priority", "Target", "Created", ""], rows.map((r) => [`<strong>${esc(r.title)}</strong><br><span class="muted">${esc(r.details)}</span>`, badge(r.priority), esc([r.targetFarmerId && `Farmer #${r.targetFarmerId}`, r.targetSupplierId && `Supplier #${r.targetSupplierId}`, r.verificationRequestId && `Request #${r.verificationRequestId}`].filter(Boolean).join(", ") || "General"), fmt.date(r.createdAt), `<div class="actions">${btn("edit", "Edit", { id: r.id })}${btn("del", "Delete", { id: r.id }, "btn-danger")}</div>`])) : empty("No recommendations yet."),
    handlers: {
      new: (d, el, reload) => modal({ title: "New recommendation", wide: true, body: recForm(), onSubmit: async (v) => { await O("/api/Recommendations", { method: "POST", body: { title: v.title, details: v.details, priority: v.priority, targetFarmerId: numOrNull(v.targetFarmerId), targetSupplierId: numOrNull(v.targetSupplierId), verificationRequestId: numOrNull(v.verificationRequestId) } }); toast("Recommendation saved."); reload(); } }),
      edit: (d, el, reload) => modal({ title: "Edit recommendation", body: recForm(cache.find((x) => x.id == d.id), false), onSubmit: async (v) => { await O(`/api/Recommendations/${d.id}`, { method: "PUT", body: { title: v.title, details: v.details, priority: v.priority } }); toast("Saved."); reload(); } }),
      del: async (d, el, reload) => { if (await ask("Delete", "Delete this recommendation?", { danger: true })) { await O(`/api/Recommendations/${d.id}`, { method: "DELETE" }); reload(); } }
    }
  });
}

function compForm(v = {}, create = true) {
  return (create ? f.row(f.select({ label: "Subject", name: "subjectType", options: ["Farmer", "Supplier"], required: true, blank: false }), f.input({ label: "Subject id", name: "subjectId", type: "number", min: 1, required: true })) + f.input({ label: "Subject name", name: "subjectName", required: true }) + f.input({ label: "Standard inspected", name: "standard", required: true, placeholder: "e.g. Pesticide handling" }) : "") +
    f.select({ label: "Status", name: "status", options: CSTATUS, value: v.status || "Compliant", blank: false }) + f.textarea({ label: "Findings", name: "findings", required: true, value: v.findings, maxlength: 2000 }) + f.textarea({ label: "Corrective action", name: "correctiveAction", value: v.correctiveAction, maxlength: 1000 }) + f.input({ label: "Next review date", name: "nextReviewDate", type: "date", value: dateValue(v.nextReviewDate) });
}
function compliance(view) {
  let cache = [];
  listPage(view, {
    title: "Compliance monitoring", actions: btn("new", "New record", {}, "btn-primary"),
    filters: f.filter(f.row(f.select({ label: "Subject", name: "subjectType", options: ["Farmer", "Supplier"], blank: "Any" }), f.select({ label: "Status", name: "status", options: CSTATUS, blank: "Any" }), `<div class="field"><label>&nbsp;</label><label style="font-weight:400"><input type="checkbox" name="reviewDue" style="width:auto"> Review due</label></div>`)),
    load: async (q) => (cache = await O("/api/ComplianceRecords", { query: { mine: "true", subjectType: q.subjectType, status: q.status, reviewDue: q.reviewDue } })),
    render: (rows) => rows.length ? dataTable(["Subject", "Standard", "Status", "Findings", "Inspected", "Next review", ""], rows.map((r) => [esc(`${r.subjectType}: ${r.subjectName}`), esc(r.standard), badge(r.status), esc(r.findings) + (r.correctiveAction ? `<br><small class="muted">Action: ${esc(r.correctiveAction)}</small>` : ""), fmt.date(r.inspectedAt), fmt.date(r.nextReviewDate) + (r.isReviewDue ? " " + badge("Due", "warn") : ""), btn("edit", "Update", { id: r.id })])) : empty("No records yet."),
    handlers: {
      new: (d, el, reload) => modal({ title: "New compliance record", wide: true, body: compForm(), onSubmit: async (v) => { await O("/api/ComplianceRecords", { method: "POST", body: { subjectType: v.subjectType, subjectId: Number(v.subjectId), subjectName: v.subjectName, standard: v.standard, status: v.status, findings: v.findings, correctiveAction: v.correctiveAction || null, nextReviewDate: isoDate(v.nextReviewDate) } }); toast("Record saved."); reload(); } }),
      edit: (d, el, reload) => modal({ title: "Update record", body: compForm(cache.find((x) => x.id == d.id), false), onSubmit: async (v) => { await O(`/api/ComplianceRecords/${d.id}`, { method: "PUT", body: { status: v.status, findings: v.findings, correctiveAction: v.correctiveAction || null, nextReviewDate: isoDate(v.nextReviewDate) } }); toast("Updated."); reload(); } })
    }
  });
}

async function profile(view) {
  const me = await O("/api/Auth/me");
  view.innerHTML = pageHeader("My profile") + `<section class="card"><h2>Details</h2><form id="profileForm" style="max-width:520px"><p class="muted">${esc(me.email)} · Employee ${esc(me.employeeNumber)}</p>
    ${f.input({ label: "Full name", name: "fullName", required: true, value: me.fullName })}${f.input({ label: "Phone", name: "phone", type: "tel", required: true, value: me.phone })}${f.select({ label: "District covered", name: "region", options: DISTRICTS, value: me.region, required: true })}
    <div class="form-error" hidden></div><button class="btn btn-primary" type="submit">Save changes</button></form></section>` + passwordForm();
  const form = view.querySelector("#profileForm");
  form.addEventListener("submit", async (e) => {
    e.preventDefault(); const err = form.querySelector(".form-error"); err.hidden = true;
    try { const u = await O(`/api/Officers/${me.id}`, { method: "PUT", body: formValues(form) }); Session.set({ ...S, user: u }); toast("Profile saved."); }
    catch (ex) { err.textContent = ex.message; err.hidden = false; }
  });
  bindPasswordForm(view, "officer", "/api/Auth/change-password");
}

startRouter({ "/dashboard": dashboard, "/verifications": verifications, "/verifications/:id": verification, "/recommendations": recommendations, "/compliance": compliance, "/profile": profile }, "/dashboard");
