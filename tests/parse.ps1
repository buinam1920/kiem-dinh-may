Add-Type -AssemblyName System.Xml.Linq
$null=[Reflection.Assembly]::LoadFrom($args[0]); [Console]::OutputEncoding=[Text.Encoding]::UTF8
function nvm1($crit,$used,$media){ $g=New-Object byte[] 512; $g[0]=$crit; [BitConverter]::GetBytes([uint16]313).CopyTo($g,1); $g[5]=$used; [BitConverter]::GetBytes([uint64]20000000).CopyTo($g,48); [BitConverter]::GetBytes([uint64]3000).CopyTo($g,128); [BitConverter]::GetBytes([uint64]$media).CopyTo($g,160); $d=New-Object KiemDinh.DiskInfo; "nvme $crit/$used/$media -> " + [KiemDinh.Scanner]::ParseNvme($g,$d) + " | " + $d.SmartText }
nvm1 0 5 0; nvm1 0 85 0; nvm1 0 5 3; nvm1 4 5 0; nvm1 2 5 0
function at($media,$attrs){ $t=New-Object byte[] 512; $i=0; foreach($a in $attrs){ $p=2+12*$i; $t[$p]=$a[0]; [BitConverter]::GetBytes([uint32]$a[1]).CopyTo($t,$p+5); $i++ }; $d=New-Object KiemDinh.DiskInfo; $d.Media=$media; $d.Model='CT500MX500SSD1'; "ata m$media -> " + [KiemDinh.Scanner]::ParseAta($t,$d) + " | " + $d.SmartText }
at 3 @(@(5,0),@(9,12000),@(0xC5,0),@(0xC6,0)); at 3 @(@(5,0),@(9,12000),@(0xC5,8),@(0xC6,0)); at 4 @(@(5,2),@(9,500),@(0xC5,0))
foreach($c in @(40000,52000),@(60000,52000),@(20000,52000)){ $s=New-Object KiemDinh.Session; [KiemDinh.Scanner]::BatteryXml($s,[Xml.Linq.XDocument]::Parse("<BatteryReport xmlns='http://schemas.microsoft.com/battery/2012'><Batteries><Battery><Id>A</Id><DesignCapacity>$($c[1])</DesignCapacity><FullChargeCapacity>$($c[0])</FullChargeCapacity><CycleCount>120</CycleCount></Battery></Batteries></BatteryReport>")); "pin $c -> " + $s.C("battery").Status + " " + $s.C("battery").Head }

at 3 @(@(9,100),@(0xC2,30),@(12,5)); at 4 @(@(9,100),@(0xC2,30),@(12,5))
$x=New-Object KiemDinh.Ctx
"giau card -> " + $(($h=New-Object KiemDinh.Session).HiddenGpu="RTX 3060"; [KiemDinh.Gpu]::RunAll($x,3,"vram",$h).Status)
$s=New-Object KiemDinh.Session; $s.C("cpu").Status="Fail"; $s.C("cpu").Detail="sai 3 lan."; [KiemDinh.StressPlan]::RunOne($s,"cpu",3,$x); "chay lai -> " + $s.C("cpu").Status + " | " + $s.Judge().Title
$s=New-Object KiemDinh.Session; foreach($c in $s.Checks){$c.Status="Pass"}; "sach -> " + $s.Judge().Title; $f=New-Object KiemDinh.Finding "Warn","a","cty","d"; $f.Own=$true; $s.ScanFindings.Add($f); "cong ty -> " + $s.Judge().Title
$k=[KiemDinh.Stress].GetMethod("Kernel",[Reflection.BindingFlags]"NonPublic,Static"); "kernel1 khac nhau: " + (1..8 | % { $k.Invoke($null,@(1,[uint64]$_)) } | Sort -Unique).Count
"event -> " + ([KiemDinh.Scanner]::ReadEvents((Get-Date).AddDays(-30)) | Out-String).Trim()

"sau chay lai Shown -> " + $(($q=New-Object KiemDinh.Check "a","b",$false).Status="Pass"; $q.Past="x"; $q.Shown)
$s=New-Object KiemDinh.Session; foreach($c in $s.Checks){$c.Status="Pass"}; $s.Swell=2; "pin phong -> " + $s.Judge().Title
$g=New-Object KiemDinh.Session; $a=New-Object KiemDinh.GpuAdapter; $a.Name="RTX 3060"; $a.Vendor=0x10DE; $a.Dedicated=6GB; $g.Gpus.Add($a); $r=[KiemDinh.Gpu]::RunAll($x,3,"vram",$g); "card bien mat (roi=$($a.IsDiscrete)) -> " + $r.Status + " | " + $r.Extra[0].Title
at 0 @(@(5,0),@(9,12000),@(0xC5,0),@(3,90),@(0x0A,0)); at 4 @(@(5,0),@(9,500),@(0xCA,0),@(0xC5,0))
$d=New-Object KiemDinh.DiskInfo; foreach($z in 7,12,14,15,17,11,13,8){ $d.Bus=$z; "bus $z ngoai=" + $d.External }
$t=Select-String -Path $PSScriptRoot\..\src\Scan.cs -Pattern 'MdmUrl' ; $t.Line.Trim()
$re="(?m)^\s*MdmUrl\s*:\s*http"; "mdm: " + ("  MdmUrl : https://a" -match $re) + " " + ("  WorkplaceMdmUrl : https://a" -match $re) + " " + ("  MdmUrl :" -match $re)
