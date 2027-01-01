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
$S.Swell=2; $go.Invoke($w,@(1)); Snap lap2
$S.Swell=1; $c=$S.C('ram'); $c.Status='Pass'; $c.Detail='ok'; $c.Past='RAM sai 3 o.'; $go.Invoke($w,@(1)); Snap lap1
$S.HiddenGpu='RTX 3060';$S.HiddenSoft=$true; $go.Invoke($w,@(0)); Snap lapscan

[Console]::OutputEncoding=[Text.Encoding]::UTF8
function Btns($r){ $q=New-Object Collections.Queue; $q.Enqueue($r); while($q.Count){ $e=$q.Dequeue(); if($e -is [Windows.Controls.Button]){$e}; for($i=0;$i -lt [Windows.Media.VisualTreeHelper]::GetChildrenCount($e);$i++){$q.Enqueue([Windows.Media.VisualTreeHelper]::GetChild($e,$i))} } }
function Hit($n){ Pump 200; $b=@(Btns $w | ? { $_.Content -eq $n -and $_.IsEnabled }); if(!$b){"MISS $n";return}; $b[0].RaiseEvent((New-Object Windows.RoutedEventArgs ([Windows.Controls.Primitives.ButtonBase]::ClickEvent))); Pump 500 }
$S.HiddenGpu='';$S.HiddenSoft=$false; $S.IsLaptop=$false; $S.Swell=0; $S.C('ram').Past=''
$go.Invoke($w,@(8)); Hit 'Pin phồng'; "phong: swell=$($S.Swell) fails=$($S.Judge().Fails)"; $go.Invoke($w,@(1)); Snap pcswell
Hit 'Tôi bấm nhầm, pin không phồng'; "go o trang tai: swell=$($S.Swell) body=$($S.C('body').Status) fails=$($S.Judge().Fails)"
$go.Invoke($w,@(8)); Hit 'Pin phồng'; Hit 'Trầy, cấn nhẹ'; "sua o ngoai hinh: swell=$($S.Swell) body=$($S.C('body').Status) fails=$($S.Judge().Fails)"
$S.IsDesktop=$true; $go.Invoke($w,@(8)); Snap pcbody; $S.IsDesktop=$false
$go.Invoke($w,@(3)); Pump 300; $l=$T.GetField('lack',$bf).GetValue($w).Invoke(); "phim: $l"
$S.C('battery').Status='None'; $go.Invoke($w,@(0)); $S.Swell=0; Hit 'Máy bàn, không có pin'; "bam may ban: ban=$($S.Desk) hoi=$($S.AskSwell)"; Snap desk; Hit 'Tôi chọn nhầm, đây là laptop'; Hit 'Pin ổn'; "sua thanh pin on: laptop=$($S.IsLaptop) ban=$($S.Desk) hoi lai=$($S.AskSwell) pin=$($S.C('battery').Status)"; Hit 'Laptop mất pin'; "mat pin: $($S.C('battery').Status) hoi=$($S.AskSwell)"
$S.IsLaptop=$false;$S.Swell=0;$S.C('battery').Status='None';$go.Invoke($w,@(1)); Snap unsure; Hit 'Máy bàn, không có pin'; "xac nhan may ban: swell=$($S.Swell) hoi=$($S.AskSwell) pin=$($S.C('battery').Status) ban=$($S.IsDesktop)"; $S.IsDesktop=$false; $go.Invoke($w,@(8)); Snap unkbody
$S.C('body').Status='None';$S.C('body').Choice='';$S.C('battery').Status='None';$S.C('battery').Choice='';$S.IsDesktop=$S.IsLaptop=$false; $S.Swell=0
$go.Invoke($w,@(8)); Hit 'Pin phồng'; $go.Invoke($w,@(0)); $S.C('battery').Head=''; $go.Invoke($w,@(0)); Snap swscan; [void]$w.Dispatcher.BeginInvoke([Action]{ $go.Invoke($w,@(7)) }); Pump 4000; Snap swport; $go.Invoke($w,@(1)); Hit 'Máy bàn, không có pin'; "phong roi may ban: swell=$($S.Swell) body=$($S.C('body').Status) fails=$($S.Judge().Fails) hoi=$($S.AskSwell)"
$S.C('battery').Status='Warn';$S.C('battery').Choice='';$S.C('battery').Head='Pin chai, còn 70%';$S.IsDesktop=$false;$S.HasBat=$true; $go.Invoke($w,@(0)); Snap ups; Hit 'Laptop'; "UPS chon laptop: laptop=$($S.IsLaptop) hoi=$($S.AskSwell) pin=$($S.C('battery').Status)"; Hit 'Máy bàn, không có pin'; "UPS chon may ban: ban=$($S.Desk) hoi=$($S.AskSwell) pin=$($S.C('battery').Status)"
$S.IsLaptop=$true;$S.IsDesktop=$false;$S.KindSure=$true;$c=$S.C('battery');$c.Status='Pass';$c.Choice='';$c.Head='Pin tốt, còn 100%'; $go.Invoke($w,@(0)); Hit 'Pin tụt nhanh'; Snap batt; "tut nhanh: warns=$($S.Judge().Warns)"; Hit 'Bỏ ghi nhận pin tụt nhanh'; "bo: extra=$($c.Extra.Count)"
$dir=[KiemDinh.Util]::ReportsDir(); $m=[Environment]::MachineName; $m2=$m -replace '\W+','_'; $tk=([DateTime]::UtcNow.AddDays(-400)).Ticks
foreach($n in 901,902,903){ [IO.File]::WriteAllText("$dir\dang-test-${m2}_$n.txt","$m/`nBai$n`n$tk") }
$S.Serial=''; $S.Carry.Clear(); [KiemDinh.Util]::JournalCheck('') | ? { $_.Dev -match '90[123]' } | % { $S.Carry.Add($_) }; $go.Invoke($w,@(0)); Snap two; function cy { ($S.Carry | % { "$($_.Level):$($_.Title)" }) -join ' ; ' }
"dau: $(cy)"; Hit 'Đúng là máy này'; "xac nhan: $(cy)"; Hit 'Máy này, nhưng do tôi tự tắt'; "tu tat: $(cy)"; Hit 'Không phải máy này'; "khong phai: $(cy)"; "file: " + ((dir $dir *90?.txt | % Name) -join ','); Hit 'Lần đó do tôi tự tắt máy, bỏ qua'; "het: $($S.Carry.Count)"; del "$dir\dang-test-${m2}_90?.txt"
$b=$S.C('battery'); $b.Extra.Clear(); $b.Choice=''; $b.Status='Warn'; $S.Swell=1; $S.IsLaptop=$true; $S.IsDesktop=$false; $S.KindSure=$true; $S.HasBat=$true
foreach($h in 'Pin đã chai, còn 70%','Pin có thể đã chết'){ $b.Head=$h; $go.Invoke($w,@(0)); Pump 500; "$h : nut dung thu = " + [bool](@(Btns $w | ? { $_.Content -eq 'Pin tụt nhanh' })) }
Snap dead; [void]$w.Dispatcher.BeginInvoke([Action]{ $go.Invoke($w,@(7)) }); Pump 4000; Snap deadport
$w.Close()
