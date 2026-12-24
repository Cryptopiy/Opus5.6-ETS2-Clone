# Импорт новых текстур в общий кеш проекта
. "$PSScriptRoot/../Local.ps1"
Push-Location "$root/Source"
& $godot --headless --path . --import --log-file "$root/Temp/claude/import.log" | Out-Null
$code=$LASTEXITCODE
Pop-Location
exit $code
