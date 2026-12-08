# 사용법: powershell -File Tools\run-tests.ps1 [-Steps build,scene,bots,shots] [-ShotDir 경로]
# Unity 에디터가 이 프로젝트를 열고 있지 않아야 한다 (프로젝트 잠금).
param(
    [string[]]$Steps = @('scene', 'build', 'bots', 'shots'),
    [string]$ShotDir = "$PSScriptRoot\..\Shots",
    [string]$UiShotDir = "$PSScriptRoot\..\Shots\ui",
    [string]$LogDir = "$env:TEMP\dreamland-logs"
)

$ErrorActionPreference = 'Stop'
$unity = "C:\Program Files\Unity\Hub\Editor\6000.4.0f1\Editor\Unity.exe"
$proj = (Resolve-Path "$PSScriptRoot\..").Path
New-Item -ItemType Directory -Force $LogDir | Out-Null

function Invoke-Unity([string]$Name, [string[]]$ExtraArgs) {
    $log = Join-Path $LogDir "$Name.log"
    $p = Start-Process $unity -ArgumentList (@('-batchmode', '-quit', '-projectPath', "`"$proj`"", '-logFile', "`"$log`"") + $ExtraArgs) -PassThru -Wait
    $errs = Select-String -Path $log -Pattern 'error CS\d+|Scripts/.*error|\[Dreamland\].*FAILED' -ErrorAction SilentlyContinue
    "[$Name] exit=$($p.ExitCode) compileErrors=$(@($errs).Count)"
    $errs | Select-Object -First 10 | ForEach-Object { "  " + $_.Line }
    return $p.ExitCode
}

if ($Steps -contains 'scene') { Invoke-Unity 'scene' @('-executeMethod', 'DreamlandSetup.BuildAll') | Out-Host }
if ($Steps -contains 'build') { Invoke-Unity 'build' @('-executeMethod', 'DreamlandTools.BuildPlayer') | Out-Host }

if ($Steps -contains 'bots') {
    $exe = Join-Path $proj 'Builds\Win\DreamlandEscape.exe'
    $botDir = Join-Path $LogDir 'botdir'
    if (Test-Path $botDir) { Remove-Item $botDir -Recurse -Force }
    New-Item -ItemType Directory -Force $botDir | Out-Null
    $hl = Join-Path $LogDir 'bot-hospital.log'; $pl = Join-Path $LogDir 'bot-park.log'
    $h = Start-Process $exe -ArgumentList '-batchmode', '-nographics', '-bot=hospital', "-botdir=`"$botDir`"", '-logFile', "`"$hl`"" -PassThru
    Start-Sleep 5
    $c = Start-Process $exe -ArgumentList '-batchmode', '-nographics', '-bot=park', "-botdir=`"$botDir`"", '-logFile', "`"$pl`"" -PassThru
    $null = $h.WaitForExit(150000); $null = $c.WaitForExit(30000)
    foreach ($p in @($h, $c)) { if (-not $p.HasExited) { $p.Kill() } }
    foreach ($f in @($hl, $pl)) {
        "--- $(Split-Path $f -Leaf) ---"
        Select-String -Path $f -Pattern '\[BOT' | ForEach-Object { $_.Line }
    }
}

if ($Steps -contains 'uishots') {
    # 창이 있는 빌드로 봇을 돌려 실제 HUD가 보이는 스크린샷을 찍는다 (잠깐 창 2개가 뜬다)
    $exe = Join-Path $proj 'Builds\Win\DreamlandEscape.exe'
    $botDir = Join-Path $LogDir 'botdir-ui'
    if (Test-Path $botDir) { Remove-Item $botDir -Recurse -Force }
    New-Item -ItemType Directory -Force $botDir | Out-Null
    New-Item -ItemType Directory -Force $UiShotDir | Out-Null
    Get-ChildItem $UiShotDir -Filter *.png -ErrorAction SilentlyContinue | Remove-Item -Force
    $win = '-screen-width', '1280', '-screen-height', '720', '-screen-fullscreen', '0'
    $h = Start-Process $exe -ArgumentList ($win + @('-bot=hospital', "-botdir=`"$botDir`"", "-shotdir=`"$UiShotDir`"", '-logFile', "`"$LogDir\ui-hospital.log`"")) -PassThru
    Start-Sleep 4
    $c = Start-Process $exe -ArgumentList ($win + @('-bot=park', "-botdir=`"$botDir`"", "-shotdir=`"$UiShotDir`"", '-logFile', "`"$LogDir\ui-park.log`"")) -PassThru
    $null = $h.WaitForExit(240000); $null = $c.WaitForExit(30000)
    foreach ($p in @($h, $c)) { if (-not $p.HasExited) { $p.Kill() } }
    Select-String -Path "$LogDir\ui-hospital.log", "$LogDir\ui-park.log" -Pattern '\[BOT\]' | ForEach-Object { $_.Line }
    Get-ChildItem $UiShotDir -Filter *.png | Select-Object Name, Length | Format-Table | Out-Host
}

if ($Steps -contains 'shots') {
    New-Item -ItemType Directory -Force $ShotDir | Out-Null
    Invoke-Unity 'shots' @('-executeMethod', 'DreamlandTools.CaptureShots', '-shotdir', "`"$ShotDir`"") | Out-Host
    Get-ChildItem $ShotDir -Filter *.png | Select-Object Name, Length | Format-Table | Out-Host
}
