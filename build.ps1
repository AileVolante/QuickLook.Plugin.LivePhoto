param([Parameter(Mandatory=$true)][string]$Common)
$ErrorActionPreference='Stop'
$framework="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$commonPath=(Resolve-Path -LiteralPath $Common).Path
Set-Location $PSScriptRoot
$out=Join-Path $PSScriptRoot 'dist'
New-Item -Path $out -ItemType Directory -Force | Out-Null
$name='QuickLook.Plugin.LivePhoto'
& "$framework\csc.exe" /nologo /target:library /optimize+ "/out:$out\$name.dll" "/reference:$commonPath" "/lib:$framework\WPF" /reference:WindowsBase.dll,PresentationCore.dll,PresentationFramework.dll,System.Xaml.dll,System.IO.Compression.dll,System.IO.Compression.FileSystem.dll Plugin.cs
if($LASTEXITCODE){throw 'Compilation failed'}
Add-Type -AssemblyName System.IO.Compression.FileSystem
if(Test-Path "$out\$name.qlplugin"){Remove-Item -LiteralPath "$out\$name.qlplugin"}
$archive=[IO.Compression.ZipFile]::Open("$out\$name.qlplugin",'Create')
try {
  foreach($item in @("$out\$name.dll","$PSScriptRoot\QuickLook.Plugin.Metadata.config")){
    [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,$item,[IO.Path]::GetFileName($item))
  }
} finally {$archive.Dispose()}
