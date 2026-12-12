"use strict";
const ROLES = {
  farmer: { label: "Farmer", user: "farmer", login: "/api/Auth/login", register: "/api/Auth/register", canRegister: true },
  officer: { label: "Officer", user: "officer", login: "/api/Auth/login", register: "/api/Auth/register", canRegister: true },
  supplier: { label: "Supplier", user: "supplier", login: "/api/auth/login", register: "/api/auth/register", canRegister: true },
  admin: { label: "Admin", user: "admin", login: "/api/auth/login", register: null, canRegister: false }
};
const PW_HINT = "8+ characters with a letter and a number";
let role = "farmer", mode = "login";

const existing = Session.get();
const params = new URLSearchParams(location.search);
if (existing && existing.role && (!existing.expiresAt || new Date(utc(existing.expiresAt)) > new Date()) && !params.has("expired")) {
  location.replace(existing.role + ".html");
}
if (params.has("expired")) document.getElementById("notice").innerHTML = `<div class="alert warn">Your session has expired. Please sign in again.</div>`;

function registerFields() {
  const pw = f.row(f.input({ label: "Password", name: "password", type: "password", required: true, hint: PW_HINT }), f.input({ label: "Confirm password", name: "confirmPassword", type: "password", required: true }));
  if (role === "farmer") return f.input({ label: "Full name", name: "fullName", required: true }) +
    f.row(f.input({ label: "NIC", name: "nic", required: true, hint: "9 digits + V/X, or 12 digits" }), f.input({ label: "Phone", name: "phone", type: "tel", required: true })) +
    f.input({ label: "Email", name: "email", type: "email", required: true }) +
    f.row(f.select({ label: "District", name: "region", options: DISTRICTS, required: true, blank: "Select…" }), f.input({ label: "Farm size (acres)", name: "farmSizeAcres", type: "number", step: "0.01", min: "0.01", required: true })) +
    f.input({ label: "Address", name: "address", required: true }) + f.input({ label: "Main crops", name: "mainCrops", placeholder: "e.g. Paddy, Tea" }) + pw;
  if (role === "officer") return f.row(f.input({ label: "Employee number", name: "employeeNumber", required: true }), f.input({ label: "Full name", name: "fullName", required: true })) +
    f.input({ label: "Email", name: "email", type: "email", required: true }) +
    f.row(f.input({ label: "Phone", name: "phone", type: "tel", required: true }), f.select({ label: "District covered", name: "region", options: DISTRICTS, required: true, blank: "Select…" })) + pw;
  return f.row(f.input({ label: "Company name", name: "companyName", required: true }), f.input({ label: "Contact person", name: "contactName", required: true })) +
    f.input({ label: "Email", name: "email", type: "email", required: true }) +
    f.row(f.input({ label: "Phone", name: "phone", type: "tel", required: true }), f.input({ label: "Address", name: "address", required: true })) +
    `<div class="field"><label>Districts you deliver to <span class="req">*</span></label><div class="checks">${DISTRICTS.map((d) => `<label><input type="checkbox" name="districts" value="${d}"> ${d}</label>`).join("")}</div></div>` + pw;
}

function render() {
  document.getElementById("roles").innerHTML = Object.entries(ROLES).map(([k, r]) => `<button type="button" data-role="${k}" class="${k === role ? "on" : ""}">${r.label}</button>`).join("");
  const reg = mode === "register" && ROLES[role].canRegister;
  if (!ROLES[role].canRegister) mode = "login";
  document.getElementById("heading").textContent = reg ? "Create your account" : "Welcome back";
  document.getElementById("subheading").textContent = reg ? `Register as a ${ROLES[role].label.toLowerCase()}.` : "Choose your role and sign in.";
  document.getElementById("authForm").innerHTML = (reg
    ? registerFields()
    : f.input({ label: "Email", name: "email", type: "email", required: true }) + f.input({ label: "Password", name: "password", type: "password", required: true })) +
    `<div class="form-error" hidden></div><button class="btn btn-primary" style="width:100%;padding:10px" type="submit">${reg ? "Create account" : "Sign in"}</button>`;
  document.getElementById("switch").innerHTML = !ROLES[role].canRegister
    ? "Admin accounts are created by an existing administrator."
    : reg ? `Already registered? <a href="#" id="toggle">Sign in</a>` : `New here? <a href="#" id="toggle">Create an account</a>`;
  const t = document.getElementById("toggle");
  if (t) t.onclick = (e) => { e.preventDefault(); mode = mode === "login" ? "register" : "login"; render(); };
}

document.getElementById("roles").onclick = (e) => {
  const b = e.target.closest("[data-role]");
  if (b) { role = b.dataset.role; render(); }
};

document.getElementById("authForm").addEventListener("submit", async (e) => {
  e.preventDefault();
  const form = e.target, err = form.querySelector(".form-error"), submit = form.querySelector("[type=submit]");
  err.hidden = true;
  const cfg = ROLES[role];
  let body = formValues(form);
  const registering = mode === "register" && cfg.canRegister;
  if (registering) {
    if (body.password !== body.confirmPassword) { err.textContent = "Passwords do not match."; err.hidden = false; return; }
    if (role === "farmer") body.farmSizeAcres = Number(body.farmSizeAcres);
    if (role === "supplier") {
      body.districts = [...form.querySelectorAll("input[name=districts]:checked")].map((c) => c.value);
      if (!body.districts.length) { err.textContent = "Select at least one district."; err.hidden = false; return; }
    }
  }
  submit.disabled = true;
  try {
    const data = await api(role, registering ? cfg.register : cfg.login, { method: "POST", body, auth: false });
    Session.set({ role, token: data.token, expiresAt: data.expiresAt, user: data[cfg.user] || {} });
    location.href = role + ".html";
  } catch (ex) {
    err.textContent = ex.message; err.hidden = false; submit.disabled = false;
  }
});
render();
