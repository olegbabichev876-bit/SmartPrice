# pre_tool_use.ps1 — PreToolUse security hook for SmartPrice
# Reads hook JSON from stdin, enforces security rules, logs every call.
# Exit 0 = allow, Exit 2 = block (stderr message shown to Claude).

$raw = [Console]::In.ReadToEnd()

try {
    $hook = $raw | ConvertFrom-Json
} catch {
    # Malformed input — allow and exit cleanly
    exit 0
}

$toolName  = $hook.tool_name
$toolInput = $hook.tool_input
$sessionId = $hook.session_id

# Resolve log directory
$projectDir = $env:CLAUDE_PROJECT_DIR
if (-not $projectDir) {
    $projectDir = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
}
$logDir  = Join-Path $projectDir "logs"
$logFile = Join-Path $logDir "pre_tool_use.json"

if (-not (Test-Path $logDir)) {
    New-Item -ItemType Directory -Force $logDir | Out-Null
}

# ── helpers ──────────────────────────────────────────────────────────────────

function Get-InputSummary {
    param($name, $input)
    if ($name -eq "Bash") {
        return [string]$input.command
    }
    if ($name -in @("Read", "Edit", "Write")) {
        return [string]$input.file_path
    }
    return "n/a"
}

function Write-Log {
    param([bool]$blocked, [string]$reason)
    $entry = [ordered]@{
        timestamp         = (Get-Date -Format "o")
        session_id        = [string]$sessionId
        tool_name         = [string]$toolName
        tool_input_summary = Get-InputSummary -name $toolName -input $toolInput
        blocked           = $blocked
        block_reason      = if ($reason) { $reason } else { $null }
    }
    $entry | ConvertTo-Json -Compress | Out-File -FilePath $logFile -Append -Encoding utf8
}

function Block-Call {
    param([string]$reason)
    Write-Log -blocked $true -reason $reason
    [Console]::Error.WriteLine($reason)
    exit 2
}

# ── security rules ────────────────────────────────────────────────────────────

# 1. Bash — block recursive force delete (rm -rf variants)
if ($toolName -eq "Bash") {
    $cmd = [string]$toolInput.command
    if ($cmd -match 'rm\s+-[a-zA-Z]*r[a-zA-Z]*f' -or $cmd -match 'rm\s+-rf') {
        Block-Call "Blocked: recursive force delete is not allowed"
    }
}

# 2. Read/Edit/Write — block direct .env access; allow .env.example/.sample/.template
if ($toolName -in @("Read", "Edit", "Write")) {
    $fp = [string]$toolInput.file_path
    $isEnvException = ($fp -match '\.env\.example' -or $fp -match '\.env\.sample' -or $fp -match '\.env\.template')
    if (-not $isEnvException) {
        if ($fp -match '\.env$') {
            Block-Call "Blocked: direct .env file access is not allowed"
        }
    }
}

# 3. Bash — block sudo
if ($toolName -eq "Bash") {
    $cmd = [string]$toolInput.command
    if ($cmd -match '^sudo\s') {
        Block-Call "Blocked: sudo commands are not allowed"
    }
}

# 4. Bash — block dotnet ef database drop (allow dotnet ef migrations add)
if ($toolName -eq "Bash") {
    $cmd = [string]$toolInput.command
    if ($cmd -match 'dotnet\s+ef\s+database\s+drop') {
        Block-Call "Blocked: EF Core database drop is not allowed"
    }
}

# 5. Edit/Write — block writes to appsettings.*.json except appsettings.Development.json
if ($toolName -in @("Edit", "Write")) {
    $fp = [string]$toolInput.file_path
    if ($fp -match 'appsettings\.[^.]+\.json') {
        if ($fp -notmatch 'appsettings\.Development\.json') {
            Block-Call "Blocked: writing to appsettings secrets file is not allowed"
        }
    }
}

# 6. Bash — block dotnet add package with untrusted --source flag
if ($toolName -eq "Bash") {
    $cmd = [string]$toolInput.command
    if ($cmd -match 'dotnet\s+add\s+package\s+.+--source') {
        Block-Call "Blocked: adding packages from untrusted sources is not allowed"
    }
}

# ── allow ─────────────────────────────────────────────────────────────────────

Write-Log -blocked $false -reason $null
exit 0
