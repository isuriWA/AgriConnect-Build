"use strict";
const S = requireSession("admin");
const U = S.user || {};
const A = (path, opts) => api("admin", path, opts);
const SERVICES = ["Farmer", "Officer", "Supplier"];

layout({
  title: "Administrator", user: { name: U.fullName || "Admin", sub: U.email },
  nav: [{ path: "/dashboard", label: "Dashboard" }, { path: "/users", label: "User accounts" }, { path: "/transactions", label: "Transactions" }, { path: "/analytics", label: "Analytics" }, { path: "/admins", label: "Administrators" }, { path: "/audit", label: "Audit log" }, { path: "/account", label: "My account" }]
});

const warnings = (services) => (services || []).filter((s) => !s.reachable).map((s) => `<div class="alert warn"><strong>${esc(s.service)}</strong> service could not be reached: ${esc(s.error || "no response")}</div>`).join("");

async function dashboard(view) {
  const d = await A("/api/dashboard");
  view.innerHTML = pageHeader("Platform overview", "Live status of every service") +
    `<div class="stats">${stat("Transactions (7 days)", d.transactionsLast7Days, `${d.totalTransactions} in total`)}${d.users.map((u) => stat(`${u.service} accounts`, u.reachable ? u.total : "n/a", u.reachable ? `${u.active} active · ${u.inactive} inactive` : "service unreachable")).join("")}${stat("Active admins", d.activeAdmins)}</div>
    <section class="card"><h2>Service health</h2><div class="grid-2">${d.services.map((s) => `<div><p><span class="dot ${s.reachable ? "up" : "down"}"></span><strong>${esc(s.service)}</strong> <span class="muted">${s.reachable ? `${s.responseMs} ms` : "unreachable"}</span></p>${s.error ? `<p class="muted">${esc(s.error)}</p>` : ""}<div class="mini">${Object.entries(s.metrics).map(([k, v]) => `<span>${esc(fmt.words(k))}: <b>${fmt.num(v)}</b></span>`).join("")}</div></div>`).join("")}</div></section>
    <section class="card"><h2>Recent farmer activity</h2>${d.recentFarmerActivity.length ? dataTable(["When", "Farmer", "Activity", "Reference", "Status"], d.recentFarmerActivity.map((a) => [fmt.dt(a.createdAt), esc(a.farmerName), badge(fmt.words(a.type)), esc(a.reference), badge(a.status)])) : empty("No farmer activity yet.")}</section>
    <section class="card"><h2>Recent admin activity</h2>${d.recentActivity.length ? dataTable(["When", "Admin", "Action", "Target"], d.recentActivity.map((a) => [fmt.dt(a.createdAt), esc(a.adminName), badge(a.action, ""), esc(`${a.targetService} ${a.targetType} ${a.targetId || ""}`)])) : empty("No activity yet.")}</section>`;
}

function users(view) {
  let warn = "";
  listPage(view, {
    title: "User accounts", sub: "Farmers, officers and suppliers across the platform.",
    filters: f.filter(f.row(f.select({ label: "Service", name: "service", options: SERVICES, blank: "All" }), f.select({ label: "Status", name: "isActive", options: [["true", "Active"], ["false", "Deactivated"]], blank: "Any" }), f.input({ label: "Search", name: "search", placeholder: "Name, email or district" }))),
    load: async (q) => { const r = await A("/api/users", { query: q }); warn = warnings(r.services); return r.users; },
    render: (rows) => warn + (rows.length ? dataTable(["Name", "Service", "Email", "District", "Last login", "Status", ""], rows.map((u) => [`<strong>${esc(u.name)}</strong>`, esc(u.service), esc(u.email), esc(u.region || "—"), fmt.dt(u.lastLoginAt), badge(u.isActive ? "Active" : "Deactivated", u.isActive ? "good" : "bad"), btn("toggle", u.isActive ? "Deactivate" : "Activate", { service: u.service, id: u.id, to: u.isActive ? "false" : "true", name: u.name }, u.isActive ? "btn-danger" : "")])) : empty("No users found.")),
    handlers: {
      toggle: async (d, el, reload) => {
        const on = d.to === "true";
        const reason = await ask(on ? "Activate account" : "Deactivate account", `${on ? "Activate" : "Deactivate"} ${d.name}?`, { danger: !on, reason: true, confirmText: on ? "Activate" : "Deactivate" });
        if (!reason) return;
        await A(`/api/users/${d.service}/${d.id}/status`, { method: "PUT", body: { isActive: on, reason } });
        toast(on ? "Account activated." : "Account deactivated."); reload();
      }
    }
  });
}

function transactions(view) {
  let warn = "";
  listPage(view, {
    title: "Transactions", sub: "Requests, verifications, quotations and orders across services.",
    filters: f.filter(f.row(f.select({ label: "Service", name: "service", options: SERVICES, blank: "All" }), f.select({ label: "Type", name: "type", options: ["SupplyRequest", "Verification", "Quotation", "Order"], blank: "All" }), f.input({ label: "Status", name: "status", placeholder: "e.g. Delivered" }), f.select({ label: "District", name: "region", options: DISTRICTS, blank: "All" })) +
      f.row(f.input({ label: "From", name: "from", type: "date" }), f.input({ label: "To", name: "to", type: "date" }), f.input({ label: "Search", name: "search", placeholder: "Reference or party" }))),
    load: async (q) => { const r = await A("/api/monitoring/transactions", { query: { ...q, from: q.from ? isoDate(q.from) : "", to: q.to ? isoDate(q.to) : "", limit: 200 } }); warn = warnings(r.services); return r; },
    render: (r) => warn + (r.transactions.length ? `<p class="muted">Showing ${r.transactions.length} of ${r.total}</p>` + dataTable(["Date", "Service", "Type", "Reference", "Party", "District", "Amount", "Status"], r.transactions.map((t) => [fmt.dt(t.createdAt), esc(t.service), esc(fmt.words(t.type)), esc(t.reference), esc(t.party || "—"), esc(t.region || "—"), t.amount != null ? fmt.money(t.amount) : "—", badge(t.status)])) : empty("No transactions found."))
  });
}

async function analytics(view) {
  const today = new Date(), start = new Date(Date.now() - 29 * 864e5);
  view.innerHTML = pageHeader("Analytics") + `<div class="card">${f.filter(f.row(f.input({ label: "From", name: "from", type: "date", value: start.toISOString().slice(0, 10) }), f.input({ label: "To", name: "to", type: "date", value: today.toISOString().slice(0, 10) })))}</div><div id="out"></div>`;
  const out = view.querySelector("#out");
  const load = async () => {
    out.innerHTML = loadingHtml();
    try {
      const q = formValues(view.querySelector("#filters"));
      const d = await A("/api/analytics/overview", { query: { from: isoDate(q.from), to: new Date(q.to + "T23:59:59").toISOString() } });
      const toItems = (o) => Object.entries(o).map(([label, value]) => ({ label, value }));
      out.innerHTML = warnings(d.services) + `<div class="stats">${stat("Transactions", d.totalTransactions)}${stat("Order value", fmt.money(d.totalOrderValue))}${stat("Delivered value", fmt.money(d.deliveredOrderValue))}</div>
      <div class="grid-2"><section class="card"><h2>By service</h2>${bars(toItems(d.byService))}</section><section class="card"><h2>By type</h2>${bars(toItems(d.byType))}</section></div>
      <section class="card"><h2>Daily transactions</h2>${columns(d.daily.map((x) => ({ label: x.date, value: x.count })))}<div class="mini"><span>${esc(d.daily[0]?.date || "")}</span><span style="margin-left:auto">${esc(d.daily.at(-1)?.date || "")}</span></div></section>
      <div class="grid-2"><section class="card"><h2>By status</h2>${bars(d.byStatus.map((s) => ({ label: `${fmt.words(s.type)}: ${s.status}`, value: s.count })))}</section>
      <section class="card"><h2>Busiest districts</h2>${bars(d.byRegion.slice(0, 10).map((r) => ({ label: r.region, value: r.transactions })))}</section></div>
      <section class="card"><h2>Order value by district</h2>${bars(d.byRegion.filter((r) => r.orderValue > 0).sort((a, b) => b.orderValue - a.orderValue).slice(0, 10).map((r) => ({ label: r.region, value: r.orderValue })), { money: true })}</section>
      <section class="card"><h2>Accounts</h2>${dataTable(["Service", "Total", "Active", "Inactive"], d.users.map((u) => [esc(u.service), u.reachable ? u.total : "n/a", u.active, u.inactive]))}</section>`;
    } catch (e) { out.innerHTML = errorHtml(e); }
  };
  view.querySelector("#filters").addEventListener("change", load);
  load();
}

function admins(view) {
  listPage(view, {
    title: "Administrators", actions: btn("new", "Add administrator", {}, "btn-primary"), load: () => A("/api/admins"),
    render: (rows) => dataTable(["Name", "Email", "Last login", "Status", ""], rows.map((a) => [`<strong>${esc(a.fullName)}</strong>${a.id === U.id ? " (you)" : ""}`, esc(a.email), fmt.dt(a.lastLoginAt), badge(a.isActive ? "Active" : "Deactivated", a.isActive ? "good" : "bad"), a.id === U.id ? "" : btn("toggle", a.isActive ? "Deactivate" : "Activate", { id: a.id, to: a.isActive }, a.isActive ? "btn-danger" : "")])),
    handlers: {
      new: (d, el, reload) => modal({ title: "Add administrator", body: f.input({ label: "Full name", name: "fullName", required: true }) + f.input({ label: "Email", name: "email", type: "email", required: true }) + f.input({ label: "Temporary password", name: "password", type: "password", required: true, hint: "8+ characters with a letter and a number" }), onSubmit: async (v) => { await A("/api/admins", { method: "POST", body: v }); toast("Administrator added."); reload(); } }),
      toggle: async (d, el, reload) => { await A(`/api/admins/${d.id}/status`, { method: "PUT", body: { isActive: d.to !== "true" } }); toast("Updated."); reload(); }
    }
  });
}

function audit(view) {
  listPage(view, {
    title: "Audit log", sub: "Every administrative action, newest first.",
    filters: f.filter(f.row(f.select({ label: "Service", name: "targetService", options: [...SERVICES, "Admin"], blank: "All" }), f.input({ label: "Action", name: "action", placeholder: "e.g. DeactivateUser" }), f.input({ label: "From", name: "from", type: "date" }), f.input({ label: "To", name: "to", type: "date" }))),
    load: (q) => A("/api/audit-logs", { query: { targetService: q.targetService, action: q.action, from: q.from ? isoDate(q.from) : "", to: q.to ? new Date(q.to + "T23:59:59").toISOString() : "", limit: 200 } }),
    render: (rows) => rows.length ? dataTable(["When", "Admin", "Action", "Service", "Target", "Details"], rows.map((a) => [fmt.dt(a.createdAt), esc(a.adminName), badge(a.action, ""), esc(a.targetService), esc(`${a.targetType} ${a.targetId || ""}`), esc(a.details || "—")])) : empty("No entries.")
  });
}

async function account(view) {
  const me = await A("/api/auth/me");
  view.innerHTML = pageHeader("My account") + `<section class="card"><h2>Details</h2>${kv([["Name", esc(me.fullName)], ["Email", esc(me.email)], ["Member since", fmt.date(me.createdAt)], ["Last login", fmt.dt(me.lastLoginAt)]])}</section>` + passwordForm();
  bindPasswordForm(view, "admin", "/api/auth/change-password");
}

startRouter({ "/dashboard": dashboard, "/users": users, "/transactions": transactions, "/analytics": analytics, "/admins": admins, "/audit": audit, "/account": account }, "/dashboard");
