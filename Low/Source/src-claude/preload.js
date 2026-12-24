const { contextBridge, ipcRenderer } = require("electron"); contextBridge.exposeInMainWorld("host", { save: (n, d) => ipcRenderer.invoke("save", n, d), done: c => ipcRenderer.invoke("done", c) });
