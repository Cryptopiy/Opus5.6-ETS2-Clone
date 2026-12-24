const { app, BrowserWindow, protocol, net, ipcMain } = require("electron"), path = require("path"), fs = require("fs"), { pathToFileURL } = require("url");
const home = path.dirname(process.execPath), arg = n => { const a = process.argv.find(x => x.startsWith("--" + n)); return a ? a.split("=")[1] || "1" : null; };
const check = arg("check"), test = arg("test-window"), prof = path.join(home, check || test ? "Profile-test" : "Profile");
app.setPath("userData", prof); app.setPath("crashDumps", path.join(prof, "logs"));
app.commandLine.appendSwitch("force_high_performance_gpu"); app.commandLine.appendSwitch("disable-features", "CalculateNativeWinOcclusion");
if (check || test) app.commandLine.appendSwitch("mute-audio"); if (check) app.commandLine.appendSwitch("autoplay-policy", "no-user-gesture-required");
protocol.registerSchemesAsPrivileged([{ scheme: "app", privileges: { standard: true, secure: true, supportFetchAPI: true, stream: true } }]);
app.whenReady().then(() => {
  protocol.handle("app", r => { const f = path.normalize(path.join(__dirname, decodeURIComponent(new URL(r.url).pathname))); return f.startsWith(__dirname) ? net.fetch(pathToFileURL(f).toString()) : new Response("", { status: 403 }); });
  const [w, h] = (check && /^\d+x\d+$/.test(check) ? check : "1920x1080").split("x").map(Number), quiet = check || test;
  const win = new BrowserWindow({ width: quiet ? w : 1600, height: quiet ? h : 900, useContentSize: true, autoHideMenuBar: true, backgroundColor: "#0c1116", show: false, frame: !check, enableLargerThanScreen: true, title: "NORTHLINE", webPreferences: { backgroundThrottling: false, preload: path.join(__dirname, "preload.js") } });
  win.removeMenu(); if (quiet) { win.setPosition(check ? 0 : 40, check ? 0 : 40); win.showInactive(); win.setContentSize(w, h); } else { win.maximize(); win.show(); }
  win.loadURL("app://game/index.html" + (check ? "?check=" + w + "x" + h : ""));
  win.webContents.on("before-input-event", (_, e) => { if (e.type == "keyDown" && e.key == "F11") win.setFullScreen(!win.isFullScreen()); });
  const out = arg("out") || path.join(home, "..", "check"); ipcMain.handle("save", (_, n, d) => { fs.mkdirSync(out, { recursive: true }); fs.writeFileSync(path.join(out, path.basename(n)), typeof d == "string" ? d : Buffer.from(d)); }); ipcMain.handle("done", (_, c) => { process.exitCode = c; app.exit(c); });
  if (check) setTimeout(() => app.exit(3), 12 * 60000);
});
app.on("window-all-closed", () => app.quit());
