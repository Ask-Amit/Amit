# test_benches.ps1 v1.00 (2026-12-25): the permanent check of the bench plumbing (one engine per bench, started from the SAME engine file).
# Run it BEFORE every release that touches amit_coder_routes.ps1 or amit_coder_engine.js:
#   powershell -NoProfile -ExecutionPolicy Bypass -File AmitCoder\tests\test_benches.ps1
# It uses a THROWAWAY state folder under the temp folder, never the real Coder's. It starts a main engine and two bench engines, checks that each
# is its own process with its own files, that the shared settings (permission level) are read from the main folder, that each answers its own
# commands, and that closing a bench ends only that bench's engine. It never starts Claude Code and never touches the Helper or the database.
# Every line must say PASS. Plain ASCII (Windows PowerShell 5.1).
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$watchers = Join-Path $root 'ComputerHealth\Watchers'
$rows = New-Object System.Collections.ArrayList
function Ok([string]$name, [bool]$pass, [string]$why = '') { [void]$rows.Add(@{ n = $name; p = $pass; w = $why }) }
$tmp = Join-Path $env:TEMP ('amit_bench_test_' + [Guid]::NewGuid().ToString('N').Substring(0, 8))
New-Item -ItemType Directory -Force -Path $tmp | Out-Null
$env:AMIT_CODER_STATE = $tmp
$pids = New-Object System.Collections.ArrayList
try {
    # the few helpers the routes file expects from the bridge
    function global:As-ReadJson([string]$p) { try { return (Get-Content -LiteralPath $p -Raw -ErrorAction Stop | ConvertFrom-Json) } catch { return $null } }
    function global:As-ToJson($o) { return ($o | ConvertTo-Json -Depth 8 -Compress) }
    function global:As-Get($o, [string]$k, $d) { if ($null -ne $o -and $o.PSObject.Properties[$k]) { return $o.$k }; return $d }
    . (Join-Path $watchers 'amit_coder_routes.ps1')
    $node = Ac-Node
    Ok 'Node.js is installed (the test needs it)' ([bool]$node)
    Ok 'Ac-State: no name or main = the main folder' ((Ac-State '') -eq $tmp -and (Ac-State 'main') -eq $tmp)
    Ok 'Ac-State: a name = its own folder bench-<name>' ((Ac-State 't2') -eq (Join-Path $tmp 'bench-t2'))
    Ok 'Ac-State: a bad name (path tricks, capitals) falls back to the main folder' ((Ac-State '..\x') -eq $tmp -and (Ac-State 'T2') -eq $tmp)
    # a level the person chose lives in the MAIN folder only; benches must read it from there
    [System.IO.File]::WriteAllText((Join-Path $tmp 'permission_level.json'), '{"level":"every"}')
    $claude = 'claude-not-needed-here'; $folder = $root
    foreach ($b in @('', 't2', 't3')) {
        $st = Ac-State $b; New-Item -ItemType Directory -Force -Path (Join-Path $st 'inbox'), (Join-Path $st 'reply') | Out-Null
        $up = Ac-StartEngine $watchers $folder $node $claude $b
        Ok ("Engine for bench '" + $b + "' starts") $up
    }
    foreach ($b in @('', 't2', 't3')) { $e = As-ReadJson (Join-Path (Ac-State $b) 'engine.json'); if ($e) { [void]$pids.Add([int]$e.pid) } }
    Ok 'Three different engine programs are running' (($pids | Select-Object -Unique).Count -eq 3) ($pids -join ',')
    Ok 'Each bench alive check sees only its own engine' ((Ac-EngineAlive '') -and (Ac-EngineAlive 't2') -and (Ac-EngineAlive 't3') -and -not (Ac-EngineAlive 'zz'))
    foreach ($b in @('', 't2', 't3')) {
        $t = Ac-Ask 'projects' @{} 15000 $b
        Ok ("Bench '" + $b + "' answers its own command (project list)") ([bool]$t -and $t -match '"ok":true')
    }
    # the permission level: asked of a bench, it answers with the MAIN folder's value
    foreach ($b in @('t2', 't3')) {
        $null = Ac-Ask 'level' @{} 15000 $b
        $ev = Get-Content -LiteralPath (Join-Path (Ac-State $b) 'events.jsonl') -Raw
        Ok ("Bench '" + $b + "' reads the shared permission level from the main folder") ($ev -match '"kind":"level"' -and $ev -match '"level":"every"') ($ev.Substring(0, [Math]::Min(120, $ev.Length)))
    }
    $ev2 = Get-Content -LiteralPath (Join-Path (Ac-State 't2') 'events.jsonl') -Raw; $ev3 = Get-Content -LiteralPath (Join-Path (Ac-State 't3') 'events.jsonl') -Raw
    Ok 'Each bench writes its own events file (not the same file)' ((Join-Path (Ac-State 't2') 'events.jsonl') -ne (Join-Path (Ac-State 't3') 'events.jsonl') -and $ev2.Length -gt 0 -and $ev3.Length -gt 0)
    $new = Ac-NewEvents ([int64]0) 't2'
    Ok 'Ac-NewEvents reads one bench''s events' ($new.Count -ge 1)
    # ---- reading the events file (code review 2026-12-26): the SAME lines as the old read-everything way, much faster, and safe when the engine rewrites the file
    function RefEvents([string]$file, [int64]$after) {   # the old method, kept here only to compare against
        $o = New-Object System.Collections.ArrayList
        $t = [IO.File]::ReadAllText($file, [Text.Encoding]::UTF8); $c = $t.LastIndexOf("`n"); if ($c -lt 0) { return , $o }
        foreach ($l in $t.Substring(0, $c).Split("`n")) { if ($l.Length -lt 8) { continue }; $m = [regex]::Match($l, '^\{"n":([0-9]+),'); if ($m.Success -and [int64]$m.Groups[1].Value -gt $after) { [void]$o.Add($l); if ($o.Count -ge 400) { break } } }
        return , $o
    }
    function SameLines($a, $b) { return ((@($a) -join "|") -ceq (@($b) -join "|")) }
    $pd = Ac-State 'perf'; New-Item -ItemType Directory -Force -Path $pd | Out-Null; $pf = Join-Path $pd 'events.jsonl'
    $pad = ('x' * 480) + [char]0xE9; $u8 = New-Object System.Text.UTF8Encoding($false)
    function MakeFile([int]$from, [int]$to) { $sb = New-Object System.Text.StringBuilder; foreach ($n in $from..$to) { [void]$sb.Append('{"n":' + $n + ',"t":1,"kind":"claude","data":{"pad":"' + $pad + '"}}').Append([char]10) }; [IO.File]::WriteAllText($pf, $sb.ToString(), $u8) }
    MakeFile 1000 8000
    $all = $true; $bad = ''
    foreach ($a in @(0, 999, 1000, 1099, 1100, 1101, 4321, 7500, 7999, 8000, 9999)) { $x = Ac-NewEvents ([int64]$a) 'perf'; $y = RefEvents $pf ([int64]$a); if (-not (SameLines $x $y)) { $all = $false; $bad += ' after=' + $a } }
    Ok 'Events: the new reader returns exactly the same lines as the old way (11 positions, with an accented character in every line)' $all $bad
    $null = Ac-NewEvents ([int64]7990) 'perf'
    $tNew = (Measure-Command { 1..5 | ForEach-Object { $null = Ac-NewEvents ([int64]7998) 'perf' } }).TotalMilliseconds / 5
    $tOld = (Measure-Command { 1..5 | ForEach-Object { $null = RefEvents $pf ([int64]7998) } }).TotalMilliseconds / 5
    Ok ('Events: asking for the newest lines is at least 3 times faster than the old way (new ' + [math]::Round($tNew, 1) + ' ms, old ' + [math]::Round($tOld, 1) + ' ms, 4.2 MB file)') ($tNew * 3 -lt $tOld) ('new ' + [math]::Round($tNew) + ' ms, old ' + [math]::Round($tOld) + ' ms')
    MakeFile 6001 8000   # the engine trims the file to its last 2000 lines
    $ok2 = $true; foreach ($a in @(0, 7500, 7999)) { if (-not (SameLines (Ac-NewEvents ([int64]$a) 'perf') (RefEvents $pf ([int64]$a)))) { $ok2 = $false } }
    Ok 'Events: still right after the engine trims the file shorter' $ok2
    MakeFile 20000 29000   # a different, LARGER file: the remembered positions are stale
    $ok3 = $true; foreach ($a in @(0, 20500, 28990)) { if (-not (SameLines (Ac-NewEvents ([int64]$a) 'perf') (RefEvents $pf ([int64]$a)))) { $ok3 = $false } }
    Ok 'Events: still right when the file is replaced by a larger one (stale positions are noticed)' $ok3
    # closing one bench ends only that engine
    $null = Ac-Ask 'quit' @{} 5000 't2'; Start-Sleep -Seconds 9
    Ok 'Closing bench t2 ends its engine' (-not (Ac-EngineAlive 't2') -and -not (Get-Process -Id $pids[1] -ErrorAction SilentlyContinue))
    Ok 'The other benches keep running' ((Ac-EngineAlive '') -and (Ac-EngineAlive 't3'))
} catch { Ok 'The test itself ran to the end' $false $_.Exception.Message }
finally {
    foreach ($b in @('t3', 't2', '')) { try { $null = Ac-Ask 'quit' @{} 3000 $b } catch { } }
    Start-Sleep -Seconds 1
    foreach ($p in $pids) { Stop-Process -Id $p -Force -ErrorAction SilentlyContinue }
    Start-Sleep -Milliseconds 500
    Remove-Item -LiteralPath $tmp -Recurse -Force -ErrorAction SilentlyContinue
}
Write-Output ('Bench plumbing check (' + (Get-Date -Format 'yyyy-MM-dd HH:mm') + ')'); Write-Output ''
$bad = 0
foreach ($r in $rows) { if ($r.p) { Write-Output ('PASS  ' + $r.n) } else { $bad++; Write-Output ('FAIL  ' + $r.n + $(if ($r.w) { '   [' + $r.w + ']' } else { '' })) } }
Write-Output ''; if ($bad) { Write-Output ($bad.ToString() + ' FAILED of ' + $rows.Count + ' checks. Do not release until every line passes.') } else { Write-Output ('ALL PASS (' + $rows.Count + ' checks)') }
