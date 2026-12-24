param([string]$ImagePath, [string]$OutPath)
$ErrorActionPreference = 'Stop'
try { [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false) } catch { }
$utf8 = New-Object System.Text.UTF8Encoding($false)
try {
    Add-Type -AssemblyName System.Runtime.WindowsRuntime
    [void][Windows.Storage.StorageFile, Windows.Storage, ContentType = WindowsRuntime]
    [void][Windows.Storage.FileAccessMode, Windows.Storage, ContentType = WindowsRuntime]
    [void][Windows.Storage.Streams.IRandomAccessStream, Windows.Storage.Streams, ContentType = WindowsRuntime]
    [void][Windows.Graphics.Imaging.BitmapDecoder, Windows.Graphics.Imaging, ContentType = WindowsRuntime]
    [void][Windows.Graphics.Imaging.SoftwareBitmap, Windows.Graphics.Imaging, ContentType = WindowsRuntime]
    [void][Windows.Media.Ocr.OcrEngine, Windows.Foundation, ContentType = WindowsRuntime]
    [void][Windows.Media.Ocr.OcrResult, Windows.Foundation, ContentType = WindowsRuntime]
    [void][Windows.Globalization.Language, Windows.Globalization, ContentType = WindowsRuntime]

    $asTaskGeneric = ([System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object {
        $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1'
    })[0]
    function Await($op, [Type]$resultType) {
        $task = $asTaskGeneric.MakeGenericMethod($resultType).Invoke($null, @($op))
        $task.Wait(-1) | Out-Null
        $task.Result
    }

    $file = Await ([Windows.Storage.StorageFile]::GetFileFromPathAsync($ImagePath)) ([Windows.Storage.StorageFile])
    $stream = Await ($file.OpenAsync([Windows.Storage.FileAccessMode]::Read)) ([Windows.Storage.Streams.IRandomAccessStream])
    $decoder = Await ([Windows.Graphics.Imaging.BitmapDecoder]::CreateAsync($stream)) ([Windows.Graphics.Imaging.BitmapDecoder])
    $bitmap = Await ($decoder.GetSoftwareBitmapAsync()) ([Windows.Graphics.Imaging.SoftwareBitmap])

    $engine = $null
    try {
        $lang = New-Object Windows.Globalization.Language 'zh-Hans-CN'
        $engine = [Windows.Media.Ocr.OcrEngine]::TryCreateFromLanguage($lang)
    } catch { }
    if (-not $engine) { $engine = [Windows.Media.Ocr.OcrEngine]::TryCreateFromUserProfileLanguages() }
    if (-not $engine) { throw '系统没有可用的 OCR 语言包' }

    $result = Await ($engine.RecognizeAsync($bitmap)) ([Windows.Media.Ocr.OcrResult])

    $lines = @()
    foreach ($line in $result.Lines) {
        $words = @()
        $minX = [double]::MaxValue; $minY = [double]::MaxValue; $maxX = 0.0; $maxY = 0.0
        $compact = ''
        foreach ($w in $line.Words) {
            $r = $w.BoundingRect
            $words += [ordered]@{
                text = $w.Text
                x = [math]::Round($r.X, 1); y = [math]::Round($r.Y, 1)
                width = [math]::Round($r.Width, 1); height = [math]::Round($r.Height, 1)
                cx = [math]::Round($r.X + $r.Width / 2, 1); cy = [math]::Round($r.Y + $r.Height / 2, 1)
            }
            $compact += $w.Text
            if ($r.X -lt $minX) { $minX = $r.X }
            if ($r.Y -lt $minY) { $minY = $r.Y }
            if (($r.X + $r.Width) -gt $maxX) { $maxX = $r.X + $r.Width }
            if (($r.Y + $r.Height) -gt $maxY) { $maxY = $r.Y + $r.Height }
        }
        $lines += [ordered]@{
            text = $line.Text
            compact = $compact
            x = [math]::Round($minX, 1); y = [math]::Round($minY, 1)
            width = [math]::Round($maxX - $minX, 1); height = [math]::Round($maxY - $minY, 1)
            cx = [math]::Round(($minX + $maxX) / 2, 1); cy = [math]::Round(($minY + $maxY) / 2, 1)
            words = $words
        }
    }
    $out = [ordered]@{
        ok = $true
        width = $decoder.PixelWidth
        height = $decoder.PixelHeight
        language = $engine.RecognizerLanguage.LanguageTag
        text = $result.Text
        lines = $lines
    }
    [System.IO.File]::WriteAllText($OutPath, ($out | ConvertTo-Json -Depth 9 -Compress), $utf8)
    Write-Output 'OK'
    exit 0
} catch {
    $msg = $_.Exception.Message
    try {
        $errObj = [ordered]@{ ok = $false; error = $msg }
        [System.IO.File]::WriteAllText($OutPath, ($errObj | ConvertTo-Json -Compress), $utf8)
    } catch { }
    [Console]::Error.WriteLine($msg)
    exit 1
}