$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/.."
node scripts/check-discovery.mjs
if($LASTEXITCODE){throw 'manifest'}
& ./scripts/build.ps1
$m=Get-Content raptor.json -Raw|ConvertFrom-Json
$packages=$m.distribution.packages
$out=New-Item -ItemType Directory -Force "dist/$($m.distribution.releaseTag)"
$exe=$packages[0].filename
$zip=$packages[1].filename
$setup=$packages[2].filename
Copy-Item Raptor-ToolBox.exe "$out/$exe"
Copy-Item build/Setup.exe "$out/$setup"
Copy-Item raptor.json,CHANGELOG.md $out
Compress-Archive -Path Raptor-ToolBox.exe,raptor.json,README.md,README.fr.md,LICENSE,CHANGELOG.md,docs,assets -DestinationPath "$out/$zip" -Force
$base="https://github.com/$($m.repository)/releases/download/$($m.distribution.releaseTag)"
[ordered]@{
 id=$m.id;name=$m.name;author=$m.author;category=$m.category;fr=$m.description.fr;en=$m.description.en
 type='portable';platform='win-x64';version=$m.version;channel=(Get-Culture).TextInfo.ToTitleCase($m.channel)
 page=$m.website+'/';url="$base/$exe";bytes=(Get-Item "$out/$exe").Length;sha256=(Get-FileHash "$out/$exe").Hash
}|ConvertTo-Json|Set-Content "$out/catalog-candidate.json" -Encoding utf8NoBOM
$files=@($exe,$zip,$setup,'raptor.json','CHANGELOG.md','catalog-candidate.json')
$files|ForEach-Object {"$((Get-FileHash "$out/$_").Hash)  $_"}|Set-Content "$out/SHA256SUMS.txt" -Encoding ascii
if((Get-ChildItem $out -Force).Count -ne 7){throw 'Unexpected release files'}
& ./scripts/test.ps1
