param([string]$OutputDirectory)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
function Pen($color,$size=2.4) {
 $p=[Drawing.Pen]::new([Drawing.ColorTranslator]::FromHtml($color),[single]$size)
 $p.StartCap=[Drawing.Drawing2D.LineCap]::Round
 $p.EndCap=[Drawing.Drawing2D.LineCap]::Round
 $p.LineJoin=[Drawing.Drawing2D.LineJoin]::Round
 return $p
}
function Box($x,$y,$w,$h,$fill='#E6EEF3',$stroke='#344A5A') {
 if($fill) { $b=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml($fill)); $script:taskGraphics.FillRectangle($b,[single]$x,[single]$y,[single]$w,[single]$h); $b.Dispose() }
 if($stroke) { $p=Pen $stroke; $script:taskGraphics.DrawRectangle($p,[single]$x,[single]$y,[single]$w,[single]$h); $p.Dispose() }
}
function Line($x1,$y1,$x2,$y2,$color='#344A5A',$size=2.4) {
 $p=Pen $color $size
 $script:taskGraphics.DrawLine($p,[single]$x1,[single]$y1,[single]$x2,[single]$y2)
 $p.Dispose()
}
function Polygon($coordinates,$fill='#E8B34B') {
 $points=[Collections.Generic.List[Drawing.PointF]]::new()
 for($i=0;$i -lt $coordinates.Count;$i+=2) { $points.Add([Drawing.PointF]::new($coordinates[$i],$coordinates[$i+1])) }
 $b=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml($fill))
 $p=Pen '#344A5A'
 $script:taskGraphics.FillPolygon($b,$points.ToArray())
 $script:taskGraphics.DrawPolygon($p,$points.ToArray())
 $b.Dispose()
 $p.Dispose()
}
function Circle($x,$y,$size,$fill='#E8B34B') {
 $b=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml($fill))
 $p=Pen '#344A5A' 2
 $script:taskGraphics.FillEllipse($b,[single]$x,[single]$y,[single]$size,[single]$size)
 $script:taskGraphics.DrawEllipse($p,[single]$x,[single]$y,[single]$size,[single]$size)
 $b.Dispose()
 $p.Dispose()
}
function Plus($x,$y) {
 Circle ($x-9) ($y-9) 18 '#3DA27A'
 Line ($x-5) $y ($x+5) $y '#FFFFFF' 2.6
 Line $x ($y-5) $x ($y+5) '#FFFFFF' 2.6
}
function Arrow($x1,$y1,$x2,$y2,$color='#337DB6') {
 Line $x1 $y1 $x2 $y2 $color 3
 $dx=$x2-$x1
 $dy=$y2-$y1
 $length=[Math]::Sqrt($dx*$dx+$dy*$dy)
 $dx/=$length
 $dy/=$length
 Line $x2 $y2 ($x2-$dx*6+$dy*4) ($y2-$dy*6-$dx*4) $color 3
 Line $x2 $y2 ($x2-$dx*6-$dy*4) ($y2-$dy*6+$dx*4) $color 3
}
function House($x,$y,$scale=1) {
 $state=$script:taskGraphics.Save()
 $script:taskGraphics.TranslateTransform([single]$x,[single]$y)
 $script:taskGraphics.ScaleTransform([single]$scale,[single]$scale)
 Box 2 13 24 23 '#E6EEF3'
 Polygon @(0,14,14,2,28,14) '#E8B34B'
 Box 12 24 7 12 '#337DB6'
 Box 5 19 5 6 '#FFFFFF'
 $script:taskGraphics.Restore($state)
}
function Disk {
 Polygon @(11,8,47,8,54,15,54,55,11,55) '#337DB6'
 Box 20 9 24 15 '#DDEAF0'
 Box 38 11 4 10 '#344A5A' ''
 Box 19 35 27 20 '#FFFFFF'
 Line 24 42 41 42 '#86A0B3' 2
 Line 24 48 41 48 '#86A0B3' 2
}
function Road($x,$y,$w,$h) {
 Box $x $y $w $h '#536875'
 if($h -gt $w) {
  for($t=$y+4;$t -lt $y+$h-2;$t+=9) { Line ($x+$w/2) $t ($x+$w/2) ([Math]::Min($t+4,$y+$h-2)) '#F3D16B' 1.7 }
 } else {
  for($t=$x+4;$t -lt $x+$w-2;$t+=9) { Line $t ($y+$h/2) ([Math]::Min($t+4,$x+$w-2)) ($y+$h/2) '#F3D16B' 1.7 }
 }
}
$icons=[ordered]@{
 'create-community'={
  Road 6 27 51 10
  Road 28 6 10 51
  House 4 4 .48
  House 42 37 .48
  Plus 51 13
 }
 'open-community'={
  Polygon @(7,15,25,15,31,22,55,22,55,49,7,49) '#E8B34B'
  Polygon @(7,27,58,27,50,51,7,51) '#F6D583'
  Arrow 26 37 47 37 '#337DB6'
 }
 'save-community'={ Disk }
 'save-community-as'={
  Disk
  Polygon @(32,48,52,28,59,35,39,55,30,57) '#E8B34B'
  Line 49 31 56 38 '#FFFFFF' 2
 }
 'frame-community'={
  Box 22 22 20 20 '#A9C992' ''
  House 24 22 .52
  foreach($corner in @(@(7,20,7,7,20,7),@(44,7,57,7,57,20),@(57,44,57,57,44,57),@(20,57,7,57,7,44))) {
   Line $corner[0] $corner[1] $corner[2] $corner[3] '#337DB6' 4
   Line $corner[2] $corner[3] $corner[4] $corner[5] '#337DB6' 4
  }
 }
 'add-building'={
  Box 12 10 29 44 '#DDEAF0'
  for($row=18;$row -le 36;$row+=9) { Box 18 $row 6 5 '#337DB6' ''; Box 29 $row 6 5 '#337DB6' '' }
  Box 23 44 8 10 '#536875'
  Plus 49 47
 }
 'populate-lots'={
  Box 5 29 16 24 '#A9C992'
  Box 24 29 16 24 '#A9C992'
  Box 43 29 16 24 '#A9C992'
  House 6 31 .5
  House 25 31 .5
  House 44 31 .5
  Arrow 14 9 14 25 '#3DA27A'
  Arrow 33 9 33 25 '#3DA27A'
  Arrow 52 9 52 25 '#3DA27A'
 }
 'furnish-houses'={
  Box 13 18 36 22 '#78B4C8'
  Box 9 32 44 17 '#A7D4DF'
  Box 6 27 8 22 '#78B4C8'
  Box 49 27 8 22 '#78B4C8'
  Line 14 50 14 55 '#344A5A' 3
  Line 49 50 49 55 '#344A5A' 3
  Plus 50 13
 }
 'street-spacing'={
  Road 7 9 10 46
  Road 47 9 10 46
  Arrow 20 32 44 32 '#337DB6'
  Arrow 44 32 20 32 '#337DB6'
 }
 'add-street-paths'={
  Road 5 38 54 15
  $p=Pen '#337DB6' 4
  $script:taskGraphics.DrawBezier($p,[single]10,[single]45,[single]47,[single]45,[single]14,[single]12,[single]51,[single]12)
  $p.Dispose()
  Circle 5 40 10 '#3DA27A'
  Circle 46 7 10 '#3DA27A'
  Arrow 38 12 48 12 '#337DB6'
 }
 'outside-streets'={
  Box 7 7 50 50 '#536875'
  Box 20 20 24 24 '#A9C992'
  for($t=14;$t -le 48;$t+=9) {
   Line $t 13 ($t+4) 13 '#F3D16B' 1.7
   Line $t 51 ($t+4) 51 '#F3D16B' 1.7
   Line 13 $t 13 ($t+4) '#F3D16B' 1.7
   Line 51 $t 51 ($t+4) '#F3D16B' 1.7
  }
 }
 'add-edge-street'={
  Road 13 6 16 52
  Line 8 6 8 58 '#86A0B3' 2
  Plus 48 32
 }
}
foreach($entry in $icons.GetEnumerator()) {
 $taskBitmap=[Drawing.Bitmap]::new(128,128,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
 $script:taskGraphics=[Drawing.Graphics]::FromImage($taskBitmap)
 $script:taskGraphics.SmoothingMode=[Drawing.Drawing2D.SmoothingMode]::AntiAlias
 $script:taskGraphics.Clear([Drawing.Color]::Transparent)
 $script:taskGraphics.ScaleTransform(2,2)
 & $entry.Value
 $taskBitmap.Save((Join-Path $OutputDirectory ($entry.Key+'.png')),[Drawing.Imaging.ImageFormat]::Png)
 $script:taskGraphics.Dispose()
 $taskBitmap.Dispose()
}
Write-Output "Generated $($icons.Count) descriptive PNG toolbar icons."
