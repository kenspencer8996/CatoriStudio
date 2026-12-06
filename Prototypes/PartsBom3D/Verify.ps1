$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
    dotnet build Catori.Studio.Dev.sln -v:minimal
    if($LASTEXITCODE -ne 0){throw 'Prototype build failed'}
    $checks=Join-Path $PSScriptRoot 'Parts3D.Checks\bin\Debug\net10.0-windows10.0.19041.0\Parts3D.Checks.exe'
    $process=Start-Process -FilePath $checks -PassThru -WindowStyle Hidden
    $process.WaitForExit()
    if($process.ExitCode -ne 0){Get-Content parts3d-checks.log; throw 'Feature acceptance failed'}
    dotnet build Parts3DRuntimeAcceptance/Game/InternalPathRuntime.csproj -v:minimal
    if($LASTEXITCODE -ne 0){throw 'Generated runtime build failed'}
    $runtime=Join-Path $PSScriptRoot 'Parts3DRuntimeAcceptance\Game\bin\Debug\net10.0-windows10.0.19041.0\InternalPathRuntime.exe'
    $process=Start-Process -FilePath $runtime -PassThru -WindowStyle Hidden
    $process.WaitForExit()
    Get-Content parts3d-checks.log
    Get-Content parts3d-generated-runtime-checks.log
    if($process.ExitCode -ne 0){throw 'Generated runtime acceptance failed'}
}
finally {
    Pop-Location
}
