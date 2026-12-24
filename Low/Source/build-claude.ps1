# Сборка новой версии в Claude/. Исходная Northline/ не затрагивается.
$ErrorActionPreference="Stop"; Set-Location $PSScriptRoot
if (!(Test-Path Claude/Northline.exe)) { Copy-Item node_modules/electron/dist Claude -Recurse; Rename-Item Claude/electron.exe Northline.exe; Remove-Item Claude/resources/default_app.asar -ErrorAction SilentlyContinue }
$app="Claude/resources/app"; New-Item -ItemType Directory -Force $app | Out-Null
New-Item -ItemType Directory -Force tmp/out | Out-Null
$es="./node_modules/@esbuild/win32-x64/esbuild.exe"
& $es src-claude/game.js --bundle --format=iife --minify-whitespace --log-level=warning "--outfile=tmp/out/game.js"; if ($LASTEXITCODE) { exit 1 }
& $es src-claude/worker.js --bundle --log-level=warning "--outfile=tmp/out/worker.js"; if ($LASTEXITCODE) { exit 1 }
robocopy src-claude/a "$app/a" /MIR /NFL /NDL /NJH /NJS /NP | Out-Null; if ($LASTEXITCODE -ge 8) { exit 1 }
Copy-Item tmp/out/game.js,tmp/out/worker.js,src-claude/main.js,src-claude/preload.js,src-claude/index.html,src-claude/package.json $app -Force
Copy-Item node_modules/three/LICENSE Claude/THREE.txt -Force
if (Test-Path "Ресурсы Claude.md") { Copy-Item "Ресурсы Claude.md" Claude/ -Force }
Write-Output "Claude/Northline.exe"; exit 0
