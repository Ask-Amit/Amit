# amit_coder_routes.ps1 v0.04 (2026-12-26): from the code review. (1) Ac-NewEvents no longer reads and scans the WHOLE events file on every request: it keeps, per file, a small list of checkpoints (a line number and where that line starts, every 100 lines) and starts reading near the end, so a request for 2 new lines costs a few milliseconds instead of about 150 ms at 4 MB (measured). The answer is exactly the same lines as before; if the file is rewritten shorter by the engine, or a checkpoint does not land on the line it should, the list is dropped and rebuilt. (2) Ac-EngineAlive remembers a 'yes' for 2 seconds per engine (the check costs about 20 ms and ran on every request). Was v0.03 (2026-12-25, Ryan): BENCHES. Every request may carry ?b=<name> (letters and digits, up to 12). No name (or 'main') = the one engine that has always been there, with its state in AmitCoder\ itself. A name = its OWN copy of the SAME engine file with its own state folder, AmitCoder\bench-<name>\, started the first time that bench is used, so several conversations run at once and each is independent. The bench name travels as a parameter, never as a global, because the bridge answers on several threads at once. Was v0.02 (2026-12-02): the owner-only gate on connect is removed (reasons and how to restore are written beside the connect check).
# v0.01 (Amit Helper, 2026-11-26). The Helper bridge's Amit Coder routes, everything under /api/coder/.
# Dot-sourced by amit_bridge_server.ps1 only when such a request arrives. Uses the account checks already in amit_script_routes.ps1. Plain ASCII (Windows PowerShell 5.1).
# Who may call:
#   status                : anyone local; it says only that the coding routes exist.
#   everything else       : ONLY a page from an Amit site address (a preview, a local file or any other site is refused), and after connect, only with that connection's session key.
# connect checks: the Amit sign-in (asked of Amit's own sign-in server), owner only while this is being built, the person's OWN paid Claude account (root premium rule),
# the Amit folder, and Node.js. The Claude account is checked again on EVERY message sent. This program holds no database key and never stores the person's sign-in.
# The coding work is done by amit_coder_engine.js, which has no port; commands go to it as files.

function global:Ac-Root { if ($env:AMIT_CODER_STATE) { return $env:AMIT_CODER_STATE }; return (Join-Path $env:LOCALAPPDATA 'AmitComputerHealth\AmitCoder') }
function global:Ac-Hex([int]$bytes) { $b = New-Object byte[] $bytes; $r = [System.Security.Cryptography.RandomNumberGenerator]::Create(); $r.GetBytes($b); return ([System.BitConverter]::ToString($b)).Replace('-', '').ToLowerInvariant() }
function global:Ac-Sha([string]$s) { $h = [System.Security.Cryptography.SHA256]::Create(); return ([System.BitConverter]::ToString($h.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($s)))).Replace('-', '') }
# the state folder of one bench ('' = the main one). connection.json and config.json always stay in Ac-Root.
function global:Ac-State([string]$bench = '') { if ($bench -cmatch '^[a-z0-9]{1,12}$' -and $bench -ne 'main') { return (Join-Path (Ac-Root) ('bench-' + $bench)) }; return (Ac-Root) }
function global:Ac-Config { return (As-ReadJson (Join-Path (Ac-Root) 'config.json')) }
function global:Ac-Folder { $c = Ac-Config; $f = [string](As-Get $c 'amitFolder' ''); if ($f -and (Test-Path -LiteralPath (Join-Path $f 'CLAUDE.md'))) { return $f }; return $null }
function global:Ac-Node { $g = Get-Command node.exe -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1; if ($g) { return $g.Source }; $p = Join-Path $env:ProgramFiles 'nodejs\node.exe'; if (Test-Path -LiteralPath $p) { return $p }; return $null }
function global:Ac-EngineAlive([string]$bench = '') {
    # a 'yes' is remembered for 2 seconds per engine (the engine's own heartbeat is every 2 seconds; the check costs about 20 ms). A 'no' is never remembered.
    if (-not $global:AcAliveAt) { $global:AcAliveAt = @{} }
    $ef = Join-Path (Ac-State $bench) 'engine.json'; $tick = [Environment]::TickCount
    if ($global:AcAliveAt.ContainsKey($ef)) { $d = $tick - [int]$global:AcAliveAt[$ef]; if ($d -ge 0 -and $d -lt 2000) { return $true } }
    $e = As-ReadJson $ef
    if ($null -eq $e) { return $false }
    $p = Get-Process -Id ([int](As-Get $e 'pid' 0)) -ErrorAction SilentlyContinue
    if (-not $p -or $p.ProcessName -ne 'node') { return $false }
    $now = [int64]([DateTime]::UtcNow - (Get-Date '1970-01-01')).TotalMilliseconds
    $alive = (($now - [int64](As-Get $e 'at' 0)) -lt 15000)
    if ($alive) { $global:AcAliveAt[$ef] = $tick }
    return $alive
}
function global:Ac-StartEngine([string]$watchers, [string]$folder, [string]$node, [string]$claude, [string]$bench = '') {
    if (Ac-EngineAlive $bench) { return $true }
    $st = Ac-State $bench; if (-not (Test-Path -LiteralPath $st)) { New-Item -ItemType Directory -Force -Path $st | Out-Null }
    $engine = Join-Path $watchers 'amit_coder_engine.js'
    if (-not (Test-Path -LiteralPath $engine)) { return $false }
    Remove-Item -LiteralPath (Join-Path $st 'engine.json') -ErrorAction SilentlyContinue
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = $node; $psi.Arguments = ('"{0}" "{1}" "{2}" "{3}"' -f $engine, $st, $folder.TrimEnd('\'), $claude)
    $psi.UseShellExecute = $false; $psi.CreateNoWindow = $true; $psi.WorkingDirectory = $watchers
    [void][System.Diagnostics.Process]::Start($psi)
    for ($i = 0; $i -lt 60; $i++) { Start-Sleep -Milliseconds 100; if (Ac-EngineAlive $bench) { return $true } }
    return $false
}
function global:Ac-Command([string]$what, $body, [bool]$wantReply, [string]$bench = '') {
    $inbox = Join-Path (Ac-State $bench) 'inbox'
    $id = Ac-Hex 8
    $o = @{ what = $what; body = $body }
    if ($wantReply) { $o.reply = $id }
    $name = '{0:D20}_{1}' -f [DateTime]::UtcNow.Ticks, $id
    $tmp = Join-Path $inbox ($name + '.tmp')
    [System.IO.File]::WriteAllText($tmp, (As-ToJson $o), (New-Object System.Text.UTF8Encoding($false)))
    Move-Item -LiteralPath $tmp -Destination (Join-Path $inbox ($name + '.json')) -Force
    return $id
}
# send a command and wait for the engine's answer (as the JSON text it wrote)
function global:Ac-Ask([string]$what, $body, [int]$waitMs = 20000, [string]$bench = '') {
    $id = Ac-Command $what $body $true $bench
    $file = Join-Path (Join-Path (Ac-State $bench) 'reply') ($id + '.json')
    $end = [DateTime]::UtcNow.AddMilliseconds($waitMs)
    while ([DateTime]::UtcNow -lt $end) {
        if (Test-Path -LiteralPath $file) { $t = [System.IO.File]::ReadAllText($file, [System.Text.Encoding]::UTF8); Remove-Item -LiteralPath $file -ErrorAction SilentlyContinue; return $t }
        Start-Sleep -Milliseconds 40
    }
    return $null
}
# the events newer than $after, as the raw JSON lines the engine wrote
function global:Ac-NewEvents([int64]$after, [string]$bench = '', [bool]$retry = $true) {
    $file = Join-Path (Ac-State $bench) 'events.jsonl'
    $out = New-Object System.Collections.ArrayList
    if (-not $global:AcIdx) { $global:AcIdx = @{} }
    $ix = $global:AcIdx[$file]; $start = [int64]0; $startN = [int64]-1; $len = [int64]0
    try {
        $fs = New-Object System.IO.FileStream($file, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, [System.IO.FileShare]::ReadWrite)
        try {
            $len = $fs.Length
            if ($null -eq $ix -or $len -lt [int64]$ix.size) { $ix = @{ size = $len; ns = New-Object System.Collections.ArrayList; offs = New-Object System.Collections.ArrayList }; $global:AcIdx[$file] = $ix }   # the engine rewrote the file shorter: start the list again
            for ($i = $ix.ns.Count - 1; $i -ge 0; $i--) { if ([int64]$ix.ns[$i] -le $after) { $start = [int64]$ix.offs[$i]; $startN = [int64]$ix.ns[$i]; break } }
            [void]$fs.Seek($start, [System.IO.SeekOrigin]::Begin)
            $sr = New-Object System.IO.StreamReader($fs, (New-Object System.Text.UTF8Encoding($false)), $false, 65536)
            $text = $sr.ReadToEnd()
        } finally { $fs.Dispose() }
    } catch { return , $out }
    $cut = $text.LastIndexOf("`n"); if ($cut -lt 0) { return , $out }   # a half-written last line waits for the next look
    $enc = New-Object System.Text.UTF8Encoding($false); $off = $start; $first = $true
    foreach ($line in $text.Substring(0, $cut).Split("`n")) {
        $bytes = $enc.GetByteCount($line) + 1
        if ($line.Length -ge 8) {
            $m = [regex]::Match($line, '^\{"n":([0-9]+),')
            if ($m.Success) {
                $n = [int64]$m.Groups[1].Value
                if ($first -and $startN -ge 0 -and $n -ne $startN) {   # the checkpoint does not land on the line it should (the file was rewritten): drop the list and look again from the start
                    $global:AcIdx.Remove($file)
                    if ($retry) { $again = Ac-NewEvents $after $bench $false; return , $again }
                }
                $first = $false
                if (($n % 100) -eq 0 -and ($ix.ns.Count -eq 0 -or [int64]$ix.ns[$ix.ns.Count - 1] -lt $n)) { [void]$ix.ns.Add($n); [void]$ix.offs.Add($off) }   # a checkpoint every 100 lines, at the start of that line
                if ($n -gt $after) { [void]$out.Add($line); if ($out.Count -ge 400) { break } }
            }
        }
        $off += $bytes
    }
    $ix.size = $len
    return , $out
}

function global:Invoke-AmitCoderRoute {
    param($Path, $Request, $Response, $SiteOrigins, $WatcherDir)
    $what = $Path.Substring('/api/coder/'.Length)
    if ($what -eq 'status') { As-Send $Response @{ coder = $true; version = '0.01'; benches = $true }; return }   # benches = this Helper understands ?b=<bench> (several engines at once); an older Helper does not say so
    if ((As-OriginKind $Request $SiteOrigins) -ne 'site') { As-Send $Response @{ ok = $false; error = 'Refused: only the Amit website may use the coding connection.' } 403; return }
    $bench = [string]$Request.QueryString['b']; if ($bench -cnotmatch '^[a-z0-9]{1,12}$' -or $bench -eq 'main') { $bench = '' }
    foreach ($d in @((Ac-State $bench), (Join-Path (Ac-State $bench) 'inbox'), (Join-Path (Ac-State $bench) 'reply'))) { if (-not (Test-Path -LiteralPath $d)) { New-Item -ItemType Directory -Force -Path $d | Out-Null } }
    $keyFile = Join-Path (Ac-Root) 'connection.json'

    if ($what -eq 'connect') {
        if ($Request.HttpMethod -ne 'POST') { As-Send $Response @{ ok = $false } 405; return }
        $b = $null; try { $b = (As-Js).DeserializeObject((As-Body $Request)) } catch { }
        $token = [string](As-Get $b 'token' '')
        $checks = @{ user = $false; claude = $false; folder = $false }
        $missing = New-Object System.Collections.ArrayList
        $user = As-HubUser $token
        if ($null -eq $user) { [void]$missing.Add('The Helper could not confirm your Amit sign-in.') }
        else {
            # OWNER-ONLY GATE REMOVED (2026-12-02, Ryan's instruction).
            # WHY IT WAS HERE: from v0.01 (2026-11-26) the connect step asked the database (rpc cha_is_owner) and refused every login but the owner's
            #   ("open to the owner only while it is being built"), because two things were still open: the page sends the sign-in token to whatever
            #   answers on localhost:8710 once it claims the coding routes (no way yet to confirm it is the real Helper), and /api/device lets any
            #   website read the computer name and id. The gate limited WHO was exposed to those two items; it did not fix them.
            # WHY IT WAS REMOVED: AmitCoder is for anyone signed in to Amit with their own paid Claude account. Robin (her own Hub login and her own
            #   Claude account) was refused on the accounting computer only because her login is not the owner login. The real checks stay below:
            #   the Amit sign-in (As-HubUser above), the person's OWN Claude account (As-ClaudeChoose), the Amit folder and Node.js.
            # THE TWO OPEN ITEMS ARE STILL OPEN. TO PUT THE GATE BACK: restore the cha_is_owner call here (see git history of this file, v0.01),
            #   and set OWNER_ONLY = true in AmitCoder\amit_coder_link.js and CODING_OWNER_ONLY = true in AmitCoder\AmitCoder.html.
            $checks.user = $true
            $d = As-ClaudeChoose $token
            if ((As-Get $d 'allowed' $false) -eq $true) { $checks.claude = $true } else { [void]$missing.Add([string](As-Get $d 'plain' 'Your Claude account could not be checked.')) }
        }
        $folder = Ac-Folder; $node = Ac-Node; $claude = As-ClaudeExe
        if ($folder) { $checks.folder = $true } else { [void]$missing.Add('The Helper does not know where your Amit folder is on this computer.') }
        if (-not $node) { [void]$missing.Add('Node.js was not found on this computer; the coding connection needs it for now.') }
        $ok = ($checks.user -and $checks.claude -and $checks.folder -and [bool]$node)
        $session = ''
        if ($ok) {
            if (-not (Ac-StartEngine $WatcherDir $folder $node $claude)) { $ok = $false; [void]$missing.Add('The coding engine did not start.') }
        }
        if ($ok) {
            $session = Ac-Hex 32
            # only the fingerprint of the session key is kept; several open pages may each hold their own (the newest six)
            $old = As-ReadJson $keyFile; $keys = New-Object System.Collections.ArrayList
            foreach ($k in @(As-Get $old 'connections' @())) { [void]$keys.Add($k) }
            while ($keys.Count -ge 6) { $keys.RemoveAt(0) }
            [void]$keys.Add(@{ sha = (Ac-Sha $session); user = $user.id; origin = [string]$Request.Headers['Origin']; made = (Get-Date).ToString('s') })
            As-WriteText $keyFile (As-ToJson @{ connections = $keys.ToArray() })
        }
        As-Send $Response @{ ok = $ok; session = $session; computer = $env:COMPUTERNAME; checks = $checks; missing = $missing.ToArray() }
        return
    }

    # every other route needs this connection's session key, from the same site that made it
    $given = [string]$Request.QueryString['s']
    $entry = $null
    if ($given -match '^[a-f0-9]{64}$') { $sha = Ac-Sha $given; foreach ($k in @(As-Get (As-ReadJson $keyFile) 'connections' @())) { if ([string]$k['sha'] -eq $sha -and [string]$k['origin'] -eq [string]$Request.Headers['Origin']) { $entry = $k } } }
    if ($null -eq $entry) { As-Send $Response @{ ok = $false; error = 'Not connected.' } 401; return }
    try { [System.IO.File]::WriteAllText((Join-Path (Ac-State $bench) 'alive.touch'), '') } catch { }
    # closing a bench whose engine is already gone must not start an engine just to end it
    if ($what -eq 'quit' -and $bench -ne '' -and -not (Ac-EngineAlive $bench)) { As-Send $Response @{ ok = $true; data = $true }; return }
    if (-not (Ac-EngineAlive $bench)) {
        # the main engine is started by connect (a page that finds it gone reconnects); a bench's own engine is started the first time that bench is used
        $up = $false
        if ($bench -ne '') { $f2 = Ac-Folder; $n2 = Ac-Node; $c2 = As-ClaudeExe; if ($f2 -and $n2) { $up = Ac-StartEngine $WatcherDir $f2 $n2 $c2 $bench } }
        if (-not $up) { As-Send $Response @{ ok = $false; error = 'The coding engine is not running.' } 410; return }
    }

    if ($what -eq 'events') {
        $after = [int64]0; [void][int64]::TryParse([string]$Request.QueryString['after'], [ref]$after)
        # wait up to 5 seconds for something new, so a reply is passed on at once without constant asking
        # wait=0 (a bench in the background): answer at once, so a few background benches never use up the bridge's request threads
        $waitSec = 5; if ([string]$Request.QueryString['wait'] -eq '0') { $waitSec = 0 }
        $end = [DateTime]::UtcNow.AddSeconds($waitSec); $file = Join-Path (Ac-State $bench) 'events.jsonl'; $size = -1
        $lines = New-Object System.Collections.ArrayList
        while ($true) {
            $len = 0; try { $len = (New-Object System.IO.FileInfo($file)).Length } catch { }
            if ($len -ne $size) { $size = $len; $lines = Ac-NewEvents $after $bench }
            if ($lines.Count -gt 0 -or [DateTime]::UtcNow -ge $end) { break }
            Start-Sleep -Milliseconds 60
        }
        Send-JsonRaw $Response ('{"ok":true,"events":[' + (($lines.ToArray()) -join ',') + ']}')
        return
    }
    # the Coding page's microphone and speaker (Helper 2.38): the Helper's own listening and Amit Read
    if (@('mic', 'mic-words', 'say', 'say-state') -contains $what) {
        if ($what -eq 'mic-words') {
            $after = [int64]-1; $n = [int64]0; if ([int64]::TryParse([string]$Request.QueryString['after'], [ref]$n)) { $after = $n }
            Send-JsonRaw $Response ('{"ok":true,"data":' + [AmitWhisper]::CoderMicWait($after, 4000) + '}'); return
        }
        if ($what -eq 'say-state') { Send-JsonRaw $Response ('{"ok":true,"data":' + [AmitWhisper]::CoderSayState() + '}'); return }
        if ($Request.HttpMethod -ne 'POST') { As-Send $Response @{ ok = $false } 405; return }
        $b = $null; try { $b = (As-Js).DeserializeObject((As-Body $Request)) } catch { }
        if ($what -eq 'mic') {
            $act = [string](As-Get $b 'action' '')
            if ($act -eq 'on') { $t = [AmitWhisper]::CoderMicOn() } elseif ($act -eq 'off') { $t = [AmitWhisper]::CoderMicOff() } elseif ($act -eq 'cut') { $t = [AmitWhisper]::CoderMicCut() } else { $t = '{"ok":false}' }
            if ($t -notmatch '"ok":true') { $why = [regex]::Match($t, '"reason":"([a-z]+)"').Groups[1].Value; As-Send $Response @{ ok = $false; error = $(if ($why -eq 'busy') { 'Amit is busy with another dictation.' } elseif ($why -eq 'nointernet') { 'Dictation needs the internet.' } else { 'The microphone could not be changed.' }) }; return }
            Send-JsonRaw $Response $t; return
        }
        if ((As-Get $b 'stop' $false) -eq $true) { Send-JsonRaw $Response ([AmitWhisper]::CoderSayStop()); return }
        $text = [string](As-Get $b 'text' ''); if ($text.Length -gt 8000) { $text = $text.Substring(0, 8000) + ' The rest is on the screen.' }
        Send-JsonRaw $Response ([AmitWhisper]::CoderSay($text)); return
    }
    if ($what -eq 'sessions' -or $what -eq 'projects') {
        $t = Ac-Ask $what @{} 30000 $bench
        if (-not $t) { As-Send $Response @{ ok = $false } 504; return }
        Send-JsonRaw $Response $t
        return
    }
    # 'quit' is for a bench's own engine only (closing a bench); the main engine ends by itself when no page asks for it
    if (@('new', 'send', 'permission', 'answer', 'stop', 'name', 'open', 'level', 'understand', 'permissions', 'quit') -contains $what -and $Request.HttpMethod -eq 'POST' -and -not ($what -eq 'quit' -and $bench -eq '')) {
        $b = $null; try { $b = (As-Js).DeserializeObject((As-Body $Request)) } catch { }
        if ($null -eq $b) { $b = @{} }
        if ($what -eq 'send' -or $what -eq 'open') {
            # the premium rule: the person's own Claude account is checked every time it runs
            $d = As-ClaudeAtRun ([string]$entry['user'])
            if ((As-Get $d 'allowed' $false) -ne $true) { As-Send $Response @{ ok = $false; error = [string](As-Get $d 'plain' 'Your Claude account could not be checked.') } 403; return }
        }
        $t = Ac-Ask $what $b 20000 $bench
        if (-not $t) { As-Send $Response @{ ok = $false } 504; return }
        Send-JsonRaw $Response $t
        return
    }
    As-Send $Response @{ ok = $false; error = 'Unknown route.' } 404
}
