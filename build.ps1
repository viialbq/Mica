$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force dist | Out-Null
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$refs=Get-ChildItem "$env:windir\System32\WinMetadata\*.winmd" | ForEach-Object { "/r:"+$_.FullName }
& "$fx\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 /win32icon:assets\Mica.ico /out:dist\Mica.exe /r:System.Web.Extensions.dll /r:System.Runtime.WindowsRuntime.dll /r:System.Runtime.dll /r:System.Runtime.InteropServices.WindowsRuntime.dll /r:System.Threading.Tasks.dll /r:System.IO.dll @refs /resource:src\manifest.json,manifest.json /resource:src\firefox.json,firefox.json /resource:src\bridge.js,bridge.js /resource:src\player.js,player.js /resource:src\icon.png,icon.png src\*.cs
if ($LASTEXITCODE) {throw 'Build failed'}
