## Hooks (`.claude/hooks/`)

### Language & Track
PowerShell (.ps1) — backend-dotnet track, matched to the SmartPrice .NET stack running on Windows.

### Hook Files

| File | Event | Purpose |
|------|-------|---------|
| `pre_tool_use.ps1` | PreToolUse | Security blocking + audit logging |
| `post_tool_use.ps1` | PostToolUse | Audit logging |
| `stop.ps1` | Stop | Session logging + completion notification |

### Security Rules

**Universal:**
- Blocks `rm -rf` and recursive-force-delete variants
- Blocks direct `.env` file access (allows `.env.example`, `.env.sample`, `.env.template`)
- Blocks `sudo` commands

**Backend-.NET specific:**
- Blocks `dotnet ef database drop` (allows `dotnet ef migrations add`)
- Blocks writes to `appsettings.*.json` except `appsettings.Development.json`
- Blocks `dotnet add package --source` (untrusted NuGet sources)

### Logs
All hooks append to `logs/` at the project root:
- `logs/pre_tool_use.json` — every tool call + block decisions
- `logs/post_tool_use.json` — tool results
- `logs/stop.json` — session end events

### Exit Code Semantics
| Code | Meaning |
|------|---------|
| 0 | Allow / success |
| 2 | Block — stderr shown to Claude |
| other | Soft fail — logged, execution continues |

### Testing
```powershell
# Block rm -rf
echo '{"tool_name":"Bash","tool_input":{"command":"rm -rf /"},"session_id":"test"}' | pwsh .claude/hooks/pre_tool_use.ps1
# $LASTEXITCODE should be 2

# Allow .env.example
echo '{"tool_name":"Read","tool_input":{"file_path":".env.example"},"session_id":"test"}' | pwsh .claude/hooks/pre_tool_use.ps1
# $LASTEXITCODE should be 0

# Block EF drop
echo '{"tool_name":"Bash","tool_input":{"command":"dotnet ef database drop"},"session_id":"test"}' | pwsh .claude/hooks/pre_tool_use.ps1
# $LASTEXITCODE should be 2
```
