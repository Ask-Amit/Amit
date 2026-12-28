# amit_watchman_setup.ps1 v1.00 (2026-12-28)
# Watchman's browser watch, set up from the Watchman page. It travels with the Amit Helper but is its own program.
# It only downloads the extension's files from the Amit site into the person's own folder and shows how to add it.
# No administrator rights, no settings changed, nothing switched on by itself.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
$base = 'https://askamit.org/Watchman/extension/'
$files = 'manifest.json','background.js','mark.js','notice.html','notice.js','options.html','options.js','page.css','icon.png'
$dir = Join-Path $env:LOCALAPPDATA 'AmitWatchman\extension'
$tmp = Join-Path $env:LOCALAPPDATA 'AmitWatchman\download'
try {
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    New-Item -ItemType Directory -Force -Path $dir, $tmp | Out-Null
    foreach ($f in $files) { Invoke-WebRequest -Uri ($base + $f) -OutFile (Join-Path $tmp $f) -UseBasicParsing -TimeoutSec 30 }
    Get-Content (Join-Path $tmp 'manifest.json') -Raw | ConvertFrom-Json | Out-Null    # a broken download never replaces a good copy
    foreach ($f in $files) { Copy-Item (Join-Path $tmp $f) (Join-Path $dir $f) -Force }
    Set-Clipboard -Value $dir
    $msg = "Watchman is downloaded. Its folder's location is copied.`n`n" +
           "In Edge:`n1. Type  edge://extensions  in the address bar.`n2. Turn on Developer mode.`n" +
           "3. Click Load unpacked, press Ctrl+V, press Enter, then Select Folder.`n`n" +
           "Already added before? Just click the reload arrow on Amit Watchman."
    [System.Windows.Forms.MessageBox]::Show($msg, 'Amit Watchman', 'OK', 'Information', 'Button1', 'DefaultDesktopOnly') | Out-Null
} catch {
    [System.Windows.Forms.MessageBox]::Show("Watchman could not be downloaded: $($_.Exception.Message)`n`nNothing was changed. Try again when the internet is working.", 'Amit Watchman', 'OK', 'Warning', 'Button1', 'DefaultDesktopOnly') | Out-Null
}
