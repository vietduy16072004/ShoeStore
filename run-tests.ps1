param(
    [switch]$IncludeLint
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path

function Invoke-CheckedStep {
    param(
        [string]$Name,
        [scriptblock]$Action
    )

    Write-Host "`n== $Name ==" -ForegroundColor Cyan
    & $Action
    if ($LASTEXITCODE -ne 0) {
        throw "$Name failed with exit code $LASTEXITCODE."
    }
}

Invoke-CheckedStep "Backend tests" {
    & dotnet test (Join-Path $root "BEShoe\BEShoe.sln") --logger "console;verbosity=minimal"
}

$frontend = Join-Path $root "FEShoe"
if (-not (Test-Path (Join-Path $frontend "node_modules"))) {
    throw "FEShoe/node_modules is missing. Run 'npm install' in FEShoe first."
}

Push-Location $frontend
try {
    Invoke-CheckedStep "Frontend tests" {
        & npm.cmd test
    }

    Invoke-CheckedStep "Frontend production build" {
        & npm.cmd run build
    }

    if ($IncludeLint) {
        Invoke-CheckedStep "Frontend lint" {
            & npm.cmd run lint
        }
    }
}
finally {
    Pop-Location
}

Write-Host "`nAll requested verification steps passed." -ForegroundColor Green
