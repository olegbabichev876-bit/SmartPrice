# stop.ps1 — Stop event logging hook for SmartPrice
# Reads hook JSON from stdin, logs session end, optionally emits a completion notification.
# Always exits 0.

param(
    [switch]$notify
)

$raw = [Console]::In.ReadToEnd()

try {
    $hook = $raw | ConvertFrom-Json
} catch {
    exit 0
}

$sessionId      = $hook.session_id
$stopHookActive = $hook.stop_hook_active
$transcriptPath = $hook.transcript_path

# Resolve log directory
$projectDir = $env:CLAUDE_PROJECT_DIR
if (-not $projectDir) {
    $projectDir = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
}
$logDir  = Join-Path $projectDir "logs"
$logFile = Join-Path $logDir "stop.json"

if (-not (Test-Path $logDir)) {
    New-Item -ItemType Directory -Force $logDir | Out-Null
}

$entry = [ordered]@{
    timestamp       = (Get-Date -Format "o")
    session_id      = [string]$sessionId
    stop_hook_active = $stopHookActive
    transcript_path = [string]$transcriptPath
}

$entry | ConvertTo-Json -Compress | Out-File -FilePath $logFile -Append -Encoding utf8

# Emit completion notification if --notify was passed
if ($notify -or ($args -contains "--notify")) {
    $notification = [ordered]@{
        message   = "SmartPrice task complete"
        timestamp = (Get-Date -Format "o")
    }
    $notification | ConvertTo-Json -Compress
}

exit 0
