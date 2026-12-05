// Times the pages Atlas users open most, for the Sprint 7 performance check.
// Usage: node measure.mjs <baseUrl> <email> <password> [samples]
// Signs in once, then requests each page <samples> times (after 3 warm-up requests) and prints the median and
// 95th-percentile server response time and the response size. Uses the Playwright that is installed globally.
import { createRequire } from "module";
const require = createRequire(import.meta.url);
const { chromium } = require("playwright");

const [baseUrl, email, password, samplesArg] = process.argv.slice(2);
const samples = Number(samplesArg ?? 30);

const pages = [
  ["Dashboard", "/"],
  ["My tasks panel (polled every 15 s)", "/Home/MyTasksPanel"],
  ["Bell count (polled every 15 s)", "/Notifications/Summary"],
  ["Tasks: all", "/Tasks?filter=all"],
  ["Task details", "/Tasks/Details/1"],
  ["Project board", "/Projects/Details/2"],
  ["Notifications", "/Notifications"],
  ["New task form", "/Tasks/Create"],
];

const browser = await chromium.launch();
const context = await browser.newContext({ ignoreHTTPSErrors: true });
const page = await context.newPage();
await page.goto(baseUrl + "/Account/SignIn");
await page.fill("input[name=Email]", email);
await page.fill("input[name=Password]", password);
await Promise.all([page.waitForURL(u => !u.pathname.includes("SignIn")), page.click("form button.btn-primary")]);
if (page.url().includes("SignIn")) throw new Error("Sign-in failed");

const pct = (arr, p) => arr.slice().sort((a, b) => a - b)[Math.min(arr.length - 1, Math.floor(arr.length * p))];
const rows = [];
for (const [name, path] of pages) {
  const times = [];
  let size = 0, status = 0;
  for (let i = 0; i < samples + 3; i++) {
    const start = performance.now();
    const res = await page.request.get(baseUrl + path, { maxRedirects: 0 });
    const body = await res.body();
    const ms = performance.now() - start;
    status = res.status();
    size = body.length;
    if (i >= 3) times.push(ms);
  }
  rows.push({ page: name, path, status, median_ms: +pct(times, 0.5).toFixed(1), p95_ms: +pct(times, 0.95).toFixed(1), kb: +(size / 1024).toFixed(1) });
}
console.log(JSON.stringify(rows, null, 1));
await browser.close();
