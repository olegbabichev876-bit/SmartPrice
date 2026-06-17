# post_tool_use.ps1 — PostToolUse audit logging hook for SmartPrice
# Reads hook JSON from stdin, logs the call and response summary.
# Always exits 0.

$raw = [Console]::In.ReadToEnd()

try {
    $hook = $raw | ConvertFrom-Json
} catch {
    exit 0
}

$toolName     = $hook.tool_name
$toolInput    = $hook.tool_input
$toolResponse = $hook.tool_response
$sessionId    = $hook.session_id

# Resolve log directory
$projectDir = $env:CLAUDE_PROJECT_DIR
if (-not $projectDir) {
    $projectDir = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
}
$logDir  = Join-Path $projectDir "logs"
$logFile = Join-Path $logDir "post_tool_use.json"

if (-not (Test-Path $logDir)) {
    New-Item -ItemType Directory -Force $logDir | Out-Null
}

# Summarise tool_input as a compact string
$inputSummary = try {
    if ($null -eq $toolInput) { "null" }
    elseif ($toolInput -is [string]) { $toolInput.Substring(0, [Math]::Min(200, $toolInput.Length)) }
    else { ($toolInput | ConvertTo-Json -Compress -Depth 3).Substring(0, [Math]::Min(200, ($toolInput | ConvertTo-Json -Compress -Depth 3).Length)) }
} catch { "n/a" }

# Summarise tool_response
$responseSummary = try {
    if ($null -eq $toolResponse) { "null" }
    elseif ($toolResponse -is [string]) { $toolResponse.Substring(0, [Math]::Min(200, $toolResponse.Length)) }
    else { "object" }
} catch { "n/a" }

$entry = [ordered]@{
    timestamp             = (Get-Date -Format "o")
    session_id            = [string]$sessionId
    tool_name             = [string]$toolName
    tool_input            = $inputSummary
    tool_response_summary = $responseSummary
}

$entry | ConvertTo-Json -Compress | Out-File -FilePath $logFile -Append -Encoding utf8

exit 0
