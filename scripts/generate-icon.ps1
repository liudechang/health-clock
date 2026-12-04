Add-Type -AssemblyName System.Drawing

$outputDirectory = Join-Path $PSScriptRoot '..\src\HealthClock\assets'
$outputPath = Join-Path $outputDirectory 'app.ico'
[System.IO.Directory]::CreateDirectory($outputDirectory) | Out-Null

$size = 64
$bitmap = New-Object System.Drawing.Bitmap($size, $size)
$graphics = [System.Drawing.Graphics]::FromImage($bitmap)
$graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$graphics.Clear([System.Drawing.Color]::Transparent)

$backgroundBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 47, 125, 98))
$graphics.FillEllipse($backgroundBrush, 2, 2, 60, 60)

$ringPen = New-Object System.Drawing.Pen([System.Drawing.Color]::White, 4)
$ringPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
$ringPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
$graphics.DrawEllipse($ringPen, 13, 13, 38, 38)

$handPen = New-Object System.Drawing.Pen([System.Drawing.Color]::White, 4)
$handPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
$handPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
$graphics.DrawLine($handPen, 32, 32, 32, 20)
$graphics.DrawLine($handPen, 32, 32, 42, 36)

$centerBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
$graphics.FillEllipse($centerBrush, 29, 29, 6, 6)

$graphics.Dispose()

$icon = [System.Drawing.Icon]::FromHandle($bitmap.GetHicon())
$stream = [System.IO.File]::Create($outputPath)
$icon.Save($stream)
$stream.Close()
$icon.Dispose()
$bitmap.Dispose()

Write-Output "图标已生成：$outputPath"
