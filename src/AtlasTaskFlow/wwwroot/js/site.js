// Atlas TaskFlow: small page helpers.
// - Keeps the notification bell and the dashboard's "My tasks" panel current by polling every 15 seconds (FR-4.3;
//   polling instead of SignalR, DR-0003).
// - Sprint 7: when the sign-in has expired, polling stops and the page reloads, so the person sees the sign-in page
//   instead of a sign-in form pasted inside the dashboard panel.
// - Sprint 7: a form can only be sent once; its buttons are disabled after the first click, so a double click can't
//   create two tasks or post a comment twice.
(function () {
  "use strict";

  const POLL_MS = 15000;
  const script = document.currentScript;
  const summaryUrl = script && script.dataset.summaryUrl;
  const bell = document.getElementById("bell-count");
  const myTasks = document.getElementById("my-tasks");
  let timer = null;

  // Show server UTC timestamps in the viewer's local time zone.
  document.querySelectorAll("time[datetime]").forEach(function (el) {
    const d = new Date(el.getAttribute("datetime"));
    if (!isNaN(d)) {
      el.textContent = d.toLocaleString(undefined, { month: "short", day: "numeric", hour: "numeric", minute: "2-digit" });
    }
  });

  // A poll that was redirected to the sign-in page means the sign-in expired (or the person signed out in another
  // tab). Reloading shows the sign-in page, which brings them back here afterwards.
  function signedOut(res) {
    return res.redirected && /\/Account\/SignIn/i.test(res.url);
  }

  function stopAndReload() {
    if (timer) clearInterval(timer);
    timer = null;
    window.location.reload();
  }

  async function refreshBell() {
    if (!summaryUrl || !bell) return;
    const res = await fetch(summaryUrl, { headers: { Accept: "application/json" }, cache: "no-store" });
    if (signedOut(res)) return stopAndReload();
    if (!res.ok) return;
    const data = await res.json();
    bell.textContent = data.unread;
    bell.classList.toggle("d-none", data.unread === 0);
  }

  async function refreshMyTasks() {
    if (!myTasks) return;
    const res = await fetch(myTasks.dataset.refreshUrl, { cache: "no-store" });
    if (signedOut(res)) return stopAndReload();
    if (!res.ok) return;
    const html = await res.text();
    if (html !== myTasks.innerHTML) myTasks.innerHTML = html;
  }

  function tick() {
    if (document.hidden || !timer) return; // don't poll from background tabs, or after signing out
    refreshBell().catch(function () { /* offline: try again next tick */ });
    refreshMyTasks().catch(function () { });
  }

  if (summaryUrl || myTasks) {
    timer = setInterval(tick, POLL_MS);
    document.addEventListener("visibilitychange", function () { if (!document.hidden) tick(); });
  }

  // One submission per form. Runs after other submit handlers (such as client-side validation) have had their say:
  // a form that validation stopped keeps its buttons enabled.
  document.addEventListener("submit", function (e) {
    const form = e.target;
    setTimeout(function () {
      if (e.defaultPrevented) return;
      form.querySelectorAll("button[type=submit], button:not([type]), input[type=submit]").forEach(function (b) {
        b.disabled = true;
        b.setAttribute("aria-disabled", "true");
      });
    }, 0);
  });

  // Coming back with the browser's Back button can show a cached page with its buttons still disabled.
  window.addEventListener("pageshow", function (e) {
    if (e.persisted) {
      document.querySelectorAll("button[aria-disabled=true], input[aria-disabled=true]").forEach(function (b) {
        b.disabled = false;
        b.removeAttribute("aria-disabled");
      });
    }
  });
})();
