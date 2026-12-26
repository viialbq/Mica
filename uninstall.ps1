$ErrorActionPreference = 'Stop'
$root = Join-Path $env:LOCALAPPDATA 'MicaSpotify'
foreach ($b in 'Google\Chrome','Microsoft\Edge','Chromium','BraveSoftware\Brave-Browser','Mozilla') {
  $key = "HKCU:\Software\$b\NativeMessagingHosts\local.mica.spotify"
  $manifest = if ($b -eq 'Mozilla') {'mozilla.json'} else {'host.json'}
  if ((Test-Path -LiteralPath $key) -and ((Get-Item -LiteralPath $key).GetValue('') -eq (Join-Path $root $manifest))) {
    Remove-Item -LiteralPath $key
  }
}
$files = 'prefs.txt','host.json','mozilla.json','Mica.exe'
foreach ($folder in 'Extension','Firefox') {
  foreach ($file in 'manifest.json','bridge.js','player.js','icon.png') { $files += "$folder\$file" }
}
foreach ($file in $files) {
  $path = Join-Path $root $file
  if (Test-Path -LiteralPath $path -PathType Leaf) { Remove-Item -LiteralPath $path }
}
foreach ($path in (Join-Path $root 'Extension'),(Join-Path $root 'Firefox'),$root) {
  if ((Test-Path -LiteralPath $path -PathType Container) -and !(Get-ChildItem -LiteralPath $path -Force)) {
    [IO.Directory]::Delete($path)
  }
}
