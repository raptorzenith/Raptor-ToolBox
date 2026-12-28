$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/.."
$m=Get-Content raptor.json -Raw -Encoding UTF8|ConvertFrom-Json
$v=$m.version
if($v -notmatch '^([0-9]+\.[0-9]+\.[0-9]+)(-[a-z]+\.\d+)?$'){throw 'Invalid version'}
New-Item -ItemType Directory -Force build | Out-Null
@"
using System.Reflection;
[assembly:AssemblyCompany("RaptorZenith")]
[assembly:AssemblyProduct("Raptor ToolBox")]
[assembly:AssemblyVersion("$($Matches[1]).0")]
[assembly:AssemblyInformationalVersion("$v")]
"@ | Set-Content build\Version.cs -Encoding ascii
$csc="$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /target:winexe /platform:x64 /codepage:65001 /win32icon:assets\raptor\icon.ico /out:Raptor-ToolBox.exe /resource:raptor.json,raptor.json Toolbox.cs Runtime.cs Hub.cs build\Version.cs /reference:System.Management.dll
if($LASTEXITCODE){throw 'Build failed'}
& $csc /nologo /target:winexe /platform:x64 /codepage:65001 /win32icon:assets\raptor\icon.ico /out:build\Setup.exe /resource:Raptor-ToolBox.exe,payload Setup.cs build\Version.cs
if($LASTEXITCODE){throw 'Setup failed'}

