"use strict";
let memorySession = null;
const Session = {
  KEY: "agriconnect.session",
  get() { try { return JSON.parse(localStorage.getItem(this.KEY)) || memorySession; } catch { return memorySession; } },
  set(s) { memorySession = s; try { localStorage.setItem(this.KEY, JSON.stringify(s)); } catch { /* storage blocked */ } },
  clear() { memorySession = null; try { localStorage.removeItem(this.KEY); } catch { /* ignore */ } }
};

class ApiError extends Error {
  constructor(message, status) { super(message); this.status = status; }
}

function extractError(data, res) {
  if (data && typeof data === "object") {
    if (data.error) return data.error;
    if (data.errors && typeof data.errors === "object") {
      const msgs = Object.values(data.errors).flat();
      if (msgs.length) return msgs.join(" ");
    }
    if (data.title) return data.detail ? `${data.title}: ${data.detail}` : data.title;
  }
  if (typeof data === "string" && data.length < 300) return data;
  if (res.status === 401) return "Not authorised. Please log in again.";
  if (res.status === 403) return "You do not have permission to do that.";
  if (res.status === 404) return "Not found.";
  return `Request failed (${res.status}).`;
}

async function api(service, path, { method = "GET", body, query, auth = true } = {}) {
  const base = CONFIG.services[service];
  let url = base + path;
  if (query) {
    const p = new URLSearchParams();
    for (const [k, v] of Object.entries(query)) if (v !== undefined && v !== null && v !== "") p.append(k, v);
    const qs = p.toString();
    if (qs) url += "?" + qs;
  }
  const headers = { Accept: "application/json" };
  if (body !== undefined) headers["Content-Type"] = "application/json";
  const session = Session.get();
  if (auth && session && session.token) headers.Authorization = "Bearer " + session.token;

  let res;
  try {
    res = await fetch(url, { method, headers, body: body !== undefined ? JSON.stringify(body) : undefined });
  } catch {
    throw new ApiError(`Cannot reach the ${service} service at ${base}. Check that it is running and that CORS is enabled.`, 0);
  }
  if (res.status === 401 && auth && session) {
    Session.clear();
    location.href = "index.html?expired=1";
    throw new ApiError("Your session has expired. Please log in again.", 401);
  }
  if (res.status === 204) return null;
  const text = await res.text();
  let data = null;
  if (text) { try { data = JSON.parse(text); } catch { data = text; } }
  if (!res.ok) throw new ApiError(extractError(data, res), res.status);
  return data;
}
