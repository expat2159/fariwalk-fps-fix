param(
 [Parameter(Mandatory=$true)][string]$CleanGame,
 [Parameter(Mandatory=$true)][string]$Candidate,
 [Parameter(Mandatory=$true)][string]$V01,
 [Parameter(Mandatory=$true)][string]$V02,
 [Parameter(Mandatory=$true)][string]$WorkFolder
)

$ErrorActionPreference='Stop'
$fixture=Join-Path $WorkFolder ('upgrade-fixture-'+[Guid]::NewGuid().ToString('N'))
$md=Join-Path $fixture 'Fariwalk - The Prelude_Data\Managed'
$live=Join-Path $CleanGame 'Fariwalk - The Prelude_Data\Managed'
New-Item -ItemType Directory -Path $md -Force | Out-Null
$bin=(Resolve-Path -LiteralPath $Candidate).Path
$v2=(Resolve-Path -LiteralPath $V02).Path
$v1=(Resolve-Path -LiteralPath $V01).Path
$dialog='Assembly-UnityScript-firstpass.dll'
$orig=@('Assembly-CSharp-firstpass.dll','Assembly-UnityScript.dll',$dialog)
$required=@('UnityEngine.CoreModule.dll','UnityEngine.AudioModule.dll')
$marker=Join-Path $md 'FariwalkFPS-installed.txt'
$helper=Join-Path $md 'FariwalkCamera.dll'
$suff='.fariwalkfps-original'
foreach($n in ($orig+$required)){
 $source=Join-Path $live $n
 Copy-Item -LiteralPath $source -Destination (Join-Path $md $n)
}
[IO.File]::WriteAllText((Join-Path $fixture 'Fariwalk - The Prelude.exe'),'Fixture marker.')
function OriginalSet { $orig | ForEach-Object { (Get-FileHash -LiteralPath (Join-Path $md $_)).Hash } }
function Tree { Get-ChildItem -LiteralPath $md -File | Sort-Object Name | ForEach-Object {$_.Name+' '+(Get-FileHash -LiteralPath $_.FullName).Hash} }
function Run([string]$program,[string]$op,[int]$expect) {
  $oldPref=$ErrorActionPreference
  try { $ErrorActionPreference='Continue'; $log=& $program $op $fixture 2>&1; $code=$LASTEXITCODE }
  finally { $ErrorActionPreference=$oldPref }
  if($code -ne $expect){throw "Unexpected exit ($code, wanted $expect) for $op : $log"}
  ($log | ForEach-Object { $_.ToString() }) -join ' | '
}
function Same($a,$b){ if(($a -join '|') -ne ($b -join '|')){throw 'File digests differ'} }
$unmodified=Tree
$vanilla=OriginalSet
Run $bin install 0
Run $bin rollback 0
Same $unmodified (Tree)
foreach($older in @($v1,$v2)){
 Run $older install 0
 $previous=Tree
 $blocked=Join-Path $md $dialog
 $lock=[IO.File]::Open($blocked,[IO.FileMode]::Open,[IO.FileAccess]::Read,[IO.FileShare]::Read)
 try { $failure=Run $bin install 1; $failure; if($failure -notlike "*$dialog*"){throw 'Upgrade failed somewhere other than the locked dialogue DLL'} }
 finally { $lock.Dispose() }
 Same $previous (Tree)
 if(Get-ChildItem -LiteralPath $md -Directory){throw 'Staging leftovers'}
 Run $older check 0
 Run $bin install 0
 $first=(Get-Content -LiteralPath $marker -TotalCount 1)
 if($first -ne 'FariwalkFPS:0.3.0'){throw "Old receipt was not replaced: $first"}
 $backups=$orig | ForEach-Object { (Get-FileHash -LiteralPath ((Join-Path $md $_)+$suff)).Hash }
 Same $vanilla $backups
 $updated=Tree
 Run $bin install 0
 Same $updated (Tree)
 Run $bin rollback 0
 Same $unmodified (Tree)
}
Run $v2 install 0
$validLines=[IO.File]::ReadAllLines($marker)
[IO.File]::WriteAllLines($marker,@('FariwalkFPS:9.9.9')+$validLines)
$unknown=Tree
Run $bin install 1
Same $unknown (Tree)
[IO.File]::WriteAllLines($marker,$validLines)
Run $bin rollback 0
Same $unmodified (Tree)
'PASS: clean install, 0.1.0 and 0.2.0 direct upgrades, recovery from locked DLL, idempotency, exact vanilla rollback, unknown version rejection.'
