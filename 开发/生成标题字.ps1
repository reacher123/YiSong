param([string]$OutFile)
Add-Type -AssemblyName System.Drawing
$img=New-Object Drawing.Bitmap 304,306
$g=[Drawing.Graphics]::FromImage($img)
$g.SmoothingMode='AntiAlias'
$p=New-Object Drawing.Drawing2D.GraphicsPath
$family=[Drawing.FontFamily]::Families|Where-Object {$_.Name -in 'SimSun','宋体','Microsoft YaHei','Microsoft YaHei UI'}|Sort-Object {$_.Name -notin 'SimSun','宋体'}|Select-Object -First 1
if(!$family){$family=[Drawing.FontFamily]::GenericSerif}
$p.AddString("羿",$family,1,300,[Drawing.PointF]::Empty,[Drawing.StringFormat]::GenericTypographic)
$r=$p.GetBounds()
$m=New-Object Drawing.Drawing2D.Matrix
$m.Translate(14,16)
$m.Scale((270/$r.Width),(270/$r.Height))
$m.Translate(-$r.X,-$r.Y)
$p.Transform($m)
foreach($i in 19,14,9,5,2){
 $pen=[Drawing.Pen]::new([Drawing.Color]::FromArgb(18,255,201,63),$i)
 $pen.LineJoin='Round'
 $g.DrawPath($pen,$p)
 $pen.Dispose()
}
$brush=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(255,255,207,67))
$g.FillPath($brush,$p)
$img.Save($OutFile,[Drawing.Imaging.ImageFormat]::Png)
$g.Dispose();$img.Dispose();$p.Dispose();$brush.Dispose();$m.Dispose()
