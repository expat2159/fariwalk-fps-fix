param(
 [Parameter(Mandatory=$true)][string]$GamePath,
 [Parameter(Mandatory=$true)][string]$CecilPackagePath
)
$ErrorActionPreference='Stop'
$md=Join-Path $GamePath 'Fariwalk - The Prelude_Data\Managed'
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$cecil=Join-Path $CecilPackagePath 'lib\net40\Mono.Cecil.dll'
$refs=@('mscorlib.dll','UnityEngine.CoreModule.dll','UnityEngine.PhysicsModule.dll') | ForEach-Object { "/reference:$(Join-Path $md $_)" }
& $csc /nologo /target:library /nostdlib+ /optimize+ "/out:$(Join-Path $PSScriptRoot 'FariwalkCamera.dll')" @refs (Join-Path $PSScriptRoot 'src\FariwalkCamera.cs')
if($LASTEXITCODE -ne 0){throw 'Camera helper build failed'}
& $csc /nologo /optimize+ "/out:$(Join-Path $PSScriptRoot 'FariwalkFPS.exe')" "/r:$cecil" (Join-Path $PSScriptRoot 'src\FariwalkFPS.cs') (Join-Path $PSScriptRoot 'src\DialoguePatch.cs')
if($LASTEXITCODE -ne 0){throw 'Installer build failed'}
Copy-Item -LiteralPath $cecil -Destination $PSScriptRoot -Force
