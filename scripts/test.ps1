$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/.."
$m=Get-Content raptor.json -Raw|ConvertFrom-Json
$out=Resolve-Path "dist/$($m.distribution.releaseTag)"
$sandbox=New-Item -ItemType Directory "build/test-$([guid]::NewGuid())"
$folder="$sandbox/Test installation"
$app="$folder/Raptor-ToolBox.exe"
$setup="$out/$($m.distribution.packages[2].filename)"
function Invoke-Checked($file,$arguments,$expected=0){
 $info=[Diagnostics.ProcessStartInfo]::new($file)
 $info.UseShellExecute=$false
 $info.RedirectStandardOutput=$true
 $info.StandardOutputEncoding=[Text.Encoding]::UTF8
 foreach($a in $arguments){$info.ArgumentList.Add($a)}
 $proc=[Diagnostics.Process]::Start($info)
 $read=$proc.StandardOutput.ReadToEndAsync()
 if(!$proc.WaitForExit(15000)){$proc.Kill();throw 'timeout'}
 if($proc.ExitCode -ne $expected){throw "$file $arguments code $($proc.ExitCode)"}
 $read.Result.Trim()
}
foreach($line in Get-Content "$out/SHA256SUMS.txt"){
 $hash,$file=$line -split '  '
 if((Get-FileHash "$out/$file").Hash -ne $hash){throw 'hash'}
}
Expand-Archive "$out/$($m.distribution.packages[1].filename)" "$sandbox/portable"
if((Get-FileHash "$sandbox/portable/Raptor-ToolBox.exe").Hash -ne (Get-FileHash "$out/$($m.distribution.packages[0].filename)").Hash){throw 'portable'}
if((Invoke-Checked "$sandbox/portable/Raptor-ToolBox.exe" '--version') -ne $m.version){throw 'portable version'}
Invoke-Checked $setup @('--install',$folder)
if((Invoke-Checked $app '--version') -ne $m.version){throw 'version'}
if((Invoke-Checked $app '--raptor-info') -cne (Get-Content raptor.json -Raw).Trim()){throw 'manifest'}
Invoke-Checked $app '--help'
Invoke-Checked $app '--test'
Invoke-Checked $app '--unknown' 2
Invoke-Checked $app '--check-health'
'preserve'|Set-Content "$folder/unrelated.txt"
Invoke-Checked $setup @('--install',$folder)
if(!(Test-Path "$app.previous")){throw 'backup'}
Invoke-Checked $setup @('--rollback',$folder)
Invoke-Checked $setup @('--repair',$folder)
Invoke-Checked $app '--check-health'
$lock=[IO.File]::OpenRead($app)
try{Invoke-Checked $setup @('--install',$folder) 1}finally{$lock.Dispose()}
Invoke-Checked $setup @('--uninstall',$folder)
if((Test-Path $app) -or (Get-Content "$folder/unrelated.txt") -ne 'preserve'){throw 'uninstall'}
'foreign'|Set-Content $app
Invoke-Checked $setup @('--install',$folder) 3
if((Get-Content $app) -ne 'foreign'){throw 'foreign'}
Write-Output 'Portable, setup, CLI, GUI self-test, rollback, repair, lock, uninstall, SHA-256 OK'
