$root=Split-Path -Parent $PSScriptRoot
$godot=$env:GODOT4
if (!$godot) { $godot=(Get-Command godot -ErrorAction Stop).Source }
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
