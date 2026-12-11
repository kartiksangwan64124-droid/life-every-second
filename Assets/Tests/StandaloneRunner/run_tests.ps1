$ErrorActionPreference = "Stop"
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$root = "e:\game\LifeEverySecond"
$outExe = "$env:TEMP\LifeEverySecondSimTests.exe"

$simFiles = Get-ChildItem -Path "$root\Assets\_Project\Scripts\Simulation" -Recurse -Filter "*.cs" | ForEach-Object { $_.FullName }
$runnerFile = "$root\Assets\Tests\StandaloneRunner\Program.cs"

& $csc /nologo /target:exe /out:$outExe /optimize- $simFiles $runnerFile
if ($LASTEXITCODE -ne 0) {
    Write-Error "Compilation failed!"
    exit $LASTEXITCODE
}

& $outExe
exit $LASTEXITCODE
