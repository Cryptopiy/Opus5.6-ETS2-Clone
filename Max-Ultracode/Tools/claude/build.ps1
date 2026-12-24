# Собирает Kammweg и выпускает его в папку Claude. Старый комплект в Windows не трогает.
param([switch]$SkipImport,[string]$Target="Claude")
$ErrorActionPreference="Stop"
. "$PSScriptRoot/../Local.ps1"
$log="$root/Temp/claude"; New-Item -ItemType Directory -Force $log,"$root/$Target" | Out-Null
Push-Location "$root/Source"
try {
  dotnet build Kammweg.csproj -c Debug -m:1 --disable-build-servers -p:UseSharedCompilation=false --nologo -v:q
  if ($LASTEXITCODE -ne 0) { throw "C# не собирается" }
  if (-not $SkipImport) {
    & $godot --headless --path . --import --log-file "$log/import.log" | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Импорт ресурсов завершился с ошибкой" }
  }
  & $godot --headless --path . --export-release "Windows Desktop" "$root/$Target/Kammweg.exe" --log-file "$log/export.log" | Out-Null
  if ($LASTEXITCODE -ne 0) { throw "Экспорт завершился с ошибкой" }
} finally { Pop-Location }
# Тексты лицензий лежат рядом с игрой, на них ссылается страница «Об игре».
New-Item -ItemType Directory -Force "$root/$Target/Licenses" | Out-Null
Copy-Item "$root/Licenses/*" "$root/$Target/Licenses" -Force
Copy-Item "$root/CREDITS.md" "$root/$Target/" -Force
$bad=Select-String -Path "$log/export.log" -Pattern "^ERROR|SHADER ERROR" | Select-Object -First 5
if ($bad) { $bad | ForEach-Object { Write-Host $_.Line } }
Get-Item "$root/$Target/Kammweg.exe","$root/$Target/Kammweg.pck" | Select-Object Name,Length,LastWriteTime | Format-Table -AutoSize
