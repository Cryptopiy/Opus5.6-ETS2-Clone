# Собирает новую поставку Claude/. Исходная Nordspur/ не затрагивается.
[CmdletBinding()]
param([string]$Out='Claude',[string]$Runtime="$env:LOCALAPPDATA\Cryptopiy\ETS2\Max\v1.0")
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
$oldT=$env:TEMP;$oldP=$env:TMP
try{
 if (Test-Path -LiteralPath $Out) {throw "Use a fresh output directory with -Out."}
 New-Item -ItemType Directory -Force -Path 'tmp/claude' | Out-Null
 $env:TEMP="$PWD\tmp\claude";$env:TMP=$env:TEMP
 $dir="$Out/engine";$deps="$dir/node_modules";$g='node_modules/node-gles-webgl2'
 New-Item -ItemType Directory -Force -Path "$deps/node-gles-webgl2/build/Release","$deps/@napi-rs","$dir/assets/claude/sky","$Out/licenses" | Out-Null
 function Sync([string]$from,[string]$to){
  & robocopy $from $to /MIR /NJH /NJS /NP /NFL /NDL /R:1 /W:1 | Out-Null
  if($LASTEXITCODE -ge 8){throw "robocopy $from"}
 }
 if (!(Test-Path "$Runtime/engine/node.exe")) { throw 'Launch Max v1.0 once or set -Runtime to the unpacked game directory.' }
 $native=(Test-Path 'vendor/claude/platform.node') -and (Test-Path 'vendor/claude/Nordspur.exe')
 $hostFiles=if($native){'vendor/claude'}else{$Runtime}
 $platform=if($native){'vendor/claude'}else{"$Runtime/engine"}
 Copy-Item "$hostFiles/Nordspur.exe" "$Out/Nordspur.exe"
 Copy-Item "$platform/platform.node" "$dir/platform.node"
 Copy-Item "$Runtime/engine/node.exe" "$dir/node.exe"
 Sync "$Runtime/engine/node_modules" $deps
 Sync "$Runtime/licenses" "$Out/licenses"
 Copy-Item "$Runtime/engine/*LICENSE*" $dir
 Copy-Item "$Runtime/CRYPTOPIY-LICENSE.txt","$Runtime/CREDITS.md" $Out
 Sync 'src/assets/claude' "$dir/assets/claude"
 foreach($f in Get-ChildItem "$dir/assets" -File){if($f.Name -notlike 'land-*' -and $f.Name -notin 'asphalt.jpg','rock.jpg'){Remove-Item -LiteralPath $f.FullName}}
 Get-ChildItem src/assets -File | Where-Object {$_.Name -like 'land-*' -or $_.Name -in 'asphalt.jpg','rock.jpg'} | Copy-Item -Destination "$dir/assets" -Force

 foreach($f in 'Инструкция Claude.md','Ресурсы Claude.md'){if(Test-Path $f){Copy-Item $f $Out -Force}}
 foreach($f in Get-ChildItem src/delivery-claude -File -ErrorAction SilentlyContinue){Copy-Item $f.FullName $Out -Force}
 & .\node_modules\@esbuild\win32-x64\esbuild.exe src/game.js --bundle --platform=node --log-level=warning --external:@napi-rs/canvas --external:node-gles-webgl2 --external:./platform.node "--outfile=$dir/game.cjs"
 if($LASTEXITCODE -ne 0){throw 'esbuild'}
 $s=Get-ChildItem $Out -Recurse -File | Measure-Object Length -Sum
 Write-Output ("{0}: {1} files, {2:N1} MB" -f $Out,$s.Count,($s.Sum/1MB))
}finally{$env:TEMP=$oldT;$env:TMP=$oldP;Pop-Location}
