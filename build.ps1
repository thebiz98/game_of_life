# Runs the tests, builds the screensaver and copies it to dist\GameOfLife.scr.
# Works from any current directory, on Windows PowerShell 5.1 or later.

$root = $PSScriptRoot

function Stop-Build([string]$message) {
    [Console]::Error.WriteLine("BUILD FAILED: $message")
    exit 1
}

$command = Get-Command dotnet -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
if ($command) {
    $dotnet = $command.Source
} else {
    $dotnet = 'C:\Program Files\dotnet\dotnet.exe'
    if (-not (Test-Path -LiteralPath $dotnet)) {
        Stop-Build "dotnet was not found. Install the .NET 10 SDK and open a new terminal."
    }
}

$project = Join-Path $root 'src\screensaver\Screensaver.csproj'
$built = Join-Path $root 'src\screensaver\bin\Release\net48\GameOfLife.exe'
$dist = Join-Path $root 'dist'
$target = Join-Path $dist 'GameOfLife.scr'

Push-Location -LiteralPath $root
try {
    & $dotnet test (Join-Path $root 'tests\Tests.csproj')
    if ($LASTEXITCODE -ne 0) { Stop-Build "the tests failed (exit code $LASTEXITCODE)." }

    & $dotnet build $project --configuration Release
    if ($LASTEXITCODE -ne 0) { Stop-Build "the screensaver did not build (exit code $LASTEXITCODE)." }
} finally {
    Pop-Location
}

try {
    New-Item -ItemType Directory -Force -Path $dist -ErrorAction Stop | Out-Null

    Copy-Item -LiteralPath $built -Destination $target -Force -ErrorAction Stop
} catch {
    Stop-Build ("could not write $target. If the screensaver or its settings window is running, " +
        "close it and build again. ($($_.Exception.Message))")
}

Write-Host "Built $target"
exit 0
