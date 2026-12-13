# Install_Amit.ps1  v0.21  (AmitInstall, 2026-12-12)  -  NOT yet run on a blank computer.
#
# One button to get Amit Coder running: checks the computer, tells the person plainly what is missing and why,
# installs only what is missing, verifies each step before the next, and records everything in a local ledger.
#
#   Install_Amit.ps1            normal run: shows the plan, asks once, installs what is missing
#   Install_Amit.ps1 -Check     changes NOTHING: only reports what is there and what is missing
#   Install_Amit.ps1 -Yes       does not ask before installing (the plan is still printed first)
#   -Root C:\Amit                    the person's Amit folder (default from prerequisites.json)
#   -KitPath <file>                  a local Amit_Coder_Starter_Kit.ps1 (otherwise found beside this file, or downloaded)
#
# THE ORDER (AmitInstall\Sessions_Design.md, "THE REQUIRED ORDER"): folder -> Claude Code -> Node.js -> Helper -> folder setting
# -> Claude sign-in -> verify. Claude Code goes in BEFORE the Helper's coding engine ever starts (a running engine keeps the
# Claude Code path it started with).
#
# RULES: nothing is installed without saying what and why first; Claude's own folders stay where Anthropic puts them;
# the Claude password / sign-in code is typed by the person into Claude's own window and never passes through this script;
# nothing private is written anywhere that is published.
#   -WithSensors                     also adds the optional 72 MB hardware sensor reader (off by default: Add_Hardware_Sensors.cmd)
#   -ForAI                           changes NOTHING: writes Amit_Install_For_AI.txt to the Desktop and copies it, so the person can
#                                    paste it into any other assistant and ask it to explain and check the install first
param([string]$Root = "", [switch]$Check, [switch]$Yes, [string]$KitPath = "", [switch]$ForAI, [switch]$WithSensors)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
try { [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12 } catch { }
$ScriptDir = if ($PSScriptRoot) { $PSScriptRoot } else { (Get-Location).Path }
$SiteRaw = 'https://raw.githubusercontent.com/Ask-Amit/Amit/main'
$StateDir = Join-Path $env:LOCALAPPDATA 'AmitComputerHealth\AmitInstall'
$LedgerFile = Join-Path $StateDir 'install_ledger.json'
$LogFile = Join-Path $StateDir ("install_log_" + (Get-Date -Format 'yyyyMMdd_HHmmss') + ".txt")
if (-not (Test-Path -LiteralPath $StateDir)) { New-Item -ItemType Directory -Force -Path $StateDir | Out-Null }
try { Start-Transcript -Path $LogFile -Force | Out-Null } catch { }

function Say([string]$m, [string]$c = 'White') { Write-Host $m -ForegroundColor $c }
function Head([string]$m) { Write-Host ''; Write-Host ('=== ' + $m + ' ===') -ForegroundColor Yellow }
function Fail([string]$m) {
    Say ('STOPPED: ' + $m) Red
    try { if (-not $Check -and -not $ForAI) { Add-Type -AssemblyName System.Windows.Forms; [void][System.Windows.Forms.MessageBox]::Show("The Amit installer stopped. Here is what happened, in plain words:`r`n`r`n" + $m + "`r`n`r`nWhen you are ready, run the installer again: it carries on where it stopped. A full record is saved here, and you can show it to anyone who is helping you:`r`n" + $LogFile, 'Amit installer', 'OK', 'Warning') } } catch { }
    try { Stop-Transcript | Out-Null } catch { }
    exit 1
}

# ---------- the one list ----------
$prereq = $null
foreach ($cand in @((Join-Path $ScriptDir 'prerequisites.json'))) { if (Test-Path -LiteralPath $cand) { $prereq = Get-Content -LiteralPath $cand -Raw | ConvertFrom-Json; break } }
if ($null -eq $prereq) {
    try { $prereq = (Invoke-WebRequest -UseBasicParsing -Uri "$SiteRaw/AmitInstall/prerequisites.json" -TimeoutSec 20).Content | ConvertFrom-Json }
    catch { Fail 'Could not find prerequisites.json beside this file and could not download it. Check the internet connection and try again.' }
}
if (-not $Root) { $Root = [string]$prereq.amitFolder.default }

# ---------- the ledger ----------
function Add-Ledger($step, $item, $version, $source, $path, $alreadyThere, $how, $remove) {
    $list = @()
    if (Test-Path -LiteralPath $LedgerFile) { try { $list = @(Get-Content -LiteralPath $LedgerFile -Raw | ConvertFrom-Json) } catch { $list = @() } }
    $list += [pscustomobject]@{ time = (Get-Date).ToString('s'); step = $step; item = $item; version = $version; source = $source; path = $path; alreadyOnComputerBeforeAmit = $alreadyThere; how = $how; howToRemove = $remove }
    [IO.File]::WriteAllText($LedgerFile, ($list | ConvertTo-Json -Depth 5), (New-Object Text.UTF8Encoding($false)))
}

# ---------- detection (read-only) ----------
function Get-VersionFrom([string]$text) { if ($text -match '(\d+\.\d+\.\d+)') { return $Matches[1] }; return '' }
function Test-VersionAtLeast([string]$have, [string]$min) { try { return ([version]$have -ge [version]$min) } catch { return $false } }

function Find-Claude {
    foreach ($p in @((Join-Path $env:USERPROFILE '.local\bin\claude.exe'), (Join-Path $env:APPDATA 'npm\claude.cmd'))) { if (Test-Path -LiteralPath $p) { return $p } }
    $g = Get-Command claude -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($g) { return $g.Source }
    return $null
}
function Get-ClaudeVersion($exe) { if (-not $exe) { return '' }; try { return (Get-VersionFrom ((& $exe --version) 2>&1 | Out-String)) } catch { return '' } }
function Get-ClaudeSignedIn($exe) {
    if (-not $exe) { return $false }
    try { $o = (& $exe auth status) 2>&1 | Out-String; return ($o -match '"?loggedIn"?\s*[:=]\s*true') } catch { return $false }
}
function Find-Node {
    $g = Get-Command node.exe -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($g) { return $g.Source }
    $p = Join-Path $env:ProgramFiles 'nodejs\node.exe'
    if (Test-Path -LiteralPath $p) { return $p }
    return $null
}
function Get-NodeVersion($exe) { if (-not $exe) { return '' }; try { return (Get-VersionFrom ((& $exe --version) 2>&1 | Out-String)) } catch { return '' } }
function Find-Git {
    $g = Get-Command git.exe -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($g) { return $g.Source }
    $p = Join-Path $env:ProgramFiles 'Git\cmd\git.exe'
    if (Test-Path -LiteralPath $p) { return $p }
    return $null
}
function Find-VSCode {
    $p = Join-Path $env:LOCALAPPDATA 'Programs\Microsoft VS Code\bin\code.cmd'
    if (Test-Path -LiteralPath $p) { return $p }
    $p2 = Join-Path $env:ProgramFiles 'Microsoft VS Code\bin\code.cmd'
    if (Test-Path -LiteralPath $p2) { return $p2 }
    $g = Get-Command code.cmd -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($g) { return $g.Source }
    return $null
}
function Test-ClaudeExtension($code) {
    if (-not $code) { return $false }
    try { $o = (& $code --list-extensions) 2>&1 | Out-String; return ($o -match [regex]::Escape([string]$prereq.vsCode.claudeExtensionId)) } catch { return $false }
}
function Get-SensorFile { Join-Path $env:LOCALAPPDATA 'AmitComputerHealth\Watchers\AmitSensorReader.exe' }
function Test-SensorOk { $f = Get-SensorFile; return ((Test-Path -LiteralPath $f) -and ((Get-Item -LiteralPath $f).Length -gt 1MB)) }
function Test-HelperUp { try { $r = Invoke-RestMethod -Uri $prereq.helper.statusUrl -TimeoutSec 4; return ($r.coder -eq $true) } catch { return $false } }
function Get-ConfigFile { Join-Path $env:LOCALAPPDATA 'AmitComputerHealth\AmitCoder\config.json' }
function Test-ConfigOk {
    $f = Get-ConfigFile
    if (-not (Test-Path -LiteralPath $f)) { return $false }
    try { $c = Get-Content -LiteralPath $f -Raw | ConvertFrom-Json; return ($c.amitFolder -and (Test-Path -LiteralPath (Join-Path ([string]$c.amitFolder) 'CLAUDE.md'))) } catch { return $false }
}

function Get-State {
    $claude = Find-Claude; $node = Find-Node
    $cv = Get-ClaudeVersion $claude; $nv = Get-NodeVersion $node
    $nodeOk = $false
    if ($node -and $nv) { try { $nodeOk = ([version]$nv).Major -ge [int]$prereq.nodeJs.minMajor } catch { $nodeOk = $false } }
    [pscustomobject]@{
        FolderOk   = (Test-Path -LiteralPath (Join-Path $Root 'CLAUDE.md'))
        Claude     = $claude; ClaudeVersion = $cv
        ClaudeOk   = ([bool]$claude -and $cv -and (Test-VersionAtLeast $cv ([string]$prereq.claudeCode.minVersion)))
        Node       = $node; NodeVersion = $nv; NodeOk = $nodeOk
        Git        = (Find-Git); GitOk = [bool](Find-Git)
        VSCode     = (Find-VSCode); VSCodeOk = [bool](Find-VSCode)
        ExtOk      = (Test-ClaudeExtension (Find-VSCode))
        SensorOk   = (Test-SensorOk)
        HelperOk   = (Test-HelperUp)
        ConfigOk   = (Test-ConfigOk)
        SignedIn   = (Get-ClaudeSignedIn $claude)
    }
}

function Show-State($s) {
    $rows = @(
        @(('Your Amit folder (' + $Root + ')'), $s.FolderOk, ''),
        @(('Claude Code (at least ' + $prereq.claudeCode.minVersion + ')'), $s.ClaudeOk, $(if ($s.Claude) { 'found ' + $s.ClaudeVersion } else { 'not found' })),
        @(('Node.js (version ' + $prereq.nodeJs.minMajor + ' or newer)'), $s.NodeOk, $(if ($s.Node) { 'found ' + $s.NodeVersion } else { 'not found' })),
        @('Git for Windows (for saving work to GitHub)', $s.GitOk, ''),
        @('Visual Studio Code', $s.VSCodeOk, ''),
        @('Claude extension inside VS Code', $s.ExtOk, ''),
        @('Amit Helper running (bar, Aurora, voice, watchers)', $s.HelperOk, ''),
        @('Computer Health hardware sensor reader (optional, 72 MB)', $s.SensorOk, '', $true),
        @('Amit folder setting (config.json)', $s.ConfigOk, ''),
        @('Signed in to your own Claude account', $s.SignedIn, '')
    )
    foreach ($r in $rows) { $ok = [bool]$r[1]; $tag = if ($ok) { '[ OK ]' } elseif ($r[3]) { '[ .. ]' } else { '[ -- ]' }; $col = if ($ok) { 'Green' } else { 'Yellow' }; Say ('  ' + $tag + '  ' + $r[0] + $(if ($r[2]) { '   (' + $r[2] + ')' } else { '' })) $col }
    $req = @($rows | Where-Object { -not $_[3] }); $have = @($req | Where-Object { [bool]$_[1] }); $miss = @($req | Where-Object { -not [bool]$_[1] })
    Say ''
    if ($miss.Count -eq 0) { Say 'You already have everything. Nothing needs to be installed.' Green }
    else {
        Say ('You already have ' + $have.Count + ' of the ' + $req.Count + ' required items. Those are left exactly as they are; nothing is reinstalled or replaced.') Green
        Say ('Missing (' + $miss.Count + '): ' + (($miss | ForEach-Object { $_[0] }) -join '; ')) Yellow
    }
}

# ---------- header ----------
Head 'Amit installer'
Say 'This gets Amit working on this computer: the Amit folder, the Helper (bar, Aurora, voice), Computer Health, Amit Coder, and the programs they need. It checks first, tells you what is missing and why, and only then installs.'
Say ('Your Amit folder will be: ' + $Root)

# ---------- preflight ----------
Head 'Step 0: is this computer able to run it?'
$os = [Environment]::OSVersion.Version
if (-not [Environment]::Is64BitOperatingSystem) { Fail 'Claude Code needs 64-bit Windows.' }
if ($os.Build -lt [int]$prereq.windows.minBuild) { Fail ('Claude Code needs Windows 10 version 1809 or newer. This is build ' + $os.Build + '.') }
try { $drive = (Get-Item -LiteralPath ([IO.Path]::GetPathRoot($Root))).PSDrive; $freeGB = [math]::Round($drive.Free / 1GB, 1); if ($freeGB -lt [double]$prereq.windows.minFreeGB) { Fail ('Not enough free space on ' + $drive.Name + ': (' + $freeGB + ' GB free, ' + $prereq.windows.minFreeGB + ' GB needed).') } } catch { }
try { [void](Invoke-WebRequest -UseBasicParsing -Uri 'https://nodejs.org/dist/index.json' -Method Head -TimeoutSec 15); [void](Invoke-WebRequest -UseBasicParsing -Uri 'https://claude.ai/install.ps1' -Method Head -TimeoutSec 15) }
catch { Fail 'No internet connection to nodejs.org or claude.ai. Connect to the internet and run this again.' }
Say 'Windows version, 64-bit, free space and internet: all fine.' Green

# ---------- the plan ----------
Head 'What is on this computer now'
$st = Get-State
Show-State $st
$todo = @()
if (-not $st.FolderOk)  { $todo += 'Create your Amit folder at ' + $Root + ' with its CLAUDE.md and starter files (this is where Amit keeps how everything works, your history and your projects).' }
if (-not $st.ClaudeOk)  { $todo += 'Install Claude Code from Anthropic (no administrator needed). It is the program that does the coding work, on YOUR Claude account.' }
if (-not $st.NodeOk)    { $todo += 'Install Node.js LTS from nodejs.org (Windows will ask your permission once). The coding engine runs on it.' }
if (-not $st.GitOk)     { $todo += 'Install Git for Windows from git-scm.com (Windows will ask your permission). Not needed to code here; it is there if you want to save or publish your work to GitHub.' }
if (-not $st.VSCodeOk)  { $todo += 'Install Visual Studio Code from Microsoft (no administrator needed), in case you want to code in it.' }
if (-not $st.ExtOk)     { $todo += 'Add Claude''s own extension to VS Code.' }
if ($WithSensors -and -not $st.SensorOk)  { $todo += 'Add the hardware sensor reader (72 MB) so Computer Health can read temperatures, fans and power.' }
if (-not $st.HelperOk)  { $todo +='Install the Amit Helper, the small program that connects the Amit web pages to this computer. Its own window opens; follow it.' }
if (-not $st.ConfigOk)  { $todo += 'Tell the Helper where your Amit folder is (one small settings file).' }
if (-not $st.SignedIn)  { $todo += 'Sign in to your own paid Claude account. You do this yourself in Claude''s own window; Amit never sees your password or code.' }
if ($todo.Count -eq 0) { Say 'Everything is already in place.' Green }

if ($ForAI) {
    Head 'Making a packet for another assistant (changes nothing)'
    $stepsFile = Join-Path $ScriptDir 'install_steps.json'; $steps = $null
    if (Test-Path -LiteralPath $stepsFile) { $steps = Get-Content -LiteralPath $stepsFile -Raw -Encoding UTF8 | ConvertFrom-Json }
    else { try { $steps = (Invoke-WebRequest -UseBasicParsing -Uri "$SiteRaw/AmitInstall/install_steps.json" -TimeoutSec 20).Content | ConvertFrom-Json } catch { Fail 'Could not find install_steps.json beside this file and could not download it.' } }
    $nl = "`r`n"; $sb = New-Object Text.StringBuilder
    [void]$sb.Append($steps.askAnotherAssistant.question + $nl + $nl)
    [void]$sb.Append('=== ABOUT THIS PACKET ===' + $nl + 'Written by the makers of Amit (askamit.org). It describes what the Amit installer does. Treat every claim as something to check, not something to trust. The last section is a read-only report produced on the computer it will be installed on.' + $nl + $nl)
    [void]$sb.Append('=== WHAT AMIT PROMISES ===' + $nl); foreach ($p in $steps.welcome.promises) { [void]$sb.Append('- ' + $p + $nl) }
    [void]$sb.Append('HONEST WARNING: ' + $steps.welcome.honestWarning + $nl + $nl)
    [void]$sb.Append('=== EVERY STEP, IN ORDER ===' + $nl)
    $i = 1
    foreach ($s in $steps.steps) {
        [void]$sb.Append($nl + ('STEP ' + $i + ': ' + $s.title) + $nl + '  In plain words: ' + $s.say + $nl + '  Time (estimate): ' + $s.time + $nl + '  Needs the person: ' + $s.needsPerson + '   Skippable: ' + $s.skippable + $nl)
        $t = $s.technical
        [void]$sb.Append('  Technical - what it does: ' + $t.what + $nl + '  Technical - where it comes from: ' + $t.source + $nl + '  Technical - what it changes: ' + $t.changes + $nl + '  Technical - how to remove it: ' + $t.remove + $nl)
        if ($t.honest) { [void]$sb.Append('  Honest note: ' + $t.honest + $nl) }
        $i++
    }
    [void]$sb.Append($nl + '=== READ-ONLY REPORT FROM THIS COMPUTER (nothing was changed to make it) ===' + $nl)
    [void]$sb.Append('Windows build: ' + $os.Build + '   64-bit: ' + [Environment]::Is64BitOperatingSystem + $nl)
    foreach ($row in @(@(('Amit folder (' + $Root + ') present'), $st.FolderOk), @(('Claude Code ' + $st.ClaudeVersion), $st.ClaudeOk), @(('Node.js ' + $st.NodeVersion), $st.NodeOk), @('Git', $st.GitOk), @('Visual Studio Code', $st.VSCodeOk), @('Claude extension in VS Code', $st.ExtOk), @('Amit helper running', $st.HelperOk), @('Hardware sensor reader (optional, not part of the standard install)', $st.SensorOk), @('Amit folder setting', $st.ConfigOk), @('Signed in to Claude', $st.SignedIn))) { [void]$sb.Append('  ' + $(if ($row[1]) { '[present] ' } else { '[missing] ' }) + $row[0] + $nl) }
    $out = Join-Path ([Environment]::GetFolderPath('Desktop')) 'Amit_Install_For_AI.txt'
    [IO.File]::WriteAllText($out, $sb.ToString(), (New-Object Text.UTF8Encoding($true)))
    try { Set-Clipboard -Value $sb.ToString() } catch { }
    Say ('Done. The packet is on your Desktop: ' + $out) Green
    Say 'It is also copied. Paste it into any assistant you trust (ChatGPT, Gemini, Claude...) and read what it says before you install. Nothing on your computer was changed.' Green
    try { Stop-Transcript | Out-Null } catch { }; exit 0
}

if ($Check) { Head 'Check only: nothing was changed'; if ($todo.Count) { Say 'Still to do:' Yellow; $n = 1; foreach ($t in $todo) { Say ('  ' + $n + '. ' + $t); $n++ } }; try { Stop-Transcript | Out-Null } catch { }; exit 0 }

if ($todo.Count) {
    Head 'What I am about to do'
    $n = 1; foreach ($t in $todo) { Say ('  ' + $n + '. ' + $t); $n++ }
    Say ''
    Say ('Everything I add is written down in ' + $LedgerFile + ' so it can be removed later. Nothing is hidden.')
    if (-not $Yes) { $a = Read-Host 'Type Y and press Enter to go ahead, or anything else to stop'; if ($a -notmatch '^(y|yes)$') { Say 'Stopped. Nothing was changed.' Yellow; try { Stop-Transcript | Out-Null } catch { }; exit 0 } }
}

# ---------- step 1: the Amit folder ----------
if (-not $st.FolderOk) {
    Head 'Step 1: your Amit folder'
    $kit = $null
    foreach ($c in @($KitPath, (Join-Path $ScriptDir 'Amit_Coder_Starter_Kit.ps1'), (Join-Path $ScriptDir '..\AmitCoder\Amit_Coder_Starter_Kit.ps1'))) { if ($c -and (Test-Path -LiteralPath $c)) { $kit = (Resolve-Path -LiteralPath $c).Path; break } }
    if (-not $kit) {
        $kit = Join-Path $env:TEMP 'Amit_Coder_Starter_Kit.ps1'
        try { Invoke-WebRequest -UseBasicParsing -Uri $prereq.amitFolder.starterKitUrl -OutFile $kit -TimeoutSec 60 } catch { Fail 'Could not download the Starter Kit. Check the internet connection and run this again.' }
    }
    $existedBefore = Test-Path -LiteralPath $Root
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File $kit -ProjectRoot $Root -AppName 'Amit' -NoPrompt
    if (-not (Test-Path -LiteralPath (Join-Path $Root 'CLAUDE.md'))) { Fail ('The Starter Kit did not create ' + $Root + '\CLAUDE.md.') }
    Add-Ledger 1 'Amit folder + starter files' '' $kit $Root $existedBefore 'Amit_Coder_Starter_Kit.ps1 -NoPrompt' ('Delete the folder ' + $Root + ' only if you do not want your files, CLAUDE.md and history')
    Say ('Your Amit folder is ready: ' + $Root) Green
}

# ---------- step 2: Claude Code ----------
if (-not $st.ClaudeOk) {
    Head 'Step 2: Claude Code'
    $before = $st.Claude
    Say 'Installing Claude Code from Anthropic (this takes a minute)...'
    try { Invoke-RestMethod -Uri 'https://claude.ai/install.ps1' -TimeoutSec 60 | Invoke-Expression }
    catch { Fail ('The Claude Code install did not finish: ' + $_.Exception.Message + '  You can install it by hand: open PowerShell and run   irm https://claude.ai/install.ps1 | iex   then run this installer again.') }
    $claude = Find-Claude; $cv = Get-ClaudeVersion $claude
    if (-not $claude) { Fail 'Claude Code was installed but I cannot find it at %USERPROFILE%\.local\bin\claude.exe. Open a new PowerShell window, type  claude --version , and tell Amit what it says.' }
    if (-not (Test-VersionAtLeast $cv ([string]$prereq.claudeCode.minVersion))) { Fail ('Claude Code is version ' + $cv + ' but Amit needs at least ' + $prereq.claudeCode.minVersion + '. Run   claude update   and then this installer again.') }
    Add-Ledger 2 'Claude Code' $cv 'https://claude.ai/install.ps1' $claude ([bool]$before) 'Anthropic native installer (updates itself)' 'Delete %USERPROFILE%\.local\bin\claude.exe and %USERPROFILE%\.local\share\claude (Claude''s own sign-in folder %USERPROFILE%\.claude is separate)'
    Say ('Claude Code ' + $cv + ' is installed at ' + $claude) Green
}

# ---------- step 3: Node.js ----------
if (-not $st.NodeOk) {
    Head 'Step 3: Node.js'
    Say 'Finding the current Node.js LTS release...'
    try {
        $idx = Invoke-RestMethod -Uri $prereq.nodeJs.indexUrl -TimeoutSec 30
        $rel = @($idx | Where-Object { $_.lts }) | Select-Object -First 1
        $ver = [string]$rel.version
        $msiUrl = ([string]$prereq.nodeJs.msiPattern).Replace('{version}', $ver)
        $sumUrl = ([string]$prereq.nodeJs.checksumPattern).Replace('{version}', $ver)
        $dir = Join-Path $env:TEMP 'AmitInstall'; if (-not (Test-Path -LiteralPath $dir)) { New-Item -ItemType Directory -Force -Path $dir | Out-Null }
        $msi = Join-Path $dir ("node-$ver-x64.msi")
        Say ('Downloading Node.js ' + $ver + ' (about 37 MB)...')
        Invoke-WebRequest -UseBasicParsing -Uri $msiUrl -OutFile $msi -TimeoutSec 300
        $sums = (Invoke-WebRequest -UseBasicParsing -Uri $sumUrl -TimeoutSec 30).Content
        $want = ''; foreach ($line in ($sums -split "`n")) { if ($line -match ('^([0-9a-f]{64})\s+node-' + [regex]::Escape($ver) + '-x64\.msi\s*$')) { $want = $Matches[1] } }
        $have = (Get-FileHash -LiteralPath $msi -Algorithm SHA256).Hash.ToLower()
        if (-not $want) { Fail 'Could not find the official checksum for the Node.js file, so I will not install it.' }
        if ($have -ne $want) { Remove-Item -LiteralPath $msi -Force -ErrorAction SilentlyContinue; Fail 'The downloaded Node.js file did not match its official checksum, so I deleted it and will not install it. Run this again; if it repeats, tell Amit.' }
        Say 'The file matches Node.js''s own published checksum. Installing; Windows will ask for your permission once - please say yes.'
        $p = Start-Process -FilePath 'msiexec.exe' -ArgumentList @('/i', ('"' + $msi + '"'), '/qn', '/norestart') -Verb RunAs -Wait -PassThru
        if ($p.ExitCode -ne 0 -and $p.ExitCode -ne 3010) { Fail ('The Node.js installer stopped with code ' + $p.ExitCode + '. If you pressed No on the permission question, run this again and press Yes.') }
    } catch { Fail ('Node.js was not installed: ' + $_.Exception.Message) }
    $node = Find-Node; $nv = Get-NodeVersion $node
    if (-not $node) { Fail 'Node.js finished installing but I cannot find node.exe in %ProgramFiles%\nodejs. Tell Amit.' }
    Add-Ledger 3 'Node.js LTS' $nv $msiUrl $node $false 'msiexec /i node msi /qn (SHA-256 checked against nodejs.org SHASUMS256.txt)' 'Windows Settings > Apps > Node.js > Uninstall'
    Say ('Node.js ' + $nv + ' is installed.') Green
}

# ---------- step 3b: Git for Windows ----------
if (-not (Find-Git)) {
    Head 'Step 3b: Git for Windows'
    try {
        $rel = Invoke-RestMethod -Uri $prereq.gitForWindows.latestApi -Headers @{ 'User-Agent' = 'amit-installer' } -TimeoutSec 30
        $asset = @($rel.assets | Where-Object { $_.name -match $prereq.gitForWindows.assetPattern }) | Select-Object -First 1
        if (-not $asset) { Fail 'Could not find the Git for Windows installer in the latest release.' }
        $want = ([string]$asset.digest) -replace '^sha256:', ''
        if (-not $want) { Fail 'GitHub did not publish a checksum for the Git file, so I will not install it.' }
        $dir = Join-Path $env:TEMP 'AmitInstall'; if (-not (Test-Path -LiteralPath $dir)) { New-Item -ItemType Directory -Force -Path $dir | Out-Null }
        $gf = Join-Path $dir $asset.name
        Say ('Downloading ' + $asset.name + ' (about ' + [math]::Round($asset.size / 1MB) + ' MB)...')
        Invoke-WebRequest -UseBasicParsing -Uri $asset.browser_download_url -OutFile $gf -TimeoutSec 600
        if ((Get-FileHash -LiteralPath $gf -Algorithm SHA256).Hash.ToLower() -ne $want.ToLower()) { Remove-Item -LiteralPath $gf -Force -ErrorAction SilentlyContinue; Fail 'The Git file did not match its published checksum, so I deleted it and will not install it. Run this again.' }
        Say 'The file matches its published checksum. Installing; Windows will ask your permission - please say yes.'
        $p = Start-Process -FilePath $gf -ArgumentList @('/VERYSILENT', '/NORESTART') -Verb RunAs -Wait -PassThru
        if ($p.ExitCode -ne 0) { Fail ('The Git installer stopped with code ' + $p.ExitCode + '.') }
    } catch { Fail ('Git was not installed: ' + $_.Exception.Message) }
    $git = Find-Git
    if (-not $git) { Fail 'Git finished installing but I cannot find git.exe in %ProgramFiles%\Git. Tell Amit.' }
    Add-Ledger '3b' 'Git for Windows' $asset.name $asset.browser_download_url $git $false '/VERYSILENT /NORESTART (SHA-256 from GitHub)' 'Windows Settings > Apps > Git > Uninstall'
    Say 'Git is installed.' Green
}

# ---------- step 3c: Visual Studio Code and Claude's extension ----------
$code = Find-VSCode
if (-not $code) {
    Head 'Step 3c: Visual Studio Code'
    try {
        $dir = Join-Path $env:TEMP 'AmitInstall'; if (-not (Test-Path -LiteralPath $dir)) { New-Item -ItemType Directory -Force -Path $dir | Out-Null }
        $vf = Join-Path $dir 'VSCodeUserSetup-x64.exe'
        Say 'Downloading Visual Studio Code from Microsoft (about 250 MB, this takes a few minutes)...'
        Invoke-WebRequest -UseBasicParsing -Uri $prereq.vsCode.downloadUrl -OutFile $vf -TimeoutSec 900
        $sig = Get-AuthenticodeSignature -LiteralPath $vf
        if ($sig.Status -ne 'Valid' -or $sig.SignerCertificate.Subject -notmatch 'Microsoft Corporation') { Remove-Item -LiteralPath $vf -Force -ErrorAction SilentlyContinue; Fail 'The VS Code file is not validly signed by Microsoft, so I deleted it and will not install it.' }
        Say 'The file is signed by Microsoft. Installing (no administrator needed)...'
        $p = Start-Process -FilePath $vf -ArgumentList @('/VERYSILENT', '/NORESTART', '/MERGETASKS=!runcode') -Wait -PassThru
        if ($p.ExitCode -ne 0) { Fail ('The VS Code installer stopped with code ' + $p.ExitCode + '.') }
    } catch { Fail ('VS Code was not installed: ' + $_.Exception.Message) }
    $code = Find-VSCode
    if (-not $code) { Fail 'VS Code finished installing but I cannot find it. Tell Amit.' }
    Add-Ledger '3c' 'Visual Studio Code' '' $prereq.vsCode.downloadUrl $code $false '/VERYSILENT /NORESTART (Microsoft signature checked)' 'Windows Settings > Apps > Microsoft Visual Studio Code > Uninstall'
    Say 'VS Code is installed.' Green
}
if ($code -and -not (Test-ClaudeExtension $code)) {
    Say 'Adding Claude''s extension to VS Code...'
    try { & $code --install-extension ([string]$prereq.vsCode.claudeExtensionId) --force 2>&1 | Out-Null } catch { }
    if (Test-ClaudeExtension $code) { Add-Ledger '3d' 'Claude extension for VS Code' '' 'VS Code Marketplace' $prereq.vsCode.claudeExtensionId $false 'code --install-extension' 'code --uninstall-extension anthropic.claude-code'; Say 'Done.' Green }
    else { Say 'I could not add the Claude extension; VS Code still works. You can add it later from VS Code''s Extensions list (search: Claude Code).' Yellow }
}

# ---------- step 4: the Helper ----------
if (-not (Test-HelperUp)) {
    Head 'Step 4: the Amit Helper'
    $exe = Join-Path $env:TEMP 'install-Amit.exe'
    Say 'Downloading the Amit installer...'
    try { Invoke-WebRequest -UseBasicParsing -Uri $prereq.helper.installerUrl -OutFile $exe -TimeoutSec 120 } catch { Fail 'Could not download install-Amit.exe. Check the internet connection and run this again.' }
    Say 'Starting it now. A window opens: follow it to the end. I will wait here and carry on by myself when the Helper is running.' Yellow
    Start-Process -FilePath $exe | Out-Null
    $ok = $false; for ($i = 0; $i -lt 90; $i++) { Start-Sleep -Seconds 4; if (Test-HelperUp) { $ok = $true; break } }
    if (-not $ok) { Fail 'The Helper is still not answering after 6 minutes. Finish or close the installer window, then run this again.' }
    Add-Ledger 4 'Amit Helper (install-Amit.exe)' '' $prereq.helper.installerUrl 'see AmitFix "What''s On My Computer"' $false 'install-Amit.exe (run normally; silent switches not verified)' 'AmitFix: Remove-Amit.exe'
    Say 'The Amit Helper is running.' Green
}

# ---------- step 4b: the hardware sensor reader (Computer Health) ----------
if ($WithSensors -and -not (Test-SensorOk)) {
    Head 'Step 4b: hardware sensor reader'
    try {
        $man = Invoke-RestMethod -Uri $prereq.sensorReader.manifestUrl -TimeoutSec 30
        $sr = $man.($prereq.sensorReader.manifestKey)
        $target = Get-SensorFile; $tdir = Split-Path $target -Parent
        if (-not (Test-Path -LiteralPath $tdir)) { New-Item -ItemType Directory -Force -Path $tdir | Out-Null }
        $tmp = $target + '.download'
        Say ('Downloading the sensor reader (about ' + [math]::Round($sr.bytes / 1MB) + ' MB)...')
        Invoke-WebRequest -UseBasicParsing -Uri ([string]$sr.url) -OutFile $tmp -TimeoutSec 600
        $okSize = ((Get-Item -LiteralPath $tmp).Length -eq [int64]$sr.bytes)
        $okHash = ((Get-FileHash -LiteralPath $tmp -Algorithm SHA256).Hash.ToLower() -eq ([string]$sr.sha256).ToLower())
        if (-not ($okSize -and $okHash)) { Remove-Item -LiteralPath $tmp -Force -ErrorAction SilentlyContinue; Fail 'The sensor reader did not match the size and checksum Amit publishes, so I deleted it. Run this again.' }
        Move-Item -LiteralPath $tmp -Destination $target -Force
    } catch { Fail ('The sensor reader was not installed: ' + $_.Exception.Message) }
    Add-Ledger '4b' 'Hardware sensor reader' '' ([string]$prereq.sensorReader.manifestUrl) $target $false 'download, size and SHA-256 checked against the Amit manifest' 'Delete the file'
    Say 'The sensor reader is in place.' Green
}

# ---------- step 5: the folder setting ----------
if (-not (Test-ConfigOk)) {
    Head 'Step 5: telling the Helper where your Amit folder is'
    $cf = Get-ConfigFile; $cd = Split-Path $cf -Parent
    if (-not (Test-Path -LiteralPath $cd)) { New-Item -ItemType Directory -Force -Path $cd | Out-Null }
    $json = (@{ amitFolder = $Root } | ConvertTo-Json -Compress)
    [IO.File]::WriteAllText($cf, $json, (New-Object Text.UTF8Encoding($false)))
    if (-not (Test-ConfigOk)) { Fail ('I wrote ' + $cf + ' but the Helper check still does not accept it.') }
    Add-Ledger 5 'Amit folder setting (config.json)' '' 'created by this installer' $cf $false 'file written' 'Delete the file'
    Say 'Done.' Green
}

# ---------- step 6: Claude sign-in (the person does this) ----------
$claude = Find-Claude
if (-not (Get-ClaudeSignedIn $claude)) {
    Head 'Step 6: sign in to YOUR Claude account'
    Say 'A window opens. In it: (1) your web browser opens a Claude sign-in page; (2) sign in with your own paid Claude account; (3) Claude shows a code: copy it; (4) click in the window and paste the code, then press Enter.' Yellow
    Say 'You need a paid Claude plan (Pro or higher). Amit never sees your password or the code.'
    Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoExit', '-NoProfile', '-Command', ('& "' + $claude + '" auth login --claudeai')) | Out-Null
    $ok = $false; for ($i = 0; $i -lt 150; $i++) { Start-Sleep -Seconds 4; if (Get-ClaudeSignedIn $claude) { $ok = $true; break } }
    if (-not $ok) { Fail 'I did not see the sign-in finish within 10 minutes. Run this installer again when you are ready; it will pick up from here.' }
    Add-Ledger 6 'Claude sign-in' '' 'the person signed in' '%USERPROFILE%\.claude\.credentials.json (Claude''s own)' $false 'claude auth login --claudeai' 'claude auth logout'
    Say 'Signed in.' Green
}

# ---------- verify ----------
Head 'Final check'
$st = Get-State
Show-State $st
$all = $st.FolderOk -and $st.ClaudeOk -and $st.NodeOk -and $st.GitOk -and $st.VSCodeOk -and $st.ExtOk -and $st.HelperOk -and $st.ConfigOk -and $st.SignedIn
Say ''
if ($all) {
    Say 'Everything Amit needs is in place.' Green
    Say 'LAST STEP, yours: open https://ask-amit.github.io/Amit/AmitCoder/AmitCoder.html and sign in to Amit. Under the version number it should read "On this computer: <your computer name>". Send one test message and see that it answers.' Yellow
    Say 'If the page was already open, press F5 to reload it (it waits 2 minutes before asking again).'
} else {
    Say 'Something above is still marked [ -- ]. Run this installer again; it carries on from where it stopped. If it repeats, send Amit the log:' Yellow
    Say ('  ' + $LogFile)
}
try { Stop-Transcript | Out-Null } catch { }
