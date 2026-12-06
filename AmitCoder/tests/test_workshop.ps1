# test_workshop.ps1 v1.00 (2026-12-06): the permanent check of Amit's Workshop page (AmitCoder\AmitCoder.html and its scripts).
# Run it BEFORE every push of the Workshop:   powershell -NoProfile -ExecutionPolicy Bypass -File AmitCoder\tests\test_workshop.ps1
# It takes about a minute. Every line must say PASS. A FAIL line says in plain words what broke.
#
# What it does, in plain words:
#   1. Static checks: every script parses, each script's own version matches the address the page loads it from (a mismatch once made the
#      "newer version" banner impossible to clear), the page has a version badge, and no leftover test files are in the folder.
#   2. Starts a tiny local file server, makes a TEMPORARY copy of the page in which a pretend Helper (fake_helper.js) stands in for the real one,
#      and opens it in a hidden Edge window. The checks in workshop_checks.js then use the page like a person would: they look at the side bar and
#      tabs, type into the message box, press Enter (also with the microphone on and a Helper that never answers), read a pretend reply, open and
#      minimize the Details window, check the colours, and drive the usage gauge through its states.
#   3. Deletes the temporary copy and stops the server, whatever happened.
# It never touches the real Helper, your Claude account, the database or GitHub. When the Workshop is changed ON PURPOSE (a new name or colour),
# change the matching line in workshop_checks.js in the same release. Plain ASCII on purpose (Windows PowerShell 5.1).
param([int]$Budget = 60000)
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$coder = Split-Path $here -Parent
$root = Split-Path $coder -Parent
$rows = New-Object System.Collections.ArrayList
function Add-Row([bool]$pass, [string]$name, [string]$detail = '') { [void]$rows.Add([pscustomobject]@{ Pass = $pass; Name = $name; Detail = $detail }) }

# ---- 1. static checks
$node = (Get-Command node.exe -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1)
if (-not $node) { $p = Join-Path $env:ProgramFiles 'nodejs\node.exe'; if (Test-Path $p) { $node = Get-Item $p } }
Add-Row ([bool]$node) 'Node.js is installed (the test needs it)'
$edge = @('C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe', 'C:\Program Files\Microsoft\Edge\Application\msedge.exe') | Where-Object { Test-Path $_ } | Select-Object -First 1
Add-Row ([bool]$edge) 'Microsoft Edge is installed (the test needs it)'
$scripts = 'amit_coder_link.js', 'amit_coder_permissions.js', 'amit_coder_permissions_page.js', 'amit_coder_gauge.js', 'amit_coder_screen.js'
$html = [System.IO.File]::ReadAllText((Join-Path $coder 'AmitCoder.html'), [System.Text.Encoding]::UTF8)
if ($node) {
  foreach ($s in $scripts) {
    $f = Join-Path $coder $s
    & $node.Source --check $f 2>$null
    Add-Row ($LASTEXITCODE -eq 0) ("$s parses without errors")
  }
}
foreach ($s in $scripts) {
  $code = [System.IO.File]::ReadAllText((Join-Path $coder $s), [System.Text.Encoding]::UTF8)
  $own = [regex]::Match($code, "version:\s*'([0-9.]+)'")
  $tag = [regex]::Match($html, [regex]::Escape($s) + '\?v=([0-9.]+)')
  if ($own.Success -and $tag.Success) { Add-Row ($own.Groups[1].Value -eq $tag.Groups[1].Value) ("$s version matches the address the page loads it from") ("file says " + $own.Groups[1].Value + ", page asks for " + $tag.Groups[1].Value) }
  elseif (-not $tag.Success) { Add-Row $false ("the page loads $s with a ?v= version") }
}
Add-Row ($html -match 'id="pageVersion">v[0-9]+\.[0-9]+<') 'the page shows a version badge'
$left = @(Get-ChildItem $coder -Filter 'zz_*' -ErrorAction SilentlyContinue)
Add-Row ($left.Count -eq 0) 'no leftover temporary test files in the AmitCoder folder' (($left | ForEach-Object { $_.Name }) -join ', ')

# ---- 2. the page, in a hidden browser
$tempPage = Join-Path $coder 'zz_workshop_test_temp.html'
$server = $null; $edgeData = Join-Path $env:TEMP ('wstest_' + [guid]::NewGuid().ToString('N')); $dump = Join-Path $env:TEMP ('wsdom_' + [guid]::NewGuid().ToString('N') + '.html')
if ($node -and $edge) {
  try {
    # a free port
    $port = 0
    foreach ($p in 8800..8899) { try { $l = New-Object System.Net.Sockets.TcpListener([System.Net.IPAddress]::Parse('127.0.0.1'), $p); $l.Start(); $l.Stop(); $port = $p; break } catch { } }
    if (-not $port) { throw 'no free port between 8800 and 8899' }
    $server = Start-Process -FilePath $node.Source -ArgumentList ('"' + (Join-Path $here 'serve_static.js') + '" "' + $root + '" ' + $port) -WindowStyle Hidden -PassThru
    $up = $false
    for ($i = 0; $i -lt 40 -and -not $up; $i++) { Start-Sleep -Milliseconds 250; try { $null = Invoke-WebRequest -UseBasicParsing "http://127.0.0.1:$port/AmitCoder/AmitCoder.html" -TimeoutSec 3; $up = $true } catch { } }
    if (-not $up) { throw 'the local test server did not start' }

    # the temporary copy: the pretend Helper replaces the real link script, the checks run at the end of the page
    $fake = [System.IO.File]::ReadAllText((Join-Path $here 'fake_helper.js'), [System.Text.Encoding]::UTF8)
    $checks = [System.IO.File]::ReadAllText((Join-Path $here 'workshop_checks.js'), [System.Text.Encoding]::UTF8)
    $m = [regex]::Match($html, '<script src="amit_coder_link\.js[^"]*"[^>]*></script>')
    if (-not $m.Success) { throw 'the page does not load amit_coder_link.js the way the test expects' }
    $t = $html.Remove($m.Index, $m.Length).Insert($m.Index, '<script>' + $fake + '</script>')
    $i = $t.LastIndexOf('</body>')
    $t = $t.Insert($i, '<script>' + $checks + '</script>')
    [System.IO.File]::WriteAllText($tempPage, $t, (New-Object System.Text.UTF8Encoding($false)))

    $argText = '--headless=new --disable-gpu --user-data-dir="' + $edgeData + '" --window-size=1400,900 --virtual-time-budget=' + $Budget + ' --dump-dom "http://127.0.0.1:' + $port + '/AmitCoder/zz_workshop_test_temp.html"'
    $proc = Start-Process -FilePath $edge -ArgumentList $argText -RedirectStandardOutput $dump -RedirectStandardError ($dump + '.err') -WindowStyle Hidden -PassThru
    # Edge's first process can end while a child is still writing the page, so wait for the finished page itself (up to 2.5 minutes)
    $dom = ''; $deadline = (Get-Date).AddSeconds(150)
    while ((Get-Date) -lt $deadline) {
      Start-Sleep -Milliseconds 800
      try { $fsr = New-Object System.IO.FileStream($dump, 'Open', 'Read', 'ReadWrite'); $sr = New-Object System.IO.StreamReader($fsr, [System.Text.Encoding]::UTF8); $dom = $sr.ReadToEnd(); $sr.Close(); $fsr.Close() } catch { continue }
      if ($dom -match '</html>\s*$') { break }
    }
    if ($dom -notmatch '</html>') { Add-Row $false 'the browser finished within 2.5 minutes' }
    $r = [regex]::Match($dom, '(?s)<pre id="zz_result">(.*?)</pre>')
    if (-not $r.Success) { Add-Row $false 'the checks inside the page ran to the end and reported' 'no result came back; run it again with a larger -Budget' }
    else {
      $json = [System.Net.WebUtility]::HtmlDecode($r.Groups[1].Value)
      # Windows PowerShell 5.1 hands a JSON list back as ONE object, so it is unrolled by hand: each check must be judged on its own
      $items = [object[]](ConvertFrom-Json -InputObject $json)
      if ($items.Count -eq 1 -and $items[0] -is [System.Array]) { $items = [object[]]$items[0] }
      if ($items.Count -eq 0) { Add-Row $false 'the checks inside the page reported at least one result' }
      foreach ($c in $items) { Add-Row ([bool]$c.pass) ([string]$c.name) ([string]$c.detail) }
    }
  }
  catch { Add-Row $false 'the page test could be set up and run' $_.Exception.Message }
  finally {
    Remove-Item -LiteralPath $tempPage -Force -ErrorAction SilentlyContinue
    if ($server) { try { Stop-Process -Id $server.Id -Force -ErrorAction SilentlyContinue } catch { } }
    try { Get-CimInstance Win32_Process -Filter "Name='msedge.exe'" -ErrorAction SilentlyContinue | Where-Object { $_.CommandLine -like ('*' + $edgeData + '*') } | ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue } } catch { }
    Start-Sleep -Milliseconds 500
    Remove-Item -Recurse -Force $edgeData -ErrorAction SilentlyContinue
    Remove-Item -Force $dump, ($dump + '.err') -ErrorAction SilentlyContinue
  }
}

# ---- report
Write-Host ("Workshop page check (" + (Get-Date -Format 'yyyy-MM-dd HH:mm') + ")")
Write-Host ''
foreach ($row in $rows) {
  if ($row.Pass) { Write-Host ("PASS  " + $row.Name) }
  else { Write-Host ("FAIL  " + $row.Name + $(if ($row.Detail) { "   [" + $row.Detail + "]" } else { '' })) }
}
$failed = @($rows | Where-Object { -not $_.Pass }).Count
Write-Host ''
if ($failed -eq 0) { Write-Host ("ALL PASS (" + $rows.Count + " checks)") } else { Write-Host ("$failed FAILED of " + $rows.Count + " checks. Do not push until every line passes.") }
exit $(if ($failed -eq 0) { 0 } else { 1 })
