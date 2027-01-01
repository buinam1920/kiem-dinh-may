param($exe,$out)
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase,UIAutomationClient,UIAutomationTypes
[void][Reflection.Assembly]::LoadFrom($exe)
$app=New-Object Windows.Application
$w=New-Object KiemDinh.MainWindow ''
$bf=[Reflection.BindingFlags]'NonPublic,Instance,Public'
$T=$w.GetType(); $S=$T.GetField('S',$bf).GetValue($w); $go=$T.GetMethod('Go',$bf)
$w.Show()
function Pump($ms){$f=New-Object Windows.Threading.DispatcherFrame;$t=New-Object Windows.Threading.DispatcherTimer;$t.Interval=[TimeSpan]::FromMilliseconds($ms);$t.add_Tick({$t.Stop();$f.Continue=$false}.GetNewClosure());$t.Start();[Windows.Threading.Dispatcher]::PushFrame($f)}
function Snap($n){Pump 700;$r=New-Object Windows.Media.Imaging.RenderTargetBitmap ([int]$w.ActualWidth),([int]$w.ActualHeight),96,96,([Windows.Media.PixelFormats]::Pbgra32);$r.Render($w);$e=New-Object Windows.Media.Imaging.PngBitmapEncoder;$e.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($r));$s=[IO.File]::Create("$out\$n.png");$e.Save($s);$s.Close()}
$S.Scanned=$true;$S.IsLaptop=$true;$S.Title='Laptop thu';$S.Model='Laptop thu'
$go.Invoke($w,@(1)); Snap lap0
[Console]::OutputEncoding=[Text.Encoding]::UTF8
$N=[Reflection.Assembly]::LoadFrom($exe).GetType('KiemDinh.Native'); function pw($a,$f,$p){ $N.GetField('FA').SetValue($null,[byte]$a); $N.GetField('FF').SetValue($null,[byte]$f); $N.GetField('FP').SetValue($null,[byte]$p) }
$S.KindSure=$true;$S.HasBat=$true;$S.Swell=1; $b=$S.C('battery'); $b.Status='Pass'; $b.Head='Pin tốt, còn 95%'
function ports { [void]$w.Dispatcher.BeginInvoke([Action]{ $go.Invoke($w,@(7)) }); Pump 4500 }
function st($ten){ $tr=$T.GetField('tried',$bf).GetValue($w); $l=$T.GetField('lack',$bf).GetValue($w); $c=$S.C('ports'); $c.Status='Pass'; "$ten -> tried=$($tr.Invoke()) charged=$($S.Charged) hoi=[$(if($l){$l.Invoke()})] luu y=[" + (($S.AllFindings() | ? { $_.Limit } | % Title) -join ';') + "]"; $c.Status='None' }
pw 1 0 8; ports; Snap p8; st 'ket 8%'
pw 1 8 8; Pump 2500; pw 1 8 9; Pump 2500; Snap p9; st 'len 9%'
pw 1 0 9; Pump 6500; st 'ngung nap lau'
$S.Charged=$false; $S.C('ports').Extra.Clear(); pw 1 0 70; ports; pw 0 0 70; Pump 2500; pw 1 0 70; Pump 6500; Snap p70; st '70% rut cam khong nap'
$S.Charged=$false; pw 1 8 70; ports; pw 0 0 70; Pump 2500; st '70% dang nap, rut'; pw 1 8 70; Pump 2500; st '  cam lai nap'; pw 0 0 70; Pump 2500; st '  rut lan nua van nho'; pw 1 0 70; Pump 1700; st '  cam lai khong nap, hoi ngay'; Pump 5300; st '  cam lai khong nap'
function chu($r){ $q=New-Object Collections.Queue; $q.Enqueue($r); while($q.Count){ $e=$q.Dequeue(); if($e -is [Windows.Controls.TextBlock] -and $e.Text -match 'pin'){$e.Text}; for($i=0;$i -lt [Windows.Media.VisualTreeHelper]::GetChildrenCount($e);$i++){$q.Enqueue([Windows.Media.VisualTreeHelper]::GetChild($e,$i))} } }
$S.Best=2; pw 1 0 70; ports; 'pin gan chet: ' + ((chu $T.GetField('scroll',$bf).GetValue($w)) -join ' || '); $S.Best=-1
pw 1 8 8; ports; pw 255 255 255; Pump 2500; 'mat tin hieu pin: ' + ((chu $T.GetField('scroll',$bf).GetValue($w)) -join ' || ')
pw 255 255 255; ports; Snap pblind; st 'Windows khong bao'
$S.Charged=$false; $S.IsLaptop=$false; $S.KindSure=$false; pw 1 8 60; ports; Snap punk; st 'chua ro loai may'; $S.IsDesktop=$true; st '  chon may ban'
$S.IsDesktop=$false; $S.Swell=0; pw 255 255 255; ports; $S.IsLaptop=$true; $S.KindSure=$true; st 'chua ro may, khong doc duoc pin, sau do chon laptop'
$S.IsLaptop=$false; $S.IsDesktop=$true; pw 1 8 60; ports; $S.IsDesktop=$false; $S.IsLaptop=$true; st 'bam nham may ban roi sua lai laptop'
$S.IsLaptop=$true; $S.IsDesktop=$false; $S.KindSure=$true; $S.Swell=1; $S.C('ports').Extra.Clear(); foreach($c in $S.Checks){$c.Status='Pass'}; pw 1 8 70; ports; pw 1 0 69; Pump 2000; pw 1 0 68; Pump 2000; $v=$S.Judge(); "pin tut khi cam, da cham tot: $($v.Title) | $($v.Text)"; pw 1 8 68; Pump 2000; pw 1 8 69; Pump 2000; $v=$S.Judge(); "  nap lai: $($v.Title) | $($v.Text)"
$S.C('ports').Extra.Clear(); pw 0 0 30; ports; pw 1 0 30; Pump 5300; "30% cam chua nap, 5 giay: luu loi=$($S.C('ports').Extra.Count)"; Pump 6500; "  12 giay: luu loi=$($S.C('ports').Extra.Count)"; $S.Swell=2; "  pin phong: con khuyen thu sac=$(@($S.AllFindings() | ? { $_.Detail -match 'Thử sạc khác' }).Count)"; $S.Swell=1; $S.C('ports').Extra.Clear(); $S.C('ports').Status='Pass'; pw 0 0 98; ports; pw 1 0 98; Pump 2500; "98% rut cam, nhan dien: $($S.Judge().Text)"
$w.Close()
