param([string]$Editor = (Join-Path $env:ProgramFiles 'Unity/Hub/Editor/6000.3.28f1/Editor'))
$ErrorActionPreference = 'Stop'
$runtime = Join-Path $Editor 'Data/MonoBleedingEdge'
$mono = Join-Path $runtime 'bin/mono.exe'
$csc = Join-Path $runtime 'lib/mono/4.5/csc.exe'
$src = Join-Path $PSScriptRoot '../Assets/_Project/Scripts'
$out = Join-Path $PSScriptRoot '../TestResults'
New-Item -ItemType Directory -Force -Path $out | Out-Null
function Invoke-AuctionTest([string]$Name, [string[]]$Sources) {
    $exe = Join-Path $out "$Name.exe"
    & $mono $csc /nologo "/out:$exe" "$src/NormalAuction.cs" "$src/FinalAuction.cs" @Sources
    if ($LASTEXITCODE) { throw "$Name compile failed" }
    & $mono $exe
    if ($LASTEXITCODE) { throw "$Name failed" }
}
Invoke-AuctionTest Regression @("$PSScriptRoot/JamLogicTest.cs", "$PSScriptRoot/JamBeforeFinalAuction.cs", "$PSScriptRoot/JamBeforeNormalAuction.cs")
Invoke-AuctionTest Simulation @("$PSScriptRoot/AuctionChecks.cs", "$src/AuctionRun.cs")
