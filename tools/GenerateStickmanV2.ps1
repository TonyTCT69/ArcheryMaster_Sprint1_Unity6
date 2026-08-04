param(
    [string]$OutputDirectory = "Assets/Resources/Textures/Characters/Roster/Gameplay/Stickman"
)

Add-Type -AssemblyName System.Drawing
[System.IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null

$size = 512
$bodyColor = [System.Drawing.Color]::FromArgb(255, 28, 29, 32)
$edgeColor = [System.Drawing.Color]::FromArgb(255, 73, 75, 80)
$faceColor = [System.Drawing.Color]::FromArgb(255, 255, 247, 218)
$amber = [System.Drawing.Color]::FromArgb(255, 218, 139, 34)

function New-Pen([System.Drawing.Color]$color, [float]$width) {
    $pen = [System.Drawing.Pen]::new($color, $width)
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
    return $pen
}

function Draw-Limb($graphics, $from, $to, [float]$width) {
    $outline = New-Pen $edgeColor ($width + 4)
    $fill = New-Pen $bodyColor $width
    $graphics.DrawLine($outline, $from, $to)
    $graphics.DrawLine($fill, $from, $to)
    $outline.Dispose()
    $fill.Dispose()
}

function Draw-Face($graphics, [string]$expression) {
    $eyeBrush = [System.Drawing.SolidBrush]::new($faceColor)
    $mouthPen = New-Pen $faceColor 4
    if ($expression -eq "neutral") {
        $graphics.FillEllipse($eyeBrush, 247, 132, 10, 15)
        $graphics.FillEllipse($eyeBrush, 272, 132, 10, 15)
        $graphics.DrawArc($mouthPen, 252, 149, 25, 13, 12, 156)
    } elseif ($expression -eq "aim") {
        $graphics.FillEllipse($eyeBrush, 249, 134, 12, 9)
        $graphics.FillEllipse($eyeBrush, 274, 132, 12, 9)
        $graphics.DrawLine($mouthPen, 258, 154, 277, 154)
    } else {
        $graphics.FillEllipse($eyeBrush, 250, 134, 13, 8)
        $graphics.FillEllipse($eyeBrush, 276, 131, 13, 8)
        $graphics.DrawLine($mouthPen, 260, 153, 279, 150)
    }
    $eyeBrush.Dispose()
    $mouthPen.Dispose()
}

$poses = @(
    @{ Front=@(245,285); Back=@(285,285); Head=@(265,148); Expression="neutral" },
    @{ Front=@(278,270); Back=@(252,274); Head=@(266,147); Expression="neutral" },
    @{ Front=@(315,242); Back=@(235,250); Head=@(267,147); Expression="aim" },
    @{ Front=@(350,224); Back=@(225,232); Head=@(268,147); Expression="aim" },
    @{ Front=@(382,211); Back=@(218,216); Head=@(269,147); Expression="aim" },
    @{ Front=@(411,204); Back=@(205,204); Head=@(270,147); Expression="aim" },
    @{ Front=@(430,201); Back=@(190,201); Head=@(270,147); Expression="aim" },
    @{ Front=@(430,201); Back=@(222,205); Head=@(271,147); Expression="release" },
    @{ Front=@(424,205); Back=@(244,217); Head=@(273,148); Expression="release" },
    @{ Front=@(400,213); Back=@(235,232); Head=@(271,148); Expression="aim" },
    @{ Front=@(330,239); Back=@(245,257); Head=@(268,148); Expression="neutral" },
    @{ Front=@(270,278); Back=@(252,281); Head=@(266,148); Expression="neutral" }
)

for ($i = 0; $i -lt $poses.Count; $i++) {
    $pose = $poses[$i]
    $bitmap = [System.Drawing.Bitmap]::new($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.Clear([System.Drawing.Color]::Transparent)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality

    # Fixed feet and torso keep gameplay scale and ground contact stable.
    Draw-Limb $graphics ([System.Drawing.PointF]::new(258, 282)) ([System.Drawing.PointF]::new(250, 430)) 30
    Draw-Limb $graphics ([System.Drawing.PointF]::new(274, 282)) ([System.Drawing.PointF]::new(292, 430)) 30
    Draw-Limb $graphics ([System.Drawing.PointF]::new(238, 438)) ([System.Drawing.PointF]::new(257, 438)) 26
    Draw-Limb $graphics ([System.Drawing.PointF]::new(290, 438)) ([System.Drawing.PointF]::new(311, 438)) 26
    Draw-Limb $graphics ([System.Drawing.PointF]::new(266, 205)) ([System.Drawing.PointF]::new(266, 292)) 38

    $shoulder = [System.Drawing.PointF]::new(266, 211)
    $front = [System.Drawing.PointF]::new($pose.Front[0], $pose.Front[1])
    $back = [System.Drawing.PointF]::new($pose.Back[0], $pose.Back[1])
    Draw-Limb $graphics $shoulder $front 25
    Draw-Limb $graphics $shoulder $back 25

    $headBrush = [System.Drawing.SolidBrush]::new($bodyColor)
    $headPen = New-Pen $edgeColor 4
    $headX = $pose.Head[0] - 55
    $headY = $pose.Head[1] - 55
    $graphics.FillEllipse($headBrush, $headX, $headY, 110, 110)
    $graphics.DrawEllipse($headPen, $headX, $headY, 110, 110)
    $bandPen = New-Pen $amber 9
    $graphics.DrawArc($bandPen, $headX + 5, $headY + 17, 100, 45, 188, 164)
    $graphics.FillPolygon([System.Drawing.SolidBrush]::new($amber), @(
        [System.Drawing.PointF]::new($headX + 8, $headY + 43),
        [System.Drawing.PointF]::new($headX - 10, $headY + 58),
        [System.Drawing.PointF]::new($headX + 12, $headY + 61)))
    Draw-Face $graphics $pose.Expression

    $path = Join-Path $OutputDirectory ("stickman_pose_{0}.png" -f $i)
    $bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bandPen.Dispose(); $headPen.Dispose(); $headBrush.Dispose()
    $graphics.Dispose(); $bitmap.Dispose()
}

Write-Output "Generated $($poses.Count) Stickman V2 poses in $OutputDirectory"
