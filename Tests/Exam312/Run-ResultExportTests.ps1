param([string]$BinPath='D:\Temp\Exam312ExportBuild', [string]$OutputPath='D:\02. Company Data\16.KnowledgeService\Srv312WireRodEmployeeEval\Preview\Excel312')
$ErrorActionPreference='Stop'
$workspace=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$vs=& (Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe') -latest -products * -requires Microsoft.Component.MSBuild -property installationPath
$compiler=Join-Path $vs 'MSBuild/Current/Bin/Roslyn/csc.exe'
$refs=@('KnowledgeSystem.exe','BusinessLayer.dll','DataAccessLayer.dll','EntityFramework.dll','EPPlus.dll') | ForEach-Object { '/r:'+(Join-Path $BinPath $_) }
& $compiler /nologo /target:exe /r:System.Data.dll "/out:$BinPath\ResultExportTests.exe" $refs (Join-Path $PSScriptRoot 'ResultExportTests.cs')
if($LASTEXITCODE -ne 0) {throw 'Compilation failed'}
New-Item -ItemType Directory -Force $OutputPath | Out-Null
& (Join-Path $BinPath 'ResultExportTests.exe') $workspace $OutputPath | Tee-Object (Join-Path $OutputPath 'test-results.txt')
if($LASTEXITCODE -ne 0) {throw 'Export tests failed'}
