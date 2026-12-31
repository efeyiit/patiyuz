# Kenar Ada ve MP3 Indirici'yi derler. Ek kurulum gerekmez, Windows'un kendi derleyicisini kullanir.
param([string]$Cikti = "$PSScriptRoot\..")
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"; $md = "$env:WINDIR\System32\WinMetadata"
$projeler = (Resolve-Path "$PSScriptRoot\..\..").Path
$mp3 = (Get-ChildItem -LiteralPath $projeler -Directory -Filter 'MP3 *ndirici').FullName + '\kaynak'

function New-AppIcon($yol, $hex, $kod) {
  $parca = @()
  foreach ($n in 256, 64, 48, 32, 24, 16) {
    $b = New-Object Drawing.Bitmap $n, $n; $g = [Drawing.Graphics]::FromImage($b); $g.SmoothingMode = 'AntiAlias'; $g.ScaleTransform($n / 256, $n / 256)
    $p = New-Object Drawing.Drawing2D.GraphicsPath
    $p.AddArc(12, 12, 110, 110, 180, 90); $p.AddArc(134, 12, 110, 110, 270, 90); $p.AddArc(134, 134, 110, 110, 0, 90); $p.AddArc(12, 134, 110, 110, 90, 90); $p.CloseFigure()
    $g.FillPath((New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml('#3A3D41'))), $p)
    $y = New-Object Drawing.Drawing2D.GraphicsPath
    $y.AddString([string][char]$kod, (New-Object Drawing.FontFamily 'Segoe Fluent Icons'), 0, 140, (New-Object Drawing.PointF 0, 0), [Drawing.StringFormat]::GenericTypographic)
    $r = $y.GetBounds(); $m = New-Object Drawing.Drawing2D.Matrix; $m.Translate(128 - $r.X - $r.Width / 2, 128 - $r.Y - $r.Height / 2); $y.Transform($m)
    $g.FillPath((New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml($hex))), $y); $g.Dispose()
    $s = New-Object IO.MemoryStream; $b.Save($s, [Drawing.Imaging.ImageFormat]::Png); $b.Dispose(); $parca += , @($n, $s.ToArray())
  }
  $w = New-Object IO.BinaryWriter ([IO.File]::Create($yol)); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$parca.Count); $o = 6 + 16 * $parca.Count
  foreach ($q in $parca) { $z = $q[0] % 256; $w.Write([byte]$z); $w.Write([byte]$z); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$q[1].Length); $w.Write([uint32]$o); $o += $q[1].Length }
  foreach ($q in $parca) { $w.Write([byte[]]$q[1]) }; $w.Close()
}

New-AppIcon "$PSScriptRoot\ada.ico" '#ECEEF0' 0xE7A8
New-AppIcon "$mp3\mp3.ico" '#ECEEF0' 0xE8D6
$alet = (Get-ChildItem -LiteralPath $projeler -Directory -Filter 'Alet *').FullName + '\kaynak'
New-AppIcon "$alet\alet.ico" '#ECEEF0' 0xE90F
$ortak = @('/nologo', '/target:winexe', '/platform:x64', '/optimize+', '/codepage:65001', "/lib:$fw\WPF", '/r:PresentationCore.dll', '/r:PresentationFramework.dll', '/r:WindowsBase.dll', '/r:System.Xaml.dll', '/r:UIAutomationTypes.dll', '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll')
$winrt = @("/r:$fw\System.Runtime.dll", "/r:$fw\System.Runtime.InteropServices.WindowsRuntime.dll", "/r:$fw\System.Runtime.WindowsRuntime.dll", "/r:$fw\System.Threading.Tasks.dll", '/r:System.Web.Extensions.dll', '/r:Microsoft.CSharp.dll') +
  ('Foundation', 'Media', 'Graphics', 'Globalization', 'Storage', 'Security', 'Devices' | ForEach-Object { "/r:$md\Windows.$_.winmd" })
& "$fw\csc.exe" $ortak $winrt '/define:ADA' (Get-ChildItem "$PSScriptRoot\dj\*.png" | ForEach-Object { "/resource:$($_.FullName),dj.$($_.Name)" }) "/resource:$alet\alet.py,alet.py" "/win32icon:$PSScriptRoot\ada.ico" "/out:$Cikti\KenarAda.exe" "$PSScriptRoot\Ortak.cs" "$PSScriptRoot\Ada.cs" "$PSScriptRoot\Ust.cs" "$PSScriptRoot\Sivi.cs" "$PSScriptRoot\Yay.cs" "$PSScriptRoot\Alt.cs" "$PSScriptRoot\Cekmece.cs" "$PSScriptRoot\Onizleme.cs" "$PSScriptRoot\Dinleme.cs" "$PSScriptRoot\Kedi.cs" "$PSScriptRoot\Iskelet.cs" "$PSScriptRoot\Gosteri.cs" "$PSScriptRoot\Vurus.cs" "$PSScriptRoot\Panel.cs" "$mp3\Mp3.cs" "$alet\Alet.cs"
& "$fw\csc.exe" $ortak "/win32icon:$mp3\mp3.ico" "/out:$Cikti\MP3Indirici.exe" "$PSScriptRoot\Ortak.cs" "$mp3\Mp3.cs"
& "$fw\csc.exe" $ortak '/r:System.Web.Extensions.dll' '/r:Microsoft.CSharp.dll' "/win32icon:$alet\alet.ico" "/resource:$alet\alet.py,alet.py" '/define:ALET' "/out:$Cikti\AletCantasi.exe" "$PSScriptRoot\Ortak.cs" "$mp3\Mp3.cs" "$alet\Alet.cs"
Get-ChildItem "$Cikti\*.exe" | ForEach-Object { "$($_.Name) $([math]::Round($_.Length/1KB)) KB" }
