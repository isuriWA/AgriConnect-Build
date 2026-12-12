"use strict";
const DISTRICTS = ["Ampara","Anuradhapura","Badulla","Batticaloa","Colombo","Galle","Gampaha","Hambantota","Jaffna","Kalutara","Kandy","Kegalle","Kilinochchi","Kurunegala","Mannar","Matale","Matara","Monaragala","Mullaitivu","Nuwara Eliya","Polonnaruwa","Puttalam","Ratnapura","Trincomalee","Vavuniya"];

const esc = (v) => String(v ?? "").replace(/[&<>"']/g, (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));
const utc = (d) => (typeof d === "string" && !/(Z|[+-]\d\d:?\d\d)$/.test(d) ? d + "Z" : d);
const fmt = {
  date: (d) => (d ? new Date(utc(d)).toLocaleDateString("en-GB", { day: "2-digit", month: "short", year: "numeric" }) : "—"),
  dt: (d) => (d ? new Date(utc(d)).toLocaleString("en-GB", { day: "2-digit", month: "short", year: "numeric", hour: "2-digit", minute: "2-digit" }) : "—"),
  money: (n) => (n === null || n === undefined ? "—" : `${CONFIG.currency} ${Number(n).toLocaleString("en-US", { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`),
  num: (n) => (n === null || n === undefined ? "—" : Number(n).toLocaleString("en-US", { maximumFractionDigits: 2 })),
  words: (s) => String(s ?? "").replace(/([a-z])([A-Z])/g, "$1 $2").replace(/^./, (c) => c.toUpperCase())
};
const isoDate = (v) => (v ? new Date(v + "T00:00:00").toISOString() : null);
const dateValue = (d) => (d ? new Date(utc(d)).toISOString().slice(0, 10) : "");
const en = (list, v) => (typeof v === "number" ? list[v] : v);
const numOrNull = (v) => (v === "" || v === undefined || v === null ? null : Number(v));

const GOOD = ["approved", "delivered", "compliant", "sent", "active", "suitable", "replied", "true", "low", "ordered"];
const WARN = ["pending", "underreview", "submitted", "underverification", "processing", "intransit", "dispatched", "medium", "underwatch", "conditionallysuitable", "confirmed", "open", "new", "notsent", "read", "notassessed"];
const BAD = ["rejected", "failed", "cancelled", "noncompliant", "high", "notsuitable", "withdrawn", "false", "closed"];
function badge(text, tone) {
  const key = String(text).toLowerCase().replace(/\s/g, "");
  const t = tone || (GOOD.includes(key) ? "good" : WARN.includes(key) ? "warn" : BAD.includes(key) ? "bad" : "");
  return `<span class="badge ${t}">${esc(fmt.words(text))}</span>`;
}

function toast(msg, type = "ok") {
  const box = document.getElementById("toasts");
  if (!box) return;
  const t = document.createElement("div");
  t.className = "toast " + (type === "error" ? "error" : "");
  t.textContent = msg;
  box.appendChild(t);
  setTimeout(() => t.remove(), 3500);
}

const formValues = (form) => {
  const o = {};
  new FormData(form).forEach((v, k) => { o[k] = k in o ? [].concat(o[k], v) : v; });
  return o;
};

function modal({ title, body, submitText = "Save", wide = false, onSubmit, hideFooter = false }) {
  const overlay = document.createElement("div");
  overlay.className = "overlay";
  overlay.innerHTML = `<div class="modal ${wide ? "wide" : ""}" role="dialog" aria-modal="true">
    <div class="modal-head"><h3>${esc(title)}</h3><button type="button" class="icon-btn" data-close aria-label="Close">✕</button></div>
    <form class="modal-body">${body}<div class="form-error" hidden></div>
    ${hideFooter ? "" : `<div class="modal-foot"><button type="button" class="btn btn-ghost" data-close>Cancel</button><button type="submit" class="btn btn-primary">${esc(submitText)}</button></div>`}
    </form></div>`;
  document.body.appendChild(overlay);
  const form = overlay.querySelector("form");
  const errBox = overlay.querySelector(".form-error");
  const close = () => overlay.remove();
  overlay.addEventListener("click", (e) => { if (e.target === overlay || e.target.closest("[data-close]")) close(); });
  form.addEventListener("submit", async (e) => {
    e.preventDefault();
    if (!form.checkValidity()) { form.reportValidity(); return; }
    const btn = form.querySelector("[type=submit]");
    if (btn) btn.disabled = true;
    errBox.hidden = true;
    try {
      if (onSubmit) await onSubmit(formValues(form), form);
      close();
    } catch (err) {
      errBox.textContent = err.message || String(err);
      errBox.hidden = false;
      if (btn) btn.disabled = false;
    }
  });
  const first = form.querySelector("input:not([type=hidden]),select,textarea");
  if (first) first.focus();
  return { close, form };
}

function ask(title, message, { danger = false, confirmText = "Confirm", reason = false, reasonLabel = "Reason" } = {}) {
  return new Promise((resolve) => {
    let done = false;
    const m = modal({
      title,
      submitText: confirmText,
      body: `<p>${esc(message)}</p>${reason ? f.textarea({ label: reasonLabel, name: "reason" }) : ""}`,
      onSubmit: async (v) => { done = true; resolve(reason ? (v.reason || "").trim() || "—" : true); }
    });
    if (danger) m.form.querySelector("[type=submit]").className = "btn btn-primary btn-danger";
    const watcher = setInterval(() => { if (!document.body.contains(m.form)) { clearInterval(watcher); if (!done) resolve(null); } }, 200);
  });
}

const optHtml = (o, sel) => {
  const [v, l] = Array.isArray(o) ? o : typeof o === "object" ? [o.value, o.label] : [o, fmt.words(o)];
  return `<option value="${esc(v)}" ${String(v) === String(sel ?? "") ? "selected" : ""}>${esc(l)}</option>`;
};
const f = {
  input: ({ label, name, type = "text", value = "", required = false, placeholder = "", min, max, step, maxlength, hint = "" }) =>
    `<div class="field"><label>${esc(label)}${required ? ' <span class="req">*</span>' : ""}</label><input type="${type}" name="${name}" value="${esc(value)}" ${required ? "required" : ""} ${placeholder ? `placeholder="${esc(placeholder)}"` : ""} ${min !== undefined ? `min="${min}"` : ""} ${max !== undefined ? `max="${max}"` : ""} ${step ? `step="${step}"` : ""} ${maxlength ? `maxlength="${maxlength}"` : ""}>${hint ? `<small>${esc(hint)}</small>` : ""}</div>`,
  select: ({ label, name, options, value = "", required = false, blank = "" }) =>
    `<div class="field"><label>${esc(label)}${required ? ' <span class="req">*</span>' : ""}</label><select name="${name}" ${required ? "required" : ""}>${blank !== false && (blank || !required) ? `<option value="">${esc(blank || "—")}</option>` : ""}${options.map((o) => optHtml(o, value)).join("")}</select></div>`,
  textarea: ({ label, name, value = "", required = false, maxlength }) =>
    `<div class="field"><label>${esc(label)}${required ? ' <span class="req">*</span>' : ""}</label><textarea name="${name}" ${required ? "required" : ""} ${maxlength ? `maxlength="${maxlength}"` : ""}>${esc(value)}</textarea></div>`,
  row: (...cells) => `<div class="field-row">${cells.join("")}</div>`,
  filter: (inner) => `<form class="filters" id="filters" onsubmit="return false">${inner}</form>`
};

const stat = (label, value, sub = "") => `<div class="stat"><div class="label">${esc(label)}</div><div class="value">${esc(value)}</div>${sub ? `<div class="sub">${esc(sub)}</div>` : ""}</div>`;
const pageHeader = (title, sub = "", actions = "") => `<div class="page-head"><div><h1>${esc(title)}</h1>${sub ? `<p>${esc(sub)}</p>` : ""}</div><div class="actions">${actions}</div></div>`;
const dataTable = (headers, rows) => `<div class="table-wrap"><table><thead><tr>${headers.map((h) => `<th>${esc(h)}</th>`).join("")}</tr></thead><tbody>${rows.map((r) => `<tr>${r.map((c) => `<td>${c}</td>`).join("")}</tr>`).join("")}</tbody></table></div>`;
const empty = (msg = "Nothing to show yet.") => `<div class="empty">${esc(msg)}</div>`;
const loadingHtml = () => `<div class="loading">Loading…</div>`;
const errorHtml = (e) => `<div class="alert bad">${esc(e.message || e)}</div>`;
const btn = (action, label, data = {}, cls = "") => `<button class="btn btn-sm ${cls}" data-action="${action}" ${Object.entries(data).map(([k, v]) => `data-${k}="${esc(v)}"`).join(" ")}>${esc(label)}</button>`;
const kv = (pairs) => `<dl class="kv">${pairs.map(([k, v]) => `<dt>${esc(k)}</dt><dd>${v}</dd>`).join("")}</dl>`;

function bars(items, { money = false } = {}) {
  if (!items.length) return empty("No data in this period.");
  const max = Math.max(1, ...items.map((i) => i.value));
  return `<div class="bars">${items.map((i) => `<div class="bar-row"><span class="bar-label" title="${esc(i.label)}">${esc(i.label)}</span><div class="bar-track"><div class="bar-fill" style="width:${((i.value / max) * 100).toFixed(1)}%"></div></div><span class="bar-value">${money ? fmt.money(i.value) : fmt.num(i.value)}</span></div>`).join("")}</div>`;
}
function columns(items) {
  const max = Math.max(1, ...items.map((i) => i.value));
  return `<div class="cols">${items.map((i) => `<div class="col" style="height:${((i.value / max) * 100).toFixed(1)}%" title="${esc(i.label)}: ${i.value}"></div>`).join("")}</div>`;
}

function bindActions(view, actions) {
  view.onclick = (e) => {
    const el = e.target.closest("[data-action]");
    if (!el || !view.contains(el)) return;
    const fn = actions[el.dataset.action];
    if (fn) Promise.resolve(fn(el.dataset, el)).catch((err) => toast(err.message || String(err), "error"));
  };
}

const LEAF = `<svg viewBox="0 0 24 24" fill="none" stroke="#16a34a" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M11 20A7 7 0 0 1 9.8 6.1C15.5 5 17 4.5 19 2c1 2 2 4.2 2 8 0 5.5-4.8 10-10 10Z"/><path d="M2 21c0-3 1.9-5.3 5.5-7.5"/></svg>`;

function requireSession(role) {
  const s = Session.get();
  if (!s || s.role !== role || (s.expiresAt && new Date(utc(s.expiresAt)) < new Date())) {
    Session.clear();
    location.replace("index.html");
    throw new Error("Redirecting to login");
  }
  return s;
}

function layout({ title, nav, user }) {
  document.getElementById("app").innerHTML = `
  <aside class="sidebar" id="sidebar">
    <div class="brand">${LEAF}<span>AgriConnect</span></div>
    <div class="role-tag">${esc(title)}</div>
    <nav>${nav.map((n) => `<a href="#${n.path}" data-path="${n.path}">${esc(n.label)}</a>`).join("")}</nav>
  </aside>
  <div class="main">
    <header class="topbar">
      <button class="icon-btn menu-btn" id="menuBtn" aria-label="Menu">☰</button>
      <div class="spacer"></div>
      <div class="user"><div class="avatar">${esc((user.name || "?").trim().charAt(0).toUpperCase())}</div>
        <div class="user-info"><strong>${esc(user.name)}</strong><small>${esc(user.sub || "")}</small></div></div>
      <button class="btn btn-ghost btn-sm" id="logoutBtn">Log out</button>
    </header>
    <main class="view" id="view"></main>
  </div>`;
  document.getElementById("menuBtn").onclick = () => document.getElementById("sidebar").classList.toggle("open");
  document.getElementById("logoutBtn").onclick = () => { Session.clear(); location.href = "index.html"; };
}

function startRouter(routes, fallback) {
  const view = document.getElementById("view");
  const compiled = Object.entries(routes).map(([pattern, handler]) => {
    const keys = [];
    const re = new RegExp("^" + pattern.replace(/:([a-z]+)/gi, (_, k) => { keys.push(k); return "([^/]+)"; }) + "$");
    return { re, keys, handler };
  });
  async function run() {
    const path = location.hash.slice(1) || fallback;
    let hit = null; const params = {};
    for (const r of compiled) {
      const m = path.match(r.re);
      if (m) { hit = r; r.keys.forEach((k, i) => (params[k] = decodeURIComponent(m[i + 1]))); break; }
    }
    document.querySelectorAll(".sidebar nav a").forEach((a) => a.classList.toggle("active", path === a.dataset.path || path.startsWith(a.dataset.path + "/")));
    document.getElementById("sidebar").classList.remove("open");
    if (!hit) { location.hash = "#" + fallback; return; }
    view.onclick = null;
    view.innerHTML = loadingHtml();
    try { await hit.handler(view, params); } catch (e) { view.innerHTML = errorHtml(e); }
  }
  window.addEventListener("hashchange", run);
  run();
}

/** Standard list page: header + filters + table that reloads when a filter changes. */
function listPage(view, { title, sub, actions = "", filters = "", load, render, handlers = {} }) {
  view.innerHTML = pageHeader(title, sub, actions) + (filters ? `<div class="card">${filters}</div>` : "") + `<div class="card" id="list"></div>`;
  const list = view.querySelector("#list");
  const reload = async () => {
    list.innerHTML = loadingHtml();
    try {
      const form = view.querySelector("#filters");
      const q = form ? formValues(form) : {};
      if (form) form.querySelectorAll("input[type=checkbox]").forEach((c) => { q[c.name] = c.checked ? "true" : ""; });
      const rows = await load(q);
      list.innerHTML = render(rows, q);
    } catch (e) { list.innerHTML = errorHtml(e); }
  };
  const form = view.querySelector("#filters");
  if (form) { form.addEventListener("change", reload); form.addEventListener("input", debounce(reload, 400)); }
  bindActions(view, handlers.call ? handlers(reload) : Object.fromEntries(Object.entries(handlers).map(([k, fn]) => [k, (d, el) => fn(d, el, reload)])));
  reload();
  return reload;
}
function debounce(fn, ms) { let t; return (...a) => { clearTimeout(t); t = setTimeout(() => fn(...a), ms); }; }

function passwordForm() {
  return `<section class="card"><h2>Change password</h2><form id="pwForm" style="max-width:420px">
    ${f.input({ label: "Current password", name: "currentPassword", type: "password", required: true })}
    ${f.input({ label: "New password", name: "newPassword", type: "password", required: true, hint: "8+ characters with a letter and a number" })}
    ${f.input({ label: "Confirm new password", name: "confirmNewPassword", type: "password", required: true })}
    <div class="form-error" hidden></div><button class="btn btn-primary" type="submit">Update password</button></form></section>`;
}
function bindPasswordForm(view, service, path) {
  const form = view.querySelector("#pwForm");
  form.addEventListener("submit", async (e) => {
    e.preventDefault();
    const err = form.querySelector(".form-error");
    err.hidden = true;
    try { await api(service, path, { method: "POST", body: formValues(form) }); form.reset(); toast("Password updated."); }
    catch (ex) { err.textContent = ex.message; err.hidden = false; }
  });
}
