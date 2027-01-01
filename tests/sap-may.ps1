$null=[Reflection.Assembly]::LoadFrom($args[0]); [Console]::OutputEncoding=[Text.Encoding]::UTF8
$dir=[KiemDinh.Util]::ReportsDir(); $tk=([DateTime]::UtcNow.AddDays(-400)).Ticks; $now=([DateTime]::UtcNow).Ticks; $m=[Environment]::MachineName; $m2=$m -replace '\W+','_'
function put($n,$sn,$t=$tk){ [IO.File]::WriteAllText("$dir\$n.txt","$m/$sn`nCPU`n$t") }
function chk($sn){ $script:r=[KiemDinh.Util]::JournalCheck([string]$sn); "n=$($r.Count) " + (($r | % { "$($_.Level)/$($_.Soft)/$($_.Title)" }) -join ' ; ') + " file=" + ((dir $dir *.txt | ? Name -match '^(dang|sap)' | % Name) -join ',') }
put "dang-test-${m2}_SER1" 'SER1'; "sap, chua doc duoc serial: " + (chk ''); "doc duoc: " + (chk 'SER1'); "mem roi bo qua: " + $(chk '' > $null; $r | % { [KiemDinh.Util]::CrashForget($_,!$_.Soft) }; (chk '')) ; "serial doc lai duoc van bao: " + (chk 'SER1'); "may khac S2: " + (chk 'SER2'); [void](chk 'SER1'); $r | % { [KiemDinh.Util]::CrashForget($_,!$_.Soft) }; "bo qua: " + (chk 'SER1')
put "dang-test-${m2}_" ''; "ghi luc trong serial, gio co S1: " + (chk 'SER1'); $r | % { [KiemDinh.Util]::CrashForget($_,!$_.Soft) }; "bo qua, file con: " + (chk 'SER1'); del "$dir\*-${m2}_*.txt"
put "dang-test-${m2}_SER3" 'SER3' $now; [void](chk 'SER3'); put "dang-test-${m2}_SER4" 'SER4'; "S4 chac, S3 cua may khac: " + (chk 'SER4'); "S3 dong dot ngot: " + (chk 'SER3')
[IO.File]::WriteAllText("$dir\sap-may-hong.txt","$m/SER3`nCPU`nabc`n1"); "file hong khong lam mat cai khac: " + (chk 'SER3')
del "$dir\sap-may-hong.txt","$dir\sap-may-${m2}_SER3.txt","$dir\sap-may-${m2}_SER4.txt"

put "dang-test-${m2}_" ''; "hai may cung ten, cung thieu serial: " + (chk ''); "serial mac dinh: " + (chk 'To be filled by O.E.M.'); del "$dir\*-${m2}_*.txt"
put "dang-test-${m2}_SER5" 'SER5'; "khop mem khong sua file: " + (chk ''); "ve dung may: " + (chk 'SER5'); $r | % { [KiemDinh.Util]::CrashForget($_,!$_.Soft) }
"con sot: " + (chk 'SER5')

function filelist{ "ten=" + ((dir $dir *.txt | ? Name -match '^(dang|sap)' | % Name) -join ',') }
[KiemDinh.Util]::JournalStart('None','RAM'); "khong serial ghi: " + (filelist); [KiemDinh.Util]::JournalEnd(); "xong: " + (filelist)
put "dang-test-${m2}_123" ''; $x=chk ''; "khong serial: $x"; [void][KiemDinh.Util]::Same.Add("dang-test-${m2}_123.txt"); "xac nhan dung may: " + (chk ''); $r | % { [KiemDinh.Util]::CrashForget($_,$true) }; "do toi tat: " + (chk '')
