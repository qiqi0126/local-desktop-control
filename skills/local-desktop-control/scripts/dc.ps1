# 豆包本地桌面直控 - 启动器（自动编译并缓存 dc.exe）
$ErrorActionPreference = 'Stop'
try { [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false) } catch { }
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$src = Join-Path $scriptDir 'DesktopControl.cs'
if (-not (Test-Path -LiteralPath $src)) {
    Write-Output '{"ok":false,"error":"缺少 DesktopControl.cs"}'
    exit 1
}
$hash = (Get-FileHash -Algorithm SHA256 -LiteralPath $src).Hash.Substring(0, 12)
$cacheDir = Join-Path $env:LOCALAPPDATA 'DoubaoDesktopControl'
if (-not (Test-Path -LiteralPath $cacheDir)) { New-Item -ItemType Directory -Path $cacheDir -Force | Out-Null }
$exe = Join-Path $cacheDir ("dc-" + $hash + ".exe")

if (-not (Test-Path -LiteralPath $exe)) {
    $fw = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $csc = Join-Path $fw 'csc.exe'
    if (-not (Test-Path -LiteralPath $csc)) {
        $fw = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
        $csc = Join-Path $fw 'csc.exe'
    }
    if (-not (Test-Path -LiteralPath $csc)) {
        Write-Output '{"ok":false,"error":"未找到 .NET Framework 编译器 csc.exe"}'
        exit 1
    }
    $refs = @(
        (Join-Path $fw 'System.dll'),
        (Join-Path $fw 'System.Core.dll'),
        (Join-Path $fw 'System.Drawing.dll'),
        (Join-Path $fw 'System.Windows.Forms.dll'),
        (Join-Path $fw 'System.Web.Extensions.dll'),
        (Join-Path $fw 'WPF\UIAutomationClient.dll'),
        (Join-Path $fw 'WPF\UIAutomationTypes.dll'),
        (Join-Path $fw 'WPF\WindowsBase.dll')
    )
    $tmpExe = $exe + '.tmp'
    $argList = @('/nologo', '/optimize+', '/target:exe', '/codepage:65001', '/preferreduilang:en-US', ("/out:" + $tmpExe))
    foreach ($r in $refs) { $argList += ("/r:" + $r) }
    $argList += $src
    $buildOut = & $csc @argList 2>&1
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $tmpExe)) {
        $msg = ($buildOut | Out-String).Trim()
        $msg = $msg.Replace('\', '\\').Replace('"', '\"').Replace("`r", '').Replace("`n", '\n')
        Write-Output ('{"ok":false,"error":"编译 dc.exe 失败: ' + $msg + '"}')
        exit 1
    }
    Move-Item -LiteralPath $tmpExe -Destination $exe -Force
    # 清理旧版本缓存（仅限本工具缓存目录内的 dc-*.exe）
    Get-ChildItem -LiteralPath $cacheDir -Filter 'dc-*.exe' -File -ErrorAction SilentlyContinue | Where-Object { $_.FullName -ne $exe } | Remove-Item -Force -ErrorAction SilentlyContinue
}

$env:DC_SCRIPT_DIR = $scriptDir
$a = @($args)
& $exe @a
exit $LASTEXITCODE