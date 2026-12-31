# Amit Computer Health - Local Bridge Server
# Version v1.20 (2026-11-22, Ryan): imported button icons: /api/icons/save (a small PNG kept as icons\<id>.png, the button's icon field holds img:<id>) and /api/icons/get.
# Version v1.19 (2026-11-18, Ryan): /api/menu/open passes ?origin= to the Helper (Helper 2.11: Show Amit sends its picture back to the chat that opened it).
# Version v1.18 (2026-11-17, Ryan): THE NEW HOME ADDRESS. One list of the Amit site's addresses ($AmitSiteOrigins, top of the handler): askamit.org, www.askamit.org
#   and ask-amit.github.io. The five Amit Preview origin checks and the hardware-sensor download check use it, so pages served from the new domain are not refused.
# Version v1.17 (2026-11-15, Ryan): THE HANDLER IS PARSED ONCE. Every request used to re-parse the whole 3000-line handler (it was passed to the worker as text), so a page calling 8 times a second made this program churn hundreds of MB a second and its memory pauses froze the mouse hook inside the same process (a jerky pointer, "Mouse hook stopped answering"). The handler now lives as one function (Invoke-AmitBridgeHandler) in the pool's runspaces and each request calls it by name. Also a request counter: more than 240 calls in a minute writes the busiest routes and the calling page to bridge_requests.log.
# Version v1.16 (2026-11-15, Ryan): APP CRASH CAPTURE. At every start the bridge makes sure the small Windows task "Amit crash catcher" exists (no administrator rights: it only reads logs): every 5 minutes, hidden, it runs amit_appcrash.ps1 -AcTask, which writes an evidence package (data\appcrash\) for any program that crashed or hung and notes when this Helper stops answering. It runs whether or not Watch mode is on; Watch mode only adds the detailed trace to the package. The one-time sensor permission also switches on Windows crash dumps for the Amit programs (a Windows setting that needs the administrator OK given there once). Card wording updated to say so.
# Version v1.15 (2026-11-14, Ryan): new route /api/crash-notice (GET = "we noticed a Windows crash" for the Hub's pop-up, POST ?ack=<id> = answered); amit_crash_check.ps1 v1.01 writes the notice at every start after an unclean shutdown, Watch mode or not.
# Version v1.14 (2026-11-14, Ryan): WATCH MODE. New route /api/watch-mode (GET = state, POST ?on=1|0 = switch). While it is on there is NO idle stop (the timer and /api/idle-stop both stand down), the recorder keeps a permanent daily trace (resource_watcher.ps1 v1.02), and at every start of this bridge amit_crash_check.ps1 runs: after an unclean shutdown it packages the trace + Windows events into data\pending\zcrash_*.json for the Hub / Computer Health page to save. /api/pending-session-done accepts those file names.
# Version v1.13 (2026-10-31): new routes /amit-icon-whisper.ico and /amit-icon-read.ico (each part of Amit has its own icon; same circle and ring, only the symbol changes).
# Version v1.10 (2026-10-30)
# v1.10: new route /amit-icon.ico (the Amit icon for the offline Amit Live page).
# v1.09 (2026-10-30) - first numbered version was v1.01 (baseline v1.00 = everything before).
# v1.09: new route /amit-live-offline: the page the Amit Live window shows when there is no internet (served from AmitWhisper.OfflinePage()).
# v1.12: TALK (the fourth choice in the Amit Live ring, a see-through speaker that reads aloud what the person selects): new routes /talk (the speaking page, amit_talk.html), /api/talk/wait, /api/talk/event, /api/talk/voice (the person's saved voice, copied here by the Amit pages; Amit site only). Talk traffic does not count as "page contact" for the idle stop.
# v1.11: new routes /api/showamit/pending and /api/showamit/pending.png: the shot the Show Amit button just handed over, for the Amit Live window to post into the person's Ask Amit chat (Amit site only).
# v1.08: new read-only route /api/health-snapshot (processor, memory, main drive, uptime, three biggest memory users) for the Computer Health tab of the Amit Live window.
# v1.07: no personal path is written into the program any more: the AmitInbox folder and the owner-only credentials path are built from the signed-in Windows user's own profile folder ($env:USERPROFILE) instead of one fixed user name (found while preparing the public Verify It page; same result on the original computer, correct on every other).
# v1.06: Whisper mode settings routes grew: /api/whisper/settings now also takes ready= (how long the listening window stays ready) and textonly= (only type into a text box),
# and there are /api/whisper/open-hub and /api/whisper/test-overlay (all token-protected like the rest).
# v1.05: WHISPER MODE (Ryan: hold a mouse button anywhere, speak, let go, and the words are typed where the cursor is). The code is
# amit_whisper.cs (compiled here with Add-Type, so it is part of this one shared agent, not a new program or port) and the listening
# page amit_whisper.html (served at /whisper). New routes: /whisper, /api/whisper/wait|event|status|settings|learn. Whisper traffic does
# not count as "page contact" for the idle stop. AMIT_BRIDGE_PORT overrides the port (testing); AMIT_WHISPER_DISABLE=1 skips Whisper mode.
# v1.04: the idle stop asks itself once every 10 minutes while idle, not once a minute forever.
# v1.03: MEMORY (Ryan: the monitor grew all day until it used up his RAM). A full garbage collection about once a
# minute, one reusable self-call client, and a 4-HOUR RESTART OF THE MONITOR: after 4 hours of tracking the bridge
# stops the three watchers cleanly (each writes its finished-session file to data\pending, which the Hub saves to the
# database), then starts fresh ones - the tray ignores that short gap (%TEMP%\amit_rotate.flag). Also: stale idle/rotate
# markers are cleared when the bridge starts, and the resume after an idle stop no longer depends on the marker file.
# v1.01: CPU/pile-up fixes - direct file-tail read, fast JSON escaping, cheap process-status check, in-flight
# cap (16) and a 180-second reaper for stuck handlers.
# v1.02: IDLE STOP (Ryan: nothing should keep running when nothing is using it) - after 10 minutes with no
# page contact (a request carrying a browser Origin header) the three monitor watchers are stopped quietly
# (no "turned off on purpose" flag, no dashboard tab, sensor reader left alone so no UAC on return) and the
# tray icon exits; the next page contact starts tracking again and brings the tray back.
# Each push of this file bumps this number by 0.01.
# Serves the dashboard HTML and exposes local watcher data/controls over HTTP
# so a browser page (which cannot see the filesystem or processes directly)
# can read tracker output and push events to Supabase.
#
# Each request is handled on its own runspace. This matters because a client
# that times out mid-request can leave the server-side connection half-open,
# and a naive single-threaded accept loop would then hang on every request
# after that one forever. Concurrent handling means one stuck connection
# never blocks the rest.
#
# Run this, then open http://localhost:8710/ in a browser.

$port = 8710
if ($env:AMIT_BRIDGE_PORT -match '^\d+$') { $port = [int]$env:AMIT_BRIDGE_PORT }
$watcherDir = if ($PSScriptRoot) { $PSScriptRoot } else { Split-Path -Parent $MyInvocation.MyCommand.Path }
$dashboardPath = "$watcherDir\ComputerHealth_Dashboard.html"
$deviceIdFile = "$watcherDir\device_id.txt"

# Device identity is the SMBIOS UUID - a hardware-level identifier present on
# virtually every modern PC (this is what IT asset-management tools use for
# hardware fingerprinting). This matters because it survives a full reinstall
# of this software: a locally-generated random ID stored in a file would be
# lost and regenerated on reinstall, orphaning that computer's entire history
# in Supabase. The SMBIOS UUID is the same value for as long as the physical
# hardware exists, regardless of what happens to our files.
#
# BIOS serial number was tested and rejected - on custom-built desktops
# (confirmed on this machine) it's frequently just the placeholder text
# "To be filled by O.E.M.", since board makers often don't populate that
# field outside of prebuilt OEM systems. SMBIOS UUID is far more reliably
# populated on DIY builds.
try {
    $smbiosUuid = (Get-CimInstance Win32_ComputerSystemProduct -ErrorAction Stop).UUID
} catch { $smbiosUuid = $null }

if ($smbiosUuid -and $smbiosUuid -ne "00000000-0000-0000-0000-000000000000") {
    $deviceId = $smbiosUuid
    # Keep the file in sync for reference/debugging, but it's no longer the
    # source of truth - the hardware UUID is.
    $smbiosUuid | Set-Content -Path $deviceIdFile -Encoding utf8
} else {
    # Fallback only for the rare system where SMBIOS UUID genuinely isn't
    # available - a locally-generated ID, same as before.
    if (-not (Test-Path $deviceIdFile)) {
        [guid]::NewGuid().ToString() | Set-Content -Path $deviceIdFile -Encoding utf8
    }
    $deviceId = (Get-Content $deviceIdFile -Raw).Trim()
}
$deviceName = $env:COMPUTERNAME

$listener = New-Object System.Net.HttpListener
$listener.Prefixes.Add("http://localhost:$port/")
try {
    $listener.Start()
} catch {
    Write-Host "Could not bind to port $port - it may already be in use. Error: $($_.Exception.Message)"
    exit 1
}

Write-Host "Amit Computer Health bridge server running at http://localhost:$port/"
Write-Host "Device ID: $deviceId  |  Device Name: $deviceName"
Write-Host "Press Ctrl+C to stop."

# ---- Whisper mode (v1.05): the mouse watcher, the live-words box and the typing, all inside this process ----
# Compiled from amit_whisper.cs next to this script. If anything fails here the rest of the bridge is untouched.
try {
    $whisperCs = Join-Path $watcherDir "amit_whisper.cs"
    if (-not $env:AMIT_WHISPER_DISABLE -and (Test-Path $whisperCs)) {
        Add-Type -Path $whisperCs -ReferencedAssemblies System.Windows.Forms,System.Drawing,UIAutomationClient,UIAutomationTypes,WindowsBase -ErrorAction Stop
        [AmitWhisper]::Start($watcherDir, $port)
        Write-Host "Whisper mode started (hold the chosen mouse button, speak, let go)."
    }
} catch {
    Write-Host "Whisper mode could not start: $($_.Exception.Message)"
}

# ---- Mouse and keyboard across two computers (the crossing engine, 2026-12-01, Ryan). Compiled on its OWN so a fault in it can never stop Whisper or the rest of the bridge.
# OFF until the person switches it on (Hub > My computers). The engine only speaks to computers it was paired with. Routes: /api/cross/status and /api/cross/do.
try {
    $crossCs = Join-Path $watcherDir "amit_cross.cs"
    if (-not $env:AMIT_CROSS_DISABLE -and (Test-Path $crossCs)) {
        Add-Type -Path $crossCs -ReferencedAssemblies System.Windows.Forms,System.Drawing -ErrorAction Stop
        [AmitCross]::StartEngine()
        Write-Host "Crossing engine ready (off until switched on in the Hub)."
    }
} catch {
    Write-Host "Crossing engine could not start: $($_.Exception.Message)"
}

# Idle/rotate markers only mean something inside ONE bridge run (the timers they belong to live in memory). Files in the
# temp folder survive a restart of the computer, so a leftover marker from an earlier run is cleared here (v1.03).
try { Remove-Item "$env:TEMP\amit_idle_stop.flag" -ErrorAction SilentlyContinue } catch {}   # 2.61: the monitor-restart marker is NOT cleared here (the tray would see a gap and give up); the auto-start below removes it once recording runs again

# WATCH MODE crash check (v1.14, 2026-11-14, Ryan): the first thing that happens at sign-in. A hidden script that does nothing unless
# Watch mode is on AND Windows logged an unclean shutdown for this start; then it packages the recorded trace and opens Computer Health once.
try {
    $crashCheckPath = Join-Path $watcherDir "amit_crash_check.ps1"
    if (Test-Path $crashCheckPath) {
        Start-Process -FilePath "powershell.exe" -ArgumentList "-NoProfile", "-ExecutionPolicy", "Bypass", "-WindowStyle", "Hidden", "-File", ('"' + $crashCheckPath + '"') -WindowStyle Hidden
    }
} catch {}

# APP CRASH CAPTURE (v1.16, 2026-11-15, Ryan): make sure the "Amit crash catcher" task exists. It is a plain per-user Windows task (no administrator rights,
# it only reads logs) that runs amit_appcrash.ps1 -AcTask every 5 minutes through conhost --headless (no window), independent of this bridge, so a crash of
# THIS program is still noticed. Done by a separate hidden PowerShell so starting the bridge never waits. Safe to repeat: nothing changes if the task is right.
try {
    $acCatchPath = Join-Path $watcherDir "amit_appcrash.ps1"
    if ((Test-Path $acCatchPath) -and -not $env:AMIT_BRIDGE_PORT) {   # a test bridge on a test port never touches the real Windows task
        $acCatchScript = @'
$ErrorActionPreference = 'Stop'
try {
    $name = 'Amit crash catcher'
    $script = '__PATH__'
    $arg = '--headless powershell.exe -NoProfile -ExecutionPolicy Bypass -File "' + $script + '" -AcTask'
    $t = Get-ScheduledTask -TaskName $name -ErrorAction SilentlyContinue
    if ($t -and $t.Actions[0].Arguments -eq $arg -and $t.Actions[0].Execute -like '*conhost.exe') { exit 0 }
    $a = New-ScheduledTaskAction -Execute (Join-Path $env:SystemRoot 'System32\conhost.exe') -Argument $arg
    $who = $env:USERDOMAIN + '\' + $env:USERNAME
    $tr = New-ScheduledTaskTrigger -AtLogOn -User $who
    $tr.Repetition = (New-ScheduledTaskTrigger -Once -At (Get-Date) -RepetitionInterval (New-TimeSpan -Minutes 5) -RepetitionDuration (New-TimeSpan -Days 3650)).Repetition
    $p = New-ScheduledTaskPrincipal -UserId $who -LogonType Interactive -RunLevel Limited
    $s = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -StartWhenAvailable -ExecutionTimeLimit (New-TimeSpan -Minutes 3) -MultipleInstances IgnoreNew
    Register-ScheduledTask -TaskName $name -Action $a -Trigger $tr -Principal $p -Settings $s -Description 'Notes when an Amit program or any other program crashes or hangs, and keeps the evidence to find out why. Reads Windows logs and Amit logs on this computer only; nothing is sent anywhere.' -Force | Out-Null
    Start-ScheduledTask -TaskName $name
} catch {}
'@
        $acCatchScript = $acCatchScript.Replace('__PATH__', $acCatchPath.Replace("'", "''"))
        $acCatchEnc = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($acCatchScript))
        Start-Process -FilePath "powershell.exe" -ArgumentList "-NoProfile", "-ExecutionPolicy", "Bypass", "-WindowStyle", "Hidden", "-EncodedCommand", $acCatchEnc -WindowStyle Hidden
    }
} catch {}

# ── Amit Mobile listener — auto-start (2026-09-05) ──
# Per root CLAUDE.md's SINGLE LOCAL CONNECTION STANDARD: Amit Mobile's
# "desktop is thinking and replying" capability does NOT get its own
# separate server/port/install. It is a companion watcher script
# (amit_mobile_watcher.ps1, same folder) launched the same way this
# bridge already launches activity_watcher2.ps1/resource_watcher.ps1/
# diagnostics_watcher.ps1 — a hidden background PowerShell process.
# Unlike those three (which only start when someone clicks "Start
# Tracking" on the dashboard), this one starts the moment the shared
# bridge itself starts, because Ryan's stated intent is "Amit's
# listening all day long" independent of whether the diagnostics
# tracker is running. If this bridge is running, Amit Mobile is
# listening. Nothing else to start by hand.
$amitMobileStopFlag = "$env:TEMP\amit_mobile_stop.flag"
# THE HELPER KEEPS ITSELF CURRENT (2026-11-25, Ryan): a small hidden loop runs the updater 90 seconds after this program starts and every 6 hours, whether or not anyone opens the Hub.
# The updater replaces only what is missing or different, never goes backwards, never interrupts a person who is busy, and puts the old files back if the new ones do not start.
try {
    $selfUpdater = Join-Path $watcherDir 'amit_update.ps1'
    if ((Test-Path $selfUpdater) -and -not $env:AMIT_NO_SELF_UPDATE -and ($watcherDir -like (Join-Path $env:LOCALAPPDATA 'AmitComputerHealth') + '*')) {
        $loop = "`$parent = " + $PID + "; Start-Sleep -Seconds 90; while (Get-Process -Id `$parent -ErrorAction SilentlyContinue) { & powershell.exe -NoProfile -ExecutionPolicy Bypass -File '" + $selfUpdater.Replace("'", "''") + "'; `$until = (Get-Date).AddHours(6); while ((Get-Date) -lt `$until -and (Get-Process -Id `$parent -ErrorAction SilentlyContinue)) { Start-Sleep -Seconds 60 } }"
        Start-Process powershell.exe -ArgumentList ('-NoProfile -ExecutionPolicy Bypass -EncodedCommand ' + [Convert]::ToBase64String([System.Text.Encoding]::Unicode.GetBytes($loop))) -WindowStyle Hidden
    }
} catch { Write-Host ('self-update check could not start: ' + $_.Exception.Message) }

$amitMobileWatcherPath = Join-Path $watcherDir "amit_mobile_watcher.ps1"
try { Remove-Item $amitMobileStopFlag -ErrorAction SilentlyContinue } catch {}
$alreadyRunning = Get-WmiObject Win32_Process -ErrorAction SilentlyContinue |
    Where-Object { $_.CommandLine -like "*amit_mobile_watcher.ps1*" } | Select-Object -First 1
if (-not $alreadyRunning -and (Test-Path $amitMobileWatcherPath)) {
    try {
        Start-Process powershell.exe -ArgumentList "-NoProfile -ExecutionPolicy Bypass -File `"$amitMobileWatcherPath`"" -WindowStyle Hidden -ErrorAction Stop
        Write-Host "Amit Mobile listener started (see amit_mobile_watcher.ps1) - replies to phone captures will be answered automatically."
    } catch {
        Write-Host "Amit Mobile listener could not be started: $($_.Exception.Message)"
    }
} elseif ($alreadyRunning) {
    Write-Host "Amit Mobile listener already running."
}

# ── Ask Amit answering computer (AmitChat\amit_ask_watcher.js) — auto-start (2026-10-18, Ryan's request) ──
# Same idea as the Amit Mobile listener above: the moment the shared bridge starts, Amit's answering computer starts with it, so the "Amit
# Tracker" desktop shortcut (which starts this bridge) brings up everything in one double-click. It needs ask_watcher.json, which the watcher
# itself writes the first time it runs on this computer (so a computer that never ran it simply skips this). Started hidden, never twice.
$askCfgPath = "$env:LOCALAPPDATA\AmitComputerHealth\ask_watcher.json"
try {
    $askRunning = Get-WmiObject Win32_Process -Filter "Name='node.exe'" -ErrorAction SilentlyContinue |
        Where-Object { $_.CommandLine -like "*amit_ask_watcher.js*" } | Select-Object -First 1
    if (-not $askRunning -and (Test-Path $askCfgPath)) {
        $askCfg = Get-Content $askCfgPath -Raw -Encoding UTF8 | ConvertFrom-Json
        $askNode = if ($askCfg.node -and (Test-Path $askCfg.node)) { $askCfg.node } else { "node" }
        $askHome = "$env:LOCALAPPDATA\AmitComputerHealth"
        $askCmd = "cmd.exe /c `"cd /d `"$($askCfg.dir)`" && `"$askNode`" amit_ask_watcher.js >> `"$askHome\ask_watcher.log`" 2>&1`""
        $askStartup = New-CimInstance -ClassName Win32_ProcessStartup -ClientOnly -Property @{ ShowWindow = [uint16]0 }
        $askRes = Invoke-CimMethod -ClassName Win32_Process -MethodName Create -Arguments @{ CommandLine = $askCmd; CurrentDirectory = [string]$askCfg.dir; ProcessStartupInformation = $askStartup }
        if ($askRes.ReturnValue -eq 0) { Write-Host "Ask Amit answering computer started (AmitChat\amit_ask_watcher.js)." }
    } elseif ($askRunning) {
        Write-Host "Ask Amit answering computer already running."
    }
} catch {
    Write-Host "Ask Amit answering computer could not be started: $($_.Exception.Message)"
}

# ── Performance tracking — auto-start by default (2026-09-05) ──
# Per AmitMobile's "Connect Amit" design (AmitMobile\CLAUDE.md): when the
# bridge is running, BOTH the Amit Mobile phone listener (above) AND
# performance tracking (resource/diagnostics/activity watchers - NOT app-behavior:
# that one starts only when someone presses Start Watching for a specific app,
# via /api/start-behavior, never automatically; comment corrected 2026-10-23),
# started today via the existing Start-Tracking() function / the dashboard's
# Start Tracking button / the /api/start-tracking endpoint) should be ON by
# default, together, as one switch - not two separate things a person has
# to remember to turn on. This block does NOT duplicate Start-Tracking()'s
# logic and does NOT touch /api/start-tracking or /api/stop-tracking's own
# behavior below - it just calls that exact same endpoint itself, once, a
# couple seconds after the bridge is up and actually accepting connections
# (calling it synchronously here, before the accept loop below has started,
# would hang forever waiting on its own listener).
#
# A small sticky flag file is what makes "off" actually stick across a
# restart: /api/stop-tracking (below) creates it, /api/start-tracking
# (below) removes it. If the flag is present, this auto-start is skipped -
# the existing dashboard Start/Stop Tracking buttons are the only UI that
# ever needs to exist for this; no new UI was built for it here.
$amitTrackingDisabledFlag = "$env:TEMP\amit_tracking_disabled.flag"
if (-not (Test-Path $amitTrackingDisabledFlag)) {
    try {
        $autoStartCmd = "Start-Sleep -Seconds 2; try { Invoke-RestMethod -Uri 'http://localhost:$port/api/start-tracking' -Method Get -TimeoutSec 25 -ErrorAction Stop | Out-Null } catch {}; try { Remove-Item -LiteralPath '$env:TEMP\amit_rotate.flag' -ErrorAction SilentlyContinue } catch {}; try { Invoke-RestMethod -Uri 'http://localhost:$port/api/sensors/card-open?logon=1' -Method Get -TimeoutSec 15 -ErrorAction Stop | Out-Null } catch {}"
        Start-Process powershell.exe -ArgumentList "-NoProfile -WindowStyle Hidden -Command `"$autoStartCmd`"" -WindowStyle Hidden -ErrorAction Stop
        Write-Host "Performance tracking will auto-start (default) in a couple seconds - use Stop Tracking in the dashboard to turn it off (stays off across restarts until Start Tracking is used again)."
    } catch {
        Write-Host "Could not schedule auto-start of performance tracking: $($_.Exception.Message)"
    }
} else {
    try { Remove-Item "$env:TEMP\amit_rotate.flag" -ErrorAction SilentlyContinue } catch {}
    Write-Host "Performance tracking auto-start is currently OFF (previously stopped via the dashboard) - use Start Tracking to turn it back on."
}

$handlerScript = {
    param($context, $watcherDir, $dashboardPath, $deviceId, $deviceName, $bridgeState)

    # THE AMIT SITE'S ADDRESSES (2026-11-17, v1.18): askamit.org is the new home; ask-amit.github.io stays trusted during the move. Add or retire an address HERE only
    # (it must match AmitSiteOrigins in amit_whisper.cs and the trusted list in amit_update.ps1).
    $AmitSiteOrigins = @('https://askamit.org','https://www.askamit.org','https://ask-amit.github.io')

    # Amit Helper bar (2026-11-01, Ryan): the Hub (which holds the login) sends the person's WHOLE bar down; this checks it against the safe step list and writes the
    # file the bar reads (amit_bar.json). The bar reloads by itself when the file changes. Every call replaces the whole file, so nothing old survives a delete.
    # Parsed with .NET's JavaScriptSerializer and written by hand: ConvertTo-Json/ConvertFrom-Json can hang on a cold runspace (see ConvertTo-JsonString below).
    function Write-AmitBarConfig([string]$Body, [string]$Path) {
        $safe = @('open_app','open_url','open_program','play_music','speak','ask_amit','wait','open_file','audio','print','preview','preview_rules','menu','winact','run_script')   # preview and preview_rules: the Amit Preview button (2026-11-07); menu: Open a menu (2026-11-08); winact: a named Windows action by id (2026-11-16); run_script: a custom script button, the text is the button id (2026-11-24)
        $kinds = @('app','web','music','program','multi','ask')
        $fnFail = { param($m) return @{ ok = $false; error = $m } }
        $fnGet = { param($d, $k) if ($d -is [System.Collections.IDictionary] -and $d.ContainsKey($k)) { return $d[$k] } else { return $null } }
        $fnQuote = { param($s) if ($null -eq $s) { return 'null' }; return '"' + ([string]$s).Replace('\', '\\').Replace('"', '\"').Replace("`r", '\r').Replace("`n", '\n').Replace("`t", '\t') + '"' }
        $fnBool = { param($v) if ($v) { return 'true' } else { return 'false' } }
        Add-Type -AssemblyName System.Web.Extensions -ErrorAction SilentlyContinue
        $js = New-Object System.Web.Script.Serialization.JavaScriptSerializer
        $js.MaxJsonLength = 4000000
        try { $in = $js.DeserializeObject($Body) } catch { return (& $fnFail 'not readable') }
        $pl = & $fnGet $in 'profiles'
        if ($null -eq $pl) { return (& $fnFail 'no profiles') }
        $profs = @($pl)
        if ($profs.Count -lt 1 -or $profs.Count -gt 30) { return (& $fnFail 'a bar needs 1 to 30 profiles') }
        $old = $null
        if (Test-Path $Path) { try { $old = $js.DeserializeObject([System.IO.File]::ReadAllText($Path)) } catch { $old = $null } }
        $names = New-Object System.Collections.ArrayList
        $profJson = New-Object System.Collections.ArrayList
        $nBtn = 0; $missing = 0
        foreach ($p in $profs) {
            $pn = [string](& $fnGet $p 'name')
            if ([string]::IsNullOrWhiteSpace($pn) -or $pn.Length -gt 24) { return (& $fnFail 'a profile name is missing or too long') }
            $btnJson = New-Object System.Collections.ArrayList
            $bl = & $fnGet $p 'buttons'
            if ($null -ne $bl) { foreach ($b in @($bl)) {
                $bn = [string](& $fnGet $b 'name'); $bk = [string](& $fnGet $b 'kind'); $sl = @(& $fnGet $b 'steps')
                if ([string]::IsNullOrWhiteSpace($bn) -or $bn.Length -gt 24 -or $kinds -notcontains $bk -or $sl.Count -lt 1 -or $sl.Count -gt 12 -or $btnJson.Count -ge 60) { return (& $fnFail ("button '" + $bn + "' is not valid")) }
                $stepJson = New-Object System.Collections.ArrayList
                foreach ($s in $sl) {
                    $st = [string](& $fnGet $s 't')
                    if ($safe -notcontains $st) { return (& $fnFail ("step type '" + $st + "' is not a safe step")) }
                    $u = $null; $pa = $null; $tx = $null; $ms = 0
                    $uv = & $fnGet $s 'url';  if ($null -ne $uv -and [string]$uv -ne '') { $u = [string]$uv; if ($u -notmatch '^https?://' -or $u.Length -gt 1500) { return (& $fnFail ("a web address in '" + $bn + "' is not valid")) } }
                    $pv = & $fnGet $s 'path'; if ($null -ne $pv -and [string]$pv -ne '') { $pa = [string]$pv; if ($pa.Length -gt 260) { return (& $fnFail ("a program path in '" + $bn + "' is too long")) }; if ($pa -like 'shell:*' -and $pa -notmatch '^shell:AppsFolder\\.{1,240}$') { return (& $fnFail ("a program address in '" + $bn + "' is not a Start menu address")) }; if ($pa -like 'ms-settings:*' -and $pa -notmatch '^ms-settings:[a-z0-9-]{0,40}$') { return (& $fnFail ("a settings address in '" + $bn + "' is not valid")) } }
                    $xv = & $fnGet $s 'text'; if ($null -ne $xv -and [string]$xv -ne '') { $tx = [string]$xv; if ($tx.Length -gt 300) { $tx = $tx.Substring(0, 300) } }
                    $mv = & $fnGet $s 'ms';   if ($null -ne $mv) { $ms = [int][Math]::Max(0, [Math]::Min(60000, [double]$mv)) }
                    if ($st -eq 'audio') { $u = $null; $pa = $null; $ac = Get-AmitAudioCfg ([string](& $fnGet $s 'text')); if ($null -eq $ac) { return (& $fnFail ("the audio setting in '" + $bn + "' is not valid")) }; $tx = $ac; foreach ($lm in [regex]::Matches($ac, '"l":"([^"]*)"')) { if (-not (Get-AmitAudioBoundId $lm.Groups[1].Value)) { $missing++; break } } }
                    if ($st -eq 'print') { $u = $null; $pa = $null; $tx = 'menu' }
                    if ($st -eq 'menu') { $u = $null; $pa = $null; if ([string]$tx -notmatch '^[a-z0-9-]{1,40}$') { return (& $fnFail ("the menu in '" + $bn + "' is not valid")) } }   # the text is the menu's id; the Helper keeps the list and the way each one opens
                    if ($st -eq 'winact') { $u = $null; $pa = $null; if ([string]$tx -notmatch '^[a-z0-9-]{1,40}$') { return (& $fnFail ("the Windows action in '" + $bn + "' is not valid")) } }   # the text is the action's id; the bar keeps the keys for each id
                    if ($st -eq 'run_script') { $u = $null; $pa = $null; if ([string]$tx -notmatch '^[A-Za-z0-9-]{8,64}$') { return (& $fnFail ("the script button id in '" + $bn + "' is not valid")) } }   # the text is the button's id; the script and its questions are kept by the script routes (Toolkit\amit_script_routes.ps1)
                    if ($st -eq 'open_file') { $u = $null; $pa = $null; $bp = Get-AmitBoundPath ([string](& $fnGet $s 'token')); if ($bp -and (Test-AmitFileOk $bp $true)) { $pa = $bp } else { $missing++ } }
                    [void]$stepJson.Add('{"t":' + (& $fnQuote $st) + ',"url":' + (& $fnQuote $u) + ',"path":' + (& $fnQuote $pa) + ',"text":' + (& $fnQuote $tx) + ',"ms":' + $ms + '}')
                }
                $bd = [string](& $fnGet $b 'desc'); if ($bd.Length -gt 200) { $bd = $bd.Substring(0, 200) }
                $bi = [string](& $fnGet $b 'icon'); if ($bi.Length -gt 12) { $bi = $bi.Substring(0, 12) }
                [void]$btnJson.Add('{"name":' + (& $fnQuote $bn) + ',"kind":' + (& $fnQuote $bk) + ',"desc":' + (& $fnQuote $bd) + ',"icon":' + (& $fnQuote $bi) + ',"steps":[' + ($stepJson -join ',') + ']}'); $nBtn++
            } }
            $ps = [string](& $fnGet $p 'say'); if ($ps.Length -gt 40) { $ps = $ps.Substring(0, 40) }
            [void]$names.Add($pn)
            [void]$profJson.Add('{"name":' + (& $fnQuote $pn) + ',"say":' + (& $fnQuote $ps) + ',"buttons":[' + ($btnJson -join ',') + ']}')
        }
        $cur = [string](& $fnGet $in 'current')
        $oldCur = [string](& $fnGet $old 'current')
        if ((& $fnGet $in 'keep') -eq $true -and $oldCur -and $names -contains $oldCur) { $cur = $oldCur }
        if ($names -notcontains $cur) { $cur = [string]$names[0] }
        $idle = 2; $iv = & $fnGet $in 'idleMinutes'; if ($null -ne $iv) { $idle = [int][Math]::Max(1, [Math]::Min(30, [double]$iv)) }
        $wv = & $fnGet $in 'widenOnClick'
        $json = '{"alwaysOn":' + (& $fnBool ((& $fnGet $in 'alwaysOn') -eq $true)) + ',"idleMinutes":' + $idle + ',"widenOnClick":' + (& $fnBool ($null -eq $wv -or $wv -eq $true)) +
            ',"startWide":' + (& $fnBool ((& $fnGet $old 'startWide') -eq $true)) + ',"ownHook":' + (& $fnBool ((& $fnGet $old 'ownHook') -eq $true)) +
            ',"current":' + (& $fnQuote $cur) + ',"profiles":[' + ($profJson -join ',') + ']}'
        $tmp = $Path + '.tmp'
        [System.IO.File]::WriteAllText($tmp, $json, (New-Object System.Text.UTF8Encoding($false)))
        Move-Item -LiteralPath $tmp -Destination $Path -Force
        # the Aurora's default choice (Helper 3.34): button name<TAB>menu id in ring_default.txt; an empty one removes the file; an older Hub sends nothing and the file is left alone
        if ($in -is [System.Collections.IDictionary] -and $in.ContainsKey('ringDefault')) {
            $rdPath = Join-Path (Split-Path -Parent $Path) 'ring_default.txt'
            $rd = $in['ringDefault']
            $rdName = ([string](& $fnGet $rd 'name')) -replace '[\t\r\n]', ' '
            $rdMenu = [string](& $fnGet $rd 'menu'); if ($rdMenu -notmatch '^[a-z0-9-]{1,40}$') { $rdMenu = '' }
            if ($rdName.Trim() -and $rdName.Length -le 24) { [System.IO.File]::WriteAllText($rdPath, ($rdName + "`t" + $rdMenu), (New-Object System.Text.UTF8Encoding($false))) }
            elseif (Test-Path $rdPath) { Remove-Item -LiteralPath $rdPath -Force }
        }
        # the ring profile chosen in the Hub (Helper 3.37): taken only when the choice is new, so a profile picked with the mouse wheel stays until the person chooses again in the Hub
        if ($in -is [System.Collections.IDictionary] -and $in.ContainsKey('ringProfile')) {
            $rpName = ([string](& $fnGet $in['ringProfile'] 'name')) -replace '[\t\r\n]', ' '
            $rpSeen = Join-Path (Split-Path -Parent $Path) 'ring_profile_hub.txt'
            $rpNew = $rpName + "`t" + [string](& $fnGet $in['ringProfile'] 'at')
            $rpOld = if (Test-Path $rpSeen) { [System.IO.File]::ReadAllText($rpSeen) } else { '' }
            if ($rpName.Trim() -and $rpName.Length -le 24 -and $rpNew -ne $rpOld) {
                $rpEnc = New-Object System.Text.UTF8Encoding($false)
                [System.IO.File]::WriteAllText((Join-Path (Split-Path -Parent $Path) 'ring_profile.txt'), $rpName, $rpEnc)
                [System.IO.File]::WriteAllText($rpSeen, $rpNew, $rpEnc)
            }
        }
        return @{ ok = $true; profiles = $profJson.Count; buttons = $nBtn; missing = $missing }
    }
    # ---- Open a file (Ryan, 2026-11-01) ----
    # The Hub (a web page) cannot see files on this computer, so the helper does the picking. A button keeps only a TOKEN, a name and a type; THIS computer keeps its own private
    # token -> path list (file_bindings.json), so the same button on another computer says "choose the file on this computer" instead of using the wrong path.
    # Only ordinary document and media types open. Programs, scripts, shortcuts, installers, network paths and macro-enabled Office files are refused here and again in the bar.
    $amitFileExt = @('pdf','doc','docx','rtf','txt','md','csv','tsv','xls','xlsx','ppt','pptx','odt','ods','odp','png','jpg','jpeg','gif','bmp','webp','tif','tiff','mp3','wav','m4a','flac','mp4','mov','wmv','mkv','epub')
    $amitBindPath = Join-Path $env:LOCALAPPDATA 'AmitComputerHealth\file_bindings.json'
    function Test-AmitFileOk([string]$p, [bool]$mustExist) {
        if ([string]::IsNullOrWhiteSpace($p) -or $p.Length -gt 400 -or $p.StartsWith('\\')) { return $false }
        $e = [System.IO.Path]::GetExtension($p).TrimStart('.').ToLowerInvariant()
        if ($amitFileExt -notcontains $e) { return $false }
        if ($mustExist -and -not [System.IO.File]::Exists($p)) { return $false }
        return $true
    }
    function Get-AmitBindings {
        Add-Type -AssemblyName System.Web.Extensions -ErrorAction SilentlyContinue
        $js = New-Object System.Web.Script.Serialization.JavaScriptSerializer
        try { if (Test-Path $amitBindPath) { $d = $js.DeserializeObject([System.IO.File]::ReadAllText($amitBindPath)); if ($d -is [System.Collections.IDictionary]) { return $d } } } catch {}
        return (New-Object 'System.Collections.Generic.Dictionary[string,object]')
    }
    function Set-AmitBindings($d) {
        Add-Type -AssemblyName System.Web.Extensions -ErrorAction SilentlyContinue
        $js = New-Object System.Web.Script.Serialization.JavaScriptSerializer
        $tmp = $amitBindPath + '.tmp'
        [System.IO.File]::WriteAllText($tmp, $js.Serialize($d), (New-Object System.Text.UTF8Encoding($false)))
        Move-Item -LiteralPath $tmp -Destination $amitBindPath -Force
    }
    function Add-AmitBinding([string]$path) {
        $d = Get-AmitBindings
        foreach ($k in @($d.Keys)) { $v = $d[$k]; if ($v -is [System.Collections.IDictionary] -and [string]$v['path'] -eq $path) { return [string]$k } }
        $tok = 'f' + ([guid]::NewGuid().ToString('N')).Substring(0, 10)
        $d[$tok] = @{ path = $path; name = [System.IO.Path]::GetFileName($path); at = (Get-Date).ToString('s') }
        Set-AmitBindings $d
        return $tok
    }
    function Get-AmitBoundPath([string]$tok) {
        if ($tok -notmatch '^f[0-9a-f]{6,16}$') { return $null }
        $d = Get-AmitBindings
        if ($d.ContainsKey($tok) -and $d[$tok] -is [System.Collections.IDictionary]) { return [string]$d[$tok]['path'] }
        return $null
    }
    function Get-AmitRecentFiles {
        $dir = [Environment]::GetFolderPath('Recent'); $out = New-Object System.Collections.ArrayList; $seen = @{}
        if (-not (Test-Path $dir)) { return @() }
        $wsh = New-Object -ComObject WScript.Shell
        foreach ($l in @(Get-ChildItem -LiteralPath $dir -Filter *.lnk -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 150)) {
            try { $tp = [string]$wsh.CreateShortcut($l.FullName).TargetPath } catch { continue }
            if (-not (Test-AmitFileOk $tp $true)) { continue }
            $k = $tp.ToLowerInvariant(); if ($seen.ContainsKey($k)) { continue }; $seen[$k] = 1
            $sha = [System.Security.Cryptography.SHA1]::Create(); $rid = ([BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($k)))).Replace('-', '').Substring(0, 12).ToLowerInvariant(); $sha.Dispose()
            [void]$out.Add([pscustomobject]@{ rid = $rid; path = $tp; name = [System.IO.Path]::GetFileName($tp); ext = [System.IO.Path]::GetExtension($tp).TrimStart('.').ToLowerInvariant(); where = [System.IO.Path]::GetFileName([System.IO.Path]::GetDirectoryName($tp)) })
            if ($out.Count -ge 30) { break }
        }
        return $out.ToArray()
    }
    function ConvertTo-AmitQ($s) { if ($null -eq $s) { return 'null' }; return '"' + ([string]$s).Replace('\', '\\').Replace('"', '\"').Replace("`r", ' ').Replace("`n", ' ').Replace("`t", ' ') + '"' }
    # ---- Audio setting (Ryan, 2026-11-01) ----
    # The sound devices come from Windows on THIS computer (the bar program lists them: AmitBar.exe --audio-list); a button saves LABELS ("Speakers", "Headphones") and this
    # computer keeps its own label -> device list (audio_bindings.json). Every audio step is re-checked here (mode, labels, volumes capped at 80) before it reaches the bar.
    $amitAudioMax = 80
    $amitAudioBind = Join-Path $env:LOCALAPPDATA 'AmitComputerHealth\audio_bindings.json'
    function Invoke-AmitBarTool([string[]]$toolArgs) {
        $exe = Join-Path $env:LOCALAPPDATA 'AmitComputerHealth\Watchers\AmitBar.exe'
        if (-not (Test-Path $exe)) { return $null }
        $out = Join-Path $env:TEMP ('amit_audio_' + ([guid]::NewGuid().ToString('N')).Substring(0, 12) + '.json')
        $argList = @($toolArgs | ForEach-Object { if ($_ -eq '{OUT}') { '"' + $out + '"' } else { $_ } })
        $p = Start-Process -FilePath $exe -ArgumentList $argList -PassThru -WindowStyle Hidden
        if (-not $p.WaitForExit(12000)) { try { $p.Kill() } catch {}; return $null }
        if (Test-Path $out) { $txt = [System.IO.File]::ReadAllText($out); Remove-Item $out -Force -ErrorAction SilentlyContinue; return $txt }
        return $null
    }
    function Get-AmitAudioBindings {
        Add-Type -AssemblyName System.Web.Extensions -ErrorAction SilentlyContinue
        $js = New-Object System.Web.Script.Serialization.JavaScriptSerializer
        try { if (Test-Path $amitAudioBind) { $d = $js.DeserializeObject([System.IO.File]::ReadAllText($amitAudioBind)); if ($d -is [System.Collections.IDictionary]) { return $d } } } catch {}
        return (New-Object 'System.Collections.Generic.Dictionary[string,object]')
    }
    function Get-AmitAudioBoundId([string]$label) {
        $d = Get-AmitAudioBindings
        foreach ($k in @($d.Keys)) { if ([string]$k -ieq $label -and $d[$k] -is [System.Collections.IDictionary]) { return [string]$d[$k]['id'] } }
        return $null
    }
    # the person's audio step, checked and rebuilt as clean compact JSON (or $null when it is not valid)
    function Get-AmitAudioCfg([string]$json) {
        Add-Type -AssemblyName System.Web.Extensions -ErrorAction SilentlyContinue
        $js = New-Object System.Web.Script.Serialization.JavaScriptSerializer
        try { $o = $js.DeserializeObject($json) } catch { return $null }
        if ($o -isnot [System.Collections.IDictionary]) { return $null }
        $g = { param($d, $k) if ($d -is [System.Collections.IDictionary] -and $d.ContainsKey($k)) { return $d[$k] } else { return $null } }
        $vol = { param($v) if ($null -eq $v -or [string]$v -eq '') { return -1 }; try { $n = [int][double]$v } catch { return -1 }; if ($n -lt 0) { return -1 }; return [Math]::Min($n, $amitAudioMax) }
        $dev = { param($d) if ($d -isnot [System.Collections.IDictionary]) { return $null }; $l = ([string](& $g $d 'l')).Trim(); if ($l -notmatch "^[A-Za-z0-9 ._'()-]{1,24}$") { return $null }; return ('{"l":"' + $l.Replace('\', '\\').Replace('"', '\"') + '","v":' + (& $vol (& $g $d 'v')) + '}') }
        $m = [string](& $g $o 'm')
        if ($m -eq 'settings') { return '{"m":"settings"}' }
        if ($m -eq 'volume') {
            $mu = [string](& $g $o 'mute'); if (@('', 'mute', 'unmute') -notcontains $mu) { return $null }
            return ('{"m":"volume","vol":' + (& $vol (& $g $o 'vol')) + ',"mute":"' + $mu + '"}')
        }
        if ($m -eq 'set') { $a = & $dev (& $g $o 'a'); if ($null -eq $a) { return $null }; return ('{"m":"set","a":' + $a + '}') }
        if ($m -eq 'toggle') {
            $a = & $dev (& $g $o 'a'); $b = & $dev (& $g $o 'b'); if ($null -eq $a -or $null -eq $b) { return $null }
            $la = ($a | Select-String '"l":"([^"]*)"').Matches[0].Groups[1].Value; $lb = ($b | Select-String '"l":"([^"]*)"').Matches[0].Groups[1].Value
            if ($la -ieq $lb) { return $null }
            return ('{"m":"toggle","a":' + $a + ',"b":' + $b + '}')
        }
        return $null
    }
    # Installed programs (Ryan, 2026-11-01): what Windows itself lists in the Start menu on THIS computer, i.e. exactly the programs that can be opened, each with the address Windows opens it by.
    # Web shortcuts, documentation and uninstallers are left out. Written by hand (no ConvertTo-Json, see ConvertTo-JsonString below).
    function Get-AmitProgramsJson {
        $q = { param($s) return '"' + ([string]$s).Replace('\', '\\').Replace('"', '\"').Replace("`r", ' ').Replace("`n", ' ').Replace("`t", ' ') + '"' }
        $skip = 'uninstall|release notes|documentation|on the web|website|readme|\bmanual\b'
        $seen = @{}; $rows = New-Object System.Collections.ArrayList
        foreach ($a in @(Get-StartApps -ErrorAction Stop)) {
            $n = [string]$a.Name; $id = [string]$a.AppID
            if ([string]::IsNullOrWhiteSpace($n) -or [string]::IsNullOrWhiteSpace($id) -or $id.Length -gt 240 -or $n.Length -gt 80) { continue }
            if ($id -match '\.url$' -or $n -match $skip) { continue }
            $k = $n.ToLowerInvariant(); if ($seen.ContainsKey($k)) { continue }; $seen[$k] = 1
            [void]$rows.Add([pscustomobject]@{ n = $n; i = $id })
        }
        $parts = @($rows | Sort-Object n | ForEach-Object { '{"name":' + (& $q $_.n) + ',"id":' + (& $q $_.i) + '}' })
        return '{"ok":true,"programs":[' + ($parts -join ',') + ']}'
    }
    function ConvertTo-JsonString($text) {
        # Manual JSON string escaping - avoids ConvertTo-Json, which has a real
        # slowness/hang issue on some fresh runspaces in Windows PowerShell 5.1
        # (confirmed via tracing: identical code hangs on a cold runspace but not
        # a warm one, purely from the cmdlet call itself, not the data size).
        if ($null -eq $text) { return '""' }
        # Plain .Replace (not regex -replace): same result, same order (backslash first), but fast on the
        # 18,000-character lines in resource_watch_result.txt (cost fix 2026-10-23; -replace x6 per line
        # over a 500-line history is what made /api/resource-history spin for 20+ seconds).
        $escaped = ([string]$text).Replace('\', '\\').Replace('"', '\"').Replace("`r", '\r').Replace("`n", '\n').Replace("`t", '\t')
        return '"' + $escaped + '"'
    }

    function Send-JsonRaw($response, $jsonString, $statusCode = 200) {
        $buffer = [System.Text.Encoding]::UTF8.GetBytes($jsonString)
        $response.StatusCode = $statusCode
        $response.ContentType = "application/json"
        $response.KeepAlive = $false
        $response.Headers.Add("Access-Control-Allow-Origin", "*")
        # Belt-and-suspenders alongside the OPTIONS-preflight handling below -
        # some browser versions check for this on the real response too, not
        # only the preflight.
        $response.Headers.Add("Access-Control-Allow-Private-Network", "true")
        $response.ContentLength64 = $buffer.Length
        $response.OutputStream.Write($buffer, 0, $buffer.Length)
        $response.OutputStream.Close()
    }

    function Send-JsonLines($response, $lines) {
        $sb = New-Object System.Text.StringBuilder
        [void]$sb.Append('{"lines":[')
        $first = $true
        foreach ($l in $lines) {
            if (-not $first) { [void]$sb.Append(',') }
            $first = $false
            [void]$sb.Append((ConvertTo-JsonString $l))
        }
        [void]$sb.Append(']}')
        Send-JsonRaw $response $sb.ToString()
    }

    function Send-Json($response, $obj, $statusCode = 200) {
        $json = $obj | ConvertTo-Json -Depth 8 -Compress
        Send-JsonRaw $response $json $statusCode
    }
    function Send-Html($response, $content) {
        $buffer = [System.Text.Encoding]::UTF8.GetBytes($content)
        $response.ContentType = "text/html; charset=utf-8"
        $response.KeepAlive = $false
        $response.ContentLength64 = $buffer.Length
        $response.OutputStream.Write($buffer, 0, $buffer.Length)
        $response.OutputStream.Close()
    }
    function Get-TailSafe($path, $lines = 100, $maxLineLen = 400) {
        # Reads only the END of the file straight from disk (cost fix 2026-10-23, Ryan: this bridge was
        # pinning the CPU). Get-Content -Tail on resource_watch_result.txt (500 lines of ~18,000
        # characters, about 9 MB) cost about 1.4 CPU-seconds per call even to return 20 short lines, and
        # the dashboard asks every 5 seconds. Starts with a small chunk from the end and grows it only if
        # there are not yet enough lines; the file may be appended to while it is read (shared read).
        if (-not (Test-Path $path)) { return @() }
        try {
            $fs = [System.IO.File]::Open($path, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, [System.IO.FileShare]::ReadWrite)
            try {
                $len = $fs.Length
                $chunk = [long][Math]::Max(65536, $lines * 2048)
                while ($true) {
                    $start = [Math]::Max([long]0, $len - $chunk)
                    [void]$fs.Seek($start, [System.IO.SeekOrigin]::Begin)
                    $buf = New-Object byte[] ($len - $start)
                    $got = 0
                    while ($got -lt $buf.Length) {
                        $n = $fs.Read($buf, $got, $buf.Length - $got)
                        if ($n -le 0) { break }
                        $got += $n
                    }
                    $parts = [System.Text.Encoding]::UTF8.GetString($buf, 0, $got).Split("`n")
                    if ($start -eq 0 -or $parts.Count -gt ($lines + 2)) { break }
                    $chunk = $chunk * 4
                }
            } finally { $fs.Dispose() }
            $out = New-Object System.Collections.Generic.List[string]
            $from = if ($start -gt 0) { 1 } else { 0 }   # the first piece is a partial line when we did not start at the top
            for ($i = $from; $i -lt $parts.Count; $i++) {
                $l = $parts[$i].TrimEnd("`r")
                if ($l.Length -eq 0) { continue }
                $out.Add($(if ($l.Length -gt $maxLineLen) { $l.Substring(0, $maxLineLen) + "..." } else { $l }))
            }
            if ($out.Count -gt $lines) { return @($out.GetRange($out.Count - $lines, $lines)) }
            return @($out)
        } catch { return @() }
    }

    function Get-BrowserBreakdown() {
        # Same breakdown Amit did manually when Ryan asked "why does Edge have 41
        # processes for 2 tabs" - now built into Computer Health as its own tab.
        $browsers = @(
            @{ Name = "Edge"; ProcName = "msedge"; ExtPath = "$env:LOCALAPPDATA\Microsoft\Edge\User Data\Default\Extensions" },
            @{ Name = "Chrome"; ProcName = "chrome"; ExtPath = "$env:LOCALAPPDATA\Google\Chrome\User Data\Default\Extensions" },
            @{ Name = "Firefox"; ProcName = "firefox"; ExtPath = $null }
        )
        $results = @()
        foreach ($b in $browsers) {
            $procs = Get-CimInstance Win32_Process -Filter "Name='$($b.ProcName).exe'" -ErrorAction SilentlyContinue
            if (-not $procs) { continue }

            $renderer = 0; $gpu = 0; $utility = 0; $other = 0
            $totalMemMB = 0
            foreach ($p in $procs) {
                $cmd = $p.CommandLine
                if ($cmd -match '--type=renderer') { $renderer++ }
                elseif ($cmd -match '--type=gpu-process') { $gpu++ }
                elseif ($cmd -match '--type=utility') { $utility++ }
                elseif ($cmd -notmatch '--type=') { } # main process, not counted separately here
                else { $other++ }
                $procObj = Get-Process -Id $p.ProcessId -ErrorAction SilentlyContinue
                if ($procObj) { $totalMemMB += [math]::Round($procObj.WS / 1MB, 1) }
            }

            $extCount = 0
            if ($b.ExtPath -and (Test-Path $b.ExtPath)) {
                $extCount = @(Get-ChildItem $b.ExtPath -Directory -ErrorAction SilentlyContinue).Count
            }

            $results += [PSCustomObject]@{
                browser = $b.Name
                totalProcesses = $procs.Count
                rendererProcesses = $renderer
                gpuProcesses = $gpu
                utilityProcesses = $utility
                extensionCount = $extCount
                totalMemMB = [math]::Round($totalMemMB, 0)
            }
        }
        return $results
    }

    # Three new capabilities added 2026-07-16 (Ryan's direct request) -
    # reliability/failure-prediction, distinct from the Diagnostics tab's
    # "how fast is Windows right now" and the Hardware tab's live sensor
    # readings. All three use only what Windows already provides natively
    # - no third-party tool needed, the same standard this whole project
    # has held to except for LibreHardwareMonitor (which exists only
    # because Windows has no native temperature/voltage/fan sensor API).
    function Get-DriveHealth() {
        # Get-StorageReliabilityCounter is Windows' own built-in SMART-
        # style reliability data - wear, error counts, temperature,
        # power-on hours - a genuinely different concern from Hardware's
        # live activity sensors: this is about a drive's long-term
        # condition, not what it's doing right now.
        $results = @()
        try {
            $disks = Get-PhysicalDisk -ErrorAction Stop
            foreach ($d in $disks) {
                $rel = $null
                try { $rel = $d | Get-StorageReliabilityCounter -ErrorAction Stop } catch {}
                $results += [PSCustomObject]@{
                    friendlyName = $d.FriendlyName
                    healthStatus = "$($d.HealthStatus)"
                    mediaType = "$($d.MediaType)"
                    wear = if ($rel -and $null -ne $rel.Wear) { $rel.Wear } else { $null }
                    temperature = if ($rel -and $null -ne $rel.Temperature) { $rel.Temperature } else { $null }
                    powerOnHours = if ($rel -and $null -ne $rel.PowerOnHours) { $rel.PowerOnHours } else { $null }
                    readErrorsUncorrected = if ($rel -and $null -ne $rel.ReadErrorsUncorrected) { $rel.ReadErrorsUncorrected } else { $null }
                    writeErrorsUncorrected = if ($rel -and $null -ne $rel.WriteErrorsUncorrected) { $rel.WriteErrorsUncorrected } else { $null }
                }
            }
        } catch {}
        return $results
    }

    function Get-RestartPendingStatus() {
        # Fast, always-safe registry checks - the same signals Windows
        # itself uses to decide whether to show "restart required."
        # Ryan's direct request 2026-07-16: connects directly to the
        # recurring TiWorker.exe/wuauserv crash pattern found in
        # Reliability - a pending update stuck waiting on a restart (from
        # being postponed/rescheduled repeatedly) is a very plausible
        # cause of an update component retrying and failing over and
        # over instead of ever cleanly finishing.
        $reasons = @()
        try { if (Test-Path "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired") { $reasons += "Windows Update is waiting on a restart" } } catch {}
        try { if (Test-Path "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending") { $reasons += "A servicing operation is waiting on a restart" } } catch {}
        try {
            $pfro = Get-ItemProperty "HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager" -Name PendingFileRenameOperations -ErrorAction Stop
            if ($pfro -and $pfro.PendingFileRenameOperations) { $reasons += "Files are waiting to be replaced on next restart" }
        } catch {}
        return [PSCustomObject]@{ restartPending = ($reasons.Count -gt 0); reasons = $reasons }
    }

    function Get-PendingUpdateCount() {
        # Windows' own built-in Update Agent COM API - genuinely native,
        # no module/tool needed, but a real search against it can take
        # several seconds (sometimes contacting Windows Update servers),
        # so this is deliberately NOT called automatically - only on
        # explicit request from the Reliability tab's own button.
        try {
            $session = New-Object -ComObject Microsoft.Update.Session
            $searcher = $session.CreateUpdateSearcher()
            $result = $searcher.Search("IsInstalled=0 and IsHidden=0")
            $titles = @()
            foreach ($u in $result.Updates) { $titles += $u.Title }
            return [PSCustomObject]@{ found = $true; count = $result.Updates.Count; titles = $titles }
        } catch {
            return [PSCustomObject]@{ found = $false; count = 0; titles = @() }
        }
    }

    # Ryan's direct request 2026-07-16: a button that actually installs
    # pending updates, since telling someone "you have 2 updates" with no
    # way to act on it (especially if they don't know where Windows
    # Update even is, or have it turned off) just creates alarm instead
    # of solving anything. Originally this ran the install silently in
    # the background via the Update Agent COM API - replaced 2026-07-16
    # (Ryan's direct request) because that path gives no real progress or
    # time estimate, just a plain elapsed-seconds counter, which is
    # genuinely unhelpful when some updates take minutes and others take
    # hours. Windows' own Settings > Windows Update page already shows
    # real percentage/time-remaining, so the simpler and more honest move
    # is to hand off to it directly instead of re-implementing it worse.
    function Open-WindowsUpdateSettings() {
        try {
            Start-Process "ms-settings:windowsupdate"
            return $true
        } catch { return $false }
    }

    function Get-ReliabilityHistory() {
        # Win32_ReliabilityRecords is Windows' own built-in Reliability
        # Monitor data - already running in the background on every
        # Windows machine, tracking crashes/failures/driver problems with
        # timestamps, whether this app ever looked at it or not. Minidump
        # files are the hard corroborating evidence for actual BSODs
        # specifically, separate from the broader reliability log.
        $records = @()
        try {
            $raw = Get-CimInstance -ClassName Win32_ReliabilityRecords -Namespace root\cimv2 -ErrorAction Stop |
                Sort-Object TimeGenerated -Descending | Select-Object -First 25
            foreach ($r in $raw) {
                $msg = "$($r.Message)" -replace "`r`n", ' '
                $records += [PSCustomObject]@{
                    time = $r.TimeGenerated
                    source = "$($r.SourceName)"
                    product = "$($r.ProductName)"
                    message = $msg.Substring(0, [Math]::Min(200, $msg.Length))
                }
            }
        } catch {}
        $minidumps = @()
        try {
            $minidumps = @(Get-ChildItem "$env:SystemRoot\Minidump" -Filter "*.dmp" -ErrorAction SilentlyContinue |
                Sort-Object LastWriteTime -Descending | Select-Object -First 10 |
                ForEach-Object { [PSCustomObject]@{ time = $_.LastWriteTime; fileName = $_.Name } })
        } catch {}
        $lastUpdate = Get-LastUpdateInstallDate
        foreach ($rec in $records) {
            $rec | Add-Member -NotePropertyName "beforeLastUpdate" -NotePropertyValue $(
                if ($null -ne $lastUpdate -and $rec.time -lt $lastUpdate) { $true } else { $false }
            )
        }
        return [PSCustomObject]@{ records = $records; minidumps = $minidumps; lastUpdateDate = $lastUpdate }
    }

    # Ryan's direct request 2026-07-16: crash/failure history is a
    # permanent log - Windows never purges it just because the underlying
    # cause got fixed by a later update, so the same old crashes keep
    # showing indefinitely with nothing to tell the user they're probably
    # already resolved. Reading Windows' own real update-install history
    # (not a manual log entry Amit writes only when IT triggers an
    # install) means this stays accurate even for updates done entirely
    # outside Amit, like installing manually through Settings.
    function Get-LastUpdateInstallDate() {
        try {
            $session = New-Object -ComObject Microsoft.Update.Session
            $searcher = $session.CreateUpdateSearcher()
            $historyCount = $searcher.GetTotalHistoryCount()
            if ($historyCount -eq 0) { return $null }
            $history = $searcher.QueryHistory(0, [Math]::Min($historyCount, 50))
            # Real bug fixed 2026-09-18, Ryan's direct catch: Defender
            # signature updates (and MSRT) install successfully multiple
            # times a DAY, and were counting as "the last update" with no
            # filtering - so "last update" was effectively always "a few
            # hours ago," which pushed every genuinely recent error
            # (Ryan found real application errors from the last 4 days)
            # into "beforeLastUpdate" and hid them from the count above,
            # even though they were current and real. Excluding these
            # routine, high-frequency titles means "last update" reflects
            # an actual meaningful Windows/driver/app update, not
            # background signature churn.
            $lastSuccess = $history | Where-Object {
                $_.Operation -eq 1 -and $_.ResultCode -eq 2 -and
                $_.Title -notmatch 'Security Intelligence|Antivirus|Antispyware|Malicious Software Removal Tool|Defender'
            } | Sort-Object Date -Descending | Select-Object -First 1
            if ($lastSuccess) { return $lastSuccess.Date }
            return $null
        } catch { return $null }
    }

    # Driver Updates - Ryan's direct request 2026-07-16. Win32_PnPSignedDriver
    # is Windows' own native record of every installed driver (name,
    # manufacturer, version, date) - no third-party tool needed. Cross-
    # referenced against Windows Update's own driver-category search (same
    # trusted Update Agent COM API already used for the OS-update check,
    # just filtered to Type='Driver') for an honest, automatic "Windows
    # has a newer one" signal. Deliberately does NOT attempt to scrape any
    # vendor's website for their "true latest version" - no manufacturer
    # publishes a stable public API for that, and a wrong answer here is
    # worse than an honest link to go check manually.
    function Get-DriverUpdates() {
        $vendorLinks = @{
            'NVIDIA'                = 'https://www.nvidia.com/Download/index.aspx'
            'Advanced Micro Devices' = 'https://www.amd.com/en/support'
            'AMD'                   = 'https://www.amd.com/en/support'
            'ATI Technologies'       = 'https://www.amd.com/en/support'
            'Intel'                  = 'https://www.intel.com/content/www/us/en/download-center/home.html'
            'Intel Corporation'      = 'https://www.intel.com/content/www/us/en/download-center/home.html'
            'Realtek'                = 'https://www.realtek.com/en/support'
            'Realtek Semiconductor Corp.' = 'https://www.realtek.com/en/support'
            'Qualcomm'               = 'https://www.qualcomm.com/support'
            'Broadcom'               = 'https://www.broadcom.com/support'
            'MediaTek'               = 'https://www.mediatek.com/support'
        }

        $driverList = @()
        try {
            $relevantClasses = @('DISPLAY','NET','SCSIADAPTER','HDC','MEDIA','SYSTEM','BLUETOOTH')
            $pnp = Get-CimInstance Win32_PnPSignedDriver -ErrorAction Stop |
                Where-Object { $_.DeviceName -and $_.DriverVersion -and $_.DeviceClass -in $relevantClasses -and $_.Manufacturer -notmatch '^Microsoft$' } |
                Sort-Object DeviceName -Unique
            $driverList = @($pnp | Select-Object DeviceName, Manufacturer, DriverVersion, DriverDate, DeviceClass)
        } catch {}

        $driverUpdateTitles = @()
        try {
            $session = New-Object -ComObject Microsoft.Update.Session
            $searcher = $session.CreateUpdateSearcher()
            $result = $searcher.Search("IsInstalled=0 and IsHidden=0 and Type='Driver'")
            foreach ($u in $result.Updates) { $driverUpdateTitles += $u.Title }
        } catch {}

        $drivers = @()
        foreach ($d in $driverList) {
            # Fuzzy match: does any pending driver update's title contain a
            # significant word (4+ letters, to skip "the"/"for"/etc) from
            # this device's name? Genuinely approximate - Windows Update
            # titles don't follow a fixed format - so this is a signal, not
            # a guarantee, and false negatives are expected (better than a
            # false positive claiming a match that isn't real).
            $nameWords = ($d.DeviceName -split '\s+') | Where-Object { $_.Length -ge 4 }
            $matched = $false
            foreach ($title in $driverUpdateTitles) {
                foreach ($w in $nameWords) {
                    if ($title -like "*$w*") { $matched = $true; break }
                }
                if ($matched) { break }
            }
            $vendorLink = 'https://www.google.com/search?q=' + [Uri]::EscapeDataString("$($d.Manufacturer) $($d.DeviceName) driver download")
            foreach ($key in $vendorLinks.Keys) {
                if ("$($d.Manufacturer)" -match [regex]::Escape($key)) { $vendorLink = $vendorLinks[$key]; break }
            }
            $driverDateStr = $null
            if ($d.DriverDate) { try { $driverDateStr = ([Management.ManagementDateTimeConverter]::ToDateTime($d.DriverDate)).ToString("yyyy-MM-dd") } catch { $driverDateStr = "$($d.DriverDate)" } }
            $drivers += [PSCustomObject]@{
                deviceName = "$($d.DeviceName)"
                manufacturer = "$($d.Manufacturer)"
                driverVersion = "$($d.DriverVersion)"
                driverDate = $driverDateStr
                windowsUpdateAvailable = $matched
                vendorLink = $vendorLink
            }
        }
        return [PSCustomObject]@{ found = ($driverList.Count -gt 0); drivers = $drivers }
    }

    function Get-SecurityStatus() {
        # Get-MpComputerStatus is Windows Defender's own built-in
        # PowerShell interface - real-time protection state, last scan
        # time, signature age. Only gives full detail when Defender is
        # the active antivirus; if a different third-party AV is
        # installed instead, Defender may report itself as passive/
        # disabled even though the machine is actually protected by
        # something else this call has no visibility into - a real,
        # honest limitation, not a bug.
        $result = [PSCustomObject]@{
            found = $false
            antivirusEnabled = $false; realTimeProtectionEnabled = $false; antispywareEnabled = $false
            signatureAge = $null; lastQuickScan = $null; lastFullScan = $null; threatsDetected = $null
            oneDriveRunning = $false; oneDriveConfigured = $false; oneDriveLastSync = $null
        }
        try {
            $mp = Get-MpComputerStatus -ErrorAction Stop
            $result.found = $true
            $result.antivirusEnabled = [bool]$mp.AntivirusEnabled
            $result.realTimeProtectionEnabled = [bool]$mp.RealTimeProtectionEnabled
            $result.antispywareEnabled = [bool]$mp.AntispywareEnabled
            $result.signatureAge = $mp.AntivirusSignatureAge
            $result.lastQuickScan = "$($mp.QuickScanEndTime)"
            $result.lastFullScan = "$($mp.FullScanEndTime)"
            $result.threatsDetected = if ($mp.PSObject.Properties.Name -contains 'ThreatDetectionsCount') { $mp.ThreatDetectionsCount } else { $null }
        } catch {}
        # OneDrive backup status - genuinely best-effort, unlike the
        # Defender check above. Microsoft has never published an official
        # API for OneDrive sync state; this reads the same undocumented
        # registry values File Explorer's own sync icon relies on. Real,
        # useful signal, just less certain than the antivirus check -
        # Ryan's direct request 2026-07-16, explicitly accepted with that
        # caveat understood.
        try {
            $odProc = Get-Process -Name "OneDrive" -ErrorAction SilentlyContinue
            $result.oneDriveRunning = [bool]$odProc
            $result.oneDriveConfigured = Test-Path "HKCU:\Software\Microsoft\OneDrive"
            $providers = Get-ChildItem "HKCU:\Software\SyncEngines\Providers\OneDrive" -ErrorAction SilentlyContinue
            if ($providers) {
                $latest = $providers | ForEach-Object {
                    try { (Get-ItemProperty $_.PSPath -ErrorAction Stop).LastSyncTime } catch { $null }
                } | Where-Object { $_ } | Sort-Object -Descending | Select-Object -First 1
                if ($latest) { $result.oneDriveLastSync = $latest }
            }
        } catch {}
        return $result
    }

    $trackerPidFile = "$env:TEMP\amit_tracker_pids.txt"
    $trackerStopFlag = "$env:TEMP\tracker_stop.flag"
    $diagnosticsStopFlag = "$env:TEMP\diagnostics_stop.flag"
    $lhmStopFlag = "$env:TEMP\lhm_stop.flag"
    # PERMANENT FIX (2026-07-19): sensor reading no longer depends on
    # LibreHardwareMonitor's own GUI app or its "Remote Web Server" toggle -
    # that toggle silently failed to turn on for a real user despite the
    # saved config claiming it was enabled, with no reliable way to force it
    # from outside the GUI. AmitSensorReader.exe (compiled against
    # LibreHardwareMonitorLib.dll directly, self-contained net10.0) reads
    # the same sensors straight from the library and writes them to a JSON
    # file - no GUI, no web server, no toggle to silently fail.
    $sensorReaderPath = Join-Path $watcherDir "AmitSensorReader.exe"
    $sensorDataPath = "$env:TEMP\amit_sensor_data.json"

    # ---- Sensor permission (2026-11-10, Robin): the old way asked Windows for administrator rights through a bare PowerShell box on EVERY sign-in.
    # Now the Amit card explains first and asks ONCE; that one OK creates a Windows scheduled task (run with the highest rights, started on demand),
    # and every later sign-in starts the reader through the task with no prompt at all. The reader is copied into Program Files (only an administrator
    # can change it there) so that nothing running as a normal user can swap it for something else and get administrator rights for free. ----
    $sensorTaskName = "AmitSensorReader"
    $amitDataDir = Split-Path $watcherDir -Parent
    $sensorDeclinedFlag = Join-Path $amitDataDir "sensors_declined.flag"
    $sensorEnableResult = "$env:TEMP\amit_sensor_enable.txt"
    # The task counts as set up only when it runs the reader through conhost.exe --headless (no black console window). An older task that
    # starts the reader directly would show a console window at every sign-in, so it is treated as not set up and the card asks again once.
    function Test-SensorTask() {
        try {
            $st = Get-ScheduledTask -TaskName $sensorTaskName -ErrorAction Stop
            return ([string]$st.Actions[0].Execute -like '*conhost.exe')
        } catch { return $false }
    }
    function Start-SensorTask() {
        try { & schtasks.exe /run /tn $sensorTaskName *> $null; return ($LASTEXITCODE -eq 0) } catch { return $false }
    }
    function Stop-SensorTask() {
        try { & schtasks.exe /end /tn $sensorTaskName *> $null } catch {}
    }
    # "No" is remembered for 30 days, then Amit asks again (a person who said not now may want it later)
    function Test-SensorDeclined() {
        try { return ((Test-Path $sensorDeclinedFlag) -and (((Get-Date) - (Get-Item $sensorDeclinedFlag).LastWriteTime).TotalDays -lt 30)) } catch { return $false }
    }
    # ---- The welcome sequence checks (2026-11-10, Robin): each answers at once with ok, fail or pending; the card page asks again until it is ok or fail.
    # "Show the full welcome at every sign-in" is ON unless the file welcome_full.off exists (then the checks run silently and the card opens only if one fails). ----
    $welcomeOffFlag = Join-Path $amitDataDir "welcome_full.off"
    function Get-WelcomeHealth() {
        # (the request handlers do not see top-level variables: the flag's full path is written out, like the stop/start tracking routes do)
        $tr = Get-TrackerStatus
        if (-not $tr.running) {
            # not running: it is "your choice" only when the person really turned tracking off (the flag); otherwise it is still starting
            if (Test-Path "$env:TEMP\amit_tracking_disabled.flag") { return '{"state":"ok","detail":"Monitoring is turned off (your choice)"}' }
            return '{"state":"pending","detail":"the monitor is starting"}'
        }
        if (Test-SensorTask) {
            $fresh = $false
            try { $fresh = (Test-Path $sensorDataPath) -and (((Get-Date) - (Get-Item $sensorDataPath).LastWriteTime).TotalSeconds -lt 15) } catch {}
            if ($fresh) { return '{"state":"ok","detail":"Monitor connected"}' }
            if (-not (Get-Process -Name "AmitSensorReader" -ErrorAction SilentlyContinue)) { Start-SensorTask | Out-Null }
            return '{"state":"pending","detail":"waiting for the first sensor reading"}'
        }
        return '{"state":"ok","detail":"Monitor connected (hardware sensors off)"}'
    }
    # which card to show: 'wake' (Amit is waking up) or 'ask' (the one-time permission, only when the reader is installed and no OK was given)
    function Get-SensorCardMode() {
        if (Test-SensorTask) { return 'wake' }
        if ((Test-Path $sensorReaderPath) -and -not (Test-SensorDeclined)) { return 'ask' }
        return 'wake'
    }

    function Get-TrackerStatus() {
        $running = $false
        $pids = @()
        if (Test-Path $trackerPidFile) {
            $savedPids = Get-Content $trackerPidFile -ErrorAction SilentlyContinue
            foreach ($spid in $savedPids) {
                if ($spid -match '^\d+$') {
                    $p = Get-Process -Id $spid -ErrorAction SilentlyContinue
                    if ($p) { $running = $true; $pids += $spid }
                }
            }
        }
        return @{ running = $running; pids = $pids }
    }

    # Live command-line check for one of our own watcher scripts - same idea
    # as the existing LibreHardwareMonitor process check below, generalized.
    # A second "start tracking" call (a second open tab, a retry, whatever)
    # must recognize an already-running watcher and skip it, not launch a
    # duplicate that then fights the first one over the same output file
    # (this is exactly what caused the repeated "Stream was not readable"
    # crashes during testing on 2026-07-13 - two tabs each triggered
    # start-tracking, and nothing here stopped a second full set launching).
    function Test-WatcherScriptRunning($scriptFileName, [switch]$NoRetry) {
        # Get-CimInstance hangs specifically when called from inside this
        # handler's runspace - confirmed live 2026-07-14: the exact same
        # call, run standalone in a normal session, returns in well under a
        # second, but every /api/start-tracking request through the actual
        # bridge server hung indefinitely at this line. Same underlying class
        # of cold-runspace issue already documented above for ConvertTo-Json
        # (works fine in a warm/normal session, hangs in this one). Fixed the
        # same way - swap to the older COM-based WMI cmdlet, which doesn't
        # share that failure mode, instead of the WSMan/CIM one.
        #
        # Retry added 2026-07-16 (Ryan's direct request, after 1.5 hours lost
        # to two full generations of watcher processes running at once) -
        # this exact query intermittently returned nothing for a genuinely
        # still-running process in this same cold-runspace environment,
        # exactly the class of unreliability already documented above for
        # the CIM version. A single miss here means Start-Tracking() thinks
        # nothing is running and launches a full duplicate set, which then
        # never gets reconciled since Stop-Tracking() only ever knew about
        # whichever generation's PIDs it last saved. One retry after a short
        # pause catches a transient miss without meaningfully slowing down
        # the normal (nothing running) case.
        #
        # Cost fix 2026-10-23 (Ryan: fans at full speed, CPU pinned by this bridge): this used to
        # list EVERY process on the machine with its command line, twice whenever nothing matched
        # (the normal case), on every status poll. The watchers are all PowerShell, so the query now
        # asks WMI for powershell.exe processes only (filtered inside WMI, not after pulling every
        # process back), and a read-only status check passes -NoRetry so it never repeats the query
        # or sleeps. Start-Tracking and the duplicate cleanup still retry, since a miss there matters.
        $match = Get-WmiObject Win32_Process -Filter "Name='powershell.exe'" -ErrorAction SilentlyContinue |
            Where-Object { $_.CommandLine -like "*$scriptFileName*" } |
            Select-Object -First 1
        if (-not $match -and -not $NoRetry) {
            Start-Sleep -Milliseconds 400
            $match = Get-WmiObject Win32_Process -Filter "Name='powershell.exe'" -ErrorAction SilentlyContinue |
                Where-Object { $_.CommandLine -like "*$scriptFileName*" } |
                Select-Object -First 1
        }
        return $match
    }

    # Hard guarantee, not just a retry - Ryan's direct request 2026-07-16.
    # Runs first, unconditionally, before Start-Tracking does anything else:
    # for each watcher script, if MORE THAN ONE process matches it (from any
    # prior bridge-server generation, however it got orphaned), keep only the
    # single oldest one and force-kill every extra. This is what actually
    # prevents two full generations from silently running side by side and
    # fighting over the same output files - the per-script check further
    # down only prevents launching a NEW duplicate, it never cleans up
    # duplicates that already exist from before this call.
    function Remove-DuplicateWatcherProcesses() {
        $scriptNames = @('resource_watcher.ps1', 'diagnostics_watcher.ps1', 'activity_watcher2.ps1', 'app_behavior_watcher.ps1')
        foreach ($name in $scriptNames) {
            $procMatches = @(Get-WmiObject Win32_Process -ErrorAction SilentlyContinue |
                Where-Object { $_.CommandLine -like "*$name*" } |
                Sort-Object { [Management.ManagementDateTimeConverter]::ToDateTime($_.CreationDate) })
            if ($procMatches.Count -gt 1) {
                foreach ($extra in $procMatches[1..($procMatches.Count - 1)]) {
                    try { Stop-Process -Id $extra.ProcessId -Force -ErrorAction SilentlyContinue } catch {}
                }
            }
        }
    }

    function Invoke-FreeUpOptimize() {
        # Real, verifiable steps only - each reports what it actually did,
        # never a blanket "done!" the way a generic reset button would.
        # Deliberately does NOT touch DPC/interrupt latency directly (that's
        # almost always a driver holding the CPU too long, not something a
        # cleanup script can fix) - instead it re-reads the live diagnostics
        # feed afterward and names the likely driver culprit if latency is
        # still elevated, so the person gets a real answer either way.
        $steps = @()

        # 1. Kill orphaned/duplicate watcher processes, if any exist
        $beforeCount = 0
        $scriptNames = @('resource_watcher.ps1', 'diagnostics_watcher.ps1', 'activity_watcher2.ps1', 'app_behavior_watcher.ps1')
        foreach ($name in $scriptNames) {
            $procMatches = @(Get-WmiObject Win32_Process -ErrorAction SilentlyContinue | Where-Object { $_.CommandLine -like "*$name*" })
            if ($procMatches.Count -gt 1) { $beforeCount += ($procMatches.Count - 1) }
        }
        Remove-DuplicateWatcherProcesses
        $steps += @{ name = 'Duplicate watcher processes'; detail = if ($beforeCount -gt 0) { "Found and closed $beforeCount duplicate process(es)." } else { "None found - nothing to clean up." } }

        # 2. Flush DNS resolver cache - real, safe, fixes stale-lookup slowdowns
        try {
            Clear-DnsClientCache -ErrorAction Stop
            $steps += @{ name = 'DNS cache'; detail = 'Flushed.' }
        } catch {
            try { & ipconfig /flushdns | Out-Null; $steps += @{ name = 'DNS cache'; detail = 'Flushed.' } }
            catch { $steps += @{ name = 'DNS cache'; detail = 'Could not flush (non-fatal).' } }
        }

        # 3. Clear temp files older than 24 hours only - never touches
        # anything in active use (locked files are skipped silently, not
        # forced), never touches anything less than a day old.
        $deletedCount = 0
        $deletedMB = 0.0
        try {
            $cutoff = (Get-Date).AddHours(-24)
            $tempFiles = Get-ChildItem -Path $env:TEMP -File -Recurse -ErrorAction SilentlyContinue | Where-Object { $_.LastWriteTime -lt $cutoff }
            foreach ($f in $tempFiles) {
                try {
                    $deletedMB += [math]::Round($f.Length / 1MB, 2)
                    Remove-Item -Path $f.FullName -Force -ErrorAction Stop
                    $deletedCount++
                } catch { } # locked/in-use file - skip, don't force
            }
        } catch { }
        $steps += @{ name = 'Temporary files'; detail = if ($deletedCount -gt 0) { "Removed $deletedCount file(s), freed about $([math]::Round($deletedMB,1)) MB." } else { "Nothing old enough to remove." } }

        # 4. Free RAM before/after, reported honestly (a few hundred MB from
        # steps above is realistic - this does NOT claim a dramatic RAM fix,
        # since that isn't what this cleanup actually does)
        $ramAfter = Get-CimInstance Win32_OperatingSystem
        $freeRamMB = [math]::Round($ramAfter.FreePhysicalMemory / 1024, 0)
        $steps += @{ name = 'Memory free right now'; detail = "$freeRamMB MB free." }

        # 5. Re-check live DPC/interrupt latency from the diagnostics watcher's
        # own feed (same data source the Performance tab's DPC card uses) and
        # name the likely driver culprit from the top-CPU list if still high -
        # this is the honest answer instead of a false "should be smoother now"
        $dpcPct = $null
        $topCpuName = $null
        try {
            $diagPath = "$env:TEMP\diagnostics_watch_result.txt"
            if (Test-Path $diagPath) {
                $lastLine = Get-Content $diagPath -Tail 1
                if ($lastLine -match 'DPC:([\d.]+)%') { $dpcPct = [double]$Matches[1] }
                if ($lastLine -match 'TOPCPU:\[([^\]]*)\]') {
                    $first = ($Matches[1] -split ',')[0].Trim()
                    if ($first -match '^([^=]+)=') { $topCpuName = $Matches[1].Trim() }
                }
            }
        } catch { }

        $dpcVerdict = if ($null -eq $dpcPct) {
            "No diagnostics data yet - launch the tracker and wait a few seconds, then check again."
        } elseif ($dpcPct -ge 8) {
            "DPC time is elevated ($dpcPct%) - this is the actual cause of jerky/stuttery input, not memory or disk. Almost always a driver holding the CPU too long. Most likely suspect right now: $(if ($topCpuName) { $topCpuName } else { 'check the Diagnostics tab''s top-CPU list' })."
        } elseif ($dpcPct -ge 3) {
            "DPC time is a little elevated ($dpcPct%) - worth watching, not yet the clear cause."
        } else {
            "DPC time is normal ($dpcPct%) - input lag/stutter is not being caused by driver-level interrupt delay right now. If your mouse is still jerky, look at whichever app is topping the CPU list ($(if ($topCpuName) { $topCpuName } else { 'check the Diagnostics tab' })), or a USB/wireless dongle issue."
        }

        return @{ steps = $steps; dpcPct = $dpcPct; dpcVerdict = $dpcVerdict }
    }

    function Start-Tracking() {
        Remove-DuplicateWatcherProcesses
        # NOTE: a top-level "is anything already running" shortcut used to live
        # here, based on Get-TrackerStatus (whether ANY previously-recorded pid
        # is still alive). Removed 2026-07-13 - it was a real bug: if only
        # LibreHardwareMonitor (recorded in the same pid file) was still alive
        # while the three watcher scripts had actually died, this treated the
        # whole session as "already running" and skipped restarting them,
        # silently leaving Resources/Diagnostics/App Behavior stale for good.
        # The per-script checks below (Test-WatcherScriptRunning) already do
        # this correctly and specifically per script - that's the only dedup
        # guard needed.

        # Each piece starts independently - LibreHardwareMonitor requires admin
        # (it prompts UAC on its own), and if that prompt is denied or can't be
        # shown, that alone must not stop the other three watchers from starting.
        $isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltinRole]::Administrator)
        $newPids = @()
        $warnings = @()

        # Check the live process list before launching - not just whether a
        # file exists at the recorded path. A file check alone can be wrong
        # (the file could've been moved/deleted since, e.g. someone cleaning
        # out a Downloads folder) while an already-running copy is still
        # genuinely running. This is what prevents launching a duplicate.
        $alreadyRunningReader = Get-Process -Name "AmitSensorReader" -ErrorAction SilentlyContinue
        if ($alreadyRunningReader) {
            # Not one of ours to track/stop later - it was already running
            # before we started, so Stop-Tracking should leave it alone.
        } elseif (Test-Path $sensorReaderPath) {
            # AmitSensorReader.exe needs admin (LibreHardwareMonitorLib's
            # driver access requires it, same as the GUI app did). Starting
            # an elevated process this way blocks the calling thread until
            # the user answers the UAC prompt - confirmed live 2026-07-14:
            # this held the entire start-tracking response hostage, so the
            # client's short timeout gave up before the response ever came
            # back. Launching the WATCHER itself elevated (one UAC prompt)
            # avoids that - it starts the reader as its own already-
            # elevated child, then waits on a stop-flag file and kills it
            # directly when signaled. No new elevation ever needed again
            # after this one initial approval, and stopping is a plain,
            # always-reliable file write instead of a second UAC gamble.
            # 2026-11-10: no bare Windows prompt any more (see the sensor permission block above). With the one-time OK given, the Windows task starts the reader.
            if (Test-SensorTask) {
                Remove-Item $lhmStopFlag -ErrorAction SilentlyContinue
                Remove-Item $sensorDataPath -ErrorAction SilentlyContinue
                if (-not (Start-SensorTask)) {
                    $warnings += "The sensor reader could not be started by its Windows task. Resource and diagnostic tracking still work."
                }
            } elseif (-not (Test-SensorDeclined)) {
                $warnings += "Hardware sensors need a one-time OK. Amit is asking with its welcome card. Resource and diagnostic tracking still work."
                if (-not $global:AmitSensorCardAsked) {
                    $global:AmitSensorCardAsked = $true
                    try { [AmitWhisper]::OpenListedMenu('sensor-welcome') | Out-Null } catch {}
                }
            } else {
                $warnings += "Hardware sensors are off (the one-time OK was not given). Amit will ask again later. Resource and diagnostic tracking still work."
            }
        } else {
            # 2026-11-05: the sensor reader (about 72 MB) is no longer inside the installer; it is added on request from the Hardware tab (/api/sensors/install)
            $warnings += "Hardware sensors (temperatures, fans, voltages) are not added on this computer yet. Open the Hardware tab and press Add hardware sensors. Resource and diagnostic tracking still work."
        }

        $activityAlready = Test-WatcherScriptRunning "activity_watcher2.ps1"
        if ($activityAlready) { $newPids += $activityAlready.ProcessId }
        else {
            try {
                $activityProc = Start-Process powershell.exe -ArgumentList "-NoProfile -ExecutionPolicy Bypass -File `"$watcherDir\activity_watcher2.ps1`"" -WindowStyle Hidden -PassThru -ErrorAction Stop
                $newPids += $activityProc.Id
            } catch { $warnings += "activity watcher failed to start: $($_.Exception.Message)" }
        }

        $resourceAlready = Test-WatcherScriptRunning "resource_watcher.ps1"
        if ($resourceAlready) { $newPids += $resourceAlready.ProcessId }
        else {
            try {
                $resourceProc = Start-Process powershell.exe -ArgumentList "-NoProfile -ExecutionPolicy Bypass -File `"$watcherDir\resource_watcher.ps1`"" -WindowStyle Hidden -PassThru -ErrorAction Stop
                $newPids += $resourceProc.Id
            } catch { $warnings += "resource watcher failed to start: $($_.Exception.Message)" }
        }

        $diagAlready = Test-WatcherScriptRunning "diagnostics_watcher.ps1"
        if ($diagAlready) { $newPids += $diagAlready.ProcessId }
        else {
            try {
                $diagProc = Start-Process powershell.exe -ArgumentList "-NoProfile -ExecutionPolicy Bypass -File `"$watcherDir\diagnostics_watcher.ps1`"" -WindowStyle Hidden -PassThru -ErrorAction Stop
                $newPids += $diagProc.Id
            } catch { $warnings += "diagnostics watcher failed to start: $($_.Exception.Message)" }
        }

        $newPids -join "`n" | Set-Content -Path $trackerPidFile -Encoding utf8
        return @{ started = $true; pids = $newPids; elevated = $isAdmin; warnings = $warnings }
    }

    # Start-Tracking behind one lock (v1.02): a page returning after an idle stop and the Hub's own
    # ensure-tracking can arrive within the same second; without this both would launch watchers (and a
    # second elevated sensor-reader prompt). Whoever gets the lock second sees tracking already running
    # and returns $null instead of starting anything.
    function Start-TrackingOnce() {
        $m = New-Object System.Threading.Mutex($false, 'Local\AmitBridgeStartTracking')
        $got = $false
        try {
            try { $got = $m.WaitOne(60000) } catch [System.Threading.AbandonedMutexException] { $got = $true }
            if (-not $got) { return $null }
            if ((Get-TrackerStatus).running) { return $null }
            return (Start-Tracking)
        } finally {
            if ($got) { try { $m.ReleaseMutex() } catch {} }
            $m.Dispose()
        }
    }

    function Stop-Tracking([switch]$KeepSensorReader) {
        $stopped = @()
        if (Test-Path $trackerPidFile) {
            $savedPids = Get-Content $trackerPidFile -ErrorAction SilentlyContinue
            # resource_watcher.ps1 AND diagnostics_watcher.ps1 both get asked
            # nicely first (a stop-flag each checks every loop pass) instead
            # of an immediate force-kill - Ryan's direct request 2026-07-16,
            # extended 2026-07-17 to diagnostics once it also gained a final
            # session-summary write. Both stop flags are set together and
            # waited on in the SAME window (not sequentially - waiting twice
            # would double the shutdown delay for no reason), so both scripts
            # get their full graceful-exit chance in parallel. activity_watcher2
            # still has no summary to produce and stays on the immediate kill
            # it always had. Falls back to a force-kill after a few seconds
            # if either doesn't exit on its own, so Stop always actually
            # stops everything either way.
            $resourceWatcherPid = $null
            $diagnosticsWatcherPid = $null
            foreach ($spid in $savedPids) {
                if ($spid -match '^\d+$') {
                    $proc = Get-CimInstance Win32_Process -Filter "ProcessId=$spid" -ErrorAction SilentlyContinue
                    if ($proc -and $proc.CommandLine -match 'resource_watcher\.ps1') {
                        $resourceWatcherPid = [int]$spid
                    } elseif ($proc -and $proc.CommandLine -match 'diagnostics_watcher\.ps1') {
                        $diagnosticsWatcherPid = [int]$spid
                    }
                }
            }
            if ($resourceWatcherPid -or $diagnosticsWatcherPid) {
                if ($resourceWatcherPid) { New-Item $trackerStopFlag -ItemType File -Force | Out-Null }
                if ($diagnosticsWatcherPid) { New-Item $diagnosticsStopFlag -ItemType File -Force | Out-Null }
                $waited = 0
                while ($waited -lt 8000) {
                    $resourceDone = -not $resourceWatcherPid -or -not (Get-Process -Id $resourceWatcherPid -ErrorAction SilentlyContinue)
                    $diagnosticsDone = -not $diagnosticsWatcherPid -or -not (Get-Process -Id $diagnosticsWatcherPid -ErrorAction SilentlyContinue)
                    if ($resourceDone -and $diagnosticsDone) { break }
                    Start-Sleep -Milliseconds 500
                    $waited += 500
                }
                if ($resourceWatcherPid -and (Get-Process -Id $resourceWatcherPid -ErrorAction SilentlyContinue)) {
                    try { Stop-Process -Id $resourceWatcherPid -Force -ErrorAction SilentlyContinue } catch {}
                }
                if ($diagnosticsWatcherPid -and (Get-Process -Id $diagnosticsWatcherPid -ErrorAction SilentlyContinue)) {
                    try { Stop-Process -Id $diagnosticsWatcherPid -Force -ErrorAction SilentlyContinue } catch {}
                }
                Remove-Item $trackerStopFlag -ErrorAction SilentlyContinue
                Remove-Item $diagnosticsStopFlag -ErrorAction SilentlyContinue
                if ($resourceWatcherPid) { $stopped += $resourceWatcherPid }
                if ($diagnosticsWatcherPid) { $stopped += $diagnosticsWatcherPid }
            }
            foreach ($spid in $savedPids) {
                if ($spid -match '^\d+$' -and [int]$spid -ne $resourceWatcherPid -and [int]$spid -ne $diagnosticsWatcherPid) {
                    try {
                        Stop-Process -Id $spid -Force -ErrorAction SilentlyContinue
                        $stopped += $spid
                    } catch {}
                }
            }
            Remove-Item $trackerPidFile -ErrorAction SilentlyContinue
        }

        # Also stop AmitSensorReader, even if it was already running before
        # this session started it (previously left alone deliberately - Ryan's
        # direct request 2026-07-13: closing the tracker window should shut
        # everything down cleanly, not leave the monitor running invisibly).
        # Signaling the stop-flag is the primary path - the elevated watcher
        # that launched the reader (see Start-Tracking above) is already
        # sitting there watching for exactly this file and kills it directly,
        # no new elevation needed. The plain-kill-then-elevated-fallback only
        # still applies to the one case the flag can't cover: the reader was
        # already running before this session ever touched it, so no
        # elevated watcher for it exists to signal.
        # -KeepSensorReader (v1.02, idle stop only): the reader runs elevated, so stopping it means a Windows
        # permission prompt on every return to the Hub. It is light, so an idle stop leaves it running.
        $lhmProcs = if ($KeepSensorReader) { $null } else { Get-Process -Name "AmitSensorReader" -ErrorAction SilentlyContinue }
        if ($lhmProcs) {
            New-Item $lhmStopFlag -ItemType File -Force | Out-Null
            $lhmWaited = 0
            while ($lhmWaited -lt 5000) {
                if (-not (Get-Process -Name "AmitSensorReader" -ErrorAction SilentlyContinue)) { break }
                Start-Sleep -Milliseconds 500
                $lhmWaited += 500
            }
            $stillRunning = Get-Process -Name "AmitSensorReader" -ErrorAction SilentlyContinue
            if ($stillRunning) {
                # Genuinely wasn't launched by an elevated watcher of ours
                # (e.g. was already running before this session) - fall back
                # to the old best-effort approach for this one case only.
                foreach ($p in $stillRunning) {
                    try { Stop-Process -Id $p.Id -Force -ErrorAction Stop }
                    catch {
                        # 2026-11-10: the reader runs with administrator rights through its Windows task, so ask the task to end it (no Windows prompt)
                        Stop-SensorTask
                    }
                }
            }
            Remove-Item $lhmStopFlag -ErrorAction SilentlyContinue
        }

        return @{ stopped = $true; pids = $stopped }
    }

    function Send-BrowserJson($response) {
        $data = @(Get-BrowserBreakdown)
        $items = $data | ForEach-Object {
            '{"browser":' + (ConvertTo-JsonString $_.browser) + ',"totalProcesses":' + $_.totalProcesses + ',"rendererProcesses":' + $_.rendererProcesses + ',"gpuProcesses":' + $_.gpuProcesses + ',"utilityProcesses":' + $_.utilityProcesses + ',"extensionCount":' + $_.extensionCount + ',"totalMemMB":' + $_.totalMemMB + '}'
        }
        Send-JsonRaw $response ('{"browsers":[' + ($items -join ",") + ']}')
    }

    $request = $context.Request
    $response = $context.Response
    $path = $request.Url.AbsolutePath

    # Private Network Access preflight - a separate, extra check Chrome/Edge
    # added on top of regular CORS specifically for a public HTTPS page (like
    # ask-amit.github.io) calling a private-network target (localhost). The
    # browser sends an OPTIONS request with Access-Control-Request-Private-
    # Network: true BEFORE the real request, and silently blocks everything
    # afterward unless this preflight is answered with Access-Control-Allow-
    # Private-Network: true specifically - a header regular CORS handling
    # (Access-Control-Allow-Origin alone) never sends. Confirmed live
    # 2026-07-15: Launch Tracker failed silently from the GitHub Pages
    # dashboard even though the bridge itself was verified healthy and
    # responding correctly to the exact same call made directly - this was
    # the real, missing piece, not a bridge or launch-logic bug.
    if ($request.HttpMethod -eq 'OPTIONS') {
        $response.StatusCode = 200
        $response.Headers.Add("Access-Control-Allow-Origin", "*")
        $response.Headers.Add("Access-Control-Allow-Private-Network", "true")
        $response.Headers.Add("Access-Control-Allow-Methods", "GET, POST, OPTIONS")
        $response.Headers.Add("Access-Control-Allow-Headers", "Content-Type")
        $response.KeepAlive = $false
        $response.ContentLength64 = 0
        $response.OutputStream.Close()
        return
    }

    try {
        switch ($path) {
            "/" {
                if (Test-Path $dashboardPath) { Send-Html $response (Get-Content $dashboardPath -Raw -Encoding UTF8) }
                else { Send-Html $response "<h1>Dashboard file not found at $dashboardPath</h1>" }
            }
            "/api/device" { Send-Json $response @{ deviceId = $deviceId; deviceName = $deviceName } }
            # ---- Whisper mode (v1.05). The words and the mouse watching live in amit_whisper.cs; these routes only carry messages. ----
            "/whisper" {
                # The page gets this run's secret only when it is opened directly (a browser navigation carries no Origin header).
                # A web page on another site that fetches this address does send an Origin, so it gets the page WITHOUT the secret.
                $whisperPage = Join-Path $watcherDir "amit_whisper.html"
                if (Test-Path $whisperPage) {
                    $wTok = ''
                    if (-not $request.Headers['Origin']) { $wTok = [AmitWhisper]::Token() }
                    Send-Html $response ([System.IO.File]::ReadAllText($whisperPage, [System.Text.Encoding]::UTF8).Replace('__WHISPER_TOKEN__', $wTok))
                }
                else { $response.StatusCode = 404; Send-Html $response "Whisper mode page is not installed." }
            }
            "/api/whisper/wait" {
                # The listening page asks "any command for me?" and is held here (up to 20 s) until there is one.
                if (-not [AmitWhisper]::CheckToken($request.QueryString["k"])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $wSince = -1
                    try { $wSince = [long]$request.QueryString["seq"] } catch {}
                    Send-JsonRaw $response ([AmitWhisper]::WaitCommand($wSince, 20000))
                }
            }
            "/api/whisper/event" {
                if (-not [AmitWhisper]::CheckToken($request.QueryString["k"])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $wReader = New-Object System.IO.StreamReader($request.InputStream, [System.Text.Encoding]::UTF8)
                    $wBody = $wReader.ReadToEnd(); $wReader.Dispose()
                    [AmitWhisper]::OnPageEvent($wBody)
                    Send-JsonRaw $response '{"ok":true}'
                }
            }
            "/api/whisper/status" { Send-JsonRaw $response ([AmitWhisper]::StatusJson()) }
            "/api/whisper/settings" {
                if (-not [AmitWhisper]::CheckToken($request.QueryString["k"])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $wEn = $request.QueryString["enabled"]; $wHold = $request.QueryString["hold"]; $wBtn = $request.QueryString["button"]
                    $wEnter = $request.QueryString["enter"]
                    if ($wEnter) { [void][AmitWhisper]::SetSendEnter($wEnter) }
                    $wReady = $request.QueryString["ready"]
                    if ($wReady) { [void][AmitWhisper]::SetKeepReady($wReady) }
                    $wTextOnly = $request.QueryString["textonly"]
                    if ($wTextOnly) { [void][AmitWhisper]::SetTextOnly($wTextOnly) }
                    Send-JsonRaw $response ([AmitWhisper]::Configure($wEn, $wHold, $wBtn))
                }
            }
            "/api/whisper/test-overlay" {
                if (-not [AmitWhisper]::CheckToken($request.QueryString["k"])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else { Send-JsonRaw $response ('{"overlay":"' + ([AmitWhisper]::TestOverlay("* Whisper mode test box")) + '"}') }
            }
            "/api/whisper/open-hub" {
                if (-not [AmitWhisper]::CheckToken($request.QueryString["k"])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else { Send-JsonRaw $response ([AmitWhisper]::OpenHub()) }
            }            "/api/whisper/learn" {
                if (-not [AmitWhisper]::CheckToken($request.QueryString["k"])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else { Send-JsonRaw $response ([AmitWhisper]::StartLearn()) }
            }
            # ---- Amit Preview, live (2026-11-06): Claude saves the preview it wants to show in preview_current.html (Templates\show_preview.ps1); the Amit Preview
            # window asks for it here every second or two and shows it by itself, so nothing has to be pasted. Read-only: nothing is written by this route.
            # /api/preview/current may be asked by the page itself (file:// page = Origin "null", or the Amit site); /api/preview/open only by a local script (no Origin).
            "/api/preview/current" {
                $pvOrigin = $request.Headers['Origin']
                if ($pvOrigin -and $pvOrigin -ne 'null' -and ($AmitSiteOrigins -notcontains $pvOrigin)) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $pvFile = Join-Path $env:LOCALAPPDATA 'AmitComputerHealth\preview_current.html'
                    if (Test-Path $pvFile) {
                        $pvStamp = [string](Get-Item $pvFile).LastWriteTimeUtc.Ticks
                        if ($request.QueryString["since"] -eq $pvStamp) { Send-JsonRaw $response ('{"stamp":"' + $pvStamp + '","same":true}') }
                        else {
                            # the name of the version this preview belongs to (written by show_preview.ps1; "Amit" when none)
                            $pvNameFile = Join-Path $env:LOCALAPPDATA 'AmitComputerHealth\preview_current.name'
                            $pvName = 'Amit'; if (Test-Path $pvNameFile) { $pvN = ([System.IO.File]::ReadAllText($pvNameFile, [System.Text.Encoding]::UTF8)).Trim(); if ($pvN.Length -gt 0 -and $pvN.Length -le 24) { $pvName = $pvN } }
                            # the details of this preview (app, title, version, date), written by show_preview.ps1
                            $pvMetaFile = Join-Path $env:LOCALAPPDATA 'AmitComputerHealth\preview_current.meta.json'
                            $pvMeta = 'null'; if (Test-Path $pvMetaFile) { $pvM = ([System.IO.File]::ReadAllText($pvMetaFile, [System.Text.Encoding]::UTF8)).Trim(); if ($pvM.StartsWith('{')) { $pvMeta = $pvM } }
                            Send-JsonRaw $response ('{"stamp":"' + $pvStamp + '","name":' + (ConvertTo-JsonString $pvName) + ',"meta":' + $pvMeta + ',"html":' + (ConvertTo-JsonString ([System.IO.File]::ReadAllText($pvFile, [System.Text.Encoding]::UTF8))) + '}')
                        }
                    }
                    else { Send-JsonRaw $response '{"stamp":"","html":""}' }
                }
            }
            # The usage widget (amit_usage_widget.js, bottom of every page's right rail) asks for the person's last measured Claude 5-hour and weekly readings.
            # amit_coder_engine.js saves them (usage_current.json) whenever Claude Code reports them; nothing is measured here. Read-only; same Origin rule as /api/preview/current.
            "/api/usage" {
                $usO = $request.Headers['Origin']
                if ($usO -and $usO -ne 'null' -and ($AmitSiteOrigins -notcontains $usO)) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $usF = Join-Path $env:LOCALAPPDATA 'AmitComputerHealth\usage_current.json'
                    if (Test-Path $usF) {
                        $usStamp = [string](Get-Item $usF).LastWriteTimeUtc.Ticks
                        if ($request.QueryString["since"] -eq $usStamp) { Send-JsonRaw $response ('{"stamp":"' + $usStamp + '","same":true}') }
                        else {
                            $usT = ([System.IO.File]::ReadAllText($usF, [System.Text.Encoding]::UTF8)).Trim()
                            if ($usT.StartsWith('{') -and $usT.EndsWith('}')) { Send-JsonRaw $response ('{"stamp":"' + $usStamp + '",' + $usT.Substring(1)) } else { Send-JsonRaw $response '{"stamp":"","at":0}' }
                        }
                    }
                    else { Send-JsonRaw $response '{"stamp":"","at":0}' }
                }
            }
            # The history of every preview Claude sent (show_preview.ps1 files each one in preview_history\ with its app, title, version and date). Read-only; same Origin rule.
            "/api/preview/history" {
                $pvHO = $request.Headers['Origin']
                if ($pvHO -and $pvHO -ne 'null' -and ($AmitSiteOrigins -notcontains $pvHO)) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $pvHF = Join-Path $env:LOCALAPPDATA 'AmitComputerHealth\preview_history\index.json'
                    $pvHT = '[]'; if (Test-Path $pvHF) { $pvHR = ([System.IO.File]::ReadAllText($pvHF, [System.Text.Encoding]::UTF8)).Trim(); if ($pvHR.StartsWith('[')) { $pvHT = $pvHR } }
                    Send-JsonRaw $response ('{"items":' + $pvHT + '}')
                }
            }
            "/api/preview/item" {
                $pvIO = $request.Headers['Origin']
                $pvId = [string]$request.QueryString["id"]
                if ($pvIO -and $pvIO -ne 'null' -and ($AmitSiteOrigins -notcontains $pvIO)) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                elseif ($pvId -notmatch '^[0-9A-Za-z-]{6,40}$') { Send-JsonRaw $response '{"error":"bad id"}' 400 }
                else {
                    $pvIDir = Join-Path $env:LOCALAPPDATA 'AmitComputerHealth\preview_history'
                    $pvIH = Join-Path $pvIDir ($pvId + '.html'); $pvIJ = Join-Path $pvIDir ($pvId + '.json')
                    if (-not (Test-Path $pvIH)) { Send-JsonRaw $response '{"error":"not found"}' 404 }
                    else {
                        $pvIM = 'null'; if (Test-Path $pvIJ) { $pvIMr = ([System.IO.File]::ReadAllText($pvIJ, [System.Text.Encoding]::UTF8)).Trim(); if ($pvIMr.StartsWith('{')) { $pvIM = $pvIMr } }
                        Send-JsonRaw $response ('{"meta":' + $pvIM + ',"html":' + (ConvertTo-JsonString ([System.IO.File]::ReadAllText($pvIH, [System.Text.Encoding]::UTF8))) + '}')
                    }
                }
            }
            # The Amit Preview page keeps the person's versions (one per AI's answer) on this computer and sends a copy here, so Claude can read them when asked
            # ("I like version 3's look and version 1's functionality"). Written only by the page itself (Origin "null" or the Amit site); nothing is ever read back out to a web page.
            "/api/preview/save" {
                $pvSO = $request.Headers['Origin']
                if ($request.HttpMethod -ne 'POST' -or ($pvSO -and $pvSO -ne 'null' -and ($AmitSiteOrigins -notcontains $pvSO))) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $pvSR = New-Object System.IO.StreamReader($request.InputStream, [System.Text.Encoding]::UTF8)
                    $pvSB = $pvSR.ReadToEnd(); $pvSR.Dispose()
                    if ($pvSB.Length -gt 8000000) { Send-JsonRaw $response '{"error":"too big"}' 413 }
                    else {
                        $pvSDir = Join-Path $env:LOCALAPPDATA 'AmitComputerHealth'
                        # ?archive=N keeps a finished set as its own file (preview_set_N.json); otherwise the current set is saved as preview_versions.json
                        $pvArch = 0; [void][int]::TryParse([string]$request.QueryString["archive"], [ref]$pvArch)
                        $pvSName = if ($pvArch -gt 0 -and $pvArch -lt 100000) { "preview_set_$pvArch.json" } else { 'preview_versions.json' }
                        [System.IO.File]::WriteAllText((Join-Path $pvSDir $pvSName), $pvSB, (New-Object System.Text.UTF8Encoding($false)))
                        Send-JsonRaw $response '{"ok":true}'
                    }
                }
            }
            "/api/preview/open" {
                if ($request.Headers['Origin']) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else { Send-JsonRaw $response ([AmitWhisper]::OpenPreviewWindow()) }
            }
            # 2.47: Amit opens a question/request popup (AmitQuestionPopup.html) for Ryan. Only a local script opens it (no Origin), the same rule as /api/preview/open.
            # Body: {"kind":"question"|"request","items":[{"text":"...","options":["...","..."]}]}
            "/api/question/open" {
                if ($request.Headers['Origin']) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $qoR = New-Object System.IO.StreamReader($request.InputStream, [System.Text.Encoding]::UTF8)
                    $qoB = $qoR.ReadToEnd(); $qoR.Dispose()
                    if ($qoB.Length -gt 20000 -or -not $qoB.TrimStart().StartsWith('{')) { Send-JsonRaw $response '{"error":"bad"}' 400 }
                    else { Send-JsonRaw $response ([AmitWhisper]::OpenQuestionWindow($qoB)) }
                }
            }
            # The question window's microphone: the SAME listening Dictate already uses, already permissioned, so the window never asks for its own
            # microphone access. Only the question window itself calls these (Origin "null", a local file:// page), same rule as /api/preview/current.
            "/api/question/mic-on" {
                $qmO = $request.Headers['Origin']
                if ($qmO -and $qmO -ne 'null' -and ($AmitSiteOrigins -notcontains $qmO)) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else { Send-JsonRaw $response ([AmitWhisper]::QuestionMicOn()) }
            }
            "/api/question/mic-off" {
                $qmfO = $request.Headers['Origin']
                if ($qmfO -and $qmfO -ne 'null' -and ($AmitSiteOrigins -notcontains $qmfO)) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else { Send-JsonRaw $response ([AmitWhisper]::QuestionMicOff()) }
            }
            "/api/question/mic-words" {
                $qmwO = $request.Headers['Origin']
                if ($qmwO -and $qmwO -ne 'null' -and ($AmitSiteOrigins -notcontains $qmwO)) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $qmwAfter = [int64]-1; $qmwN = [int64]0; [void][int64]::TryParse([string]$request.QueryString['after'], [ref]$qmwN); $qmwAfter = $qmwN
                    Send-JsonRaw $response ([AmitWhisper]::QuestionMicWait($qmwAfter, 4000))
                }
            }
            # The page posts its finished answer here (Origin "null", a local file:// window); a local script (no Origin) reads it back, same pattern as /api/preview/status.
            "/api/question/result" {
                $qrO = $request.Headers['Origin']
                $qrF = Join-Path $env:LOCALAPPDATA 'AmitComputerHealth\question_result.json'
                if ($request.HttpMethod -eq 'POST') {
                    if ($qrO -and $qrO -ne 'null' -and ($AmitSiteOrigins -notcontains $qrO)) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                    else {
                        $qrR = New-Object System.IO.StreamReader($request.InputStream, [System.Text.Encoding]::UTF8)
                        $qrB = $qrR.ReadToEnd(); $qrR.Dispose()
                        if ($qrB.Length -gt 20000 -or -not $qrB.TrimStart().StartsWith('{')) { Send-JsonRaw $response '{"error":"bad"}' 400 }
                        else { [System.IO.File]::WriteAllText($qrF, $qrB, (New-Object System.Text.UTF8Encoding($false))); Send-JsonRaw $response '{"ok":true}' }
                    }
                }
                elseif ($qrO) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $qrT = '{}'; if (Test-Path $qrF) { $qrX = ([System.IO.File]::ReadAllText($qrF, [System.Text.Encoding]::UTF8)).Trim(); if ($qrX.StartsWith('{')) { $qrT = $qrX } }
                    Send-JsonRaw $response $qrT
                }
            }
            # 2.52: the question window says what it did (shown, picked, closed), for the Helper's log. Same rule as /api/question/result.
            "/api/question/note" {
                $qnO = $request.Headers['Origin']
                if ($qnO -and $qnO -ne 'null' -and ($AmitSiteOrigins -notcontains $qnO)) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $qnR = New-Object System.IO.StreamReader($request.InputStream, [System.Text.Encoding]::UTF8)
                    $qnB = $qnR.ReadToEnd(); $qnR.Dispose()
                    if ($qnB.Length -gt 600) { Send-JsonRaw $response '{"error":"bad"}' 400 }
                    else { Send-JsonRaw $response ([AmitWhisper]::QuestionNote($qnB)) }
                }
            }
            # What the Amit Preview page decided about a send (page v2.17 on): it checks that the preview came with its details and reports here, stamped with the
            # send's stamp. The page writes it (POST: Origin "null" or the Amit site); only a local script reads it back (GET, no Origin), so show_preview.ps1 can tell the sender.
            "/api/preview/status" {
                $pvStO = $request.Headers['Origin']
                $pvStF = Join-Path $env:LOCALAPPDATA 'AmitComputerHealth\preview_status.json'
                if ($request.HttpMethod -eq 'POST') {
                    if ($pvStO -and $pvStO -ne 'null' -and ($AmitSiteOrigins -notcontains $pvStO)) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                    else {
                        $pvStR = New-Object System.IO.StreamReader($request.InputStream, [System.Text.Encoding]::UTF8)
                        $pvStB = $pvStR.ReadToEnd(); $pvStR.Dispose()
                        if ($pvStB.Length -gt 20000 -or -not $pvStB.TrimStart().StartsWith('{')) { Send-JsonRaw $response '{"error":"bad"}' 400 }
                        else { [System.IO.File]::WriteAllText($pvStF, $pvStB, (New-Object System.Text.UTF8Encoding($false))); Send-JsonRaw $response '{"ok":true}' }
                    }
                }
                elseif ($pvStO) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $pvStT = '{}'; if (Test-Path $pvStF) { $pvStX = ([System.IO.File]::ReadAllText($pvStF, [System.Text.Encoding]::UTF8)).Trim(); if ($pvStX.StartsWith('{')) { $pvStT = $pvStX } }
                    Send-JsonRaw $response $pvStT
                }
            }
            # Press an Amit Helper bar button from a program or an AI (not with the mouse): GET /api/bar/press?profile=Amit%20Coder&button=Amit%20PreView.
            # Only local callers (no Origin). It runs the button's "preview" step (opens the Amit Preview window) and RETURNS the text of its "note" steps, so whoever pressed the
            # button is handed the instructions that belong to it (for the preview button: how to send a preview, and what details are required). Any other kind of step is
            # not run here (the bar itself does those when a person presses the button); they are listed under "skipped".
            "/api/bar/press" {
                if ($request.Headers['Origin']) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $bpP = [string]$request.QueryString["profile"]; $bpB = [string]$request.QueryString["button"]
                    $bpFile = Join-Path $env:LOCALAPPDATA 'AmitComputerHealth\amit_bar.json'
                    Add-Type -AssemblyName System.Web.Extensions -ErrorAction SilentlyContinue
                    $bpJs = New-Object System.Web.Script.Serialization.JavaScriptSerializer
                    $bpBtn = $null
                    if (Test-Path $bpFile) {
                        try {
                            $bpCfg = $bpJs.DeserializeObject([System.IO.File]::ReadAllText($bpFile, [System.Text.Encoding]::UTF8))
                            foreach ($bpPr in @($bpCfg['profiles'])) { if ([string]$bpPr['name'] -ieq $bpP) { foreach ($bpBt in @($bpPr['buttons'])) { if ([string]$bpBt['name'] -ieq $bpB) { $bpBtn = $bpBt } } } }
                        } catch { $bpBtn = $null }
                    }
                    if (-not $bpBtn) { Send-JsonRaw $response '{"ok":false,"error":"no such button"}' 404 }
                    else {
                        $bpNotes = New-Object System.Collections.ArrayList; $bpDid = New-Object System.Collections.ArrayList; $bpSkip = New-Object System.Collections.ArrayList
                        foreach ($bpSt in @($bpBtn['steps'])) {
                            $bpK = [string]$bpSt['t']
                            if ($bpK -eq 'preview') { [void][AmitWhisper]::OpenPreviewWindow(); [void]$bpDid.Add('preview') }
                            elseif ($bpK -eq 'note') { [void]$bpNotes.Add([string]$bpSt['text']) }
                            elseif ($bpK -eq 'preview_rules') {
                                # the rules for sending a preview live in ONE place, the first block of the Amit Preview page itself; this step hands them out (the sync keeps a step's text to 300 characters, so they are never stored in the button)
                                $bpPg = Join-Path $watcherDir 'AmitPreview.html'
                                if (Test-Path $bpPg) {
                                    $bpRm = [regex]::Match([System.IO.File]::ReadAllText($bpPg, [System.Text.Encoding]::UTF8), '<script type="text/plain" id="pvRules">\s*(.*?)\s*</script>', 'Singleline')
                                    if ($bpRm.Success) { [void]$bpNotes.Add($bpRm.Groups[1].Value.Trim()); [void]$bpDid.Add('preview_rules') }
                                }
                            }
                            elseif ($bpK -ne 'wait') { [void]$bpSkip.Add($bpK) }
                        }
                        $bpOut = New-Object 'System.Collections.Generic.Dictionary[string,object]'
                        $bpOut['ok'] = $true; $bpOut['button'] = [string]$bpBtn['name']; $bpOut['did'] = @($bpDid); $bpOut['notes'] = @($bpNotes); $bpOut['skipped'] = @($bpSkip)
                        Send-JsonRaw $response ($bpJs.Serialize($bpOut))
                    }
                }
            }
            # ---- Dictate (v1.56): the Dictate window (page amit_dictate.html). The words are heard in the page itself; Place waits here for the next left click on a text box and types the message there. ----
            "/dictate" {
                # Gets this run's secret only when opened directly (same rule as /whisper and /talk).
                $dictPage = Join-Path $watcherDir "amit_dictate.html"
                if (Test-Path $dictPage) {
                    $dTok = ''
                    if (-not $request.Headers['Origin']) { $dTok = [AmitWhisper]::Token() }
                    Send-Html $response ([System.IO.File]::ReadAllText($dictPage, [System.Text.Encoding]::UTF8).Replace('__WHISPER_TOKEN__', $dTok).Replace('__START__', [AmitWhisper]::StartId()))
                }
                else { $response.StatusCode = 404; Send-Html $response "The Dictate page is not installed." }
            }
            # ---- Amit welcome card (2026-11-10): "Amit is waking up" at sign-in, and the ONE-TIME sensor permission. Same secret rule as /dictate. ----
            "/sensors-welcome" {
                $swTok = ''
                if (-not $request.Headers['Origin']) { $swTok = [AmitWhisper]::Token() }
                $swHtml = @'
<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Amit initializing</title><link rel="icon" href="data:image/x-icon;base64,__ICON__">
<style>
*{box-sizing:border-box}html,body{margin:0;height:100%}
body{font:14px/1.45 "Segoe UI",system-ui,sans-serif;background:#161c28;color:#e8ecf3;border:2px solid #c9a24a;padding:16px;display:flex;flex-direction:column;overflow:hidden}
body.err{border-color:#e0605a}
#root{flex:1;position:relative;display:flex;flex-direction:column;min-height:0}
.hd{display:flex;gap:12px;align-items:center;margin-bottom:8px}
.logo{width:42px;height:42px;border-radius:50%;background:radial-gradient(circle at 35% 30%,#f2d98a,#b8862b);display:grid;place-items:center;color:#2a1c00;font-weight:700;font-size:22px;flex:none}
.logo.pulse{animation:pl 1.4s ease-in-out infinite}@keyframes pl{50%{box-shadow:0 0 0 8px #c9a24a33}}
.ti{font-weight:600;font-size:16px}
p{margin:6px 0;color:#cdd6e4}
ul{list-style:none;padding:0;margin:8px 0}li{padding:2px 0;color:#cdd6e4}li.d::before{content:"\2713  ";color:#8fd19e}
.btns{display:flex;gap:8px;margin-top:auto;padding-top:10px}
button{flex:1;padding:10px;border-radius:8px;border:1px solid #2c3750;background:#1f2838;color:#e8ecf3;cursor:pointer;font:inherit}
button.go{background:#c9a24a;color:#1a1405;border-color:#c9a24a;font-weight:600}
.step{display:flex;gap:10px;align-items:flex-start;padding:7px 0}
.ic{width:22px;height:22px;border-radius:50%;flex:none;display:grid;place-items:center;font-size:13px;font-weight:700;border:2px solid #3a4560;color:#9aa6b8;margin-top:1px}
.ic.wk{border-color:#c9a24a;border-top-color:transparent;animation:sp .8s linear infinite}@keyframes sp{to{transform:rotate(360deg)}}
.ic.ok{background:#2e7d4f;border-color:#2e7d4f;position:relative}.ic.no{background:#c0443d;border-color:#c0443d;position:relative}
.ic.ok::before{content:"";position:absolute;left:6px;top:2px;width:5px;height:10px;border:solid #fff;border-width:0 2.5px 2.5px 0;transform:rotate(45deg)}
.ic.no::before,.ic.no::after{content:"";position:absolute;left:8px;top:3px;width:2.5px;height:12px;background:#fff;border-radius:1px}
.ic.no::before{transform:rotate(45deg)}.ic.no::after{transform:rotate(-45deg)}
.st b{display:block;font-weight:600}.st span{font-size:12.5px;color:#9aa6b8}.st span.g{color:#8fd19e}.st span.r{color:#ff9a94}
.word2{align-self:center;margin:18px 0 8px;transform:rotate(-8deg) scale(.85);font-size:28px;font-weight:800;letter-spacing:.05em;color:#f2d98a;text-shadow:0 3px 12px #000;opacity:0;transition:.4s;white-space:nowrap}
.word2.on{opacity:1;transform:rotate(-8deg) scale(1)}
.fade{transition:opacity .8s;opacity:0}
</style></head><body><div id="root"></div>
<script>
var TOK='__TOKEN__',root=document.getElementById('root'),run=0;
function sl(ms){return new Promise(function(r){setTimeout(r,ms)})}
function esc(s){return String(s==null?'':s).replace(/[&<>]/g,function(c){return {'&':'&amp;','<':'&lt;','>':'&gt;'}[c]})}
function hd(c,t){return '<div class="hd"><div class="ti">'+t+'</div></div>'}
function closeSoon(ms){setTimeout(function(){root.className='fade';setTimeout(function(){try{window.close()}catch(e){}},900)},ms)}
var STEPS=[
 {t:"Your computer monitor",failName:"Your computer monitor did not initialize",to:18000,fix:"http://localhost:8710/",fixName:"Open your computer monitor"},
 {t:"Connecting your helper",failName:"Your helper did not initialize",to:10000,fix:"https://ask-amit.github.io/Amit/AmitFix/AmitFix.html",fixName:"Open Amit Fix"},
 {t:"Initializing Amit Helper",failName:"Amit Helper did not initialize",to:9000,fix:"https://ask-amit.github.io/Amit/AmitFix/AmitFix.html",fixName:"Open Amit Fix"}];
// the window opens only as big as what it shows: the page measures itself and asks the Helper to resize the window (its bottom-right corner stays put)
var fitT=0,lastFit='';
function fit(){
 var w=document.body.className==='err'?400:(root.querySelector('.step')?340:420);
 try{
  document.body.style.width=w+'px';root.style.flex='none';
  var h=root.offsetHeight+36;
  root.style.flex='';document.body.style.width='';
  var dpr=window.devicePixelRatio||1;
  var ow=Math.round((w+(window.outerWidth-window.innerWidth))*dpr),oh=Math.round((h+(window.outerHeight-window.innerHeight))*dpr);
  var key=ow+'x'+oh;if(key===lastFit)return;lastFit=key;
  fetch('/api/welcome/size?w='+ow+'&h='+oh+'&k='+TOK,{method:'POST'}).catch(function(){});
 }catch(e){}
}
new MutationObserver(function(){clearTimeout(fitT);fitT=setTimeout(fit,30)}).observe(root,{childList:true});function draw(st,dt,title,foot,word,pulse){
 var h=hd(pulse?'pulse':'',title);
 STEPS.forEach(function(s,i){var x=st[i]||'';var ic='';var cls=x=='wk'?'ic wk':x=='ok'?'ic ok':x=='no'?'ic no':'ic';
  var sub=x=='ok'?'<span class="g">'+esc(dt[i])+'</span>':x=='no'?'<span class="r">'+esc(dt[i])+'</span>':x=='wk'?'<span>Checking\u2026</span>':'<span>Waiting</span>';
  h+='<div class="step"><div class="'+cls+'">'+ic+'</div><div class="st"><b>'+s.t+'</b>'+sub+'</div></div>'});
 root.innerHTML=h+(foot||'')+(word?'<div class="word2" id="w2">INITIALIZED</div>':'');
}
// each check answers quickly (ok, fail or still starting); this asks again until it is ok or fail, or the time for that step is up
async function poll(n,me){
 var t0=Date.now(),first=1,last={state:'pending',detail:''};
 while(Date.now()-t0<STEPS[n-1].to){
  try{var r=await fetch('/api/welcome/step?n='+n+'&first='+first+'&k='+TOK,{method:'POST'});last=await r.json();first=0;if(last.state!=='pending')return last}catch(e){}
  await sl(600);if(me!=run)return {state:'stale'};
 }
 return {state:'fail',detail:'Did not start in time'+(last.detail?' ('+last.detail+')':'')};
}
async function sequence(){
 var me=++run,st=[],dt=[];
 document.body.className='';
 draw(st,dt,'Initializing','',false,true);
 for(var i=0;i<3;i++){
  st[i]='wk';draw(st,dt,'Initializing','',false,true);
  var hold=sl(1300);
  var res=await poll(i+1,me);await hold;if(me!=run)return;
  if(res.state==='ok'){st[i]='ok';dt[i]=res.detail||'Ready';draw(st,dt,'Initializing','',false,true);await sl(400);if(me!=run)return}
  else{st[i]='no';dt[i]=res.detail||'This did not start';failure(i,st,dt);return}
 }
 draw(st,dt,'Everything is up and running','',true,false);
 await sl(60);var w=document.getElementById('w2');if(w)w.className='word2 on';
 await sl(2300);if(me!=run)return;
 closeSoon(100);
}
function failure(i,st,dt){
 document.body.className='err';
 var foot='<div class="btns"><button class="go" id="fx">'+esc(STEPS[i].fixName)+'</button><button id="rt">Try again</button><button id="cl">Close</button></div>';
 draw(st,dt,STEPS[i].failName,foot,false,false);
 document.getElementById('fx').onclick=function(){try{window.open(STEPS[i].fix,'_blank')}catch(e){}};
 document.getElementById('rt').onclick=function(){sequence()};
 document.getElementById('cl').onclick=function(){try{window.close()}catch(e){}};
}
function ask(){
 root.innerHTML=hd('pulse',"Let Amit watch over your computer's health")+
 '<p>Amit can keep an eye on how hard your computer is working and how hot it is running, so you hear about a problem <b>before it becomes one</b>.</p>'+
 '<ul><li class="d">Catches overheating before it slows or freezes your computer</li><li class="d">Helps find the real reason when something runs slow or crashes</li><li class="d">Helps your computer last longer</li></ul>'+
 '<p>Windows needs your OK for this <b>one time</b>. Its box may say <i>PowerShell</i>; that is just how Windows asks. Amit only reads, and it all stays on your computer. The same OK also lets Windows keep a small record if one of Amit\'s programs ever crashes, so the reason can be found.</p>'+
 '<div class="btns"><button id="no">Not now</button><button class="go" id="yes">Yes, watch over my computer</button></div>';
 var watch=setInterval(function(){fetch('/api/sensors/welcome').then(function(r){return r.json()}).then(function(s){if(s.taskExists&&document.getElementById('yes')){clearInterval(watch);sequence()}}).catch(function(){})},2000);
 document.getElementById('no').onclick=function(){clearInterval(watch);fetch('/api/sensors/decline?k='+TOK,{method:'POST'}).catch(function(){});sequence()};
 document.getElementById('yes').onclick=function(){
  clearInterval(watch);
  root.innerHTML=hd('pulse','Waiting for Windows\u2026')+'<p>Windows is asking for your OK. Please answer Yes in its box.</p>';
  fetch('/api/sensors/enable?k='+TOK,{method:'POST'}).catch(function(){});
  var n=0,t=setInterval(function(){n++;
   fetch('/api/sensors/welcome').then(function(r){return r.json()}).then(function(s){
    if(s.taskExists){clearInterval(t);fetch('/api/sensors/start?k='+TOK,{method:'POST'}).catch(function(){});sequence()}
    else if(s.enable==='declined'){clearInterval(t);sequence()}
    else if(s.enable==='done'&&n>3){clearInterval(t);root.innerHTML=hd('','That did not finish')+'<p>Windows did not finish setting this up. Amit will ask again next time.</p>';setTimeout(sequence,3500)}
   }).catch(function(){});
   if(n>150){clearInterval(t);sequence()}
  },1000)}
}
fetch('/api/sensors/welcome').then(function(r){return r.json()}).then(function(s){if(s.mode==='ask')ask();else sequence()}).catch(function(){sequence()});
</script></body></html>
'@
                $swIcon = ''; try { $swIcon = [Convert]::ToBase64String([System.IO.File]::ReadAllBytes((Join-Path $watcherDir 'amit_icon.ico'))) } catch {}
                Send-Html $response ($swHtml.Replace('__TOKEN__', $swTok).Replace('__ICON__', $swIcon))
            }
            "/api/sensors/welcome" {
                $swMode = Get-SensorCardMode
                $swTask = Test-SensorTask
                $swEn = ''
                try { if (Test-Path $sensorEnableResult) { $swEn = ([System.IO.File]::ReadAllText($sensorEnableResult)).Trim() } } catch {}
                if ($swEn -eq 'declined') { try { 'declined' | Set-Content -Path $sensorDeclinedFlag -Encoding ASCII } catch {} }
                Send-JsonRaw $response ('{"mode":"' + $swMode + '","taskExists":' + $swTask.ToString().ToLower() + ',"enable":"' + $swEn + '"}')
            }
            "/api/welcome/step" {
                if (-not [AmitWhisper]::CheckToken($request.QueryString["k"])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $wsN = 0; [void][int]::TryParse([string]$request.QueryString["n"], [ref]$wsN)
                    $wsFirst = ($request.QueryString["first"] -eq "1")
                    $wsOut = '{"state":"fail","detail":"Unknown step"}'
                    # self-test hook: a file holding a step number makes that step fail on purpose (to see the failure screen); nothing else uses it
                    $wsTf = ''
                    try { $tfp = "$env:TEMP\amit_welcome_testfail.txt"; if (Test-Path $tfp) { $wsTf = ([System.IO.File]::ReadAllText($tfp)).Trim() } } catch {}
                    try {
                        if ($wsTf -eq [string]$wsN) { $wsOut = '{"state":"fail","detail":"Test failure on purpose"}' }
                        elseif ($wsN -eq 1) { $wsOut = Get-WelcomeHealth }
                        elseif ($wsN -eq 2) { $wsOut = [AmitWhisper]::WelcomeBar($wsFirst, $true) }
                        elseif ($wsN -eq 3) { $wsOut = [AmitWhisper]::WelcomeLive($wsFirst, $true) }
                    } catch {
                        $wsMsg = ([string]$_.Exception.Message) -replace '[\r\n"\\]', ' '
                        if ($wsMsg.Length -gt 110) { $wsMsg = $wsMsg.Substring(0, 110) }
                        $wsOut = '{"state":"fail","detail":"The check itself failed (' + $wsMsg + ')"}'
                    }
                    Send-JsonRaw $response $wsOut
                }
            }
            "/api/welcome/size" {
                if (-not [AmitWhisper]::CheckToken($request.QueryString["k"])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $szW = 0; $szH = 0
                    [void][int]::TryParse([string]$request.QueryString["w"], [ref]$szW); [void][int]::TryParse([string]$request.QueryString["h"], [ref]$szH)
                    Send-JsonRaw $response ([AmitWhisper]::WelcomeSize($szW, $szH))
                }
            }
            "/api/welcome/quiet-check" {
                # read-only version for the silent sign-in (switch OFF): nothing is shown; the Helper bar is only made sure to be running
                $qOk = $false
                try {
                    $q1 = Get-WelcomeHealth; $q2 = [AmitWhisper]::WelcomeBar($true, $false); $q3 = [AmitWhisper]::WelcomeLive($false, $false)
                    $qOk = ($q1 -like '*"state":"ok"*') -and ($q2 -like '*"state":"ok"*') -and ($q3 -like '*"state":"ok"*')
                } catch {}
                Send-JsonRaw $response ('{"ok":' + $qOk.ToString().ToLower() + '}')
            }
            "/api/welcome/setting" {
                if ($request.HttpMethod -eq 'POST') {
                    if (-not [AmitWhisper]::CheckToken($request.QueryString["k"])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                    else {
                        if ($request.QueryString["full"] -eq "0") { try { 'off' | Set-Content -Path $welcomeOffFlag -Encoding ASCII } catch {} }
                        else { Remove-Item $welcomeOffFlag -ErrorAction SilentlyContinue }
                        Send-JsonRaw $response ('{"full":' + (-not (Test-Path $welcomeOffFlag)).ToString().ToLower() + '}')
                    }
                } else { Send-JsonRaw $response ('{"full":' + (-not (Test-Path $welcomeOffFlag)).ToString().ToLower() + '}') }
            }
            "/api/sensors/start" {
                # The card calls this once the one-time OK exists: start the reader now (through its Windows task) instead of waiting for the next sign-in.
                if (-not [AmitWhisper]::CheckToken($request.QueryString["k"])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $swStarted = $false
                    try {
                        if ((Test-SensorTask) -and -not (Get-Process -Name "AmitSensorReader" -ErrorAction SilentlyContinue)) {
                            Remove-Item $lhmStopFlag -ErrorAction SilentlyContinue
                            Remove-Item $sensorDataPath -ErrorAction SilentlyContinue
                            $swStarted = Start-SensorTask
                        }
                    } catch {}
                    Send-JsonRaw $response ('{"started":' + $swStarted.ToString().ToLower() + '}')
                }
            }
            "/api/sensors/card-open" {
                # Called once at sign-in by the auto-start. 'wake' only right after sign-in (never after an update restart); 'ask' is opened by Start-Tracking itself.
                $swOpen = $false
                try {
                    $swMode2 = Get-SensorCardMode
                    $explorerAge = 9999
                    $ex = Get-Process -Name explorer -ErrorAction SilentlyContinue | Sort-Object StartTime | Select-Object -First 1
                    if ($ex) { $explorerAge = ((Get-Date) - $ex.StartTime).TotalMinutes }
                    if ($swMode2 -eq 'wake' -and $explorerAge -lt 5) {
                        $port = $request.Url.Port
                        if (Test-Path $welcomeOffFlag) {
                            # switch OFF: check quietly in a hidden PowerShell; the card opens only if something does not come up
                            $quietCmd = "Start-Sleep -Seconds 4; `$bad=`$true; for(`$i=0;`$i -lt 20;`$i++){ try { `$r=Invoke-RestMethod -Uri 'http://localhost:$port/api/welcome/quiet-check' -TimeoutSec 8; if(`$r.ok){`$bad=`$false;break} } catch {}; Start-Sleep -Seconds 2 }; if(`$bad){ try { Invoke-RestMethod -Uri 'http://localhost:$port/api/menu/open?id=sensor-welcome' -TimeoutSec 8 | Out-Null } catch {} }"
                            Start-Process powershell.exe -ArgumentList "-NoProfile -WindowStyle Hidden -Command `"$quietCmd`"" -WindowStyle Hidden -ErrorAction SilentlyContinue
                        } else { $swOpen = $true }
                    }
                    elseif ($swMode2 -eq 'ask' -and -not $global:AmitSensorCardAsked) { $global:AmitSensorCardAsked = $true; $swOpen = $true }
                    if ($swOpen) { [AmitWhisper]::OpenListedMenu('sensor-welcome') | Out-Null }
                } catch {}
                Send-JsonRaw $response ('{"opened":' + $swOpen.ToString().ToLower() + '}')
            }
            "/api/sensors/decline" {
                if (-not [AmitWhisper]::CheckToken($request.QueryString["k"])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    try { 'declined' | Set-Content -Path $sensorDeclinedFlag -Encoding ASCII } catch {}
                    Send-JsonRaw $response '{"ok":true}'
                }
            }
            "/api/sensors/enable" {
                if (-not [AmitWhisper]::CheckToken($request.QueryString["k"])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                elseif (-not (Test-Path $sensorReaderPath)) { Send-JsonRaw $response '{"ok":false,"error":"The hardware sensors are not added on this computer yet."}' }
                else {
                    Remove-Item $sensorEnableResult -ErrorAction SilentlyContinue
                    Remove-Item $sensorDeclinedFlag -ErrorAction SilentlyContinue
                    $q = { param($s) ([string]$s).Replace("'", "''") }
                    $regScript = @'
$ErrorActionPreference='Stop'
$src='__SRC__'
$dstDir=Join-Path $env:ProgramFiles 'Amit'
New-Item -ItemType Directory -Force -Path $dstDir | Out-Null
$dst=Join-Path $dstDir 'AmitSensorReader.exe'
Copy-Item -LiteralPath $src -Destination $dst -Force
$a=New-ScheduledTaskAction -Execute (Join-Path $env:SystemRoot 'System32\conhost.exe') -Argument ('--headless "' + $dst + '" "__DATA__" "__FLAG__"')
$p=New-ScheduledTaskPrincipal -UserId '__USER__' -LogonType Interactive -RunLevel Highest
$s=New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit ([TimeSpan]::Zero) -MultipleInstances IgnoreNew
Register-ScheduledTask -TaskName '__TASK__' -Action $a -Principal $p -Settings $s -Description 'Starts the Amit hardware sensor reader (temperatures, fans, voltages) with the permission given once. It only reads.' -Force | Out-Null
# Crash dumps (v1.16): the same one OK also asks Windows to keep a small crash record when one of the Amit programs crashes, so the reason can be found.
# Windows' own "LocalDumps" setting (administrator only); it writes into this person's own AmitComputerHealth\data\appcrash\dumps folder, 3 files per program. Never blocks the sensors.
try {
    $ld='HKLM:\SOFTWARE\Microsoft\Windows\Windows Error Reporting\LocalDumps'
    foreach ($pn in 'powershell.exe','node.exe','AmitBar.exe','AmitTracker.exe') {
        $k = Join-Path $ld $pn
        New-Item -Path $k -Force | Out-Null
        New-ItemProperty -Path $k -Name 'DumpFolder' -PropertyType ExpandString -Value '%LOCALAPPDATA%\AmitComputerHealth\data\appcrash\dumps' -Force | Out-Null
        New-ItemProperty -Path $k -Name 'DumpCount' -PropertyType DWord -Value 3 -Force | Out-Null
        New-ItemProperty -Path $k -Name 'DumpType' -PropertyType DWord -Value 1 -Force | Out-Null
    }
} catch {}
'@
                    $regScript = $regScript.Replace('__SRC__', (& $q $sensorReaderPath)).Replace('__DATA__', (& $q $sensorDataPath)).Replace('__FLAG__', (& $q $lhmStopFlag)).Replace('__USER__', (& $q ([Environment]::UserDomainName + '\' + [Environment]::UserName))).Replace('__TASK__', $sensorTaskName)
                    $regEnc = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($regScript))
                    # The Windows question blocks whoever asks it, so a separate hidden PowerShell asks it; this bridge stays free to answer the page.
                    $outerScript = "try { Start-Process powershell.exe -Verb RunAs -Wait -WindowStyle Hidden -ArgumentList '-NoProfile -EncodedCommand $regEnc'; 'done' | Set-Content -Path '" + (& $q $sensorEnableResult) + "' -Encoding ASCII } catch { 'declined' | Set-Content -Path '" + (& $q $sensorEnableResult) + "' -Encoding ASCII }"
                    $outerEnc = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($outerScript))
                    try {
                        Start-Process powershell.exe -ArgumentList "-NoProfile -EncodedCommand $outerEnc" -WindowStyle Hidden -ErrorAction Stop
                        Send-JsonRaw $response '{"ok":true}'
                    } catch { Send-JsonRaw $response '{"ok":false}' }
                }
            }
            "/api/dictate/place" {
                if (-not [AmitWhisper]::CheckToken($request.QueryString["k"])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $dReader = New-Object System.IO.StreamReader($request.InputStream, [System.Text.Encoding]::UTF8)
                    $dBody = $dReader.ReadToEnd(); $dReader.Dispose()
                    Send-JsonRaw $response ([AmitWhisper]::DictatePlace($dBody))
                }
            }
            "/api/dictate/listen" {
                if (-not [AmitWhisper]::CheckToken($request.QueryString["k"])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else { Send-JsonRaw $response ([AmitWhisper]::DictateListen()) }
            }
            "/api/dictate/pause" {
                if (-not [AmitWhisper]::CheckToken($request.QueryString["k"])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else { Send-JsonRaw $response ([AmitWhisper]::DictatePause()) }
            }
            "/api/dictate/words" {
                # The Dictate window asks "anything new?" and is held here (up to 20 s) until the listening page has words for it.
                if (-not [AmitWhisper]::CheckToken($request.QueryString["k"])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $dwSince = -1
                    try { $dwSince = [long]$request.QueryString["seq"] } catch {}
                    Send-JsonRaw $response ([AmitWhisper]::DictateWait($dwSince, 20000))
                }
            }
            "/api/dictate/handoff" {
                # v1.76: words that had nowhere to go (no text box had the focus while the person kept speaking) are handed to the Dictate window, once.
                if (-not [AmitWhisper]::CheckToken($request.QueryString["k"])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else { Send-JsonRaw $response ([AmitWhisper]::DictateTakeHandoff()) }
            }
            "/api/dictate/autoplace" {
                # v1.77: a Dictate window that opened by itself sends its message here when the person has clicked into a text box; it is typed there.
                if (-not [AmitWhisper]::CheckToken($request.QueryString["k"])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $apReader = New-Object System.IO.StreamReader($request.InputStream, [System.Text.Encoding]::UTF8)
                    $apBody = $apReader.ReadToEnd(); $apReader.Dispose()
                    Send-JsonRaw $response ([AmitWhisper]::DictateAutoPlace($apBody))
                }
            }
            "/api/dictate/ask" {
                # 3.35: the Dictate window's Ask Amit button: the note is held for the Ask Amit window, which is opened.
                if ($request.HttpMethod -ne 'POST' -or -not [AmitWhisper]::CheckToken($request.QueryString["k"])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $daReader = New-Object System.IO.StreamReader($request.InputStream, [System.Text.Encoding]::UTF8)
                    $daBody = $daReader.ReadToEnd(); $daReader.Dispose()
                    Send-JsonRaw $response ([AmitWhisper]::DictateAsk($daBody))
                }
            }
            "/api/ask/pending" {
                # 3.35: the note waiting for the Ask Amit window (nothing after 10 minutes). Only the Amit site or a local program may read it.
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else { Send-JsonRaw $response ([AmitWhisper]::AskPendingJson()) }
            }
            "/api/dictate/test-handoff" {
                # tests only: opens the Dictate window as if the person had left a text box (words in ?words=); nodict=1 = do not start typing dictation afterwards
                if (-not [AmitWhisper]::CheckToken($request.QueryString["k"])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else { Send-JsonRaw $response ([AmitWhisper]::DictateTestHandoff([string]$request.QueryString["words"], ($request.QueryString["nodict"] -eq '1'))) }
            }
            "/api/dictate/cancel" {
                if (-not [AmitWhisper]::CheckToken($request.QueryString["k"])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else { Send-JsonRaw $response ([AmitWhisper]::DictateCancel()) }
            }
            # ---- Talk (v1.12): the speaking half of the "Talk" choice in the Amit Live ring. The words and the speaker on the screen live in amit_whisper.cs; these routes only carry messages. ----
            "/talk" {
                # The speaking page (a hidden Edge window of its own). Gets this run's secret only when opened directly (same rule as /whisper).
                $talkPage = Join-Path $watcherDir "amit_talk.html"
                if (Test-Path $talkPage) {
                    $tTok = ''
                    if (-not $request.Headers['Origin']) { $tTok = [AmitWhisper]::Token() }
                    Send-Html $response ([System.IO.File]::ReadAllText($talkPage, [System.Text.Encoding]::UTF8).Replace('__WHISPER_TOKEN__', $tTok))
                }
                else { $response.StatusCode = 404; Send-Html $response "Talk page is not installed." }
            }
            "/api/talk/wait" {
                if (-not [AmitWhisper]::CheckToken($request.QueryString["k"])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $tSince = -1
                    try { $tSince = [long]$request.QueryString["seq"] } catch {}
                    Send-JsonRaw $response ([AmitWhisper]::TalkWait($tSince, 20000))
                }
            }
            "/api/talk/event" {
                if (-not [AmitWhisper]::CheckToken($request.QueryString["k"])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $tReader = New-Object System.IO.StreamReader($request.InputStream, [System.Text.Encoding]::UTF8)
                    $tBody = $tReader.ReadToEnd(); $tReader.Dispose()
                    [AmitWhisper]::TalkEvent($tBody)
                    Send-JsonRaw $response '{"ok":true}'
                }
            }
            "/api/talk/voice" {
                # The person's saved Amit voice. POST: the Amit pages (which hold the login) copy it here when the person signs in or changes it (Amit site only, same Origin rule as /api/words/*).
                # GET: the speaking page reads it (needs this run's secret).
                if ($request.HttpMethod -eq 'POST') {
                    if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                    else {
                        $tvReader = New-Object System.IO.StreamReader($request.InputStream, [System.Text.Encoding]::UTF8)
                        $tvBody = $tvReader.ReadToEnd(); $tvReader.Dispose()
                        $tvForce = [string]$request.QueryString["force"]
                        Send-JsonRaw $response ([AmitWhisper]::TalkVoiceSet($tvBody, $tvForce))
                    }
                }
                else {
                    if (-not [AmitWhisper]::CheckToken($request.QueryString["k"])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                    else { Send-JsonRaw $response ([AmitWhisper]::TalkVoiceGet()) }
                }
            }
            "/api/talk/voice-save" {
                # the voice window next to the speaker saves a new voice here (needs this run's secret); it waits here until an Amit page writes it to the login
                if (-not [AmitWhisper]::CheckToken($request.QueryString["k"])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $tsReader = New-Object System.IO.StreamReader($request.InputStream, [System.Text.Encoding]::UTF8)
                    $tsBody = $tsReader.ReadToEnd(); $tsReader.Dispose()
                    Send-JsonRaw $response ([AmitWhisper]::TalkVoiceSave($tsBody))
                }
            }
            "/api/talk/voice-ack" {
                # an Amit page (which holds the login) confirms it wrote the waiting voice into the person's saved voice (Amit site only)
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else { Send-JsonRaw $response ([AmitWhisper]::TalkVoiceAck()) }
            }
            "/amit-icon-whisper.ico" {
                # The Whisper icon (microphone), for the Whisper window's title bar and taskbar entry. Falls back to the Amit icon if it is not installed.
                $iconFile = Join-Path $watcherDir "amit_icon_whisper.ico"
                if (-not (Test-Path $iconFile)) { $iconFile = Join-Path $watcherDir "amit_icon.ico" }
                if (Test-Path $iconFile) {
                    $iconBytes = [System.IO.File]::ReadAllBytes($iconFile)
                    $response.ContentType = "image/x-icon"
                    $response.KeepAlive = $false
                    $response.ContentLength64 = $iconBytes.Length
                    $response.OutputStream.Write($iconBytes, 0, $iconBytes.Length)
                    $response.OutputStream.Close()
                }
                else { $response.StatusCode = 404; Send-Html $response "No icon." }
            }
            "/amit-icon-read.ico" {
                # The Read icon (speaker), for the Read window's title bar and taskbar entry. Falls back to the Amit icon if it is not installed.
                $iconFile = Join-Path $watcherDir "amit_icon_read.ico"
                if (-not (Test-Path $iconFile)) { $iconFile = Join-Path $watcherDir "amit_icon.ico" }
                if (Test-Path $iconFile) {
                    $iconBytes = [System.IO.File]::ReadAllBytes($iconFile)
                    $response.ContentType = "image/x-icon"
                    $response.KeepAlive = $false
                    $response.ContentLength64 = $iconBytes.Length
                    $response.OutputStream.Write($iconBytes, 0, $iconBytes.Length)
                    $response.OutputStream.Close()
                }
                else { $response.StatusCode = 404; Send-Html $response "No icon." }
            }
            "/amit-icon.ico" {
                # The Amit icon, for the offline Amit Live page's title bar and taskbar entry.
                $iconFile = Join-Path $watcherDir "amit_icon.ico"
                if (Test-Path $iconFile) {
                    $iconBytes = [System.IO.File]::ReadAllBytes($iconFile)
                    $response.ContentType = "image/x-icon"
                    $response.KeepAlive = $false
                    $response.ContentLength64 = $iconBytes.Length
                    $response.OutputStream.Write($iconBytes, 0, $iconBytes.Length)
                    $response.OutputStream.Close()
                }
                else { $response.StatusCode = 404; Send-Html $response "No icon." }
            }
            "/amit-live-offline" {
                # The Amit Live window's page for when there is no internet (the helper opens it instead of the live page). The page itself is inside amit_whisper.cs.
                Send-Html $response ([AmitWhisper]::OfflinePage())
            }
            "/api/health-snapshot" {
                # A quick, plain picture of how this computer is doing right now (processor, memory, main drive, uptime, the three biggest memory users) for the
                # Computer Health tab of the Amit Live window. Read-only; works without tracking being started. Same Origin rule as /api/words/*. JSON is built by hand (ConvertTo-Json can stall on a cold runspace).
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    try {
                        $hsOs = Get-CimInstance Win32_OperatingSystem
                        $hsTotal = [double]$hsOs.TotalVisibleMemorySize / 1024
                        $hsFree = [double]$hsOs.FreePhysicalMemory / 1024
                        $hsRam = [int][math]::Round(100 * ($hsTotal - $hsFree) / $hsTotal)
                        $hsCpuObj = Get-CimInstance Win32_PerfFormattedData_PerfOS_Processor -Filter "Name='_Total'"
                        $hsCpu = [int]$hsCpuObj.PercentProcessorTime
                        $hsDisk = Get-CimInstance Win32_LogicalDisk -Filter "DeviceID='C:'"
                        $hsDiskSize = [double]$hsDisk.Size
                        $hsDiskFreePct = if ($hsDiskSize -gt 0) { [int][math]::Round(100 * [double]$hsDisk.FreeSpace / $hsDiskSize) } else { -1 }
                        $hsDiskFreeGb = [math]::Round([double]$hsDisk.FreeSpace / 1GB, 1)
                        $hsUpHours = [math]::Round(((Get-Date) - $hsOs.LastBootUpTime).TotalHours, 1)
                        $hsTop = @(Get-Process | Group-Object ProcessName | ForEach-Object { New-Object psobject -Property @{ N = $_.Name; M = [math]::Round((($_.Group | Measure-Object WorkingSet64 -Sum).Sum) / 1MB) } } | Sort-Object M -Descending | Select-Object -First 3)
                        $hsTopJson = @()
                        foreach ($hsT in $hsTop) { $hsTopJson += ('{"name":' + (ConvertTo-JsonString $hsT.N) + ',"mb":' + [int]$hsT.M + '}') }
                        $hsTracking = if ((Get-TrackerStatus).running) { 'true' } else { 'false' }
                        Send-JsonRaw $response ('{"cpuPct":' + $hsCpu + ',"ramPct":' + $hsRam + ',"ramTotalGb":' + [math]::Round($hsTotal / 1024, 1) + ',"diskFreePct":' + $hsDiskFreePct + ',"diskFreeGb":' + $hsDiskFreeGb + ',"uptimeHours":' + $hsUpHours + ',"top":[' + ($hsTopJson -join ',') + '],"tracking":' + $hsTracking + ',"device":' + (ConvertTo-JsonString $deviceName) + '}')
                    }
                    catch { Send-JsonRaw $response ('{"error":' + (ConvertTo-JsonString $_.Exception.Message) + '}') 500 }
                }
            }
            "/api/books/waiting" {
                # Helper 3.04: receipts Show Amit returned to one AmitBooks book and not yet in it. Amit site only.
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else { Send-JsonRaw $response ([AmitWhisper]::BooksWaiting([string]$request.QueryString['book'])) }
            }
            "/api/books/done" {
                # Helper 3.04: AmitBooks says a returned receipt is now in the books ("posted") or its draft was removed ("removed"). Amit site only, POST only.
                if ($request.HttpMethod -ne 'POST' -or -not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else { Send-JsonRaw $response ([AmitWhisper]::BooksMark([string]$request.QueryString['book'], [string]$request.QueryString['number'], [string]$request.QueryString['how'])) }
            }
            "/api/books/picture" {
                # Helper 3.04: the picture of a returned receipt. It stays on this computer; only the Amit site may ask.
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $bkBytes = [AmitWhisper]::BooksPictureOf([string]$request.QueryString['number'])
                    if ($null -eq $bkBytes) { Send-JsonRaw $response '{"error":"none"}' 404 }
                    else {
                        $response.ContentType = "image/jpeg"
                        $response.KeepAlive = $false
                        $response.Headers.Add("Access-Control-Allow-Origin", "*")
                        $response.Headers.Add("Access-Control-Allow-Private-Network", "true")
                        $response.ContentLength64 = $bkBytes.Length
                        $response.OutputStream.Write($bkBytes, 0, $bkBytes.Length)
                        $response.OutputStream.Close()
                    }
                }
            }
            "/api/showamit/pending" {
                # v1.11: the shot the Show Amit button just handed over (id, file name, title, typed words), for the Amit Live window to post into the person's Ask Amit chat. Only the Amit site may ask (same Origin rule as /api/words/*); nothing is offered after 5 minutes.
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else { Send-JsonRaw $response ([AmitWhisper]::ShotPendingJson()) }
            }
            "/api/amitlive/dictate" {
                # v1.58: the Amit Live window has put the cursor in its message box; this switches dictation on there (after Amit has finished speaking). Amit site only, POST only.
                if ($request.HttpMethod -ne 'POST' -or -not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $adx = 0; $ady = 0
                    [void][int]::TryParse([string]$request.QueryString['x'], [ref]$adx); [void][int]::TryParse([string]$request.QueryString['y'], [ref]$ady)
                    Send-JsonRaw $response ([AmitWhisper]::ChatDictateReady($adx, $ady))
                }
            }
            "/api/showamit/pending.png" {
                # v1.11: the picture itself, only while it is the pending one (the id must match), only to the Amit site.
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $saBytes = [AmitWhisper]::ShotPendingBytes($request.QueryString["id"])
                    if ($null -eq $saBytes) { Send-JsonRaw $response '{"error":"none"}' 404 }
                    else {
                        $response.ContentType = "image/png"
                        $response.KeepAlive = $false
                        $response.Headers.Add("Access-Control-Allow-Origin", "*")
                        $response.Headers.Add("Access-Control-Allow-Private-Network", "true")
                        $response.ContentLength64 = $saBytes.Length
                        $response.OutputStream.Write($saBytes, 0, $saBytes.Length)
                        $response.OutputStream.Close()
                    }
                }
            }
            "/api/helper/status" {
                # Which version of Amit's helper is installed here, and a fingerprint (SHA-256) of each file that can change, so the Hub can compare it with the
                # published manifest (amit_helper_manifest.json) and tell the person when an update is available. Read-only. Same Origin rule as /api/words/*.
                # KEEP THE FILE LIST THE SAME AS make_helper_manifest.ps1.
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $hsNames = @('amit_bridge_server.ps1','ComputerHealth_Dashboard.html','activity_watcher2.ps1','resource_watcher.ps1','diagnostics_watcher.ps1','app_behavior_watcher.ps1','install_snapshot_watcher.ps1','Run_AmitTracker.ps1','process_inbox.bat','process_inbox_prompt.txt','amit_whisper.cs','amit_whisper.html','amit_dictate.html','amit_talk.html','AmitPreview.html','AmitQuestionPopup.html','amit_update.ps1','amit_reload.ps1','amit_crash_check.ps1','amit_appcrash.ps1','amit_pad.html','amit_pad_pair.html','amit_cross.cs','AmitBar.cs','AmitToolkit.psm1','never_list.json', 'amit_watchman_setup.ps1','amit_script_check.ps1','amit_script_host.ps1','amit_run_script.ps1','amit_script_routes.ps1','amit_coder_routes.ps1','amit_coder_engine.js','amit_coder_sessions.js','AmitScriptPopup.html','amit_claude_run.ps1','amit_claude_hook.ps1','AmitClaudePopup.html')
                    $hsSha = [System.Security.Cryptography.SHA256]::Create()
                    $hsParts = @()
                    foreach ($hsN in $hsNames) {
                        $hsP = Join-Path $watcherDir $hsN
                        if (Test-Path $hsP) {
                            $hsB = [System.IO.File]::ReadAllBytes($hsP)
                            $hsH = ([BitConverter]::ToString($hsSha.ComputeHash($hsB))).Replace('-', '').ToLowerInvariant()
                            $hsParts += ('{"name":"' + $hsN + '","sha256":"' + $hsH + '","bytes":' + $hsB.Length + '}')
                        }
                    }
                    $hsSha.Dispose()
                    $hsCan = (Test-Path (Join-Path $watcherDir 'amit_update.ps1')).ToString().ToLowerInvariant()
                    Send-JsonRaw $response ('{"ok":true,"helperVersion":"' + [AmitWhisper]::Version + '","computer":"' + [System.Environment]::MachineName + '","canUpdate":' + $hsCan + ',"files":[' + ($hsParts -join ',') + ']}')
                }
            }
            "/api/helper/update" {
                # The Hub (signed in) asks this computer to bring itself up to date. The helper does NOT take any file or address from the caller:
                # amit_update.ps1 reads the published manifest from the Amit site itself, checks every fingerprint, waits until the person is not busy,
                # and rolls back on its own if the new version does not start. Same Origin rule as /api/words/*.
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $huReader = New-Object System.IO.StreamReader($request.InputStream, [System.Text.Encoding]::UTF8)
                    $huBody = $huReader.ReadToEnd().Trim(); $huReader.Dispose()
                    if ($huBody -notmatch '^[A-Za-z0-9]{6,40}$') { $huBody = 'r' + [DateTime]::UtcNow.Ticks }
                    $huScript = Join-Path $watcherDir 'amit_update.ps1'
                    if (-not (Test-Path $huScript)) { Send-JsonRaw $response '{"ok":false,"error":"this helper cannot update itself yet"}' }
                    else {
                        Start-Process -FilePath "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe" -ArgumentList '-NoProfile','-ExecutionPolicy','Bypass','-File',$huScript,'-RunId',$huBody -WindowStyle Hidden
                        Send-JsonRaw $response ('{"ok":true,"started":true,"id":"' + $huBody + '"}')
                    }
                }
            }
            "/api/helper/update-result" {
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $hrPath = Join-Path $env:LOCALAPPDATA 'AmitComputerHealth\update_result.json'
                    if (Test-Path $hrPath) { Send-JsonRaw $response ([System.IO.File]::ReadAllText($hrPath, [System.Text.Encoding]::UTF8)) }
                    else { Send-JsonRaw $response '{"status":"none"}' }
                }
            }
            "/api/words/get" {
                # My Words (v1.23): this computer's copy of the person's list (fixes, shortcuts, voice/key/mouse commands). Only the Amit site or a local program may ask.
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else { Send-JsonRaw $response ([AmitWhisper]::WordsGet()) }
            }
            "/api/words/sync" {
                # The Hub (which holds the login) sends the whole list down; reply = rows changed on this computer that the database does not have yet.
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $wsReader = New-Object System.IO.StreamReader($request.InputStream, [System.Text.Encoding]::UTF8)
                    $wsBody = $wsReader.ReadToEnd(); $wsReader.Dispose()
                    $wsOut = [AmitWhisper]::WordsSync($wsBody)
                    Send-JsonRaw $response ('{"ok":true,"text":"' + ($wsOut.Replace('\', '\\').Replace('"', '\"').Replace("`r", '').Replace("`n", '\n')) + '"}')
                }
            }
            "/api/words/ack" {
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $waReader = New-Object System.IO.StreamReader($request.InputStream, [System.Text.Encoding]::UTF8)
                    $waBody = $waReader.ReadToEnd(); $waReader.Dispose()
                    [void][AmitWhisper]::WordsAck($waBody)
                    Send-JsonRaw $response '{"ok":true}'
                }
            }
            "/api/bar/sync" {
                # Amit Helper (2026-11-01): the Hub sends the person's whole bar; written to amit_bar.json, which the bar reloads by itself. Only the Amit site or a local program may send.
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $bsReader = New-Object System.IO.StreamReader($request.InputStream, [System.Text.Encoding]::UTF8)
                    $bsBody = $bsReader.ReadToEnd(); $bsReader.Dispose()
                    try {
                        $bsRes = Write-AmitBarConfig $bsBody (Join-Path $env:LOCALAPPDATA 'AmitComputerHealth\amit_bar.json')
                        if ($bsRes.ok) { Send-JsonRaw $response ('{"ok":true,"profiles":' + $bsRes.profiles + ',"buttons":' + $bsRes.buttons + ',"missing":' + $bsRes.missing + '}') }
                        else { Send-JsonRaw $response ('{"ok":false,"error":"' + ([string]$bsRes.error).Replace('\', '\\').Replace('"', '\"') + '"}') }
                    } catch { Send-JsonRaw $response '{"ok":false,"error":"could not write the bar"}' }
                }
            }
            "/api/menus" {
                # the list of every menu and pop-up the Helper can open, and how (Helper 1.80). Only the Amit site or a local program may ask.
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else { Send-JsonRaw $response ([AmitWhisper]::MenusJson()) }
            }
            # Watchman (2026-12-28): download its browser extension and show how to add it. Only a page on the Amit site may ask.
            "/api/watchman/setup" {
                if ($AmitSiteOrigins -notcontains $request.Headers['Origin']) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $wsPath = Join-Path $env:LOCALAPPDATA 'AmitComputerHealth\Watchers\amit_watchman_setup.ps1'
                    if (Test-Path $wsPath) { Start-Process powershell.exe -ArgumentList "-NoProfile -STA -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$wsPath`"" -WindowStyle Hidden; Send-JsonRaw $response '{"ok":true}' }
                    else { Send-JsonRaw $response '{"ok":false,"error":"setup file missing"}' }
                }
            }
            "/api/menu/open" {
                # a button asks the Helper to open a menu by id or name: ?id=amit-menu. The Helper calls it alive with the mechanism in its list.
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else { Send-JsonRaw $response ([AmitWhisper]::OpenListedMenu([string]$request.QueryString["id"], [string]$request.QueryString["origin"])) }   # Helper 2.11: ?origin= names the page that asked (Show Amit sends its picture back there)
            }
            "/api/icons/save" {
                # IMPORTED BUTTON ICONS (Helper 2.21, 2026-11-22): the Hub sends a small PNG (base64) the person picked for a button. It is kept here as icons\<id>.png where id = first 8 hex of its SHA-1, and the button's icon field holds "img:<id>" (12 characters, the bar's limit). The bar and the Aurora ring read the file from this folder.
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $icReader = New-Object System.IO.StreamReader($request.InputStream, [System.Text.Encoding]::UTF8)
                    $icBody = $icReader.ReadToEnd(); $icReader.Dispose()
                    try {
                        Add-Type -AssemblyName System.Web.Extensions -ErrorAction SilentlyContinue
                        $icJs = New-Object System.Web.Script.Serialization.JavaScriptSerializer; $icJs.MaxJsonLength = 600000
                        $icIn = $icJs.DeserializeObject($icBody)
                        $icB64 = [string]$icIn['png']; if ($icB64 -match '^data:image/png;base64,') { $icB64 = $icB64.Substring(22) }
                        $icBytes = [Convert]::FromBase64String($icB64)
                        if ($icBytes.Length -lt 60 -or $icBytes.Length -gt 120000 -or $icBytes[0] -ne 0x89 -or $icBytes[1] -ne 0x50 -or $icBytes[2] -ne 0x4E -or $icBytes[3] -ne 0x47) { Send-JsonRaw $response '{"ok":false,"error":"that is not a small PNG picture"}' }
                        else {
                            $icSha = [System.Security.Cryptography.SHA1]::Create(); $icHash = (($icSha.ComputeHash($icBytes) | ForEach-Object { $_.ToString('x2') }) -join '').Substring(0, 8)
                            $icDir = Join-Path $env:LOCALAPPDATA 'AmitComputerHealth\icons'; if (-not (Test-Path $icDir)) { New-Item -ItemType Directory -Path $icDir -Force | Out-Null }
                            [System.IO.File]::WriteAllBytes((Join-Path $icDir ($icHash + '.png')), $icBytes)
                            Send-JsonRaw $response ('{"ok":true,"icon":"img:' + $icHash + '"}')
                        }
                    } catch { Send-JsonRaw $response '{"ok":false,"error":"could not keep the picture"}' }
                }
            }
            "/api/icons/get" {
                # an imported icon back to the Hub (?id=img:xxxxxxxx or xxxxxxxx), as base64 PNG, so the Hub can draw it
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $igId = ([string]$request.QueryString["id"]) -replace '^img:', ''
                    if ($igId -notmatch '^[0-9a-f]{8}$') { Send-JsonRaw $response '{"ok":false,"error":"no such icon"}' }
                    else {
                        $igPath = Join-Path $env:LOCALAPPDATA ('AmitComputerHealth\icons\' + $igId + '.png')
                        if (Test-Path $igPath) { Send-JsonRaw $response ('{"ok":true,"png":"' + [Convert]::ToBase64String([System.IO.File]::ReadAllBytes($igPath)) + '"}') }
                        else { Send-JsonRaw $response '{"ok":false,"error":"this computer does not have that picture"}' }
                    }
                }
            }
            "/api/cross/status" {
                # Mouse and keyboard across two computers: what is on, who is paired, who is nearby. Only the Amit site or a local program may ask.
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                elseif (-not ('AmitCross' -as [type])) { Send-JsonRaw $response '{"ok":false,"error":"this Helper does not have the crossing engine yet"}' }   # each request runs in its own runspace, so test the TYPE (process-wide), not a script variable
                else { try { Send-JsonRaw $response ([AmitCross]::Status()) } catch { Send-JsonRaw $response '{"ok":false,"error":"could not read the state"}' } }
            }
            "/api/cross/do" {
                # POST {action: enable | disable | pair | offer | accept | remove, ...}. The shared key of a same-login pairing arrives here from the Hub and is never logged or shown.
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                elseif (-not ('AmitCross' -as [type])) { Send-JsonRaw $response '{"ok":false,"error":"this Helper does not have the crossing engine yet"}' }
                else {
                    try {
                        Add-Type -AssemblyName System.Web.Extensions -ErrorAction SilentlyContinue
                        $crJs = New-Object System.Web.Script.Serialization.JavaScriptSerializer
                        $crReader = New-Object System.IO.StreamReader($request.InputStream, [System.Text.Encoding]::UTF8)
                        $crBody = $crReader.ReadToEnd(); $crReader.Dispose()
                        $crReq = $crJs.DeserializeObject($crBody)
                        $crAct = [string]$crReq['action']
                        if ($crAct -eq 'enable') { Send-JsonRaw $response ([AmitCross]::SetEnabled($true)) }
                        elseif ($crAct -eq 'disable') { Send-JsonRaw $response ([AmitCross]::SetEnabled($false)) }
                        elseif ($crAct -eq 'pair') { Send-JsonRaw $response ([AmitCross]::PairAccount([string]$crReq['peer'], [string]$crReq['secret'], [string]$crReq['side'])) }
                        elseif ($crAct -eq 'offer') { $crMin = 480; if ($null -ne $crReq['minutes']) { $crMin = [int]$crReq['minutes'] }; Send-JsonRaw $response ([AmitCross]::MakeOffer($crMin)) }
                        elseif ($crAct -eq 'accept') { Send-JsonRaw $response ([AmitCross]::AcceptCode([string]$crReq['peer'], [string]$crReq['code'], [string]$crReq['side'])) }
                        elseif ($crAct -eq 'remove') { Send-JsonRaw $response ([AmitCross]::Remove([string]$crReq['id'])) }
                        elseif ($crAct -eq 'handback') { Send-JsonRaw $response ([AmitCross]::HandBack()) }
                        elseif ($crAct -eq 'viewstart') { Send-JsonRaw $response ([AmitCross]::ViewStart([string]$crReq['peer'])) }
                        elseif ($crAct -eq 'viewstop') { Send-JsonRaw $response ([AmitCross]::ViewStop()) }
                        else { Send-JsonRaw $response '{"ok":false,"error":"unknown action"}' 400 }
                    } catch { Send-JsonRaw $response '{"ok":false,"error":"could not do that"}' }
                }
            }
            "/api/mouse/sync" {
                # Amit Mouse (Helper 1.71): the page sends the person's mice and sets; the Helper keeps them (mouse_config.json) and runs them. Only the Amit site or a local program may send.
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $msReader = New-Object System.IO.StreamReader($request.InputStream, [System.Text.Encoding]::UTF8)
                    $msBody = $msReader.ReadToEnd(); $msReader.Dispose()
                    try { Send-JsonRaw $response ([AmitWhisper]::MouseSync($msBody)) } catch { Send-JsonRaw $response '{"ok":false,"error":"could not keep the setup"}' }
                }
            }
            "/api/mouse/status" {
                # which mouse and which control, just now (Windows raw input), for the Amit Mouse page. ?since=N returns only newer events.
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $msSince = 0; [void][long]::TryParse([string]$request.QueryString["since"], [ref]$msSince)
                    try { Send-JsonRaw $response ([AmitWhisper]::MouseStatusJson($msSince)) } catch { Send-JsonRaw $response '{"ok":false}' }
                }
            }
            "/api/keyboard/sync" {
                # Amit Keyboard (Helper 1.88): the page sends the person's keyboards and sets; the Helper keeps them (keyboard_config.json) and runs them. Only the Amit site or a local program may send.
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $kbReader = New-Object System.IO.StreamReader($request.InputStream, [System.Text.Encoding]::UTF8)
                    $kbBody = $kbReader.ReadToEnd(); $kbReader.Dispose()
                    try { Send-JsonRaw $response ([AmitWhisper]::KeyboardSync($kbBody)) } catch { Send-JsonRaw $response '{"ok":false,"error":"could not keep the setup"}' }
                }
            }
            "/api/keyboard/status" {
                # the keyboards and sets running now. ?learn=1 (the page asks every few seconds while it is learning) also returns which key on which keyboard; with no learn flag NO key is reported.
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $kbSince = 0; [void][long]::TryParse([string]$request.QueryString["since"], [ref]$kbSince)
                    $kbLearn = ([string]$request.QueryString["learn"]) -eq '1'
                    $kbSwallow = ([string]$request.QueryString["swallow"]) -eq '1'
                    try { Send-JsonRaw $response ([AmitWhisper]::KeyboardStatusJson($kbSince, $kbLearn, $kbSwallow)) } catch { Send-JsonRaw $response '{"ok":false}' }
                }
            }
            "/api/programs" {
                # the programs installed on THIS computer (what the Start menu lists), for the Amit Helper "open a program" picker. Only the Amit site or a local program may ask.
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    try { Send-JsonRaw $response (Get-AmitProgramsJson) }
                    catch { Send-JsonRaw $response '{"ok":false,"error":"could not read the program list"}' }
                }
            }
            "/api/files/recent" {
                # recent files of an allowed type (what Windows lists), for the Open a file picker. No full paths leave this computer.
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    try {
                        $parts = @(Get-AmitRecentFiles | ForEach-Object { '{"rid":' + (ConvertTo-AmitQ $_.rid) + ',"name":' + (ConvertTo-AmitQ $_.name) + ',"ext":' + (ConvertTo-AmitQ $_.ext) + ',"where":' + (ConvertTo-AmitQ $_.where) + '}' })
                        Send-JsonRaw $response ('{"ok":true,"files":[' + ($parts -join ',') + ']}')
                    } catch { Send-JsonRaw $response '{"ok":false,"error":"could not read the recent files"}' }
                }
            }
            "/api/files/bind" {
                # the person picked one recent file: give it a token for THIS computer
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $fbR = New-Object System.IO.StreamReader($request.InputStream, [System.Text.Encoding]::UTF8); $fbRid = ($fbR.ReadToEnd()).Trim(); $fbR.Dispose()
                    try {
                        $fbHit = $null; if ($fbRid -match '^[0-9a-f]{12}$') { $fbHit = @(Get-AmitRecentFiles | Where-Object { $_.rid -eq $fbRid })[0] }
                        if ($null -eq $fbHit) { Send-JsonRaw $response '{"ok":false,"error":"that file is not in the recent list any more"}' }
                        else { $fbTok = Add-AmitBinding $fbHit.path; Send-JsonRaw $response ('{"ok":true,"token":' + (ConvertTo-AmitQ $fbTok) + ',"name":' + (ConvertTo-AmitQ $fbHit.name) + ',"ext":' + (ConvertTo-AmitQ $fbHit.ext) + ',"where":' + (ConvertTo-AmitQ $fbHit.where) + '}') }
                    } catch { Send-JsonRaw $response '{"ok":false,"error":"could not choose that file"}' }
                }
            }
            "/api/files/pick" {
                # shows the normal Windows file picker on this computer (in its own window); the Hub then asks /api/files/pick-result until the person has chosen
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    try {
                        $fpHome = Join-Path $env:LOCALAPPDATA 'AmitComputerHealth'
                        Get-ChildItem -LiteralPath $fpHome -Filter 'file_pick_*.json' -ErrorAction SilentlyContinue | Where-Object { $_.LastWriteTime -lt (Get-Date).AddMinutes(-15) } | Remove-Item -Force -ErrorAction SilentlyContinue
                        $fpId = ([guid]::NewGuid().ToString('N')).Substring(0, 16)
                        $fpOut = Join-Path $fpHome ('file_pick_' + $fpId + '.json')
                        $fpOutQ = $fpOut.Replace("'", "''")
                        $fpFilter = 'Documents and media|' + (($amitFileExt | ForEach-Object { '*.' + $_ }) -join ';')
                        $fpScript = @"
`$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
`$o = @{ ok = `$false; error = 'no answer' }
try {
  `$f = New-Object System.Windows.Forms.Form; `$f.TopMost = `$true; `$f.ShowInTaskbar = `$false; `$f.FormBorderStyle = 'None'; `$f.Opacity = 0; `$f.Width = 1; `$f.Height = 1; `$f.StartPosition = 'CenterScreen'; `$f.Show(); `$f.Activate()
  `$d = New-Object System.Windows.Forms.OpenFileDialog; `$d.Title = 'Choose the file for this button'; `$d.Filter = '$fpFilter'; `$d.CheckFileExists = `$true; `$d.Multiselect = `$false
  if (`$d.ShowDialog(`$f) -eq [System.Windows.Forms.DialogResult]::OK) { `$o = @{ ok = `$true; path = `$d.FileName } } else { `$o = @{ ok = `$false; cancelled = `$true } }
} catch { `$o = @{ ok = `$false; error = `$_.Exception.Message } }
[System.IO.File]::WriteAllText('$fpOutQ', (`$o | ConvertTo-Json -Compress), (New-Object System.Text.UTF8Encoding(`$false)))
"@
                        $fpEnc = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($fpScript))
                        Start-Process -FilePath "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe" -ArgumentList '-STA', '-NoProfile', '-ExecutionPolicy', 'Bypass', '-WindowStyle', 'Hidden', '-EncodedCommand', $fpEnc
                        Send-JsonRaw $response ('{"ok":true,"id":"' + $fpId + '"}')
                    } catch { Send-JsonRaw $response '{"ok":false,"error":"could not open the file picker"}' }
                }
            }
            "/api/files/pick-result" {
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    try {
                        $prId = [string]$request.QueryString['id']
                        if ($prId -notmatch '^[0-9a-f]{16}$') { Send-JsonRaw $response '{"ok":false,"error":"bad id"}' }
                        else {
                            $prFile = Join-Path (Join-Path $env:LOCALAPPDATA 'AmitComputerHealth') ('file_pick_' + $prId + '.json')
                            if (-not (Test-Path $prFile)) { Send-JsonRaw $response '{"ok":true,"pending":true}' }
                            else {
                                Add-Type -AssemblyName System.Web.Extensions -ErrorAction SilentlyContinue
                                $prJs = New-Object System.Web.Script.Serialization.JavaScriptSerializer
                                $prD = $prJs.DeserializeObject([System.IO.File]::ReadAllText($prFile)); Remove-Item $prFile -Force -ErrorAction SilentlyContinue
                                if ($prD['ok'] -eq $true -and (Test-AmitFileOk ([string]$prD['path']) $true)) {
                                    $prP = [string]$prD['path']; $prTok = Add-AmitBinding $prP
                                    Send-JsonRaw $response ('{"ok":true,"token":' + (ConvertTo-AmitQ $prTok) + ',"name":' + (ConvertTo-AmitQ ([System.IO.Path]::GetFileName($prP))) + ',"ext":' + (ConvertTo-AmitQ ([System.IO.Path]::GetExtension($prP).TrimStart('.').ToLowerInvariant())) + ',"where":' + (ConvertTo-AmitQ ([System.IO.Path]::GetFileName([System.IO.Path]::GetDirectoryName($prP)))) + '}')
                                }
                                elseif ($prD['cancelled'] -eq $true) { Send-JsonRaw $response '{"ok":false,"cancelled":true}' }
                                elseif ($prD['ok'] -eq $true) { Send-JsonRaw $response '{"ok":false,"error":"that kind of file cannot be used in a button (programs, scripts, shortcuts and installers are not allowed)"}' }
                                else { Send-JsonRaw $response '{"ok":false,"error":"no file was chosen"}' }
                            }
                        }
                    } catch { Send-JsonRaw $response '{"ok":false,"error":"could not read the choice"}' }
                }
            }
            "/api/files/status" {
                # which tokens are ready on THIS computer (the Ready here? check); body = tokens separated by commas
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $fsR = New-Object System.IO.StreamReader($request.InputStream, [System.Text.Encoding]::UTF8); $fsBody = $fsR.ReadToEnd(); $fsR.Dispose()
                    try {
                        $fsParts = New-Object System.Collections.ArrayList; $fsBind = Get-AmitBindings
                        foreach ($fsT in @($fsBody.Split(',') | ForEach-Object { $_.Trim() } | Where-Object { $_ -match '^f[0-9a-f]{6,16}$' } | Select-Object -First 60)) {
                            $fsP = $null; if ($fsBind.ContainsKey($fsT) -and $fsBind[$fsT] -is [System.Collections.IDictionary]) { $fsP = [string]$fsBind[$fsT]['path'] }
                            $fsOk = ($fsP -and (Test-AmitFileOk $fsP $true))
                            [void]$fsParts.Add('"' + $fsT + '":{"ready":' + $(if ($fsOk) { 'true' } else { 'false' }) + ',"name":' + (ConvertTo-AmitQ $(if ($fsP) { [System.IO.Path]::GetFileName($fsP) } else { $null })) + '}')
                        }
                        Send-JsonRaw $response ('{"ok":true,"items":{' + ($fsParts -join ',') + '}}')
                    } catch { Send-JsonRaw $response '{"ok":false,"error":"could not check the files"}' }
                }
            }
            "/api/files/open" {
                # opens the chosen file in its own program (used by the Test button in the Hub); body = the token
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $foR = New-Object System.IO.StreamReader($request.InputStream, [System.Text.Encoding]::UTF8); $foTok = ($foR.ReadToEnd()).Trim(); $foR.Dispose()
                    try {
                        $foP = Get-AmitBoundPath $foTok
                        if ($foP -and (Test-AmitFileOk $foP $true)) { Start-Process -FilePath $foP; Send-JsonRaw $response '{"ok":true}' }
                        else { Send-JsonRaw $response '{"ok":false,"error":"that file is not set up on this computer"}' }
                    } catch { Send-JsonRaw $response '{"ok":false,"error":"could not open the file"}' }
                }
            }
            "/api/audio/devices" {
                # the playback devices on THIS computer, read from Windows by the bar program. Microphones are never listed.
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    try {
                        $adTxt = Invoke-AmitBarTool @('--audio-list', '{OUT}')
                        if ($adTxt -and $adTxt.TrimStart().StartsWith('{')) { Send-JsonRaw $response $adTxt }
                        else { Send-JsonRaw $response '{"ok":false,"error":"The Amit bar program is not on this computer yet, so the sound devices cannot be listed. Press Update and reload on the bar."}' }
                    } catch { Send-JsonRaw $response '{"ok":false,"error":"could not read the sound devices"}' }
                }
            }
            "/api/audio/status" {
                # which labels have a device chosen on THIS computer (the Ready here? check); body = labels separated by |
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $asR = New-Object System.IO.StreamReader($request.InputStream, [System.Text.Encoding]::UTF8); $asBody = $asR.ReadToEnd(); $asR.Dispose()
                    try {
                        $asBind = Get-AmitAudioBindings; $asParts = New-Object System.Collections.ArrayList
                        foreach ($asL in @($asBody.Split('|') | ForEach-Object { $_.Trim() } | Where-Object { $_ -match "^[A-Za-z0-9 ._'()-]{1,24}$" } | Select-Object -First 20)) {
                            $asId = $null; $asName = $null
                            foreach ($asK in @($asBind.Keys)) { if ([string]$asK -ieq $asL -and $asBind[$asK] -is [System.Collections.IDictionary]) { $asId = [string]$asBind[$asK]['id']; $asName = [string]$asBind[$asK]['name'] } }
                            [void]$asParts.Add((ConvertTo-AmitQ $asL) + ':{"chosen":' + $(if ($asId) { 'true' } else { 'false' }) + ',"id":' + (ConvertTo-AmitQ $asId) + ',"name":' + (ConvertTo-AmitQ $asName) + '}')
                        }
                        Send-JsonRaw $response ('{"ok":true,"items":{' + ($asParts -join ',') + '}}')
                    } catch { Send-JsonRaw $response '{"ok":false,"error":"could not check the sound choices"}' }
                }
            }
            "/api/audio/bind" {
                # the person chose which of THIS computer's devices is their "Speakers" (or "Headphones"...): body = label|deviceId; the device must really be on this computer
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $abR = New-Object System.IO.StreamReader($request.InputStream, [System.Text.Encoding]::UTF8); $abBody = ($abR.ReadToEnd()).Trim(); $abR.Dispose()
                    try {
                        $abBar = $abBody.IndexOf('|'); $abL = if ($abBar -gt 0) { $abBody.Substring(0, $abBar).Trim() } else { '' }; $abId = if ($abBar -gt 0) { $abBody.Substring($abBar + 1).Trim() } else { '' }
                        if ($abL -notmatch "^[A-Za-z0-9 ._'()-]{1,24}$" -or $abId -notmatch '^\{[0-9A-Fa-f.\-]+\}\.\{[0-9A-Fa-f\-]+\}$') { Send-JsonRaw $response '{"ok":false,"error":"that is not a device choice"}' }
                        else {
                            $abTxt = Invoke-AmitBarTool @('--audio-list', '{OUT}'); $abName = $null
                            Add-Type -AssemblyName System.Web.Extensions -ErrorAction SilentlyContinue; $abJs = New-Object System.Web.Script.Serialization.JavaScriptSerializer
                            if ($abTxt) { $abD = $abJs.DeserializeObject($abTxt); foreach ($abX in @($abD['devices'])) { if ([string]$abX['id'] -ieq $abId) { $abName = [string]$abX['name'] } } }
                            if (-not $abName) { Send-JsonRaw $response '{"ok":false,"error":"that device is not on this computer"}' }
                            else {
                                $abBind = Get-AmitAudioBindings; foreach ($abK in @($abBind.Keys)) { if ([string]$abK -ieq $abL) { [void]$abBind.Remove($abK) } }
                                $abBind[$abL] = @{ id = $abId; name = $abName }
                                $abTmp = $amitAudioBind + '.tmp'; [System.IO.File]::WriteAllText($abTmp, $abJs.Serialize($abBind), (New-Object System.Text.UTF8Encoding($false))); Move-Item -LiteralPath $abTmp -Destination $amitAudioBind -Force
                                Send-JsonRaw $response ('{"ok":true,"label":' + (ConvertTo-AmitQ $abL) + ',"name":' + (ConvertTo-AmitQ $abName) + '}')
                            }
                        }
                    } catch { Send-JsonRaw $response '{"ok":false,"error":"could not save that choice"}' }
                }
            }
            "/api/mobile/pull" {
                # The "Mobile" ring slice (2026-11-05, stage 1, Ryan): the phone puts a photo in the database (amit_mobile_captures, destination 'to_computer'); pressing Mobile on the
                # computer lands here, fetches whatever is new for THIS computer's owner, saves it in Pictures\Show Amit and marks it delivered. Called only by the Amit Live program on
                # this computer (POST, and no Origin header, so a web page cannot start it). Stage 1 reads with the same local-only key file the Amit Mobile watcher uses; a computer
                # without that file (or without mobile_owner.txt, the signed-in owner's id) answers "not_connected". Stage 2 replaces the key with a per-computer pairing.
                if ($request.HttpMethod -ne 'POST' -or $request.Headers['Origin']) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    try {
                        [System.Net.ServicePointManager]::SecurityProtocol = [System.Net.SecurityProtocolType]3072
                        Add-Type -AssemblyName System.Web.Extensions -ErrorAction SilentlyContinue
                        $mdir = Join-Path $env:LOCALAPPDATA 'AmitComputerHealth'
                        $ownerFile = Join-Path $mdir 'mobile_owner.txt'
                        $cfgPath = Join-Path (Split-Path -Parent (Split-Path -Parent $watcherDir)) 'Database\supabase_config.md'
                        if (-not (Test-Path $cfgPath)) { $cfgPath = Join-Path $env:USERPROFILE 'OneDrive\Documents - onedrive\Amit\Database\supabase_config.md' }
                        $owner = ''; if (Test-Path $ownerFile) { $owner = (Get-Content $ownerFile -Raw).Trim() }
                        $mkey = $null; if (Test-Path $cfgPath) { $mm = [regex]::Match((Get-Content $cfgPath -Raw), 'sb_secret_[A-Za-z0-9_]+'); if ($mm.Success) { $mkey = $mm.Value } }
                        if ($owner -notmatch '^[0-9a-fA-F-]{36}$' -or -not $mkey) { Send-JsonRaw $response '{"ok":false,"reason":"not_connected"}' }
                        else {
                            $mbase = 'https://hleqtjqojksurvkyqixt.supabase.co'
                            $mser = New-Object System.Web.Script.Serialization.JavaScriptSerializer
                            $mwc = New-Object System.Net.WebClient; $mwc.Encoding = [System.Text.Encoding]::UTF8
                            $mwc.Headers.Add('apikey', $mkey); $mwc.Headers.Add('Authorization', "Bearer $mkey"); $mwc.Headers.Add('User-Agent', 'supabase-js/2.0')
                            $mtxt = $mwc.DownloadString("$mbase/rest/v1/amit_mobile_captures?user_id=eq.$owner&destination=eq.to_computer&select=id,created_at,photo_url,transcript&order=created_at.asc&limit=10")
                            $mrows = $mser.DeserializeObject($mtxt)
                            $mpics = [Environment]::GetFolderPath('MyPictures'); if (-not $mpics) { $mpics = Join-Path $env:USERPROFILE 'Pictures' }
                            $mfolder = Join-Path $mpics 'Show Amit'; if (-not (Test-Path $mfolder)) { New-Item -ItemType Directory -Path $mfolder -Force | Out-Null }
                            $mout = New-Object System.Collections.ArrayList
                            foreach ($mrow in $mrows) {
                                $mid = [int64]$mrow['id']; $mpaths = @()
                                $mraw = [string]$mrow['photo_url']
                                if ($mraw.TrimStart().StartsWith('[')) { $mpaths = @($mser.DeserializeObject($mraw)) } elseif ($mraw) { $mpaths = @($mraw) }
                                $mstamp = ([DateTime]::Parse([string]$mrow['created_at'])).ToLocalTime().ToString('yyyy-MM-dd HH.mm.ss')
                                $mok = $true; $mn = 0; $mgot = New-Object System.Collections.ArrayList
                                foreach ($mp in $mpaths) {
                                    $mp = [string]$mp
                                    if ($mp -notmatch '^[A-Za-z0-9_./ -]+$' -or $mp.Contains('..')) { $mok = $false; continue }
                                    $mext = [System.IO.Path]::GetExtension($mp).ToLowerInvariant(); if ($mext -notin @('.jpg', '.jpeg', '.png', '.webp')) { $mext = '.jpg' }
                                    $mn++; $mname = 'Phone photo ' + $mstamp + $(if ($mn -gt 1) { " ($mn)" } else { '' })
                                    $mdest = Join-Path $mfolder ($mname + $mext); $mk = 2
                                    while (Test-Path $mdest) { $mdest = Join-Path $mfolder ($mname + " ($mk)" + $mext); $mk++ }
                                    $mseg = ($mp -split '/' | ForEach-Object { [System.Uri]::EscapeDataString($_) }) -join '/'
                                    $mwc2 = New-Object System.Net.WebClient; $mwc2.Headers.Add('apikey', $mkey); $mwc2.Headers.Add('Authorization', "Bearer $mkey"); $mwc2.Headers.Add('User-Agent', 'supabase-js/2.0')
                                    try { $mwc2.DownloadFile("$mbase/storage/v1/object/amitmobile-captures/$mseg", $mdest); [void]$mgot.Add($mdest) } catch { $mok = $false }
                                }
                                if ($mok -and $mgot.Count -gt 0) {
                                    $mwc3 = New-Object System.Net.WebClient; $mwc3.Encoding = [System.Text.Encoding]::UTF8
                                    $mwc3.Headers.Add('apikey', $mkey); $mwc3.Headers.Add('Authorization', "Bearer $mkey"); $mwc3.Headers.Add('User-Agent', 'supabase-js/2.0'); $mwc3.Headers.Add('Content-Type', 'application/json'); $mwc3.Headers.Add('Prefer', 'return=minimal')
                                    [void]$mwc3.UploadString("$mbase/rest/v1/amit_mobile_captures?id=eq.$mid", 'PATCH', '{"destination":"delivered"}')
                                    $mnote = [string]$mrow['transcript']; if ($mnote.Length -gt 600) { $mnote = $mnote.Substring(0, 600) }
                                    $mnoteJson = $mser.Serialize($mnote)      # v1.60: the caption typed on the phone travels with the photo (properly quoted)
                                    foreach ($mg in $mgot) { [void]$mout.Add('{"id":' + $mid + ',"file":"' + ($mg.Replace('\', '\\').Replace('"', '\"')) + '","note":' + $mnoteJson + '}') }
                                }
                            }
                            Send-JsonRaw $response ('{"ok":true,"photos":[' + ($mout -join ',') + ']}')
                        }
                    } catch { $mErr = ([string]$_.Exception.Message -replace '[^\x20-\x7E]', '?'); $mErr = $mErr.Replace('\', '/').Replace('"', "'"); if ($mErr.Length -gt 200) { $mErr = $mErr.Substring(0, 200) }; Send-JsonRaw $response ('{"ok":false,"reason":"error","msg":"' + $mErr + '"}') }
                }
            }
            "/api/mobile/note" {
                # the note spoken or typed about a phone photo goes back onto that photo's row (its transcript column), only for this computer's owner; same caller rules as /api/mobile/pull
                if ($request.HttpMethod -ne 'POST' -or $request.Headers['Origin']) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    try {
                        [System.Net.ServicePointManager]::SecurityProtocol = [System.Net.SecurityProtocolType]3072
                        Add-Type -AssemblyName System.Web.Extensions -ErrorAction SilentlyContinue
                        $nReader = New-Object System.IO.StreamReader($request.InputStream, [System.Text.Encoding]::UTF8); $nBody = $nReader.ReadToEnd(); $nReader.Close()
                        $nser = New-Object System.Web.Script.Serialization.JavaScriptSerializer
                        $nobj = $nser.DeserializeObject($nBody)
                        $nid = [int64]$nobj['id']; $ntext = [string]$nobj['note']
                        if ($ntext.Length -gt 20000) { $ntext = $ntext.Substring(0, 20000) }
                        $ndir = Join-Path $env:LOCALAPPDATA 'AmitComputerHealth'
                        $nowner = ''; $nof = Join-Path $ndir 'mobile_owner.txt'; if (Test-Path $nof) { $nowner = (Get-Content $nof -Raw).Trim() }
                        $ncfg = Join-Path (Split-Path -Parent (Split-Path -Parent $watcherDir)) 'Database\supabase_config.md'
                        if (-not (Test-Path $ncfg)) { $ncfg = Join-Path $env:USERPROFILE 'OneDrive\Documents - onedrive\Amit\Database\supabase_config.md' }
                        $nkey = $null; if (Test-Path $ncfg) { $nm = [regex]::Match((Get-Content $ncfg -Raw), 'sb_secret_[A-Za-z0-9_]+'); if ($nm.Success) { $nkey = $nm.Value } }
                        if ($nowner -notmatch '^[0-9a-fA-F-]{36}$' -or -not $nkey -or $nid -le 0) { Send-JsonRaw $response '{"ok":false,"reason":"not_connected"}' }
                        else {
                            $nwc = New-Object System.Net.WebClient; $nwc.Encoding = [System.Text.Encoding]::UTF8
                            $nwc.Headers.Add('apikey', $nkey); $nwc.Headers.Add('Authorization', "Bearer $nkey"); $nwc.Headers.Add('User-Agent', 'supabase-js/2.0'); $nwc.Headers.Add('Content-Type', 'application/json'); $nwc.Headers.Add('Prefer', 'return=minimal')
                            [void]$nwc.UploadString("https://hleqtjqojksurvkyqixt.supabase.co/rest/v1/amit_mobile_captures?id=eq.$nid&user_id=eq.$nowner", 'PATCH', $nser.Serialize(@{ transcript = $ntext }))
                            Send-JsonRaw $response '{"ok":true}'
                        }
                    } catch { $mErr = ([string]$_.Exception.Message -replace '[^\x20-\x7E]', '?'); $mErr = $mErr.Replace('\', '/').Replace('"', "'"); if ($mErr.Length -gt 200) { $mErr = $mErr.Substring(0, 200) }; Send-JsonRaw $response ('{"ok":false,"reason":"error","msg":"' + $mErr + '"}') }
                }
            }
            "/api/print/open" {
                # the Test button for a Print step: starts the bar program's print choice on this computer (it asks, previews, and prints nothing until the person presses Print)
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    try {
                        $poExe = Join-Path $env:LOCALAPPDATA 'AmitComputerHealth\Watchers\AmitBar.exe'
                        if (-not (Test-Path $poExe)) { Send-JsonRaw $response '{"ok":false,"msg":"The Amit bar program is not installed on this computer."}' }
                        else { Start-Process -FilePath $poExe -ArgumentList '--print'; Send-JsonRaw $response '{"ok":true}' }
                    } catch { Send-JsonRaw $response '{"ok":false,"msg":"could not start the print choice"}' }
                }
            }
            "/api/audio/apply" {
                # runs ONE audio step now (the Test button in the Hub); the step is checked first, exactly as in a saved button
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    $aaR = New-Object System.IO.StreamReader($request.InputStream, [System.Text.Encoding]::UTF8); $aaBody = $aaR.ReadToEnd(); $aaR.Dispose()
                    try {
                        $aaCfg = Get-AmitAudioCfg $aaBody
                        if ($null -eq $aaCfg) { Send-JsonRaw $response '{"ok":false,"msg":"This audio setting is not valid."}' }
                        else {
                            $aaB64 = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($aaCfg))
                            $aaTxt = Invoke-AmitBarTool @('--audio-step', $aaB64, '{OUT}')
                            if ($aaTxt -and $aaTxt.TrimStart().StartsWith('{')) { Send-JsonRaw $response $aaTxt } else { Send-JsonRaw $response '{"ok":false,"msg":"The Amit bar program did not answer. Press Update and reload on the bar."}' }
                        }
                    } catch { Send-JsonRaw $response '{"ok":false,"msg":"could not run the audio setting"}' }
                }
            }
            "/api/amit-mobile-status" {
                # Lets anyone (Ryan, a future dashboard tile, the setup guide's
                # own troubleshooting step) confirm the Amit Mobile listener is
                # actually alive without digging through Task Manager.
                $running = Get-WmiObject Win32_Process -ErrorAction SilentlyContinue |
                    Where-Object { $_.CommandLine -like "*amit_mobile_watcher.ps1*" } | Select-Object -First 1
                Send-Json $response @{ listening = [bool]$running }
            }
            "/api/claude-status" {
                # Built 2026-09-05 for the shared AmitMobile/Hub readiness-check
                # work (see AmitMobile\CLAUDE.md "Connect Amit" section) -
                # reports whether Claude CODE (the CLI - `claude` - NOT Claude
                # Desktop, a different, unrelated Anthropic product not used
                # anywhere in this mechanism) is installed and signed in on
                # THIS computer.
                #
                # Deliberately read-only. Does NOT run `claude auth login`,
                # `claude auth logout`, `claude setup-token`, or any live
                # `claude -p` smoke-test call - per this project's own
                # documented caution (ComputerHealth CLAUDE.md), any of those
                # can disrupt an already-open Claude Code session on this same
                # machine. Instead this reads the same on-disk evidence Claude
                # Code itself relies on, confirmed live on this machine before
                # writing this check:
                #   - installed: `claude` resolves on PATH, OR the known npm
                #     global install location exists directly
                #     (`%APPDATA%\npm\claude.cmd`) - covers a PATH that
                #     hasn't refreshed yet in whatever process the bridge
                #     happens to be running under.
                #   - connected: `%USERPROFILE%\.claude\.credentials.json`
                #     exists and contains a real OAuth access token. Real
                #     shape confirmed on this machine: a top-level
                #     `claudeAiOauth` object with `accessToken` /
                #     `refreshToken` / `expiresAt` / `refreshTokenExpiresAt`
                #     (both timestamps are Unix milliseconds, not ISO
                #     strings - also confirmed live, not assumed). A present
                #     access token is treated as connected even past its own
                #     `expiresAt` - Claude Code silently refreshes an expired
                #     access token using the refresh token during normal use,
                #     so that alone doesn't mean disconnected. Only a
                #     missing/blank access token, or a refresh token whose
                #     OWN expiry has passed, is reported as not connected.
                try {
                    $claudeCmdPath = "$env:APPDATA\npm\claude.cmd"
                    $installed = [bool](Get-Command claude -ErrorAction SilentlyContinue) -or (Test-Path $claudeCmdPath) -or (Test-Path "$env:USERPROFILE\.local\bin\claude.exe")

                    $connected = $false
                    $credPath = "$env:USERPROFILE\.claude\.credentials.json"
                    if (Test-Path $credPath) {
                        try {
                            $cred = Get-Content $credPath -Raw | ConvertFrom-Json
                            $oauth = $cred.claudeAiOauth
                            if ($oauth -and $oauth.accessToken) {
                                $refreshExpired = $false
                                if ($oauth.refreshTokenExpiresAt) {
                                    try {
                                        $refreshExpiry = [DateTimeOffset]::FromUnixTimeMilliseconds([int64]$oauth.refreshTokenExpiresAt).UtcDateTime
                                        if ($refreshExpiry -lt (Get-Date).ToUniversalTime()) { $refreshExpired = $true }
                                    } catch { }
                                }
                                $connected = -not $refreshExpired
                            }
                        } catch { }
                    }
                    Send-Json $response @{ installed = $installed; connected = $connected }
                } catch {
                    Send-Json $response @{ installed = $false; connected = $false; error = $_.Exception.Message } 500
                }
            }
            "/scan" {
                # AmitBooks/AmitScan - "Scan from this computer" (2026-08-01,
                # rewritten same day after live testing on Ryan's machine).
                #
                # First version used WIA.CommonDialog.ShowAcquireImage(),
                # which pops Windows' native "Scan a Document" UI dialog -
                # that version connected fine but the dialog itself never
                # actually appeared on screen. Real cause: even with this
                # runspace pool correctly set to STA (required for WIA COM
                # objects), a background thread handling an HTTP request has
                # no active Windows message loop - a modal dialog can get
                # created without one ever actually pumping/painting it, so
                # it just sits invisible while the call blocks waiting for a
                # user interaction that can never happen.
                #
                # Fix: skip the interactive dialog entirely and drive WIA
                # headlessly - pick the real scanner from DeviceManager
                # (Type=1) and call Transfer() directly on its scan item, no
                # window involved at all, nothing that needs a message pump.
                try {
                    $wiaFormatJPEG = "{B96B3CAE-0728-11D3-9D7B-0000F81EF32E}"
                    $deviceManager = New-Object -ComObject WIA.DeviceManager
                    $scannerInfo = $deviceManager.DeviceInfos | Where-Object { $_.Type -eq 1 } | Select-Object -First 1
                    if ($null -eq $scannerInfo) {
                        Send-Json $response @{ error = "No scanner found - check it's connected and powered on." } 400
                    } else {
                        $device = $scannerInfo.Connect()
                        $scanItem = $device.Items.Item(1)
                        # Setting the WIA resolution properties (6147/6148)
                        # was tried first but confirmed NOT to work on Ryan's
                        # actual scanner (Brother MFC-J6545DW) - three real
                        # scans all came back at the exact same 49.5MB
                        # regardless, meaning this driver silently ignores
                        # that property and always returns its own fixed
                        # default. Rather than keep chasing driver-specific
                        # WIA property quirks, this now resizes/recompresses
                        # AFTER transfer, unconditionally - guaranteed small
                        # output no matter what the scanner actually hands
                        # back, on any device.
                        try { $scanItem.Properties.Item("6147").Value = 150; $scanItem.Properties.Item("6148").Value = 150 } catch { }
                        $image = $scanItem.Transfer($wiaFormatJPEG)
                        $rawPath = [System.IO.Path]::Combine([System.IO.Path]::GetTempPath(), "amitscan_raw_" + [guid]::NewGuid().ToString() + ".jpg")
                        $image.SaveFile($rawPath)

                        Add-Type -AssemblyName System.Drawing
                        $maxDim = 1600
                        $bmp = [System.Drawing.Image]::FromFile($rawPath)
                        try {
                            if ($bmp.Width -gt $maxDim -or $bmp.Height -gt $maxDim) {
                                $ratio = [Math]::Min($maxDim / $bmp.Width, $maxDim / $bmp.Height)
                                $newW = [int]($bmp.Width * $ratio)
                                $newH = [int]($bmp.Height * $ratio)
                                $resized = New-Object System.Drawing.Bitmap $newW, $newH
                                $g = [System.Drawing.Graphics]::FromImage($resized)
                                $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                                $g.DrawImage($bmp, 0, 0, $newW, $newH)
                                $g.Dispose()
                                $bmp.Dispose()
                                $bmp = $resized
                            }
                            $jpegCodec = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object { $_.MimeType -eq 'image/jpeg' }
                            $encParams = New-Object System.Drawing.Imaging.EncoderParameters(1)
                            $encParams.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter([System.Drawing.Imaging.Encoder]::Quality, [int64]75)
                            $finalPath = [System.IO.Path]::Combine([System.IO.Path]::GetTempPath(), "amitscan_" + [guid]::NewGuid().ToString() + ".jpg")
                            $bmp.Save($finalPath, $jpegCodec, $encParams)
                        } finally {
                            $bmp.Dispose()
                        }
                        Remove-Item $rawPath -ErrorAction SilentlyContinue

                        $bytes = [System.IO.File]::ReadAllBytes($finalPath)
                        $base64 = [Convert]::ToBase64String($bytes)
                        Remove-Item $finalPath -ErrorAction SilentlyContinue
                        Send-Json $response @{ image = $base64; filename = ("scan-" + (Get-Date -Format "yyyyMMdd-HHmmss") + ".jpg") }
                    }
                } catch {
                    Send-Json $response @{ error = $_.Exception.Message } 500
                }
            }
            "/api/coder-token" {
                # AmitCoder's management/child session system (J Manage, 2026-09-07).
                # Bridges a real, live Hub sign-in to the local credentials file a
                # Claude Code session reads - a browser tab's Supabase session token
                # lives only in that tab's own memory, and no other local process can
                # reach it unless the page itself deliberately sends it somewhere. The
                # Hub's own onAuthStateChange listener POSTs here on SIGNED_IN and
                # TOKEN_REFRESHED, so this file stays current as long as the Hub tab
                # stays open and signed in - same real security posture as
                # /amit-inbox below: the SIGNED-IN USER's own token, never the
                # Supabase service-role key, RLS-scoped to just their own data.
                try {
                    $body = [System.IO.StreamReader]::new($request.InputStream).ReadToEnd()
                    $json = $body | ConvertFrom-Json
                    $credPath = Join-Path $env:USERPROFILE "OneDrive\Documents - onedrive\Amit\Database\amit_coder_credentials.md"
                    $content = @"
# AmitCoder Credentials - LOCAL ONLY, never committed to GitHub

This file holds the real, per-person Supabase connection details a management/child
session (J Manage, J Instruct, J Check, any child session) needs to reach
``coder_sessions`` and ``coder_directive_log``. It is read directly by those shortcuts -
see ``amit_shortcuts`` (activation_key='J', trigger_phrase='manage') Step 1.

**Never commit this file.** It lives only in this OneDrive folder, the same way
``supabase_config.md`` in this same folder never leaves this computer.

**Written automatically by the Bridge server's /api/coder-token endpoint** (see
``amit_bridge_server.ps1``), pushed by the Hub's own sign-in flow the moment a real
session exists or refreshes - never typed in by hand. Last written: $((Get-Date).ToString("o"))

``````
SUPABASE_URL=https://hleqtjqojksurvkyqixt.supabase.co
SUPABASE_PUBLISHABLE_KEY=sb_publishable_0pptfPselXI0V9JmnhXgbA_dAGurCiF
USER_ID=$($json.user_id)
EMAIL=$($json.email)
ACCESS_TOKEN=$($json.access_token)
TOKEN_EXPIRES_AT=$($json.expires_at)
``````

**Never put the Supabase secret/service-role key in this file.** This file is meant to
be readable by any management/child session per the ABSOLUTE RULE in J Manage - the
secret key must never appear here, ever, under any circumstance.
"@
                    Set-Content -Path $credPath -Value $content -Encoding utf8
                    Send-Json $response @{ success = $true; written_at = (Get-Date).ToString("o") }
                } catch {
                    Send-Json $response @{ error = $_.Exception.Message } 500
                }
            }
            "/amit-inbox" {
                # AmitBooks "Send Selected to Local Processing" (2026-08-01).
                # Pulls a Pending Scan's image out of Supabase and drops it
                # as a plain local file - not an automated OCR pipeline, just
                # getting the file onto this computer so Amit can read it
                # directly in a live VS Code (or Claude Desktop) session.
                # Fixed local folder, independent of wherever this script
                # itself happens to be running from.
                try {
                    $body = [System.IO.StreamReader]::new($request.InputStream).ReadToEnd()
                    $json = $body | ConvertFrom-Json
                    $inboxDir = Join-Path $env:USERPROFILE "AmitInbox"
                    if (-not (Test-Path $inboxDir)) { New-Item -ItemType Directory -Path $inboxDir -Force | Out-Null }
                    $safeName = ($json.filename -replace '[^\w\.\-]', '_')
                    $imgPath = Join-Path $inboxDir $safeName
                    [System.IO.File]::WriteAllBytes($imgPath, [Convert]::FromBase64String($json.image))
                    # access_token is the SIGNED-IN USER's own token, never the
                    # Supabase service-role key - RLS-scoped to just their own
                    # data, same protection every other AmitBooks call relies
                    # on. It sits here in plain text briefly (expires ~1hr,
                    # deleted alongside the image once processed) - acceptable
                    # specifically because it's user-scoped, not admin-scoped.
                    # See ComputerHealth CLAUDE.md for the full reasoning.
                    $meta = [ordered]@{
                        scan_id = $json.scan_id
                        mode = $json.mode
                        captured_at = $json.captured_at
                        filename = $safeName
                        received_at = (Get-Date).ToString("o")
                        access_token = $json.access_token
                    }
                    $metaPath = [System.IO.Path]::ChangeExtension($imgPath, ".json")
                    ($meta | ConvertTo-Json) | Set-Content -Path $metaPath -Encoding utf8
                    Send-Json $response @{ success = $true; savedAs = $safeName }
                } catch {
                    Send-Json $response @{ error = $_.Exception.Message } 500
                }
            }
            "/amit-process-inbox" {
                # AmitBooks "Send Selected to Local Processing" - the trigger
                # step, called once after all selected items have already
                # landed via /amit-inbox above. Event-triggered by design
                # (Ryan's own correction, 2026-08-01) - this fires because
                # something was just sent, not on a timer. Launches the
                # processing .bat, which needs Claude Code's CLI installed as
                # "claude" on this computer - NOT done yet as of this build,
                # so this will report success (the .bat launches) but the
                # .bat itself will fail until that install happens. See
                # ComputerHealth CLAUDE.md for the full design and the
                # still-open unattended-permission-scope decision.
                try {
                    $body = [System.IO.StreamReader]::new($request.InputStream).ReadToEnd()
                    $json = $body | ConvertFrom-Json
                    $inboxDir = Join-Path $env:USERPROFILE "AmitInbox"
                    $batPath = "$watcherDir\process_inbox.bat"
                    # mode (added 2026-08-02): "light" for the quick pass,
                    # anything else (including absent) defaults to Detailed
                    # inside the .bat itself.
                    $mode = if ($json.mode) { $json.mode } else { "detailed" }
                    if (-not (Test-Path $batPath)) {
                        Send-Json $response @{ error = "process_inbox.bat not found at $batPath" } 500
                    } else {
                        Start-Process -FilePath $batPath -ArgumentList $mode -WindowStyle Hidden
                        Send-Json $response @{ success = $true; mode = $mode }
                    }
                } catch {
                    Send-Json $response @{ error = $_.Exception.Message } 500
                }
            }
            "/api/installed-programs" {
                # Ryan's direct request 2026-07-19: same technique verified live
                # in chat that evening (registry Uninstall keys, cross-checked
                # against each install folder's real NTFS creation date, which
                # doesn't silently drift forward the way the registry's own
                # self-reported InstallDate can on an ordinary update). Identity
                # for change-tracking is PSChildName - the actual registry
                # subkey name/GUID - not DisplayName, since several real
                # entries (the VC++ Redistributables) bake their own version
                # number into DisplayName, which would make a routine update
                # misread as a brand-new install if matched by name.
                try {
                    $paths = @(
                        'HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\*',
                        'HKLM:\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*',
                        'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\*'
                    )
                    $items = Get-ItemProperty $paths -ErrorAction SilentlyContinue |
                        Where-Object { $_.DisplayName } |
                        Select-Object DisplayName, DisplayVersion, Publisher, InstallDate, InstallLocation, PSChildName |
                        Sort-Object DisplayName -Unique
                    $rowsJson = ($items | ForEach-Object {
                        # Ryan's direct request 2026-07-19: keep the real time
                        # of day, not just the date - the folder's actual NTFS
                        # CreationTime already has it, this was just being
                        # thrown away by formatting to date-only. Two things
                        # installed ten minutes apart are very likely one real
                        # install event (an app plus its runtime dependencies);
                        # two installed hours apart on the same calendar day
                        # almost certainly are not.
                        $folderDate = $null; $folderDateTime = $null
                        if ($_.InstallLocation -and (Test-Path $_.InstallLocation)) {
                            try {
                                $ct = (Get-Item $_.InstallLocation -ErrorAction Stop).CreationTime
                                $folderDate = $ct.ToString('yyyy-MM-dd')
                                $folderDateTime = $ct.ToString('yyyy-MM-ddTHH:mm:ss')
                            } catch {}
                        }
                        $regDate = $null
                        if ($_.InstallDate -and $_.InstallDate -match '^\d{8}$') {
                            $regDate = "$($_.InstallDate.Substring(0,4))-$($_.InstallDate.Substring(4,2))-$($_.InstallDate.Substring(6,2))"
                        }
                        '{"regKeyId":' + (ConvertTo-JsonString $_.PSChildName) +
                        ',"displayName":' + (ConvertTo-JsonString $_.DisplayName) +
                        ',"publisher":' + (ConvertTo-JsonString $_.Publisher) +
                        ',"version":' + (ConvertTo-JsonString $_.DisplayVersion) +
                        ',"folderDate":' + $(if ($folderDate) { ConvertTo-JsonString $folderDate } else { 'null' }) +
                        ',"folderDateTime":' + $(if ($folderDateTime) { ConvertTo-JsonString $folderDateTime } else { 'null' }) +
                        ',"registryDate":' + $(if ($regDate) { ConvertTo-JsonString $regDate } else { 'null' }) + '}'
                    }) -join ","
                    Send-JsonRaw $response ('{"programs":[' + $rowsJson + ']}')
                } catch {
                    Send-Json $response @{ error = "Could not read installed-programs list: $($_.Exception.Message)" } 500
                }
            }
            "/api/resource" { Send-JsonLines $response (Get-TailSafe "$env:TEMP\resource_watch_result.txt" 20) }
            "/api/resource-history" {
                # Every line already contains a full sensor dump (resource_watcher.ps1
                # captures this every 30s) - returning the whole retained window (up to
                # its own 500-line cap) instead of just the last 20 lets the dashboard
                # build a real per-sensor trend over time, not just a live snapshot.
                #
                # maxLineLen was 2000 - real lines run 10,000-15,000+ characters (a full
                # sensor dump across every component). Every line was getting silently
                # truncated with "..." appended, which broke the closing "]" the JS
                # parser looks for and dropped EVERY row entirely, for every component
                # (caught live 2026-07-13 - Ryan reported nothing captured anywhere,
                # not just Motherboard). Raised well above the largest real line seen.
                Send-JsonLines $response (Get-TailSafe "$env:TEMP\resource_watch_result.txt" 500 20000)
            }
            "/api/diagnostics" { Send-JsonLines $response (Get-TailSafe "$env:TEMP\diagnostics_watch_result.txt" 30) }
            "/api/activity" { Send-JsonLines $response (Get-TailSafe "$env:TEMP\activity_watch2_result.txt" 30) }
            "/api/behavior" { Send-JsonLines $response (Get-TailSafe "$env:TEMP\app_behavior_result.txt" 50) }
            "/api/behavior-full" {
                # The live-scrolling view above deliberately tails only the
                # last ~50 lines (cheap to poll every second). The final
                # session report needs the WHOLE file - a real session runs
                # long enough that early detections (a new program, an early
                # network flag) fall outside any tail window well before the
                # session ends, which was silently producing "nothing was
                # detected" reports for sessions that actually caught real
                # activity early on. Ryan caught this live 2026-08-08.
                Send-JsonLines $response (Get-TailSafe "$env:TEMP\app_behavior_result.txt" 20000)
            }
            "/api/behavior-status" {
                # Real bug caught live 2026-07-14: Start Watching and Stop
                # were both always shown/enabled regardless of whether a
                # session was actually running - a genuine process check
                # (same pattern as the main Tracker on/off state) instead of
                # guessing from the log's text content.
                $running = [bool](Test-WatcherScriptRunning "app_behavior_watcher.ps1" -NoRetry)
                Send-JsonRaw $response ('{"running":' + $(if ($running) {'true'} else {'false'}) + '}')
            }
            "/api/browser" { Send-BrowserJson $response }
            "/api/drive-health" {
                $drives = @(Get-DriveHealth)
                $items = $drives | ForEach-Object {
                    '{"friendlyName":' + (ConvertTo-JsonString $_.friendlyName) + ',"healthStatus":' + (ConvertTo-JsonString $_.healthStatus) + ',"mediaType":' + (ConvertTo-JsonString $_.mediaType) + ',"wear":' + $(if ($null -ne $_.wear) { $_.wear } else { 'null' }) + ',"temperature":' + $(if ($null -ne $_.temperature) { $_.temperature } else { 'null' }) + ',"powerOnHours":' + $(if ($null -ne $_.powerOnHours) { $_.powerOnHours } else { 'null' }) + ',"readErrorsUncorrected":' + $(if ($null -ne $_.readErrorsUncorrected) { $_.readErrorsUncorrected } else { 'null' }) + ',"writeErrorsUncorrected":' + $(if ($null -ne $_.writeErrorsUncorrected) { $_.writeErrorsUncorrected } else { 'null' }) + '}'
                }
                Send-JsonRaw $response ('{"drives":[' + ($items -join ",") + ']}')
            }
            "/api/reliability" {
                $rel = Get-ReliabilityHistory
                $recordItems = $rel.records | ForEach-Object {
                    '{"time":' + (ConvertTo-JsonString "$($_.time)") + ',"source":' + (ConvertTo-JsonString $_.source) + ',"product":' + (ConvertTo-JsonString $_.product) + ',"message":' + (ConvertTo-JsonString $_.message) + ',"beforeLastUpdate":' + $(if ($_.beforeLastUpdate) {'true'} else {'false'}) + '}'
                }
                $dumpItems = $rel.minidumps | ForEach-Object {
                    '{"time":' + (ConvertTo-JsonString "$($_.time)") + ',"fileName":' + (ConvertTo-JsonString $_.fileName) + '}'
                }
                $lastUpdateStr = if ($null -ne $rel.lastUpdateDate) { ConvertTo-JsonString "$($rel.lastUpdateDate)" } else { 'null' }
                Send-JsonRaw $response ('{"records":[' + ($recordItems -join ",") + '],"minidumps":[' + ($dumpItems -join ",") + '],"lastUpdateDate":' + $lastUpdateStr + '}')
            }
            "/api/restart-pending" {
                $rp = Get-RestartPendingStatus
                $reasonItems = $rp.reasons | ForEach-Object { ConvertTo-JsonString $_ }
                Send-JsonRaw $response ('{"restartPending":' + $(if ($rp.restartPending) {'true'} else {'false'}) + ',"reasons":[' + ($reasonItems -join ",") + ']}')
            }
            "/api/pending-updates" {
                $pu = Get-PendingUpdateCount
                $titleItems = $pu.titles | ForEach-Object { ConvertTo-JsonString $_ }
                Send-JsonRaw $response ('{"found":' + $(if ($pu.found) {'true'} else {'false'}) + ',"count":' + $pu.count + ',"titles":[' + ($titleItems -join ",") + ']}')
            }
            "/api/driver-updates" {
                $du = Get-DriverUpdates
                $driverItems = $du.drivers | ForEach-Object {
                    '{"deviceName":' + (ConvertTo-JsonString $_.deviceName) + ',"manufacturer":' + (ConvertTo-JsonString $_.manufacturer) + ',"driverVersion":' + (ConvertTo-JsonString $_.driverVersion) + ',"driverDate":' + $(if ($_.driverDate) { ConvertTo-JsonString $_.driverDate } else { 'null' }) + ',"windowsUpdateAvailable":' + $(if ($_.windowsUpdateAvailable) {'true'} else {'false'}) + ',"vendorLink":' + (ConvertTo-JsonString $_.vendorLink) + '}'
                }
                Send-JsonRaw $response ('{"found":' + $(if ($du.found) {'true'} else {'false'}) + ',"drivers":[' + ($driverItems -join ",") + ']}')
            }
            "/api/open-windows-update" {
                $opened = Open-WindowsUpdateSettings
                Send-JsonRaw $response ('{"opened":' + $(if ($opened) {'true'} else {'false'}) + '}')
            }
            "/api/free-up" {
                $result = Invoke-FreeUpOptimize
                $stepItems = $result.steps | ForEach-Object {
                    '{"name":' + (ConvertTo-JsonString $_.name) + ',"detail":' + (ConvertTo-JsonString $_.detail) + '}'
                }
                $dpcStr = if ($null -ne $result.dpcPct) { $result.dpcPct } else { 'null' }
                Send-JsonRaw $response ('{"steps":[' + ($stepItems -join ",") + '],"dpcPct":' + $dpcStr + ',"dpcVerdict":' + (ConvertTo-JsonString $result.dpcVerdict) + '}')
            }
            "/api/restart-computer" {
                # Native shutdown.exe with a short, visible grace period -
                # Windows itself shows its own "restarting in N seconds"
                # notice and gives a real way to cancel (shutdown /a)
                # right up until it fires, rather than an instant
                # force-restart with zero warning. The client is
                # responsible for gracefully stopping App Behavior/the
                # Tracker (closeEverything()) BEFORE ever calling this -
                # this endpoint only ever does the restart itself.
                try {
                    Start-Process shutdown.exe -ArgumentList "/r /t 15 /c `"Amit Computer Health is restarting this computer to finish installing updates.`""
                    Send-JsonRaw $response '{"started":true}'
                } catch {
                    Send-JsonRaw $response '{"started":false}'
                }
            }
            "/api/security" {
                $sec = Get-SecurityStatus
                $json = '{"found":' + $(if ($sec.found) {'true'} else {'false'}) +
                    ',"antivirusEnabled":' + $(if ($sec.antivirusEnabled) {'true'} else {'false'}) +
                    ',"realTimeProtectionEnabled":' + $(if ($sec.realTimeProtectionEnabled) {'true'} else {'false'}) +
                    ',"antispywareEnabled":' + $(if ($sec.antispywareEnabled) {'true'} else {'false'}) +
                    ',"signatureAge":' + $(if ($null -ne $sec.signatureAge) { $sec.signatureAge } else { 'null' }) +
                    ',"lastQuickScan":' + (ConvertTo-JsonString $sec.lastQuickScan) +
                    ',"lastFullScan":' + (ConvertTo-JsonString $sec.lastFullScan) +
                    ',"threatsDetected":' + $(if ($null -ne $sec.threatsDetected) { $sec.threatsDetected } else { 'null' }) +
                    ',"oneDriveRunning":' + $(if ($sec.oneDriveRunning) {'true'} else {'false'}) +
                    ',"oneDriveConfigured":' + $(if ($sec.oneDriveConfigured) {'true'} else {'false'}) +
                    ',"oneDriveLastSync":' + (ConvertTo-JsonString "$($sec.oneDriveLastSync)") +
                    '}'
                Send-JsonRaw $response $json
            }
            "/api/sensors" {
                # PERMANENT FIX (2026-07-19): reads AmitSensorReader.exe's own
                # output file directly instead of proxying LibreHardwareMonitor's
                # GUI web server (localhost:8085/data.json). That web server
                # required a "Remote Web Server > Run" toggle that a real user
                # hit tonight with the toggle silently off despite the saved
                # config claiming it was on, with no reliable way to force it
                # from outside the GUI. AmitSensorReader.exe reads the same
                # sensors straight from LibreHardwareMonitorLib and writes the
                # identical tree shape (Text/Value/Children) to this file every
                # 2 seconds - no GUI, no web server, no toggle to silently fail.
                try {
                    if (-not (Test-Path $sensorDataPath)) { throw "not started yet" }
                    $raw = Get-Content $sensorDataPath -Raw -ErrorAction Stop
                    $bytes = [System.Text.Encoding]::UTF8.GetBytes($raw)
                    $response.StatusCode = 200
                    $response.ContentType = "application/json"
                    $response.Headers.Add("Access-Control-Allow-Origin", "*")
                    $response.ContentLength64 = $bytes.Length
                    $response.OutputStream.Write($bytes, 0, $bytes.Length)
                    $response.OutputStream.Close()
                } catch {
                    if (-not (Test-Path $sensorReaderPath)) {
                        Send-JsonRaw $response '{"error":"Hardware sensors are not added on this computer yet.","notInstalled":true,"sizeMb":72}' 502
                    } else {
                        Send-Json $response @{ error = "Sensor data not available yet - the tracker may still be starting, or admin approval (UAC) for sensor access wasn't granted this session." } 502
                    }
                }
            }
            "/api/sensors/install" {
                # 2026-11-05 (Ryan): the 72 MB sensor reader is not in the installer any more. The Hardware tab's "Add hardware sensors" button posts here. It downloads the file from the
                # Amit site and only keeps it when its size AND SHA-256 match the fingerprint in the published helper manifest (it runs with admin rights, so it is never trusted unchecked).
                # POST only, Amit site or this computer only. Takes a minute or two; the tab waits.
                if ($request.HttpMethod -ne 'POST' -or -not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                else {
                    try {
                        [System.Net.ServicePointManager]::SecurityProtocol = [System.Net.SecurityProtocolType]3072
                        if ((Test-Path $sensorReaderPath) -and ((Get-Item $sensorReaderPath).Length -gt 1000000)) { Send-JsonRaw $response '{"ok":true,"already":true}' }
                        else {
                            Add-Type -AssemblyName System.Web.Extensions -ErrorAction SilentlyContinue
                            $sMan = (New-Object System.Web.Script.Serialization.JavaScriptSerializer).DeserializeObject((New-Object System.Net.WebClient).DownloadString('https://ask-amit.github.io/Amit/ComputerHealth/amit_helper_manifest.json'))
                            $sInfo = $sMan['sensorReader']
                            # the download may only come from one of the Amit site's addresses (the github.io site keeps its /Amit/ folder; the new domain has none)
                            $sOkUrls = @($AmitSiteOrigins | ForEach-Object { if ($_ -like '*github.io') { $_ + '/Amit/ComputerHealth/AmitSensorReader.exe' } else { $_ + '/ComputerHealth/AmitSensorReader.exe' } })
                            if (-not $sInfo -or $sInfo['name'] -ne 'AmitSensorReader.exe' -or ($sOkUrls -notcontains [string]$sInfo['url']) -or [string]$sInfo['sha256'] -notmatch '^[0-9a-f]{64}$') {
                                Send-JsonRaw $response '{"ok":false,"reason":"The published list does not offer the hardware sensors right now."}'
                            } else {
                                $sPart = $sensorReaderPath + '.part'
                                Remove-Item $sPart -Force -ErrorAction SilentlyContinue
                                $sWc = New-Object System.Net.WebClient; $sWc.Headers.Add('User-Agent', 'amit-helper')
                                $sWc.DownloadFile([string]$sInfo['url'], $sPart)
                                $sOk = ((Get-Item $sPart).Length -eq [int64]$sInfo['bytes'])
                                if ($sOk) { $sHash = (Get-FileHash -Algorithm SHA256 -Path $sPart).Hash.ToLowerInvariant(); $sOk = ($sHash -eq [string]$sInfo['sha256']) }
                                if ($sOk) { Move-Item $sPart $sensorReaderPath -Force; Send-JsonRaw $response '{"ok":true}' }
                                else { Remove-Item $sPart -Force -ErrorAction SilentlyContinue; Send-JsonRaw $response '{"ok":false,"reason":"The download did not match its fingerprint, so it was thrown away. Nothing was installed."}' }
                            }
                        }
                    } catch {
                        $sErr = ([string]$_.Exception.Message -replace '[^\x20-\x7E]', '?').Replace('\', '/').Replace('"', "'"); if ($sErr.Length -gt 160) { $sErr = $sErr.Substring(0, 160) }
                        Send-JsonRaw $response ('{"ok":false,"reason":"' + $sErr + '"}')
                    }
                }
            }
            "/api/ask-watcher-status" {
                # Ask Amit answering computer (AmitChat\amit_ask_watcher.js) - added 2026-10-17, Ryan's request:
                # the Hub's eye button shows whether it is running and can start it. Read-only.
                $cfgPath = "$env:LOCALAPPDATA\AmitComputerHealth\ask_watcher.json"
                $running = Get-WmiObject Win32_Process -Filter "Name='node.exe'" -ErrorAction SilentlyContinue |
                    Where-Object { $_.CommandLine -like "*amit_ask_watcher.js*" } | Select-Object -First 1
                Send-Json $response @{ configured = [bool](Test-Path $cfgPath); running = [bool]$running }
            }
            "/api/ask-watcher-start" {
                # Starts the Ask Amit watcher hidden, detached from this request, if it is not already running.
                # No parameters: it only ever starts the one watcher recorded in ask_watcher.json (written by the
                # watcher itself the first time it runs on this computer). Output goes to ask_watcher.log.
                $home2 = "$env:LOCALAPPDATA\AmitComputerHealth"
                $cfgPath = "$home2\ask_watcher.json"
                $running = Get-WmiObject Win32_Process -Filter "Name='node.exe'" -ErrorAction SilentlyContinue |
                    Where-Object { $_.CommandLine -like "*amit_ask_watcher.js*" } | Select-Object -First 1
                if ($running) { Send-Json $response @{ started = $false; running = $true } }
                elseif (-not (Test-Path $cfgPath)) { Send-Json $response @{ started = $false; running = $false; error = "The Ask Amit watcher has not been set up on this computer yet." } 404 }
                else {
                    $cfg = Get-Content $cfgPath -Raw -Encoding UTF8 | ConvertFrom-Json
                    $node = if ($cfg.node -and (Test-Path $cfg.node)) { $cfg.node } else { "node" }
                    $cmd = "cmd.exe /c `"cd /d `"$($cfg.dir)`" && `"$node`" amit_ask_watcher.js >> `"$home2\ask_watcher.log`" 2>&1`""
                    $startup = New-CimInstance -ClassName Win32_ProcessStartup -ClientOnly -Property @{ ShowWindow = [uint16]0 }
                    $res = Invoke-CimMethod -ClassName Win32_Process -MethodName Create -Arguments @{ CommandLine = $cmd; CurrentDirectory = [string]$cfg.dir; ProcessStartupInformation = $startup }
                    Send-Json $response @{ started = ($res.ReturnValue -eq 0); running = ($res.ReturnValue -eq 0); code = $res.ReturnValue }
                }
            }
            "/api/tracking-pause" {
                # Helper 2.61 (2026-12-01, Ryan): the UPDATER stops Computer Health's background recording CLEANLY just before it swaps the files, so an update never has to
                # wait for it. The watchers write their finished session on their own graceful exit (same as the idle stop). This sets NO "turned off" marker, so the
                # restarted helper starts recording again by itself a couple of seconds after it starts (the auto-start block near the top). POST only; the sensor reader is left alone.
                if (-not [AmitWhisper]::OriginAllowed($request.Headers['Origin'])) { Send-JsonRaw $response '{"error":"forbidden"}' 403 }
                elseif ($request.HttpMethod -ne 'POST') { Send-JsonRaw $response '{"ok":false,"error":"POST only"}' 405 }
                else {
                    # the tray program treats "running -> stopped" as a person pressing Stop (it would call /api/stop-tracking and leave the "turned off" marker); the monitor-restart marker
                    # tells it this is only a short gap. It is removed again by the auto-start below once recording is running again.
                    try { New-Item "$env:TEMP\amit_rotate.flag" -ItemType File -Force | Out-Null } catch {}
                    try { $tpR = Stop-Tracking -KeepSensorReader; Send-JsonRaw $response ('{"ok":true,"pidCount":' + $tpR.pids.Count + '}') }
                    catch { Send-JsonRaw $response '{"ok":false,"error":"could not pause the recording"}' }
                }
            }
            "/api/tracker-status" {
                $s = Get-TrackerStatus
                Send-JsonRaw $response ('{"running":' + $(if ($s.running) {'true'} else {'false'}) + ',"pidCount":' + $s.pids.Count + '}')
            }
            "/api/idle-status" {
                # Read-only view of the idle timer (v1.02) - for testing and for anyone asking "why did it stop".
                $idleSec = [int]((Get-Date) - $bridgeState.LastContact).TotalSeconds
                $limitMin = $bridgeState.LimitMinutes
                Send-JsonRaw $response ('{"secondsSincePageContact":' + $idleSec + ',"limitMinutes":' + $limitMin + ',"lastPage":' + (ConvertTo-JsonString $bridgeState.LastPage) + ',"lastRoute":' + (ConvertTo-JsonString $bridgeState.LastRoute) + ',"rotateHours":' + $bridgeState.RotateHours + ',"idleStopped":' + $(if (Test-Path "$env:TEMP\amit_idle_stop.flag") {'true'} else {'false'}) + ',"tracking":' + $(if ((Get-TrackerStatus).running) {'true'} else {'false'}) + '}')
            }
            "/api/watch-mode" {
                # WATCH MODE (v1.14, 2026-11-14, Ryan): the switch the person turns on while the computer is having crashes.
                # GET = the state. POST ?on=1 / ?on=0 = switch it. While on: no idle stop, the recorder keeps a permanent daily trace
                # (resource_watcher.ps1) and a hard crash is packaged at the next sign-in (amit_crash_check.ps1). Normal mode is unchanged.
                $wmFile = "$env:LOCALAPPDATA\AmitComputerHealth\watch_mode.json"
                $wmDir = "$env:LOCALAPPDATA\AmitComputerHealth\data\watch"
                $wm = $null
                try { if (Test-Path $wmFile) { $wm = [System.IO.File]::ReadAllText($wmFile) | ConvertFrom-Json } } catch {}
                if ($request.HttpMethod -eq 'POST') {
                    $want = $request.QueryString["on"]
                    if ($want -eq '1' -or $want -eq '0') {
                        $wmSince = if ($want -eq '1') { (Get-Date).ToString('o') } elseif ($wm -and $wm.since) { [string]$wm.since } else { '' }
                        $wmKeep = if ($wm -and $wm.retentionDays) { [int]$wm.retentionDays } else { 14 }
                        $newWm = '{"on":' + $(if ($want -eq '1') {'true'} else {'false'}) + ',"since":"' + $wmSince + '","retentionDays":' + $wmKeep + ',"crashWindowHours":24}'
                        [System.IO.File]::WriteAllText($wmFile, $newWm)
                        if ($want -eq '1') {
                            # turning Watch on means "record" - clear a leftover stop so tracking really runs
                            try { Remove-Item "$env:TEMP\amit_tracking_disabled.flag", "$env:TEMP\amit_idle_stop.flag" -ErrorAction SilentlyContinue } catch {}
                            if (-not (Get-TrackerStatus).running) { [void](Start-TrackingOnce) }
                        }
                        try { $wm = $newWm | ConvertFrom-Json } catch {}
                    }
                }
                $wmOnNow = [bool]($wm -and $wm.on)
                $tFiles = @(Get-ChildItem $wmDir -Filter 'trace_*.jsonl' -File -ErrorAction SilentlyContinue)
                $tBytes = ($tFiles | Measure-Object Length -Sum).Sum
                if (-not $tBytes) { $tBytes = 0 }
                $lastRead = ''
                $newestT = $tFiles | Sort-Object Name -Descending | Select-Object -First 1
                if ($newestT) { try { $ll = Get-Content $newestT.FullName -Tail 3 | Where-Object { $_ -match '"t":"' } | Select-Object -Last 1; if ($ll -match '"t":"([^"]+)"') { $lastRead = $Matches[1] } } catch {} }
                $crashPending = @(Get-ChildItem "$env:LOCALAPPDATA\AmitComputerHealth\data\pending" -Filter 'zcrash_*.json' -File -ErrorAction SilentlyContinue).Count
                $wmKeepOut = if ($wm -and $wm.retentionDays) { [int]$wm.retentionDays } else { 14 }
                Send-JsonRaw $response ('{"on":' + $(if ($wmOnNow) {'true'} else {'false'}) + ',"since":' + (ConvertTo-JsonString ([string]$wm.since)) + ',"retentionDays":' + $wmKeepOut + ',"traceFiles":' + $tFiles.Count + ',"traceMB":' + [math]::Round($tBytes / 1MB, 1) + ',"lastReading":' + (ConvertTo-JsonString $lastRead) + ',"crashPending":' + $crashPending + ',"tracking":' + $(if ((Get-TrackerStatus).running) {'true'} else {'false'}) + '}')
            }
            "/api/crash-notice" {
                # (v1.15, 2026-11-14, Ryan) "We noticed a Windows crash". The Hub asks at sign-in. amit_crash_check.ps1 writes crash_notice.json at every
                # start that followed an unclean shutdown, Watch mode or not. GET = the notice (if the person has not answered it yet) plus the Watch state.
                # POST ?ack=<id> = the person answered it; it is not shown again.
                $cnFile = "$env:LOCALAPPDATA\AmitComputerHealth\crash_notice.json"
                $cn = $null
                try { if (Test-Path $cnFile) { $cn = [System.IO.File]::ReadAllText($cnFile) | ConvertFrom-Json } } catch {}
                if ($request.HttpMethod -eq 'POST' -and $cn) {
                    $ackId = $request.QueryString["ack"]
                    if ($ackId -and $ackId -eq [string]$cn.id) {
                        try { $cn.acked = $true; $cn.ackedAt = (Get-Date).ToString('o'); [System.IO.File]::WriteAllText($cnFile, ($cn | ConvertTo-Json -Compress)) } catch {}
                    }
                }
                $cnWatchOn = $false
                try { $cnWm = "$env:LOCALAPPDATA\AmitComputerHealth\watch_mode.json"; if (Test-Path $cnWm) { $cnWatchOn = [bool](([System.IO.File]::ReadAllText($cnWm) | ConvertFrom-Json).on) } } catch {}
                if ($cn -and -not [bool]$cn.acked) {
                    Send-JsonRaw $response ('{"pending":true,"watchOn":' + $(if ($cnWatchOn) {'true'} else {'false'}) + ',"notice":' + ($cn | ConvertTo-Json -Compress) + '}')
                } else {
                    Send-JsonRaw $response ('{"pending":false,"watchOn":' + $(if ($cnWatchOn) {'true'} else {'false'}) + '}')
                }
            }
            "/api/idle-stop" {
                # Called ONLY by the bridge's own idle timer (v1.02), never by a page. Stops the three monitor
                # watchers and leaves a marker so the tray program knows this is a quiet idle stop (no dashboard
                # tab, no "turned off on purpose" flag - that flag would stop the Hub from ever restarting it).
                # Does nothing while an App Behavior session is running: that was started on purpose.
                $s = Get-TrackerStatus
                $behaviorRunning = [bool](Test-WatcherScriptRunning "app_behavior_watcher.ps1" -NoRetry)
                # Watch mode (v1.14): never idle-stop while the person is watching for crashes
                $wmOnIdle = $false
                try { $wmfIdle = "$env:LOCALAPPDATA\AmitComputerHealth\watch_mode.json"; if (Test-Path $wmfIdle) { $wmOnIdle = [bool](([System.IO.File]::ReadAllText($wmfIdle) | ConvertFrom-Json).on) } } catch {}
                if ($s.running -and -not $behaviorRunning -and -not $wmOnIdle) {
                    New-Item "$env:TEMP\amit_idle_stop.flag" -ItemType File -Force | Out-Null
                    [void](Stop-Tracking -KeepSensorReader)
                    Send-JsonRaw $response '{"idleStopped":true}'
                } else {
                    Send-JsonRaw $response ('{"idleStopped":false,"tracking":' + $(if ($s.running) {'true'} else {'false'}) + ',"appBehaviorRunning":' + $(if ($behaviorRunning) {'true'} else {'false'}) + '}')
                }
            }
            "/api/rotate-tracking" {
                # Called ONLY by the bridge's own timer (v1.03), never by a page. After the rotate limit of tracking it stops the
                # three watchers cleanly (each writes its finished-session file to data\pending for the Hub to save to the
                # database), leaves the sensor reader running, and starts fresh watchers. The marker tells the tray program this
                # short gap is not a real stop. Skipped while an App Behavior session runs (started on purpose).
                $s = Get-TrackerStatus
                $behaviorRunning = [bool](Test-WatcherScriptRunning "app_behavior_watcher.ps1" -NoRetry)
                $ageH = if (Test-Path $trackerPidFile) { ((Get-Date) - (Get-Item $trackerPidFile).LastWriteTime).TotalHours } else { 0 }
                if ($s.running -and -not $behaviorRunning -and $ageH -ge $bridgeState.RotateHours) {
                    New-Item "$env:TEMP\amit_rotate.flag" -ItemType File -Force | Out-Null
                    try {
                        [void](Stop-Tracking -KeepSensorReader)
                        Start-Sleep -Milliseconds 800
                        [void](Start-TrackingOnce)
                    } finally { Remove-Item "$env:TEMP\amit_rotate.flag" -ErrorAction SilentlyContinue }
                    Send-JsonRaw $response '{"rotated":true}'
                } else {
                    Send-JsonRaw $response ('{"rotated":false,"tracking":' + $(if ($s.running) {'true'} else {'false'}) + ',"appBehaviorRunning":' + $(if ($behaviorRunning) {'true'} else {'false'}) + ',"ageHours":' + [math]::Round($ageH, 2) + '}')
                }
            }
            "/api/resume-from-idle" {
                # Called ONLY by the bridge's own main loop (v1.02) the first time a page makes contact after an
                # idle stop. Starts tracking again (unless the person turned it off on purpose) and brings the
                # tray icon back - the tray program has a single-instance guard, so this can never double up.
                if ($true) {
                    # (v1.03) no longer decided by the marker file: the Hub's own ensure-tracking can start tracking a moment
                    # before this runs and delete it, and that must not stop the tray icon from coming back.
                    Remove-Item "$env:TEMP\amit_idle_stop.flag" -ErrorAction SilentlyContinue
                    if (-not (Test-Path "$env:TEMP\amit_tracking_disabled.flag")) {
                        [void](Start-TrackingOnce)
                        if (-not (Get-Process -Name "AmitTracker" -ErrorAction SilentlyContinue)) {
                            $trayExe = Join-Path $watcherDir "AmitTracker.exe"
                            if (Test-Path $trayExe) { try { Start-Process -FilePath $trayExe -ArgumentList "--tray-only","--at-logon" -WindowStyle Hidden } catch {} }
                        }
                        Send-JsonRaw $response '{"resumed":true}'
                    } else {
                        Send-JsonRaw $response '{"resumed":false,"disabledByUser":true}'
                    }
                } else {
                    Send-JsonRaw $response '{"resumed":false}'
                }
            }
            "/api/ensure-tracking" {
                # Added 2026-10-20 (Ryan: opening the Hub should start the helper's trackers if they are not
                # running). Unlike /api/start-tracking this NEVER overrides a Stop the person chose on purpose:
                # if the sticky "tracking disabled" flag is present it starts nothing and says so.
                $s = Get-TrackerStatus
                if ($s.running) {
                    Send-JsonRaw $response '{"running":true,"started":false,"disabledByUser":false}'
                } elseif (Test-Path "$env:TEMP\amit_tracking_disabled.flag") {
                    Send-JsonRaw $response '{"running":false,"started":false,"disabledByUser":true}'
                } else {
                    $r = Start-TrackingOnce
                    if ($null -eq $r) {
                        # someone else (an idle-resume, another tab) started it a moment ago
                        Send-JsonRaw $response '{"running":true,"started":false,"disabledByUser":false}'
                    } else {
                        $warningsJson = if ($r.warnings -and $r.warnings.Count -gt 0) { ($r.warnings | ForEach-Object { ConvertTo-JsonString $_ }) -join "," } else { "" }
                        Send-JsonRaw $response ('{"running":true,"started":true,"disabledByUser":false,"pidCount":' + $r.pids.Count + ',"warnings":[' + $warningsJson + ']}')
                    }
                }
            }
            "/api/start-tracking" {
                $r = Start-Tracking
                # Clears the sticky "tracking disabled" flag (2026-09-05) so a
                # manual Start Tracking here also re-arms auto-start on the
                # NEXT bridge restart, not just for the current run - see the
                # auto-start block near the top of this file.
                try { Remove-Item "$env:TEMP\amit_tracking_disabled.flag" -ErrorAction SilentlyContinue } catch {}
                # Real gap caught live 2026-07-20 (Ryan) - Start-Tracking() already
                # collects real failure reasons into $warnings (e.g. the sensor
                # reader needing UAC approval it never got), but this response
                # never included them - a real launch failure was completely
                # invisible to the dashboard/user, looking identical to success.
                $warningsJson = if ($r.warnings -and $r.warnings.Count -gt 0) { ($r.warnings | ForEach-Object { ConvertTo-JsonString $_ }) -join "," } else { "" }
                Send-JsonRaw $response ('{"started":true,"pidCount":' + $r.pids.Count + ',"elevated":' + $(if ($r.elevated) {'true'} else {'false'}) + ',"warnings":[' + $warningsJson + ']}')
            }
            "/api/stop-tracking" {
                $r = Stop-Tracking
                # Sets the sticky "tracking disabled" flag (2026-09-05) so
                # stopping tracking here also survives a future bridge
                # restart, instead of auto-starting again next time the
                # bridge launches - see the auto-start block near the top
                # of this file. Purely additive: existing stop behavior
                # (killing the watcher processes above) is unchanged.
                try { New-Item "$env:TEMP\amit_tracking_disabled.flag" -ItemType File -Force -ErrorAction SilentlyContinue | Out-Null } catch {}
                Send-JsonRaw $response ('{"stopped":true,"pidCount":' + $r.pids.Count + '}')
            }
            "/api/install-diff-latest" {
                $snapDir = "$env:TEMP\amit_install_snapshots"
                $latest = if (Test-Path $snapDir) { Get-ChildItem "$snapDir\diff_report_*.json" -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1 } else { $null }
                # Plain text (2026-10-08): Get-Content's attached PSDrive/PSProvider
                # metadata made ConvertTo-Json -Depth 8 hang - why Compare Now never answered.
                if ($latest) { Send-Json $response @{ found = $true; content = [System.IO.File]::ReadAllText($latest.FullName) } }
                else { Send-Json $response @{ found = $false } }
            }
            "/api/start-behavior" {
                # Real bug caught live 2026-07-14: two App Behavior watcher
                # processes ended up running simultaneously, both targeting
                # the same (mistyped) process name - nothing stopped a
                # second "Start Watching" click from launching a duplicate,
                # same class of bug already fixed for the bridge server and
                # the three main watchers. Same fix: check the live process
                # list first, no-op if one's already running.
                $body = New-Object System.IO.StreamReader($request.InputStream)
                $data = $body.ReadToEnd() | ConvertFrom-Json
                $alreadyRunning = Test-WatcherScriptRunning "app_behavior_watcher.ps1"
                if ($alreadyRunning) {
                    Send-Json $response @{ started = $true; alreadyRunning = $true; processName = $data.processName }
                } else {
                    Start-Process powershell.exe -ArgumentList "-NoProfile -ExecutionPolicy Bypass -File `"$watcherDir\app_behavior_watcher.ps1`" -TargetProcess `"$($data.processName)`"" -WindowStyle Hidden
                    Send-Json $response @{ started = $true; processName = $data.processName }
                }
            }
            "/api/stop-behavior" {
                New-Item "$env:TEMP\app_behavior_stop.flag" -ItemType File -Force | Out-Null
                Send-Json $response @{ stopped = $true }
            }
            "/api/behavior-metrics" {
                # app_behavior_watcher.ps1 writes this once, right as it exits
                # its main loop after Stop is pressed - the aggregated min/max/
                # avg/stddev/count rows for the whole session, reduced from
                # running accumulators, never raw per-second data. The
                # dashboard polls this right after Stop to pick up the rows
                # and bulk-insert them into amit_device_session_metrics.
                $metricsFile = "$env:TEMP\app_behavior_metrics.json"
                if (Test-Path $metricsFile) {
                    # Passed straight through as raw text instead of parsing
                    # with ConvertFrom-Json and rebuilding with ConvertTo-Json
                    # - confirmed live 2026-07-16 that round-tripping a large
                    # JSON array through this PowerShell version's
                    # ConvertFrom-Json produced a malformed {"value":[...]}
                    # wrapper (even after forcing @() on the outside), which
                    # silently broke the dashboard's d.rows.map(). The file
                    # already contains valid JSON written by
                    # app_behavior_watcher.ps1 - no need to parse it at all,
                    # just splice it directly into the response body.
                    # File now shaped {"sessionEndTime":"...","rows":[...]}
                    # (added for reconciliation-check parity with the
                    # tracker) - "found":true spliced in front the same way
                    # as /api/tracker-metrics below, not wrapped under a
                    # "rows" key.
                    $content = (Get-Content $metricsFile -Raw -Encoding UTF8).Trim()
                    Send-JsonRaw $response ('{"found":true,' + $content.Substring(1))
                } else {
                    Send-JsonRaw $response '{"found":false,"sessionEndTime":null,"rows":[]}'
                }
            }
            "/api/tracker-metrics" {
                # Same pattern as /api/behavior-metrics above, for the main
                # tracker's session-end summary. resource_watcher.ps1
                # writes this file already shaped as
                # {"sessionEndTime":"...","rows":[...]} - "found":true is
                # spliced in front rather than wrapping it under a "rows"
                # key, since sessionEndTime needs to sit alongside rows,
                # not inside it, for the dashboard's reconciliation check.
                $trackerMetricsFile = "$env:TEMP\tracker_metrics.json"
                if (Test-Path $trackerMetricsFile) {
                    $tContent = (Get-Content $trackerMetricsFile -Raw -Encoding UTF8).Trim()
                    Send-JsonRaw $response ('{"found":true,' + $tContent.Substring(1))
                } else {
                    Send-JsonRaw $response '{"found":false,"sessionEndTime":null,"rows":[]}'
                }
            }
            "/api/tracker-metrics-live" {
                # Real gap caught live 2026-07-18 (Ryan, watching the
                # Performance gauge sit frozen during an active session):
                # /api/tracker-metrics above only ever has data once the
                # session has ENDED. This serves resource_watcher.ps1's new
                # tracker_metrics_live.json instead, rewritten every ~30s
                # pass while tracking is still running, same shape/pattern
                # as the other metrics endpoints.
                $liveMetricsFile = "$env:TEMP\tracker_metrics_live.json"
                if (Test-Path $liveMetricsFile) {
                    $lContent = (Get-Content $liveMetricsFile -Raw -Encoding UTF8).Trim()
                    Send-JsonRaw $response ('{"found":true,' + $lContent.Substring(1))
                } else {
                    Send-JsonRaw $response '{"found":false,"sessionEndTime":null,"rows":[]}'
                }
            }
            "/api/pending-sessions" {
                # Added 2026-10-20 (Ryan's design). The watchers keep every finished session's summary as its own small
                # file under data\pending until the Hub (or dashboard) confirms it reached the database - so it survives
                # Windows clearing the temp folder, and a newer session never overwrites an unsaved older one.
                # Oldest first, at most 20 per call; each file's own JSON is passed through as-is with its file name added.
                $pDir = "$env:LOCALAPPDATA\AmitComputerHealth\data\pending"
                $pParts = @()
                if (Test-Path $pDir) {
                    foreach ($pf in (Get-ChildItem $pDir -Filter "*.json" -File -ErrorAction SilentlyContinue | Sort-Object Name | Select-Object -First 20)) {
                        try {
                            $pTxt = [System.IO.File]::ReadAllText($pf.FullName).Trim()
                            if ($pTxt.StartsWith("{")) { $pParts += ('{"name":' + (ConvertTo-JsonString $pf.Name) + ',' + $pTxt.Substring(1)) }
                        } catch {}
                    }
                }
                Send-JsonRaw $response ('{"items":[' + ($pParts -join ",") + ']}')
            }
            "/api/pending-session-done" {
                # The Hub calls this after a pending session is safely in the database (or was deliberately dismissed).
                # Only a file name in the exact pending-queue shape is accepted, so it can never delete anything else.
                $pName = $request.QueryString["name"]
                if ($request.HttpMethod -eq 'POST' -and $pName -match '^(tracker|behavior|zcrash)_\d{14}\.json$') {
                    $pTarget = "$env:LOCALAPPDATA\AmitComputerHealth\data\pending\$pName"
                    $pGone = $false
                    if (Test-Path $pTarget) { try { Remove-Item $pTarget -Force -ErrorAction Stop; $pGone = $true } catch {} }
                    Send-JsonRaw $response ('{"deleted":' + $(if ($pGone) {'true'} else {'false'}) + '}')
                } else {
                    Send-JsonRaw $response '{"deleted":false,"error":"not a pending session file name"}'
                }
            }
            "/api/diagnostics-metrics" {
                # Same pattern as /api/tracker-metrics above - Ryan's direct
                # request 2026-07-17: diagnostics_watcher.ps1 now writes its
                # own final aggregated summary the same way, so it can be
                # pushed into the same shared amit_device_session_metrics
                # table under the same event as the Tracker's own rows.
                $diagMetricsFile = "$env:TEMP\diagnostics_metrics.json"
                if (Test-Path $diagMetricsFile) {
                    $dContent = (Get-Content $diagMetricsFile -Raw -Encoding UTF8).Trim()
                    Send-JsonRaw $response ('{"found":true,' + $dContent.Substring(1))
                } else {
                    Send-JsonRaw $response '{"found":false,"sessionEndTime":null,"rows":[]}'
                }
            }
            # 2026-10-08: wait for THIS process only, capped at 2 minutes.
            # Start-Process -Wait also waited on things beyond the snapshot
            # process and never returned - Compare Now hung with its report
            # already written, so the page never got an answer.
            "/api/install-start" {
                $snapProc = Start-Process powershell.exe -ArgumentList "-NoProfile -ExecutionPolicy Bypass -File `"$watcherDir\install_snapshot_watcher.ps1`" -Start" -WindowStyle Hidden -PassThru
                [void]$snapProc.WaitForExit(120000)
                Send-Json $response @{ baselineStarted = $true }
            }
            "/api/install-compare" {
                $snapProc = Start-Process powershell.exe -ArgumentList "-NoProfile -ExecutionPolicy Bypass -File `"$watcherDir\install_snapshot_watcher.ps1`" -Compare" -WindowStyle Hidden -PassThru
                [void]$snapProc.WaitForExit(120000)
                $snapDir = "$env:TEMP\amit_install_snapshots"
                $latest = Get-ChildItem "$snapDir\diff_report_*.json" -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1
                # Plain text (2026-10-08): Get-Content's attached PSDrive/PSProvider
                # metadata made ConvertTo-Json -Depth 8 hang - why Compare Now never answered.
                if ($latest) { Send-Json $response @{ found = $true; content = [System.IO.File]::ReadAllText($latest.FullName) } }
                else { Send-Json $response @{ found = $false } }
            }
            # Custom script buttons (2026-11-24): everything under /api/script/ is handled by amit_script_routes.ps1 (source: AmitHelper\Toolkit), loaded only when such a request arrives and kept for the
            # life of this runspace. Who may call which route is decided inside it (Hub origin, no origin, or a one-time token). See AmitHelper\Button_Creator_SPEC.md section 11.
            { $_ -like '/api/script/*' } {
                $asRoutes = Join-Path $watcherDir 'amit_script_routes.ps1'
                if (-not (Get-Command Invoke-AmitScriptRoute -ErrorAction SilentlyContinue) -and (Test-Path $asRoutes)) { . $asRoutes }
                if (Get-Command Invoke-AmitScriptRoute -ErrorAction SilentlyContinue) { Invoke-AmitScriptRoute -Path $path -Request $request -Response $response -SiteOrigins $AmitSiteOrigins }
                else { Send-JsonRaw $response '{"ok":false,"error":"Custom script buttons are not installed on this computer yet."}' 404 }
            }
            # Amit Coder (2026-11-26): everything under /api/coder/ is handled by amit_coder_routes.ps1, which uses the account checks in amit_script_routes.ps1. Loaded only when asked for.
            { $_ -like '/api/coder/*' } {
                $asRoutes = Join-Path $watcherDir 'amit_script_routes.ps1'
                $acRoutes = Join-Path $watcherDir 'amit_coder_routes.ps1'
                if (-not (Get-Command Invoke-AmitScriptRoute -ErrorAction SilentlyContinue) -and (Test-Path $asRoutes)) { . $asRoutes }
                if (-not (Get-Command Invoke-AmitCoderRoute -ErrorAction SilentlyContinue) -and (Test-Path $acRoutes)) { . $acRoutes }
                if (Get-Command Invoke-AmitCoderRoute -ErrorAction SilentlyContinue) { Invoke-AmitCoderRoute -Path $path -Request $request -Response $response -SiteOrigins $AmitSiteOrigins -WatcherDir $watcherDir }
                else { Send-JsonRaw $response '{"ok":false,"error":"The coding connection is not installed on this computer yet."}' 404 }
            }
            default {
                $response.StatusCode = 404
                Send-Html $response "Not found"
            }
        }
    } catch {
        try { Send-Json $response @{ error = $_.Exception.Message } 500 } catch {}
    }
}

# v1.17 (2026-11-15, Ryan: the mouse was jerky while a Computer Health page was open): the handler used to be handed to every request as TEXT
# ($ps.AddScript($handlerScript)), so PowerShell re-parsed the whole ~3000-line handler (about 250 KB) for EVERY call. A page calling 8 times a second
# made the bridge build and throw away hundreds of MB a second, and the collector's pauses froze the mouse hook that lives in this same process.
# Now the handler is defined ONCE as a function inside the pool's runspaces and each request just calls it by name. Nothing about what it does changes.
$handlerIss = [System.Management.Automation.Runspaces.InitialSessionState]::CreateDefault()
$handlerIss.Commands.Add((New-Object System.Management.Automation.Runspaces.SessionStateFunctionEntry('Invoke-AmitBridgeHandler', $handlerScript.ToString())))
$pool = [runspacefactory]::CreateRunspacePool(1, 8, $handlerIss, $Host)
# WMI/CIM cmdlets are COM-based underneath and need an STA apartment to
# marshal correctly. A runspace pool defaults to MTA, so the first WMI call
# made inside one of this pool's worker runspaces deadlocks waiting on COM
# marshaling that never completes - confirmed live 2026-07-14: identical WMI
# calls returned in well under a second run standalone (a normal PowerShell
# host is STA by default), but hung indefinitely every single time when run
# through this pool's handler script, which is exactly where
# Test-WatcherScriptRunning (used by start-tracking) calls one. This is the
# actual root cause of start-tracking hanging and never writing the PID
# file - not the earlier LHM/UAC or Get-CimInstance-vs-Get-WmiObject
# theories, both of which were reasonable but didn't fix it because the
# pool's apartment state was the real problem underneath either cmdlet.
$pool.ApartmentState = [System.Threading.ApartmentState]::STA
$pool.Open()
$running = New-Object System.Collections.ArrayList

# Pile-up guard (2026-10-23, Ryan: this bridge sat at ~4 cores and 100+ threads, fans at full
# speed, slowing the whole computer). The pool above only RUNS 8 handlers at once, but every
# request used to be queued behind them with no limit and no time limit, so slow or stuck
# handlers (and a dashboard polling every few seconds) stacked up without end, each one slowing
# the next. Two limits now keep that from ever building up:
#   - at most $maxInFlight handlers running or waiting; past that a new request is told "busy"
#     (503, try again in 5 seconds) instead of being queued - callers just poll again later.
#   - a handler still going after $maxHandlerSeconds is stopped and its connection dropped.
# The reaper also runs every 5 seconds while no request arrives, since a stuck handler keeps
# burning CPU whether or not anyone is calling.
$maxInFlight = 16
$maxHandlerSeconds = 180

# Idle stop (v1.02). A "page contact" is a request carrying a browser Origin header: every Amit page (Hub,
# Computer Health, AmitMobile...) sends one, while the tray program, the watchers and command-line checks do
# not. After $idleMinutes of no page contact the bridge asks itself to stop the monitor (/api/idle-stop); the
# next page contact undoes it (/api/resume-from-idle). The self-calls carry no Origin, so they never count as
# contact. $bridgeState is shared with the handlers so /api/idle-status can report it. For testing, a number of
# minutes in %TEMP%\amit_idle_minutes.txt overrides the default.
$idleMinutes = 10
$idleOverrideFile = "$env:TEMP\amit_idle_minutes.txt"
$bridgeState = [hashtable]::Synchronized(@{ LastContact = (Get-Date); LimitMinutes = $idleMinutes; LastPage = ''; LastRoute = ''; RotateHours = 4 })
$idleCallAt = [datetime]::MinValue
$idleCallMade = $false
# One reusable client for the bridge's calls to itself (v1.03; it used to make a new one every time). A busy one is replaced.
$selfClient = $null
function Invoke-BridgeSelf($route) {
    try {
        if ($null -eq $script:selfClient -or $script:selfClient.IsBusy) {
            $script:selfClient = New-Object System.Net.WebClient
            $script:selfClient.Headers[[System.Net.HttpRequestHeader]::ContentType] = "text/plain"
        }
        $script:selfClient.UploadStringAsync([uri]("http://localhost:$port" + $route), "POST", "")
    } catch {}
}

# Memory housekeeping (v1.03): the runtime frees garbage lazily, so a long-running bridge looks like it is growing. A full
# collection about once a minute keeps it at its true size. Cheap: a few hundredths of a second.
$gcAt = Get-Date
function Invoke-Housekeeping {
    if (((Get-Date) - $script:gcAt).TotalSeconds -lt 60) { return }
    $script:gcAt = Get-Date
    [GC]::Collect(); [GC]::WaitForPendingFinalizers(); [GC]::Collect()
}

# 4-hour restart of the monitor (v1.03). The watchers are long-running scripts and slowly accumulate memory; after
# $rotateHours of tracking the bridge asks itself (/api/rotate-tracking) to stop them cleanly - each writes its finished-session
# file to data\pending, which the Hub saves to the database - and start fresh ones. The age is the tracker pid file's own
# time (rewritten whenever tracking starts). For testing, a number of hours in %TEMP%\amit_rotate_hours.txt overrides the default.
$rotateHours = 4
$rotateOverrideFile = "$env:TEMP\amit_rotate_hours.txt"
$rotatePidFile = "$env:TEMP\amit_tracker_pids.txt"
$rotateCheckAt = [datetime]::MinValue
$rotateCallAt = [datetime]::MinValue
function Test-Rotate {
    if (((Get-Date) - $script:rotateCheckAt).TotalSeconds -lt 30) { return }
    $script:rotateCheckAt = Get-Date
    $limit = $rotateHours
    try { if (Test-Path $rotateOverrideFile) { $v = [double]((Get-Content $rotateOverrideFile -Raw).Trim()); if ($v -gt 0) { $limit = $v } } } catch {}
    $bridgeState.RotateHours = $limit
    if (((Get-Date) - $script:rotateCallAt).TotalSeconds -lt 120) { return }
    if (-not (Test-Path $rotatePidFile)) { return }
    if (((Get-Date) - (Get-Item $rotatePidFile).LastWriteTime).TotalHours -lt $limit) { return }
    $script:rotateCallAt = Get-Date
    Invoke-BridgeSelf '/api/rotate-tracking'
}
# WATCH MODE (v1.14): while the person has it switched on (watch_mode.json, written by /api/watch-mode) the computer is being
# watched for crashes, so the monitor must never idle-stop. Re-read at most every 10 seconds.
$watchModeFile = "$env:LOCALAPPDATA\AmitComputerHealth\watch_mode.json"
$watchCheckAt = [datetime]::MinValue
$watchOnCached = $false
function Test-WatchOn {
    if (((Get-Date) - $script:watchCheckAt).TotalSeconds -lt 10) { return $script:watchOnCached }
    $script:watchCheckAt = Get-Date
    $v = $false
    try { if (Test-Path $watchModeFile) { $v = [bool](([System.IO.File]::ReadAllText($watchModeFile) | ConvertFrom-Json).on) } } catch {}
    $script:watchOnCached = $v
    return $v
}
function Test-IdleStop {
    if (Test-WatchOn) { return }
    $limit = $idleMinutes
    try { if (Test-Path $idleOverrideFile) { $v = [double]((Get-Content $idleOverrideFile -Raw).Trim()); if ($v -gt 0) { $limit = $v } } } catch {}
    $bridgeState.LimitMinutes = $limit
    if (((Get-Date) - $bridgeState.LastContact).TotalMinutes -lt $limit) { return }
    # (v1.04) once every 10 minutes while idle, not every 60 seconds forever: that was about 1,440 pointless requests a day
    # (each one runs a handler). 10 minutes still catches an App Behavior session that ended after the first attempt.
    if (((Get-Date) - $script:idleCallAt).TotalSeconds -lt 600) { return }
    $script:idleCallAt = Get-Date
    $script:idleCallMade = $true
    Invoke-BridgeSelf '/api/idle-stop'
}

function Remove-FinishedOrStuckHandlers {
    for ($i = $running.Count - 1; $i -ge 0; $i--) {
        $h = $running[$i]
        if ($h.Handle.IsCompleted) {
            try { $h.PS.EndInvoke($h.Handle) } catch {}
            try { $h.PS.Dispose() } catch {}
            $running.RemoveAt($i)
        } elseif (((Get-Date) - $h.Started).TotalSeconds -gt $maxHandlerSeconds) {
            try { $h.Ctx.Response.Abort() } catch {}
            try { [void]$h.PS.BeginStop($null, $null) } catch {}
            $running.RemoveAt($i)
        }
    }
}

$script:reqCounts = @{}; $script:reqPages = @{}; $script:reqTotal = 0; $script:reqWindowStart = Get-Date
while ($listener.IsListening) {
    $ctxTask = $listener.GetContextAsync()
    $gotContext = $false
    try {
        while (-not $gotContext) {
            if ($ctxTask.Wait(5000)) { $gotContext = $true } else { Remove-FinishedOrStuckHandlers; Test-IdleStop; Test-Rotate; Invoke-Housekeeping }
        }
    } catch { break }
    $context = $ctxTask.Result

    # Request counter (v1.17): when more than 240 calls arrive in one minute (4 a second, far more than any page needs) the busiest routes and the page that
    # calls them most are written to bridge_requests.log, so a flood names itself. Costs one hashtable update per call.
    try {
        $rcPath = $context.Request.Url.AbsolutePath
        $script:reqCounts[$rcPath] = 1 + [int]$script:reqCounts[$rcPath]
        $script:reqTotal++
        $rcRef = [string]$context.Request.Headers['Referer']
        if ($rcRef) { $script:reqPages[$rcPath] = $rcRef }
        if (((Get-Date) - $script:reqWindowStart).TotalSeconds -ge 60) {
            if ($script:reqTotal -gt 240) {
                $rcTop = ($script:reqCounts.GetEnumerator() | Sort-Object Value -Descending | Select-Object -First 6 | ForEach-Object { $_.Key + '=' + $_.Value + $(if ($script:reqPages[$_.Key]) { ' (from ' + $script:reqPages[$_.Key] + ')' } else { '' }) }) -join '; '
                Add-Content -Path "$env:LOCALAPPDATA\AmitComputerHealth\bridge_requests.log" -Value ((Get-Date -Format 'yyyy-MM-dd HH:mm:ss') + ' ' + $script:reqTotal + ' calls in the last minute: ' + $rcTop)
            }
            $script:reqCounts = @{}; $script:reqPages = @{}; $script:reqTotal = 0; $script:reqWindowStart = Get-Date
        }
    } catch {}

    $origin = $null
    try { $origin = $context.Request.Headers['Origin'] } catch {}
    # Whisper mode's own page talks to the bridge constantly; that is not "someone using an Amit page" (v1.05)
    $isWhisperCall = $false
    try { $wp = $context.Request.Url.AbsolutePath; $isWhisperCall = ($wp -eq '/whisper' -or $wp -like '/api/whisper/*' -or $wp -eq '/talk' -or $wp -like '/api/talk/*') } catch {}
    if ($origin -and -not $isWhisperCall) {
        $bridgeState.LastContact = Get-Date
        # which page and which call, so /api/idle-status can answer "what is keeping it awake"
        try {
            $bridgeState.LastPage = [string]$context.Request.Headers['Referer']
            $bridgeState.LastRoute = $context.Request.Url.AbsolutePath
        } catch {}
        if ($script:idleCallMade) { $script:idleCallMade = $false; Invoke-BridgeSelf '/api/resume-from-idle' }
    }

    Remove-FinishedOrStuckHandlers
    Test-IdleStop
    Test-Rotate
    Invoke-Housekeeping
    if ($running.Count -ge $maxInFlight) {
        try {
            $context.Response.StatusCode = 503
            $context.Response.Headers.Add("Access-Control-Allow-Origin", "*")
            $context.Response.Headers.Add("Retry-After", "5")
            $context.Response.Close()
        } catch {}
        continue
    }

    $ps = [powershell]::Create()
    $ps.RunspacePool = $pool
    [void]$ps.AddCommand('Invoke-AmitBridgeHandler').AddArgument($context).AddArgument($watcherDir).AddArgument($dashboardPath).AddArgument($deviceId).AddArgument($deviceName).AddArgument($bridgeState)
    $handle = $ps.BeginInvoke()
    [void]$running.Add(@{ PS = $ps; Handle = $handle; Ctx = $context; Started = (Get-Date) })
}
