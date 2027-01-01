$null=[Reflection.Assembly]::LoadFrom($args[0]); [Console]::OutputEncoding=[Text.Encoding]::UTF8
Add-Type -AssemblyName PresentationFramework,System.Xml.Linq
"---- vong 3"
$carry=[KiemDinh.MainWindow].GetMethod('Carry',[Reflection.BindingFlags]'NonPublic,Static')
function two { ,@((New-Object KiemDinh.Session),(New-Object KiemDinh.Session)) }
$a,$b=(two); $a.C('smart').Status='Fail'; $a.C('smart').Head='hong'; $b.C('smart').Status='Pass'; $carry.Invoke($null,[object[]]@($a.psobject.BaseObject,$b.psobject.BaseObject)); "smart fail->pass: " + $b.C('smart').Shown + " | " + $b.Judge().Title
$a,$b=(two); $a.C('smart').Status='Pass'; $b.C('smart').Extra.Add((New-Object KiemDinh.Finding 'Warn','x','canh bao moi','')); $carry.Invoke($null,[object[]]@($a.psobject.BaseObject,$b.psobject.BaseObject)); "smart pass->khong doc: " + $b.C('smart').Status + " extra=" + $b.C('smart').Extra.Count
function soft($s){ $s.HiddenGpu='RTX 3060'; $s.HiddenSoft=$true; $f=New-Object KiemDinh.Finding 'Warn','Card','Chưa thể test card: RTX 3060','d'; $f.Soft=$true; $s.ScanFindings.Add($f) }
$a,$b=(two); soft $a; $a.Dismiss(); foreach($c in $a.Checks){$c.Status='Pass'}; "bo qua card: " + $a.Judge().Title; soft $b; $carry.Invoke($null,[object[]]@($a.psobject.BaseObject,$b.psobject.BaseObject)); "quet lai sau bo qua: gpu=" + $b.C('gpu').Status + " | " + $b.Judge().Title
$m=[KiemDinh.Scanner].GetMethod('Arc',[Reflection.BindingFlags]'NonPublic,Static'); "arc A770=" + $m.Invoke($null,@('PCI\VEN_8086&DEV_56A0&x')) + " B580=" + $m.Invoke($null,@('PCI\VEN_8086&DEV_E20B')) + " HD620=" + $m.Invoke($null,@('PCI\VEN_8086&DEV_5916')) + " iArc=" + $m.Invoke($null,@('PCI\VEN_8086&DEV_7D55'))
$s=New-Object KiemDinh.Session; $x=New-Object KiemDinh.Ctx; $x.Cancel=$true; [KiemDinh.StressPlan]::RunOne($s,'cpu',3,$x); "dung cpu: " + $s.C('cpu').Status + " " + $s.C('cpu').Detail

"---- vong 4"
function rel($bus,$media,$w,$re,$wr){ $d=New-Object KiemDinh.DiskInfo; $d.Bus=$bus; $d.Media=$media; "rel bus$bus m$media wear=$w re=$re wr=$wr -> " + [KiemDinh.Scanner]::Reliability($d,$w,$re,$wr,500) + " nowear=" + $d.NoWear + " | " + $d.SmartText }
rel 11 4 0 0 0; rel 11 4 0 12 0; rel 11 4 $null 12 $null; rel 11 4 $null 0 0; rel 11 4 30 0 0; rel 11 4 85 0 0; rel 17 4 0 0 0; rel 8 4 0 0 0; rel 11 3 $null 0 0; rel 11 3 $null $null $null; rel 11 3 $null $null 2
$doCarry={ param($a,$b) $carry.Invoke($null,[object[]]@($a.psobject.BaseObject,$b.psobject.BaseObject)) }
$a,$b=(two); foreach($z in $a,$b){ $z.Specs.Add((New-Object KiemDinh.Row 'CPU','i7')) }; $a.C('match').Status='Pass'; & $doCarry $a $b; "cau hinh nhu cu: match=" + $b.C('match').Status
$a,$b=(two); $a.Specs.Add((New-Object KiemDinh.Row 'CPU','i7')); $b.Specs.Add((New-Object KiemDinh.Row 'CPU','i5')); $a.C('match').Status='Pass'; & $doCarry $a $b; "cau hinh doi: match=" + $b.C('match').Status
$a,$b=(two); $g=New-Object KiemDinh.GpuAdapter; $g.Name='RTX 3060'; $g.Vendor=0x10DE; $g.Dedicated=6GB; $a.Gpus.Add($g); & $doCarry $a $b; $e=New-Object KiemDinh.Session; & $doCarry $b $e; "card mat, quet 2 lan: " + $e.ScanFindings.Count + " " + $e.ScanFindings[0].Title
$s=New-Object KiemDinh.Session; "hoi pin khi chua ro: " + $s.AskSwell; $s.IsDesktop=$true; "may ban: " + $s.AskSwell; $s.IsLaptop=$true; "laptop: " + $s.AskSwell
$s=New-Object KiemDinh.Session; foreach($c in $s.Checks){$c.Status='Pass'}; $f=New-Object KiemDinh.Finding 'Info','RAM','Mới kiểm được 30% RAM','d'; $f.Limit=$true; $s.C('ram').Extra.Add($f); "ram it: " + $s.Judge().Title + " | " + $s.Judge().Text

"---- vong 5"
function fd($lv,$cat,$title,$own){ $f=New-Object KiemDinh.Finding $lv,$cat,$title,'d'; $f.Own=$own; $f }
$a,$b=(two); $a.ScanFindings.Add((fd 'Warn' 'Nguồn gốc' 'cty' $true)); & $doCarry $a $b; "cong ty, lan sau khong hoi duoc: " + $b.Judge().Title
$a,$b=(two); $a.ScanFindings.Add((fd 'Warn' 'Nguồn gốc' 'cty' $true)); $b.OwnOk=$true; & $doCarry $a $b; "cong ty, lan sau da go: " + $b.Judge().Title
$a,$b=(two); $a.ScanFindings.Add((fd 'Fail' 'Lịch sử lỗi' 'Windows đã ghi 3 lỗi phần cứng nặng' $false)); & $doCarry $a $b; $b2=New-Object KiemDinh.Session; $b2.ScanFindings.Add((fd 'Fail' 'Lịch sử lỗi' 'Windows đã ghi 4 lỗi phần cứng nặng' $false)); & $doCarry $b $b2; "WHEA giu, khong trung: " + $b.Judge().Title + " n=" + $b2.ScanFindings.Count
$a,$b=(two); $a.ScanFindings.Add((fd 'Fail' 'Card đồ họa' 'Card đồ họa báo lỗi 43: RTX' $false)); $b.Gpus.Add($g); & $doCarry $a $b; "loi 43 roi chay lai: " + $b.ScanFindings[0].Level + " " + $b.ScanFindings[0].Title
$m=[KiemDinh.Scanner].GetMethod('Discrete',[Reflection.BindingFlags]'NonPublic,Static'); "AMD: " + (@('AMD Radeon Pro 5500M','Radeon Pro W6600','Radeon RX 6600M','AMD Radeon(TM) Graphics','AMD Radeon 780M Graphics') | % { $m.Invoke($null,[object[]]@([string]$_.psobject.BaseObject)) })
$x=New-Object KiemDinh.Ctx; $dl=New-Object 'Collections.Generic.List[KiemDinh.DiskInfo]'; $d=New-Object KiemDinh.DiskInfo; $d.Model='O la'; $dl.Add($d); $r=[KiemDinh.Stress]::Disk($x,2,$dl); "o size 0: " + $r.Status + " " + $r.Detail
$s=New-Object KiemDinh.Session; [KiemDinh.Scanner]::BatteryXml($s,[Xml.Linq.XDocument]::Parse("<BatteryReport xmlns='http://schemas.microsoft.com/battery/2012'><Batteries><Battery><Id>A</Id><DesignCapacity>50000</DesignCapacity><FullChargeCapacity>50000</FullChargeCapacity><CycleCount>0</CycleCount></Battery></Batteries></BatteryReport>")); "pin y nhu moi: " + $s.C('battery').Status + " " + $s.C('battery').Detail

"---- vong 6"
function card($n,$dev){ $g=New-Object KiemDinh.GpuAdapter; $g.Name=$n; $g.Vendor=0x10DE; $g.Device=$dev; $g.Dedicated=6GB; $g }
function e43($n,$dev){ $f=fd 'Fail' 'Card đồ họa' "Card đồ họa báo lỗi 43: $n" $false; $f.Dev=$dev; $f }
$a,$b=(two); $a.ScanFindings.Add((e43 'RTX A' 'VEN_10DE&DEV_2520')); $b.Gpus.Add((card 'RTX B' 0x2482)); & $doCarry $a $b; "loi 43, card KHAC chay: " + $b.Judge().Title
$a,$b=(two); $a.ScanFindings.Add((e43 'RTX A' 'VEN_10DE&DEV_2520')); $b.Gpus.Add((card 'RTX A' 0x2520)); & $doCarry $a $b; "loi 43, chinh card do chay lai: " + $b.ScanFindings[0].Level
$a,$b=(two); $a.Serial='S1'; $a.Carry.Add((fd 'Fail' 'Sập máy' 'Máy tự tắt' $false)); & $doCarry $a $b; "sap may, lan sau mat serial: " + $b.Judge().Title + " serial=" + $b.Serial
$a,$b=(two); $a.ScanFindings.Add((fd 'Fail' 'Lịch sử lỗi' 'Card đồ họa đã treo 3 đợt' $false)); $b.ScanFindings.Add((fd 'Warn' 'Lịch sử lỗi' 'Card đồ họa đã treo 1 đợt' $false)); & $doCarry $a $b; "treo 3 -> 1: " + $b.ScanFindings.Count + " " + $b.ScanFindings[0].Level + " " + $b.ScanFindings[0].Title
$a,$b=(two); $a.ScanFindings.Add((fd 'Warn' 'Lịch sử lỗi' 'Có 2 lần màn hình xanh' $false)); $a.ScanFindings.Add((fd 'Warn' 'Card đồ họa' 'Chưa thể test card: X' $false)); & $doCarry $a $b; "xoa log giu, card da bat thi bo: " + ($b.ScanFindings | % { $_.Title })
$a,$b=(two); $a.IsLaptop=$true; & $doCarry $a $b; "giu loai may: " + $b.IsLaptop
$s=New-Object KiemDinh.Session; foreach($c in $s.Checks){$c.Status='Pass'}; $f=fd 'Info' 'Nguồn gốc' 'Không kiểm được máy có thuộc công ty không' $false; $f.Limit=$true; $s.ScanFindings.Add($f); "khong hoi duoc chu: " + $s.Judge().Title + " | " + $s.Judge().Text
$u=[KiemDinh.MainWindow].GetMethod('UsbNow',[Reflection.BindingFlags]'NonPublic,Static'); $n=$u.Invoke($null,$null); "usb thay: " + $n.Count; [KiemDinh.Scanner]::FakeNoWmi=$true; "usb khi WMI hong: " + ($null -eq $u.Invoke($null,$null)); [KiemDinh.Scanner]::FakeNoWmi=$false
"card that: " + ([KiemDinh.Gpu].GetMethod('List',[Reflection.BindingFlags]'NonPublic,Public,Static').Invoke($null,$null) | % { $_.Name + ' ' + $_.Dev })

"---- vong 7"
function ssd($model,$attrs){ $t=New-Object byte[] 512; $i=0; foreach($a in $attrs){ $p=2+12*$i; $t[$p]=$a[0]; $t[$p+3]=$a[2]; [BitConverter]::GetBytes([uint32]$a[1]).CopyTo($t,$p+5); $i++ }; $d=New-Object KiemDinh.DiskInfo; $d.Media=4; $d.Model=$model; "$model -> " + [KiemDinh.Scanner]::ParseAta($t,$d) + " | " + $d.SmartText }
ssd 'WDC WDS500G2B0A' @(@(5,0,100),@(0xE9,5000,100)); ssd 'INTEL SSDSC2KW512G8' @(@(5,0,100),@(0xE9,0,15)); ssd 'Samsung SSD 860 EVO 500GB' @(@(5,0,100),@(0xB1,40,93),@(0xCA,0,100)); ssd 'CT500MX500SSD1' @(@(5,0,100),@(0xCA,90,10)); ssd 'KINGSTON SA400S37240G' @(@(5,0,100),@(0xE7,60,60)); ssd 'XYZ SSD' @(@(5,0,100),@(0xE7,40,100))
function smart($s,$st,$head){ $s.C('smart').Status=$st; $s.C('smart').Head=$head; $s.C('smart').Detail='d' }
$a,$b=(two); smart $a 'Warn' 'Ổ cứng có cảnh báo'; smart $b 'Pass' 'Ổ cứng khỏe'; & $doCarry $a $b; $e=New-Object KiemDinh.Session; smart $e 'Pass' 'Ổ cứng khỏe'; & $doCarry $b $e; "smart warn->pass->pass: extra=" + $e.C('smart').Extra.Count + " " + $e.C('smart').Extra[0].Title
$a,$b=(two); smart $a 'Warn' 'Không rõ độ hao mòn của ổ cứng'; smart $b 'Pass' 'Ổ cứng khỏe'; & $doCarry $a $b; "khong ro -> doc duoc: extra=" + $b.C('smart').Extra.Count
$a,$b=(two); smart $a 'Warn' 'Ổ cứng có cảnh báo'; & $doCarry $a $b; "warn -> khong doc duoc: " + $b.C('smart').Status + " extra=" + $b.C('smart').Extra.Count
$a,$b=(two); $a.C('battery').Status='Warn'; $a.C('battery').Head='Pin yếu, tụt nhanh'; $b.C('battery').Status='Pass'; $b.C('battery').Head='Pin tốt, còn 100%'; & $doCarry $a $b; "pin yeu -> may noi tot: extra=" + $b.C('battery').Extra.Count
$a,$b=(two); $a.ScanFindings.Add((fd 'Warn' 'Lịch sử lỗi' 'Có 2 lần màn hình xanh' $false)); $b.ScanFindings.Add((fd 'Pass' 'Lịch sử lỗi' 'Nhật ký Windows sạch' $false)); & $doCarry $a $b; "nhat ky: " + ($b.ScanFindings | % { $_.Title })
$a,$b=(two); $a.ScanFindings.Add((fd 'Warn' 'Ổ cứng' 'Ổ cứng phản hồi bất thường: 870' $false)); $b.ScanFindings.Add((fd 'Warn' 'Ổ cứng' 'Ổ cứng phản hồi bất thường: 860' $false)); & $doCarry $a $b; "hai o khac ten: " + $b.ScanFindings.Count

"---- vong 8"
ssd 'Samsung SSD 860 EVO 500GB' @(,@(0xB1,40,93))
$s=New-Object KiemDinh.Session; $c=$s.C('cpu'); $c.Status='Pass'; $c.Extra.Add((fd 'Warn' 'Nhiệt độ' 'CPU nóng tới 96°C' $false)); $x=New-Object KiemDinh.Ctx; [KiemDinh.StressPlan]::RunOne($s,'cpu',3,$x); [KiemDinh.StressPlan]::RunOne($s,'cpu',3,$x); "chay lai 2 lan: $($c.Status) " + (($c.Extra | % Title) -join ' ; ') + ' | warns=' + $s.Judge().Warns
$x.Cancel=$true; [KiemDinh.StressPlan]::RunOne($s,'cpu',3,$x); "bam dung: $($c.Status) " + (($c.Extra | % Title) -join ' ; ')
$s=New-Object KiemDinh.Session; $c=$s.C('ram'); $c.Status='Warn'; $c.Detail='cham'; $a1=$c.Aged(); "warn khong tieu de: " + $a1[0].Title; $c.AddAged($a1); "van warn thi khong trung: " + $c.Extra.Count; $c.Status='Pass'; $c.AddAged($a1); "pass: " + $c.Extra.Count
$a,$b=(two); $a.C('battery').Status='NA'; $a.C('battery').Choice='Máy bàn, không có pin'; $a.IsDesktop=$true; $b.IsLaptop=$true;$b.KindSure=$true;$b.HasBat=$true; & $doCarry $a $b; "tung chon may ban, gio co pin: pin=$($b.C('battery').Status) hoi=$($b.AskSwell) laptop=$($b.IsLaptop)"
$a,$b=(two); $a.C('battery').Status='NA'; $a.C('battery').Choice='x'; $a.IsDesktop=$true; & $doCarry $a $b; "tung chon may ban, van khong ro: pin=$($b.C('battery').Status) ban=$($b.Desk)"
$a,$b=(two); $a.C('battery').Status='NA'; $a.IsDesktop=$true;$a.KindSure=$true; $b.HasBat=$true; $b.C('battery').Status='Warn'; $b.C('battery').Head='Pin chai'; & $doCarry $a $b; "may ban, cam UPS: pin=$($b.C('battery').Status) ban=$($b.Desk) hoi=$($b.AskSwell) sure=$($b.KindSure)"
$a,$b=(two); $a.HasBat=$b.HasBat=$true; $a.C('battery').Status='NA'; $a.C('battery').Choice='x'; $a.IsDesktop=$true; $b.C('battery').Status='Warn'; $b.C('battery').Head='Pin chai'; & $doCarry $a $b; "UPS da tra loi may ban, quet lai: pin=$($b.C('battery').Status) ban=$($b.Desk) extra=$($b.C('battery').Extra.Count)"
$a,$b=(two); $a.Gpus.Add((card 'RTX A' 1)); $a.C('gpu').Status='Pass'; $a.C('gpu').Extra.Add((fd 'Warn' 'Nhiệt độ' 'Card nóng tới 92°C' $false)); $a.C('gpu').Extra.Add((fd 'Warn' 'Card đồ họa' 'Card rời biến mất giữa chừng: RTX A' $false)); & $doCarry $a $b; "mat card: gpu=$($b.C('gpu').Status) " + (($b.C('gpu').Extra | % Title) -join ' ; ') + " | scan=" + ($b.ScanFindings | % Title)
$s=New-Object KiemDinh.Session; foreach($c in $s.Checks){$c.Status='Pass'}; foreach($k in 'vram','gpu'){ $f=fd 'Info' 'Card tích hợp' 'Chưa test được card tích hợp Intel' $false; $f.Limit=$true; $s.C($k).Extra.Add($f) }; $s.Judge().Text
function cr($lv,$dev,$soft){ $f=fd $lv 'Sập máy' "$lv $dev" $false; $f.Dev=$dev; $f.Soft=$soft; $f }
$a,$b=(two); $a.Serial='S1'; $a.Carry.Add((cr 'Fail' 'f1' $false)); $b.Carry.Add((cr 'Warn' 'f1' $true)); & $doCarry $a $b; "chac roi mat serial: $($b.Carry.Count) $($b.Carry[0].Level) $($b.Serial)"
$a,$b=(two); $a.Carry.Add((cr 'Warn' 'f1' $true)); $b.Serial='S2'; & $doCarry $a $b; "co the, gio ro la may khac: $($b.Carry.Count)"
$m=[KiemDinh.Scanner].GetMethod('Battery',[Reflection.BindingFlags]'NonPublic,Static',$null,[Type[]]@([KiemDinh.Session]),$null); $s=New-Object KiemDinh.Session; $s.IsLaptop=$true; $m.Invoke($null,@($s.psobject.BaseObject)); "laptop that khong pin: $($s.C('battery').Status) $($s.C('battery').Head)"
$m=[KiemDinh.Scanner].GetMethod('Ram',[Reflection.BindingFlags]'NonPublic,Static'); [KiemDinh.Scanner]::FakeNoWmi=$true; $s=New-Object KiemDinh.Session; $m.Invoke($null,@($s.psobject.BaseObject)); [KiemDinh.Scanner]::FakeNoWmi=$false; "ram mat WMI: " + $s.Specs[0].V

"---- vong 9"
function ram($all,$use,$stick,$gpus){ $s=New-Object KiemDinh.Session; $s.RamAll=$all*1GB;$s.RamUse=$use*1GB;$s.RamStick=$stick*1GB; $s.Specs.Add((New-Object KiemDinh.Row 'RAM','x')); foreach($g in $gpus){ $z=New-Object KiemDinh.GpuAdapter; $z.Name='g'; $z.Uma=$g[0]; $z.Dedicated=[uint64]($g[1]*1GB); $s.Gpus.Add($z) }; [KiemDinh.Scanner]::RamCheck($s); "ram $all/$use/$stick -> $($s.Specs[0].V) | $(if($s.ScanFindings.Count){$s.ScanFindings[0].Title}else{'khong bao'})" }
$i=@(1,0.125); $d=@(0,6)
ram 16 7.9 8 @($i,$d); ram 16 15.8 8 @(,$i); ram 32 27.6 4 @(,@(1,4)); ram 16 11.7 4 @(,@(1,4)); ram 16 13.7 2 @(,@(1,2)); ram 16 7.4 8 @(,@(1,0.5)); ram 16 11.7 4 @(,@(-1,4)); ram 16 7.9 8 @()
foreach($q in 'To be filled by O.E.M.','System Serial Number','Default string','00000000','0123456789','None','','PF2X9K1Z','9S717K412ZK7','5CD1234ABC'){ "serial '$q' -> '" + [KiemDinh.Util]::Known($q) + "'" }
$s=New-Object KiemDinh.Session; foreach($c in $s.Checks){$c.Status='Pass'}; $s.Swell=2; $s.C('body').Status='Fail'; $s.C('body').Choice='Pin phồng'; $s.C('body').Head='Ngoại hình: pin phồng'; "phong: " + $s.Judge().Text + ' | ' + (($s.AllFindings() | ? Level -eq 'Fail') | % { $_.Title + ' - ' + $_.Detail })
$a,$b=(two); $a.Gpus.Add((card 'RTX A' 1)); $f=fd 'Warn' 'Card đồ họa' 'Card rời biến mất giữa chừng: RTX A' $false; $f.Keep=$true; $a.ScanFindings.Add($f); & $doCarry $a $b; "card chap chon: " + $b.ScanFindings.Count


"---- vong 10"
ssd 'KINGSTON SA400S37240G' @(@(0xE7,90,90),@(0xC4,0,100),@(0xBB,0,100)); ssd 'KINGSTON SA400S37240G' @(@(0xE7,90,90),@(0xC4,0,100),@(0xBB,3,100)); ssd 'Samsung SSD 860' @(,@(0xB1,90,10))
function hd($s,$m,$bus){ $d=New-Object KiemDinh.DiskInfo; $d.Model=$m; $d.Bus=$bus; $d.Size=1e12; $s.Disks.Add($d) }
$a,$b=(two); hd $a 'SSD A' 17; hd $a 'HDD B' 11; hd $b 'SSD A' 17; & $doCarry $a $b; "mat o: " + (($b.ScanFindings | % Title) -join ';'); $e=New-Object KiemDinh.Session; hd $e 'SSD A' 17; & $doCarry $b $e; "quet them: " + $e.ScanFindings.Count
$a,$b=(two); hd $a 'SSD A' 11; hd $a 'SSD A' 11; hd $b 'SSD A' 11; & $doCarry $a $b; "mat 1 trong 2 o cung ten: " + $b.ScanFindings.Count
$a,$b=(two); hd $a 'SSD A' 11; & $doCarry $a $b; "khong doc duoc o nao: " + $b.ScanFindings.Count
$a,$b=(two); hd $a 'SSD A' 11; hd $a 'USB' 7; hd $b 'SSD A' 11; & $doCarry $a $b; "rut USB: " + $b.ScanFindings.Count
$s=New-Object KiemDinh.Session; [KiemDinh.Scanner]::BatteryXml($s,[Xml.Linq.XDocument]::Parse("<BatteryReport xmlns='http://schemas.microsoft.com/battery/2012'><Batteries><Battery><Id>A</Id><DesignCapacity>50000</DesignCapacity><FullChargeCapacity>50000</FullChargeCapacity><CycleCount>0</CycleCount></Battery></Batteries></BatteryReport>")); $c=$s.C('battery'); "pin: " + $s.Say($c); $s.Swell=2; "pin phong: " + $s.Say($c) + " | co 'rut sac': " + [bool](($s.AllFindings() | % Detail) -match 'Rút sạc dùng')
$a,$b=(two); $a.IsDesktop=$true; $a.HasBat=$b.HasBat=$true; $a.C('battery').Status='NA'; $a.C('battery').Choice='x'; $b.Specs.Add((New-Object KiemDinh.Row 'Pin','con 80%')); & $doCarry $a $b; "UPS quet lai con dong pin: " + @($b.Specs | ? K -eq 'Pin').Count


"---- vong 11"
rel 11 4 95 $null 0; rel 11 4 50 $null 0; rel 17 4 95 $null $null; rel 11 4 95 0 0
$a,$b=(two); hd $a 'A' 17; hd $a 'B' 11; & $doCarry $a $b; $e=New-Object KiemDinh.Session; hd $e 'A' 17; & $doCarry $b $e; "A+B, rong, A: " + (($e.ScanFindings | % Title) -join ';')
$a,$b=(two); hd $a 'A' 17; & $doCarry $a $b; $e=New-Object KiemDinh.Session; hd $e 'A' 17; & $doCarry $b $e; "A, rong, A: " + $e.ScanFindings.Count
$a,$b=(two); 1,2 | % { $a.Gpus.Add((card 'RTX A' 1)) }; $b.Gpus.Add((card 'RTX A' 1)); & $doCarry $a $b; "mat 1 trong 2 card: " + (($b.ScanFindings | % Title) -join ';')
$a,$b=(two); $a.Carry.Add((cr 'Fail' 'C:\x\dang-test-M_S1.txt' $false)); $b.Serial='SER1'; $b.Carry.Add((cr 'Fail' 'C:\x\sap-may-M_S1.txt' $false)); & $doCarry $a $b; "mot lan sap, hai ten file: $($b.Carry.Count) $($b.Carry[0].Dev)"
$m=[KiemDinh.Scanner].GetMethod('Discrete',[Reflection.BindingFlags]'NonPublic,Static'); "Vega: " + (@('AMD Radeon(TM) RX Vega 10 Graphics','AMD Radeon RX Vega 8 Graphics','Radeon RX Vega 56','Radeon RX Vega 64','Radeon RX 6600M','Radeon RX Vega') | % { $m.Invoke($null,[object[]]@([string]$_)) })
$a,$b=(two); $a.C('battery').Status='Pass'; $a.C('battery').Head='Pin tốt'; $a.C('battery').Extra.Add((fd 'Warn' 'Pin' 'Pin tụt nhanh khi dùng thử' $false)); $b.C('battery').Status='Pass'; $b.C('battery').Head='Pin tốt'; & $doCarry $a $b; "pin tut nhanh, quet lai: " + (($b.C('battery').Extra | % Title) -join ';')

"---- vong 12"
"card: " + (@('AMD Radeon 530','AMD Radeon(TM) 520','AMD Radeon 540X Series','Radeon RX550/550 Series','AMD FirePro W5170M','Radeon 625','AMD Radeon 610M','AMD Radeon 660M','AMD Radeon 780M Graphics','AMD Radeon(TM) Graphics','AMD Radeon(TM) Vega 8 Graphics') | % { "$_=" + $m.Invoke($null,[object[]]@([string]$_)) })
$s=New-Object KiemDinh.Session; foreach($c in $s.Checks){$c.Status='Pass'}; "du: " + $s.Judge().Text; $c=$s.C('smart'); $c.Status='Warn'; $c.Choice='Không xem được'; $c.Head='Chưa xác minh được sức khỏe ổ cứng'; "khong xem duoc o: " + $s.Judge().Title + ' | ' + $s.Judge().Text
$s=New-Object KiemDinh.Session; $c=$s.C('battery'); $c.Status='Pass'; $c.Head='Pin tốt, còn 100%'; "pin: $($c.Shown) $($c.Title)"; $c.Extra.Add((fd 'Warn' 'Pin' 'Pin tụt nhanh khi dùng thử' $false)); "pin tut: $($c.Shown) $($c.Title)"
[KiemDinh.Scanner]::FakeNoWmi=$true; "card khi WMI hong: " + [KiemDinh.Gpu].GetMethod('List',[Reflection.BindingFlags]'NonPublic,Public,Static').Invoke($null,$null).Count; [KiemDinh.Scanner]::FakeNoWmi=$false

"---- vong 13"
"card cu: " + (@('AMD Radeon R5 Graphics','AMD Radeon(TM) R7 Graphics','AMD Radeon HD 8610G','AMD Radeon R9 M370X','AMD Radeon R7 M260','AMD Radeon HD 7670M','AMD Radeon R7 200 Series') | % { "$_=" + $m.Invoke($null,[object[]]@([string]$_)) })
$s=New-Object KiemDinh.Session; foreach($c in $s.Checks){$c.Status='Pass'}; $s.C('smart').Status='None'; $s.C('disk').Status='None'; "khong Admin: " + $s.Judge().Title + ' | ' + $s.Judge().Text
$s=New-Object KiemDinh.Session; $c=$s.C('battery'); $c.Detail='do duoc.'; $c.Hint='Rut sac.'; "chua ro loai: " + $s.Say($c); $s.IsLaptop=$true; "laptop: " + $s.Say($c)
$s=New-Object KiemDinh.Session; $z=New-Object KiemDinh.GpuAdapter; $z.Name='Intel Mat Tich'; $z.Uma=1; $s.Gpus.Add($z); $x=New-Object KiemDinh.Ctx; $o=[KiemDinh.Gpu]::RunAll($x,3,'gpu',$s); "card tich hop mat: $($o.Status) " + (($o.Extra | % { "$($_.Title) limit=$($_.Limit)" }) -join ';')

"---- vong 14"
ssd 'Samsung SSD 860' @(@(5,0,100),@(0xC6,0,100),@(0xBB,4,100),@(0xB1,40,95)); ssd 'XYZ SSD' @(@(5,0,100),@(0xC6,0,100),@(0xBB,4,100)); ssd 'Samsung SSD 860' @(@(5,0,100),@(0xC6,0,100),@(0xBB,0,100),@(0xB1,40,95))
function mkgpu($n,$uma){ $z=New-Object KiemDinh.GpuAdapter; $z.Name=$n; $z.Uma=$uma; $z }
$a,$b=(two); $a.Gpus.Add((mkgpu 'Intel' 1)); $a.Gpus.Add((mkgpu 'RTX' 0)); $b.Gpus.Add((mkgpu 'RTX' 0)); & $doCarry $a $b; "iGPU mat sau quet lai: " + (($b.ScanFindings | % { "$($_.Title) limit=$($_.Limit)" }) -join ';')
$e=New-Object KiemDinh.Session; $e.Gpus.Add((mkgpu 'RTX' 0)); & $doCarry $b $e; "quet them: " + $e.ScanFindings.Count; $f=New-Object KiemDinh.Session; $f.Gpus.Add((mkgpu 'RTX' 0)); $f.Gpus.Add((mkgpu 'Intel' 1)); & $doCarry $e $f; "iGPU tro lai: " + $f.ScanFindings.Count
function good($st,$head,$extra){ $a,$b=(two); hd $a 'A' 17; hd $b 'A' 17; $c=$a.C('smart'); $c.Status='Pass'; $c.Choice='Mọi ổ đều Good'; $c.Head='Ổ cứng khỏe'; $n=$b.C('smart'); $n.Status=$st; $n.Head=$head; if($extra){ $n.Extra.Add((fd 'Warn' 'S' $extra $false)) }; & $doCarry $a $b; $r=$b.C('smart'); "Good, roi [$st $head $extra] -> $($r.Status) $($r.Head) | $($r.Choice) | extra=" + (($r.Extra | % Title) -join ';') + " past=$($r.Past)" }
good 'None' 'Chưa đọc được hết' 'Không rõ độ hao mòn của ổ cứng'; good 'Warn' 'Không rõ độ hao mòn của ổ cứng' ''; good 'Warn' 'Ổ cứng có cảnh báo' ''; good 'Fail' 'Ổ cứng sắp hỏng' ''; good 'None' 'x' 'Ổ cứng đã hao mòn'
$s=New-Object KiemDinh.Session; $c=$s.C('smart'); $c.Status='Pass'; $c.Head='Ổ cứng khỏe'; $c.Extra.Add((fd 'Warn' 'S' 'Ổ cứng đã hao mòn' $false)); "tieu de: " + $c.Title
$x=New-Object KiemDinh.Ctx; $x.Cancel=$true; $s=New-Object KiemDinh.Session; $o=[KiemDinh.Gpu]::RunAll($x,3,'gpu',$s); "dung: $($o.Status) $($o.Detail)"

"---- vong 15"
$a,$b=(two); $a.Gpus.Add((mkgpu 'RTX' 0)); $a.C('gpu').Status='Pass'; $a.C('vram').Status='Pass'; $b.HiddenGpu='RTX'; & $doCarry $a $b; "RTX bi tat: gpu=$($b.C('gpu').Status) vram=$($b.C('vram').Status)"
$a,$b=(two); foreach($n in 'RTX','Intel'){ $a.Gpus.Add((mkgpu $n 0)) }; foreach($n in 'Intel','RTX'){ $b.Gpus.Add((mkgpu $n 0)) }; $a.C('gpu').Status='Pass'; & $doCarry $a $b; "doi thu tu card: gpu=" + $b.C('gpu').Status
function dsk($m){ $d=New-Object KiemDinh.DiskInfo; $d.Model=$m; $d.Size=5; $d }
$a,$b=(two); $a.Disks.Add((dsk 'A')); $a.Disks.Add((dsk 'B')); $b.Disks.Add((dsk 'B')); $b.Disks.Add((dsk 'A')); $a.C('disk').Status='Pass'; & $doCarry $a $b; "doi thu tu o: disk=" + $b.C('disk').Status
$a,$b=(two); $a.Gpus.Add((mkgpu 'Intel' 1)); $a.Late='RTX'; $x=New-Object KiemDinh.Ctx; $o=[KiemDinh.Gpu]::RunAll($x,3,'gpu',$a); "card muon, chay lai: $($o.Status) $($o.Detail)"
$b.Gpus.Add((mkgpu 'Intel' 1)); & $doCarry $a $b; "quet lai khong thay: " + (($b.ScanFindings | % Title) -join ';') + " late=[$($b.Late)]"; $e=New-Object KiemDinh.Session; $e.Gpus.Add((mkgpu 'Intel' 1)); & $doCarry $b $e; "quet them: " + $e.ScanFindings.Count
$b=New-Object KiemDinh.Session; $b.Gpus.Add((mkgpu 'Intel' 1)); $b.Gpus.Add((mkgpu 'RTX' 0)); $a.C('vram').Status='Pass'; & $doCarry $a $b; "quet lai thay: n=" + $b.ScanFindings.Count + " vram=" + $b.C('vram').Status
rel 17 4 5 0 $null

"---- vong 16"
function pin2($p){ $s=New-Object KiemDinh.Session; $x="<R><Batteries>"; foreach($v in $p){ $x+="<Battery><DesignCapacity>50000</DesignCapacity><FullChargeCapacity>$v</FullChargeCapacity><CycleCount>9</CycleCount></Battery>" }; try { [KiemDinh.Scanner]::BatteryXml($s,[Xml.Linq.XDocument]::Parse($x+"</Batteries></R>")) } catch { "pin $p loi: " + $_.Exception.InnerException.Message; return }; $c=$s.C('battery'); "pin [$p] -> $($c.Status) | $($c.Head) | $($c.Detail) | $($c.Hint)" }
pin2 @(22500,0); pin2 @(0,48000); pin2 @(0,0); pin2 @(48000,47000)
$d=New-Object KiemDinh.DiskInfo; $d.Media=3; $d.Bus=11; "HDD wear rac: " + [KiemDinh.Scanner]::Reliability($d,90,0,0,5) + " worn=" + $d.Worn
$s=New-Object KiemDinh.Session; $c=$s.C('smart'); $c.Status='Pass'; $c.Head='Ổ cứng khỏe'; $c.Past='hong cu'; "tung loi: " + $c.Title + " | " + $s.Judge().Title
$a,$b=(two); foreach($n in 'X','Y'){ $a.Specs.Add((New-Object KiemDinh.Row 'Card',$n)) }; foreach($n in 'Y','X'){ $b.Specs.Add((New-Object KiemDinh.Row 'Card',$n)) }; $a.C('match').Status='Pass'; & $doCarry $a $b; "doi thu tu cau hinh: match=" + $b.C('match').Status
$l=[KiemDinh.Gpu]::List(); "card: " + (($l | % { "$($_.Name) uma=$($_.Uma) slot=$($_.Slot)" }) -join ';')
$g=$l[0].psobject.BaseObject; $bad=New-Object KiemDinh.GpuAdapter; $bad.Name='ma'; $bad.LuidLo=12345; try { $q=New-Object KiemDinh.Gpu $bad; "SAI: mo duoc card la" } catch { "card la: " + $_.Exception.InnerException.Message }

"---- vong 17"
function bat3($p){ $s=New-Object KiemDinh.Session; $x="<R><Batteries>"; foreach($v in $p){ $x+="<Battery><DesignCapacity>$($v[0])</DesignCapacity><FullChargeCapacity>$($v[1])</FullChargeCapacity><CycleCount>9</CycleCount></Battery>" }; $s.IsLaptop=$true; $s.KindSure=$true; $s.HasBat=$true; [KiemDinh.Scanner]::BatteryXml($s,[Xml.Linq.XDocument]::Parse($x+"</Batteries></R>")); $s }
function shb($t,$s){ $c=$s.C('battery'); "$t -> $($c.Status) $($c.Head) | " + (($c.Extra | % { "$($_.Level) $($_.Title)" }) -join ';') }
$one=bat3 @(,@(50000,48000)); $two=bat3 @(@(50000,48000),@(0,0)); shb 'hai vien, mot an' $two; & $doCarry $one $two; shb 'truoc Pin tot, sau thieu 1 vien' $two
$two=bat3 @(@(50000,48000),@(50000,0)); shb 'hai vien, mot chet' $two
$w1=bat3 @(,@(50000,25000)); $two=bat3 @(@(50000,48000),@(0,0)); & $doCarry $w1 $two; shb 'truoc chai, sau thieu' $two
$u=bat3 @(@(50000,48000),@(0,0)); $c=$u.C('battery'); $c.Status='Pass'; $c.Head=$c.Choice='Pin ổn'; $two=bat3 @(@(50000,48000),@(0,0)); & $doCarry $u $two; shb 'tu cham Pin on, quet lai' $two; foreach($q in $two.Checks){ if($q.Key -ne 'battery'){$q.Status='Pass'} }; "ket luan: " + $two.Judge().Title + " | " + $two.Judge().Text
$two2=bat3 @(@(50000,48000),@(50000,47000)); & $doCarry (bat3 @(@(50000,48000),@(0,0))) $two2; shb 'truoc thieu, sau du' $two2
$c=$s.C('disk'); $c.Extra.Clear(); $c.Status='Pass'; $c.Extra.Add((fd 'Warn' 'Ổ cứng' 'Ổ đọc chậm bất thường: SSD 500GB' $false)); $old=New-Object 'Collections.Generic.List[KiemDinh.Finding]'; $old.Add((fd 'Warn' 'Ổ cứng' 'Ổ đọc chậm bất thường: SSD 250GB (lần chạy trước)' $false)); $old.Add((fd 'Warn' 'Ổ cứng' 'Ổ đọc chậm bất thường: SSD 500GB (lần chạy trước)' $false)); $c.AddAged($old); "hai o: " + (($c.Extra | % Title) -join ';')
$c=$s.C('gpu'); $c.Extra.Clear(); $c.Status='Pass'; $c.Extra.Add((fd 'Warn' 'Nhiệt độ' 'Card nóng tới 90°C' $false)); $old.Clear(); $old.Add((fd 'Warn' 'Nhiệt độ' 'Card nóng tới 88°C (lần chạy trước)' $false)); $c.AddAged($old); "nhiet khong trung: " + $c.Extra.Count
$k=New-Object KiemDinh.Stress+CpuLoad; $k.Start(''); $k.Stop(); "vua chay da dung: full=" + $k.Full; $k=New-Object KiemDinh.Stress+CpuLoad; $k.Start(''); Start-Sleep 4; $k.Stop(); "chay 4 giay: full=" + $k.Full

"---- vong 18"
function shb2($t,$s){ shb $t $s; "    tieu de=" + $s.C('battery').Title + " | " + (($s.ScanFindings | % Title) -join ';') + " | " + $s.C('battery').Detail }
$dead=bat3 @(,@(50000,0)); shb2 'mot pin chet' $dead
$a=bat3 @(,@(50000,47500)); $dead=bat3 @(,@(50000,0)); & $doCarry $a $dead; shb2 'truoc tot, sau chet' $dead
"thieu truong: "; $s=New-Object KiemDinh.Session; [KiemDinh.Scanner]::BatteryXml($s,[Xml.Linq.XDocument]::Parse("<R><Batteries><Battery><DesignCapacity>50000</DesignCapacity><FullChargeCapacity>45000</FullChargeCapacity></Battery><Battery><DesignCapacity>50000</DesignCapacity></Battery></Batteries></R>")); shb2 'hai vien, mot thieu truong' $s
$u=bat3 @(@(50000,48000),@(0,0)); $c=$u.C('battery'); $c.Status='Pass'; $c.Head=$c.Choice='Pin ổn'; $n=New-Object KiemDinh.Session; $n.IsLaptop=$true; $n.KindSure=$true; & $doCarry $u $n; shb2 'Pin on, powercfg loi' $n
$n2=bat3 @(,@(50000,48000)); & $doCarry $n $n2; shb2 'roi mat 1 vien' $n2; $n3=bat3 @(,@(50000,48000)); & $doCarry $n2 $n3; "    quet them: " + $n3.ScanFindings.Count
$u=bat3 @(@(50000,48000),@(50000,0)); $c=$u.C('battery'); $c.Status='Pass'; $c.Head=$c.Choice='Pin ổn'; shb2 'chet 1, tu cham on' $u
$u=bat3 @(@(50000,48000),@(50000,0)); $u.IsLaptop=$false; $u.IsDesktop=$true; $c=$u.C('battery'); $c.Status='NA'; $c.Head=$c.Choice='Máy bàn, không có pin'; $c.Extra.Clear(); $n=bat3 @(@(50000,48000),@(50000,0)); $n.IsLaptop=$false; $n.KindSure=$false; & $doCarry $u $n; shb2 'bo luu dien' $n
$r=New-Object KiemDinh.GpuAdapter; $r.Name='NVIDIA X'; $r.Vendor=0x10DE; $al=New-Object 'Collections.Generic.List[KiemDinh.GpuAdapter]'; $al.Add($r); $r2=New-Object KiemDinh.GpuAdapter; $r2.Name='NVIDIA X'; $r2.Vendor=0x10DE; $r2.Slot='10.0.0'; $al.Add($r2); foreach($q in $al){ $z=New-Object KiemDinh.GpuSensor $q,$al; $z.Dispose() }; "cam bien 2 card trung ten: ok"

"---- vong 19"
function xb($x){ $s=New-Object KiemDinh.Session; $s.IsLaptop=$true; $s.KindSure=$true; $s.HasBat=$true; try { [KiemDinh.Scanner]::BatteryXml($s,[Xml.Linq.XDocument]::Parse("<R><Batteries>$x</Batteries></R>")) } catch { $c=$s.C('battery'); $c.Status='None'; $c.Head='Khong doc duoc'; $c.Hint='RUT SAC' }; $s }
function wk($t,$s){ $c=$s.C('battery'); "$t -> yeu=$($s.WeakBat) best=$($s.Best) | $($c.Status) $($c.Head) | " + $s.Say($c) }
$D='<DesignCapacity>50000</DesignCapacity>'
wk 'pin 2%' (xb "<Battery>$D<FullChargeCapacity>1000</FullChargeCapacity></Battery>")
wk 'full=0, thieu design' (xb "<Battery><FullChargeCapacity>0</FullChargeCapacity></Battery>")
wk 'ca hai = 0' (xb "<Battery><DesignCapacity>0</DesignCapacity><FullChargeCapacity>0</FullChargeCapacity></Battery>")
wk 'thieu ca hai' (xb "<Battery></Battery>")
wk 'hai vien 2%+90%' (xb "<Battery>$D<FullChargeCapacity>1000</FullChargeCapacity></Battery><Battery>$D<FullChargeCapacity>45000</FullChargeCapacity></Battery>")
$a=xb "<Battery>$D<FullChargeCapacity>0</FullChargeCapacity></Battery>"; $b=xb "<Battery>$D<FullChargeCapacity>48000</FullChargeCapacity></Battery>"; & $doCarry $a $b; wk 'chet roi tot' $b
$a=bat3 @(@(50000,48000),@(0,0)); $n=xb "<Battery></Battery>"; & $doCarry $a $n; shb 'thieu 1 vien chua cham, powercfg loi' $n
$u=bat3 @(@(50000,48000),@(50000,0)); $c=$u.C('battery'); $c.Status='Pass'; $c.Head=$c.Choice='Pin ổn'; $m=[KiemDinh.Scanner].Assembly.GetType('KiemDinh.Report'); $mm=$m.GetMethods() | ? { $_.ReturnType -eq [string] -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType -eq [KiemDinh.Session] } | select -first 1; if($mm){ $h=$mm.Invoke($null,[object[]]@($u.psobject.BaseObject)); if(Test-Path $h -ErrorAction SilentlyContinue){$h=[IO.File]::ReadAllText($h)}; "bao cao: " + [regex]::Match($h,'[^<>]*in ổn\.').Value } else { "khong tim thay ham bao cao" }

"---- vong 20"
function pg($t,$s){ "$t -> du dien: [" + $s.PlugNote(1,80) + "] | 3%: [" + $s.PlugNote(4,3) + "] | khong pin: [" + $s.PlugNote(128,255) + "] | khong ro: [" + $s.PlugNote(255,255) + "]" }
$ok=xb "<Battery>$D<FullChargeCapacity>45000</FullChargeCapacity></Battery>"; pg 'pin 90%' $ok
pg 'pin 2%' (xb "<Battery>$D<FullChargeCapacity>1000</FullChargeCapacity></Battery>")
$z=xb "<Battery><DesignCapacity>0</DesignCapacity><FullChargeCapacity>0</FullChargeCapacity></Battery>"; pg '0/0' $z; $c=$z.C('battery'); $c.Status='Pass'; $c.Head=$c.Choice='Pin ổn'; $c.Hint=''; pg '0/0 roi cham Pin on' $z; "   noi: " + $z.Say($c)
$n=xb "<Battery>$D<FullChargeCapacity>45000</FullChargeCapacity></Battery>"; $c=$n.C('battery'); $c.Status='Warn'; $c.Head=$c.Choice='Laptop không có pin'; pg 'cham mat pin' $n
$z=xb "<Battery><DesignCapacity>0</DesignCapacity><FullChargeCapacity>0</FullChargeCapacity></Battery>"; $a=xb "<Battery>$D<FullChargeCapacity>47500</FullChargeCapacity></Battery>"; & $doCarry $a $z; shb '95% roi 0/0' $z; "   ket luan: " + $z.Judge().Title; pg '  rut sac' $z
$z=xb "<Battery><DesignCapacity>0</DesignCapacity><FullChargeCapacity>0</FullChargeCapacity></Battery>"; $b=xb "<Battery>$D<FullChargeCapacity>46000</FullChargeCapacity></Battery>"; & $doCarry $z $b; shb '0/0 roi 92%' $b; pg '  rut sac' $b
$a=xb "<Battery>$D<FullChargeCapacity>1000</FullChargeCapacity></Battery>"; $b=xb "<Battery>$D<FullChargeCapacity>46000</FullChargeCapacity></Battery>"; & $doCarry $a $b; shb '2% roi 92%' $b; pg '  rut sac' $b
$z=xb "<Battery></Battery>"; $a=xb "<Battery>$D<FullChargeCapacity>47500</FullChargeCapacity></Battery>"; & $doCarry $a $z; shb '95% roi powercfg loi' $z

"---- vong 21"
function cw($t,$steps){ $k=New-Object KiemDinh.ChargeWatch; $o=''; foreach($q in $steps){ $o=$k.Feed($q[0],$q[1],$q[2]) }; "$t -> " + (('Ok','Full','Wait','Bad','Sure','Good','Pass','Lost' | ? { $k.$_ }) -join ' ') }
cw 'pin 8% ket, khong nap' @(@(1,0,8),@(1,0,8),@(1,0,8)); cw 'pin 8% dang nap, chua tang' @(@(1,8,8),@(1,8,8)); cw 'pin 8 len 9%' @(@(1,8,8),@(1,8,9))
cw 'rut roi cam, nap' @(@(1,8,45),@(0,0,45),@(1,8,45)); cw 'rut roi cam, 45% khong nap' @(@(0,0,45),@(1,0,45)); cw '80% gioi han sac, rut cam' @(@(1,0,80),@(0,0,80),@(1,0,80)); cw 'chi cam, 80%' @(@(1,0,80),@(1,0,80)); cw 'vua cam chua nap roi nap' @(@(0,0,40),@(1,0,40),@(1,8,40)); cw 'khong ro' @(,@(255,255,255)); cw 'tuot tu tang gia' @(@(1,8,50),@(0,0,48),@(1,8,48))

"---- vong 22"
cw '70% khong nap, rut roi cam' @(@(1,0,70),@(0,0,70),@(1,0,69)); cw '70% khong nap, dang rut' @(@(1,0,70),@(0,0,70)); cw 'day 100%, rut cam' @(@(1,0,100),@(0,0,99),@(1,0,99)); cw 'thap khong nap, nhich 1%, rut' @(@(1,0,40),@(1,0,41),@(0,0,41)); cw '30-31 dang nap roi ngung lau' @(@(1,8,30),@(1,8,31),@(1,0,31),@(1,0,31),@(1,0,31)); cw '30-31 roi ngung 1 nhip' @(@(1,8,30),@(1,8,31),@(1,0,31),@(1,8,31)); cw '79-80 roi hang gioi han' @(@(1,8,79),@(1,8,80),@(1,0,80),@(1,0,80),@(1,0,80),@(1,0,80))
cw 'sac tot roi rut ra' @(@(0,0,60),@(1,8,60),@(0,0,60))
function lim($t,$s){ "$t -> " + ((($s.AllFindings() | ? { $_.Limit }) | % Title) -join ';') }
$s=New-Object KiemDinh.Session; $s.IsLaptop=$true; $s.KindSure=$true; $s.NeedCharge=$true; lim 'chua cham' $s; $c=$s.C('ports'); $c.Status='Pass'; lim 'cham tot, chua sac' $s; $s.Charged=$true; lim 'sau do sac dat' $s; $s.Charged=$false; $c.Status='Fail'; lim 'khong nhan sac' $s; $c.Status='Warn'; lim 'cong long' $s
$n=New-Object KiemDinh.Session; & $doCarry $s $n; lim 'quet lai' $n; $n.Swell=2; lim 'pin phong' $n; $n.Swell=0; $s.IsLaptop=$false; $s.IsDesktop=$true; lim 'chon may ban' $s
foreach($q in $n.Checks){ $q.Status='Pass' }; "ket luan: " + $n.Judge().Title + " | " + $n.Judge().Text

"---- vong 24"
cw '70% dang nap, rut, cam lai khong nap' @(@(1,8,70),@(0,0,70),@(1,0,70)); cw '  keo dai' @(@(1,8,70),@(0,0,70),@(1,0,70),@(1,0,70),@(1,0,70)); cw '  roi nap lai' @(@(1,8,70),@(0,0,70),@(1,0,70),@(1,0,70),@(1,0,70),@(1,8,70))
$k=New-Object KiemDinh.ChargeWatch; $k.Keep=$true; 'pin gan chet 70% khong nap: ' + $k.Feed(1,0,70)

"---- vong 25"
cw '  3 nhip' @(@(0,0,45),@(1,0,45),@(1,0,45),@(1,0,45)); cw '  7 nhip' @(@(0,0,45),@(1,0,45),@(1,0,45),@(1,0,45),@(1,0,45),@(1,0,45),@(1,0,45),@(1,0,45))

"---- vong 26"
cw 'sac tot roi ngung, pin tut 70 con 68' @(@(0,0,70),@(1,8,70),@(1,0,69),@(1,0,68)); cw '  moi tut 1%' @(@(0,0,70),@(1,8,70),@(1,0,69)); cw '  nap lai' @(@(0,0,70),@(1,8,70),@(1,0,69),@(1,0,68),@(1,8,68)); cw 'khong nap, tut dan' @(@(1,0,70),@(1,0,69),@(1,0,68))
$s=New-Object KiemDinh.Session; foreach($c in $s.Checks){$c.Status='Pass'}; $s.ScanFindings.Add((fd 'Warn' 'BIOS' 'Windows báo máy có mật khẩu BIOS' $false)); "mat khau BIOS: " + $s.Judge().Title + ' | ' + $s.Judge().Text; $s.C('disk').Status='None'; "  con thieu o cung: " + $s.Judge().Title + ' | ' + $s.Judge().Text

"---- vong 27"
cw 'pin 96%, rut cam, khong nap' @(@(0,0,96),@(1,0,95)); cw '99% tut dan con 94%' @(@(0,0,99),@(1,0,98),@(1,0,97),@(1,0,96),@(1,0,95),@(1,0,94)); cw 'Windows bao tre 1 nhip' @(@(0,0,79),@(1,0,80),@(1,0,78))
$k=New-Object KiemDinh.ChargeWatch; 'chu khi tut: ' + $($null=$k.Feed(0,0,70);$null=$k.Feed(1,8,70);$k.Feed(1,0,68)); 'chu khi pin thap: ' + $($null=$k.Feed(0,0,8);$null=$k.Feed(1,0,8);$null=$k.Feed(1,0,8);$k.Feed(1,0,8)); 'chu khi day: ' + $($null=$k.Feed(0,0,99);$k.Feed(1,0,99))
