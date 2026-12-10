$ErrorActionPreference = "Stop"

$pythonCommand = Get-Command python -ErrorAction SilentlyContinue
if ($pythonCommand) {
    $pythonPath = $pythonCommand.Source
}
else {
    $pythonPath = Join-Path $env:LOCALAPPDATA "Microsoft\WindowsApps\python3.13.exe"
}

if (-not (Test-Path $pythonPath)) {
    throw "Python was not found. Install Python or add it to PATH."
}

& $pythonPath -m employee_management_mcp.mcp_demo
exit $LASTEXITCODE
