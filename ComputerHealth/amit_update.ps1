# amit_update.ps1 - keeps Amit's helper on this computer current, by itself. Plain ASCII on purpose (PowerShell 5.1).
# The helper starts this (hidden, detached) when the Hub asks (/api/helper/update), which the Hub does after sign-in whenever the published
# manifest (amit_helper_manifest.json) says this computer is behind. Nobody has to press anything.
#
# What it does, in this order, and stops at the first problem WITHOUT having changed anything:
#   1. Reads the published manifest (https://ask-amit.github.io/Amit/...), checks it is well formed and that every file name is on the allowed list.
#   2. Compares each file with the installed one (SHA-256). Nothing differs = done.
#   3. WAITS if the person is busy: dictating, a Show Amit window is open, Amit Coder is working, or a Computer Health program test (App Behavior) is running. It never interrupts them.
#      (2.61, Ryan 2026-12-01: Computer Health's ordinary background recording no longer makes the update wait. Just before the swap the updater stops it CLEANLY through the
#      helper (/api/tracking-pause, which sets no "turned off" marker) and the new helper starts it again by itself.)
#   4. Downloads every changed file to a staging folder and checks each one's SHA-256 and size against the manifest.
#   5. Keeps a copy of every file it is about to replace (update_backup).
#   6. Stops the helper, copies the new files in, starts the helper again.
#   7. Waits up to 40 seconds for the new helper to answer with the right version. If it does not, the old files are put back and the helper is started again.
# The result of every run is written to update_result.json (the Hub reads it) and update.log.
param(
    [string]$ManifestUrl = "",     # empty = try the Amit site's two addresses in order (2.63); a value (tests) is used alone
    [string]$InstallDir = "",
    [string]$RunId = "",
    [int]$Port = 8710,
    [switch]$TestMode,         # tests only: no program is stopped or started, file:// addresses are allowed, the health check is a hash check
    [switch]$TestFailHealth    # tests only: pretend the new helper never answered, to prove the roll-back
)
$ErrorActionPreference = 'Stop'
try { [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12 } catch {}

$amitHome = Join-Path $env:LOCALAPPDATA 'AmitComputerHealth'
if (-not $InstallDir) { $InstallDir = Join-Path $amitHome 'Watchers' }
if ($TestMode) { $amitHome = Split-Path $InstallDir -Parent }
$resultPath = Join-Path $amitHome 'update_result.json'
$logPath    = Join-Path $amitHome 'update.log'
$lockPath   = Join-Path $amitHome 'update.lock'
$stageDir   = Join-Path $amitHome 'update_staging'
$backupDir  = Join-Path $amitHome 'update_backup'

# the only files this program may ever write, and only into the install folder (no paths, no other names)
# WHICH FILES MAY BE WRITTEN (changed 2026-11-25, Ryan: every Helper must update itself, missing parts and all). A fixed list of names made old helpers refuse EVERY later release that added a file,
# so they were stuck for good (found: Helper 1.90). Now: any plain program-file name, into the install folder only (no paths), downloaded only from the Amit site and matched to its fingerprint;
# never a person's own settings or records.
$safeName = '^[A-Za-z0-9][A-Za-z0-9_.\-]{0,80}\.(ps1|psm1|cs|html|json|js|bat|txt)$'
$personal = '^(amit_bar|ring_sets|bar_buttons|bar_icons|installed_version|pad_devices|mobile_owner|pad_enabled|preview_versions|update_|device_id|amit_owner|.*config).*'
function Test-AllowedName([string]$n) { return ($n -match $safeName -and -not $n.Contains('..') -and $n -notmatch $personal) }

function Log([string]$m) { try { Add-Content -Path $logPath -Value ((Get-Date -Format 'yyyy-MM-dd HH:mm:ss') + ' ' + $m) } catch {} }
function JsonEsc([string]$s) { if ($null -eq $s) { return '' }; return $s.Replace('\', '\\').Replace('"', '\"').Replace("`r", ' ').Replace("`n", ' ') }
function Write-Result([string]$status, [string]$message, [string]$from, [string]$to) {
    try {
        $j = '{"id":"' + (JsonEsc $RunId) + '","status":"' + $status + '","message":"' + (JsonEsc $message) + '","from":"' + (JsonEsc $from) + '","to":"' + (JsonEsc $to) + '","at":"' + (Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ') + '"}'
        [System.IO.File]::WriteAllText($resultPath, $j, (New-Object System.Text.UTF8Encoding $false))
    } catch {}
    Log ($status + ': ' + $message)
}
function Get-Hash([string]$path) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try { return ([BitConverter]::ToString($sha.ComputeHash([System.IO.File]::ReadAllBytes($path)))).Replace('-', '').ToLowerInvariant() } finally { $sha.Dispose() }
}
function Get-Web([string]$url, [string]$toFile) {
    $u = $url
    if ($u -notlike 'file:*') { $u = $u + $(if ($u.Contains('?')) { '&' } else { '?' }) + 't=' + [DateTime]::UtcNow.Ticks }   # the site's cache must not hand back an old copy
    if ($u -like 'file:*') {      # tests only
        $wc = New-Object System.Net.WebClient
        try { if ($toFile) { $wc.DownloadFile($u, $toFile); return $null } else { return $wc.DownloadString($u) } } finally { $wc.Dispose() }
    }
    # 2.63: EVERY web request has a time limit (it had none, so a blocked or silent address froze the whole update at "Looking at what is published"),
    # and it uses the proxy settings Windows gives programs.
    $req = [System.Net.HttpWebRequest]::Create($u)
    $req.Timeout = 20000; $req.ReadWriteTimeout = 60000; $req.UserAgent = 'AmitUpdater'
    try { $req.Proxy = [System.Net.WebRequest]::GetSystemWebProxy(); $req.Proxy.Credentials = [System.Net.CredentialCache]::DefaultCredentials } catch {}
    $resp = $req.GetResponse()
    try {
        $st = $resp.GetResponseStream()
        if ($toFile) { $fs = [System.IO.File]::Create($toFile); try { $st.CopyTo($fs) } finally { $fs.Dispose() }; return $null }
        $sr = New-Object System.IO.StreamReader($st, [System.Text.Encoding]::UTF8)
        try { return $sr.ReadToEnd() } finally { $sr.Dispose() }
    } finally { $resp.Close() }
}
function Get-Json([string]$url) { try { $wc = New-Object System.Net.WebClient; $t = $wc.DownloadString($url); $wc.Dispose(); return ($t | ConvertFrom-Json) } catch { return $null } }
function Test-BehaviorRunning {
    # a Computer Health App Behavior test is something the person started on purpose for one program: stopping it would throw that test away, so it still makes the update wait
    try { return (@(Get-CimInstance Win32_Process -Filter "Name='powershell.exe'" -ErrorAction Stop | Where-Object { $_.CommandLine -like '*app_behavior_watcher.ps1*' }).Count -gt 0) } catch { return $false }
}
function Stop-Bridge {
    Get-CimInstance Win32_Process -Filter "Name='msedge.exe'" -ErrorAction SilentlyContinue | Where-Object { $_.CommandLine -like '*whisper_profile*' } | ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
    Get-CimInstance Win32_Process -Filter "Name='powershell.exe'" -ErrorAction SilentlyContinue | Where-Object { $_.ProcessId -ne $PID -and $_.CommandLine -like '*amit_bridge_server.ps1*' } | ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
}
function Start-Bridge {
    Start-Process -FilePath "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe" -ArgumentList '-NoProfile','-ExecutionPolicy','Bypass','-File',(Join-Path $InstallDir 'amit_bridge_server.ps1') -WindowStyle Hidden
}

$fromVer = ''; $toVer = ''
$gotLock = $false
try {
    # one update at a time
    if (Test-Path $lockPath) {
        # 2.63: a frozen earlier update must never block every later press (it did, for 20 minutes). The lock holds the running update's process number.
        $lockAge = ((Get-Date) - (Get-Item $lockPath).LastWriteTime).TotalMinutes
        $holder = 0; try { $holder = [int](Get-Content $lockPath -Raw -ErrorAction Stop).Trim() } catch {}
        $alive = $false
        if ($holder -gt 0 -and $holder -ne $PID) { try { $hp = Get-Process -Id $holder -ErrorAction Stop; $alive = ($hp.ProcessName -like 'powershell*') } catch {} }
        if ($alive -and $lockAge -lt 4) { Write-Result 'postponed' 'Another update is already in progress on this computer. Wait a minute and press the button again.' '' ''; exit 0 }
        if ($alive) { Log ('an earlier update has been stuck for ' + [int]$lockAge + ' minutes: ending it and taking over'); try { Stop-Process -Id $holder -Force -ErrorAction Stop } catch {} }
        else { Log 'the lock was left by an update that is no longer running: taking over' }
    }
    Set-Content -Path $lockPath -Value $PID -Encoding ASCII; $gotLock = $true
    Write-Result 'running' 'Looking at what is published' '' ''

    # 1. the published manifest
    # 2.63: the Amit site has two addresses; try askamit.org first (the Hub reads it), then the other. A computer that can reach only one of them still updates.
    $candidates = if ($ManifestUrl) { @($ManifestUrl) } else { @('https://askamit.org/ComputerHealth/amit_helper_manifest.json', 'https://ask-amit.github.io/Amit/ComputerHealth/amit_helper_manifest.json') }
    $text = $null; $usedUrl = ''
    foreach ($cand in $candidates) {
        try { $text = Get-Web $cand $null; $usedUrl = $cand; Log ('read the published list from ' + $cand); break }
        catch { Log ('could not read the published list from ' + $cand + ': ' + $_.Exception.Message) }
    }
    if (-not $text) { throw "Could not read the published list from either Amit address. Check this computer's internet connection: a firewall, proxy or filter may be blocking askamit.org and ask-amit.github.io." }
    $m = $text | ConvertFrom-Json
    if ($m.manifestFormat -ne 1) { throw 'The published manifest is in a format this helper does not understand.' }
    $toVer = [string]$m.helperVersion
    $baseUrl = [string]$m.baseUrl
    # The Amit site's trusted addresses (2026-11-17: askamit.org added; ask-amit.github.io kept so every computer keeps updating during the move)
    $trustedBases = @('https://askamit.org/','https://www.askamit.org/','https://ask-amit.github.io/Amit/')
    $okBase = (@($trustedBases | Where-Object { $baseUrl.StartsWith($_) }).Count -gt 0) -or ($TestMode -and $baseUrl.StartsWith('file:'))
    if (-not $okBase) { throw 'The published manifest points somewhere that is not the Amit site.' }
    if (-not $baseUrl.EndsWith('/')) { $baseUrl += '/' }
    # 2.63: download from the SAME address the list was read from (the other one may be blocked here), and fall back to the other per file. Both are on the trusted list above.
    $altBase = ''
    if ($usedUrl -like 'https://askamit.org/*') { $baseUrl = 'https://askamit.org/ComputerHealth/'; $altBase = 'https://ask-amit.github.io/Amit/ComputerHealth/' }
    elseif ($usedUrl -like 'https://ask-amit.github.io/*') { $baseUrl = 'https://ask-amit.github.io/Amit/ComputerHealth/'; $altBase = 'https://askamit.org/ComputerHealth/' }
    foreach ($f in $m.files) {
        if (-not (Test-AllowedName ([string]$f.name))) { throw ('The manifest names a file this helper never updates: ' + $f.name) }
        if (([string]$f.sha256) -notmatch '^[0-9a-f]{64}$') { throw ('The manifest has no usable fingerprint for ' + $f.name) }
    }

    # 2. what differs
    $todo = @()
    foreach ($f in $m.files) {
        $p = Join-Path $InstallDir $f.name
        if (-not (Test-Path $p) -or (Get-Hash $p) -ne [string]$f.sha256) { $todo += $f }
    }
    $csPath = Join-Path $InstallDir 'amit_whisper.cs'
    if (Test-Path $csPath) { $mm = [regex]::Match([System.IO.File]::ReadAllText($csPath), 'public const string Version = "([0-9.]+)"'); if ($mm.Success) { $fromVer = $mm.Groups[1].Value } }
    # NEVER GO BACKWARDS (2026-11-04): a computer that already runs a NEWER helper than the published one (the developer's own work, or a newer install) is left alone.
    # Seen in real use: the version on Ryan's computer was replaced by the older published one because its files merely "differed" from the published ones.
    try { if ($fromVer -and $toVer -and ([version]$fromVer) -gt ([version]$toVer)) { Write-Result 'current' ('This computer runs version ' + $fromVer + ', which is newer than the published ' + $toVer + ': nothing is replaced') $fromVer $toVer; exit 0 } } catch {}
    # 2.74 (2026-12-02): the files can already be the new ones while the RUNNING program is still the old one (files copied by hand, a half-finished update, a crash-restart).
    # "Already the current version" was then a lie: the button said up to date and nothing ever restarted. If the running version is older than the published one, restart onto the files.
    if ($todo.Count -eq 0) {
        $runVer = ''
        if (-not $TestMode) { $rs = Get-Json ("http://localhost:$Port/api/whisper/status"); if ($rs) { $runVer = [string]$rs.version } }
        $restartOnly = $false
        try { if ($runVer -and $toVer -and ([version]$runVer) -lt ([version]$toVer)) { $restartOnly = $true } } catch {}
        if (-not $restartOnly) { Write-Result 'current' 'Already the current version' $fromVer $toVer; exit 0 }
        $fromVer = $runVer
        Log ('the files are already version ' + $toVer + ' but the running helper is ' + $runVer + ': restarting it onto the files')
    }
    else { Log ('differing files: ' + (($todo | ForEach-Object { $_.name }) -join ', ')) }

    # 3. never interrupt the person
    if (-not $TestMode) {
        $waited = 0; $busy = ''; $pauseTracking = $false
        while ($true) {
            $busy = ''; $pauseTracking = $false
            $st = Get-Json ("http://localhost:$Port/api/whisper/status")
            if ($st) {
                if ($st.state -ne 'idle') { $busy = 'Amit is being used right now' }
                elseif ($st.editors -gt 0) { $busy = 'a Show Amit window is open' }
            }
            if (-not $busy) { try { $ce = Get-Content (Join-Path $env:LOCALAPPDATA 'AmitComputerHealth\AmitCoder\engine.json') -Raw -ErrorAction Stop | ConvertFrom-Json; if ($ce.busy -eq $true -and ([DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds() - [int64]$ce.at) -lt 15000) { $busy = 'Amit Coder is working on a job' } } catch {} }
            $tr = Get-Json ("http://localhost:$Port/api/tracker-status")
            if (-not $busy -and $tr -and $tr.running -eq $true) {
                if (Test-BehaviorRunning) { $busy = 'a Computer Health program test (App Behavior) is running' }
                else { $pauseTracking = $true }     # 2.61: ordinary background recording does not make the update wait; it is stopped cleanly below and starts again by itself
            }
            if (-not $busy) { break }
            if ($waited -ge 120) { Write-Result 'postponed' ('The update to version ' + $toVer + ' is ready and waits for you to finish: ' + $busy) $fromVer $toVer; exit 0 }
            Start-Sleep -Seconds 10; $waited += 10
        }
    }

    # 4. download and check everything BEFORE touching anything
    Write-Result 'running' ('Downloading version ' + $toVer) $fromVer $toVer
    if (Test-Path $stageDir) { Remove-Item $stageDir -Recurse -Force }
    New-Item -ItemType Directory -Path $stageDir -Force | Out-Null
    foreach ($f in $todo) {
        $dest = Join-Path $stageDir $f.name
        try { [void](Get-Web ($baseUrl + $f.name) $dest) }
        catch { if ($altBase) { Log ('download of ' + $f.name + ' failed from ' + $baseUrl + ' (' + $_.Exception.Message + '); trying the other address'); [void](Get-Web ($altBase + $f.name) $dest) } else { throw } }
        $len = (Get-Item $dest).Length
        if ($f.bytes -and $len -ne [int64]$f.bytes) { throw ('Downloaded ' + $f.name + ' is the wrong size.') }
        if ((Get-Hash $dest) -ne [string]$f.sha256) { throw ('Downloaded ' + $f.name + ' does not match its fingerprint.') }
    }

    # 5. keep what is about to be replaced
    if (Test-Path $backupDir) { Remove-Item $backupDir -Recurse -Force }
    New-Item -ItemType Directory -Path $backupDir -Force | Out-Null
    $had = @{}
    foreach ($f in $todo) {
        $p = Join-Path $InstallDir $f.name
        if (Test-Path $p) { Copy-Item $p (Join-Path $backupDir $f.name) -Force; $had[$f.name] = $true } else { $had[$f.name] = $false }
    }

    # 5a. (2.64) hand the mouse and keyboard back cleanly if they are on another computer: the swap restarts this helper, and the other computer must never be left waiting for it
    if (-not $TestMode) {
        try { Invoke-RestMethod -Uri ("http://localhost:$Port/api/cross/do") -Method Post -Body '{"action":"handback"}' -ContentType 'text/plain' -TimeoutSec 6 -ErrorAction Stop | Out-Null; Log 'mouse and keyboard handed back before the restart'; Start-Sleep -Milliseconds 900 }
        catch { Log ('hand-back not needed or not available: ' + $_.Exception.Message) }
    }

    # 5b. (2.61) Computer Health's background recording is running: stop it cleanly now (its watchers save the finished session), so nothing is cut off by the swap.
    #     It sets no "turned off" marker, so the new helper starts it again by itself. If this helper is too old to have the route, carry on: the swap leaves the recorders alone either way.
    if (-not $TestMode -and $pauseTracking) {
        Write-Result 'running' 'Pausing Computer Health for a moment (it starts again by itself)' $fromVer $toVer
        try { $pr = Invoke-RestMethod -Uri ("http://localhost:$Port/api/tracking-pause") -Method Post -Body '' -TimeoutSec 40 -ErrorAction Stop; Log ('Computer Health paused: ' + ($pr | ConvertTo-Json -Compress)) }
        catch { Log ('Computer Health could not be paused (' + $_.Exception.Message + '); carrying on') }
    }

    # 6. swap (this program replaces itself last)
    Write-Result 'running' ('Installing version ' + $toVer) $fromVer $toVer
    if (-not $TestMode) { Stop-Bridge; Start-Sleep -Seconds 2 }
    $order = @($todo | Where-Object { $_.name -ne 'amit_update.ps1' }) + @($todo | Where-Object { $_.name -eq 'amit_update.ps1' })
    foreach ($f in $order) { Copy-Item (Join-Path $stageDir $f.name) (Join-Path $InstallDir $f.name) -Force }
    if (-not $TestMode) { Stop-Bridge; Start-Bridge }

    # 7. is the new helper really working?
    $healthy = $false
    if ($TestMode) {
        $healthy = -not $TestFailHealth
        if ($healthy) { foreach ($f in $m.files) { if ((Get-Hash (Join-Path $InstallDir $f.name)) -ne [string]$f.sha256) { $healthy = $false } } }
    } else {
        $t0 = Get-Date
        while (((Get-Date) - $t0).TotalSeconds -lt 40) {
            Start-Sleep -Seconds 3
            $s2 = Get-Json ("http://localhost:$Port/api/whisper/status")
            if ($s2 -and [string]$s2.version -eq $toVer) { $healthy = $true; break }
        }
    }
    if ($healthy) {
        Write-Result 'ok' ('Updated to version ' + $toVer) $fromVer $toVer
        try { Remove-Item $stageDir -Recurse -Force -ErrorAction SilentlyContinue } catch {}
        exit 0
    }

    # roll back
    Log 'the new helper did not answer correctly: putting the old files back'
    if (-not $TestMode) { Stop-Bridge; Start-Sleep -Seconds 2 }
    foreach ($f in $todo) {
        $p = Join-Path $InstallDir $f.name
        if ($had[$f.name]) { Copy-Item (Join-Path $backupDir $f.name) $p -Force } elseif (Test-Path $p) { Remove-Item $p -Force }
    }
    if (-not $TestMode) { Start-Bridge }
    Write-Result 'failed' ('Version ' + $toVer + ' did not start correctly, so the previous version was put back. Nothing was lost.') $fromVer $toVer
}
catch {
    Write-Result 'failed' ('The update did not go ahead and nothing was changed: ' + $_.Exception.Message) $fromVer $toVer
}
finally {
    if ($gotLock) { try { Remove-Item $lockPath -Force -ErrorAction SilentlyContinue } catch {} }
}
