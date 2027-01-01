param($exe,$out)
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes,System.Drawing
Add-Type @'
using System;using System.Runtime.InteropServices;
public class W{[DllImport("user32.dll")]public static extern bool PrintWindow(IntPtr h,IntPtr dc,uint f);[DllImport("user32.dll")]public static extern bool GetWindowRect(IntPtr h,out R r);public struct R{public int l,t,r,b;}}
'@
$p=Start-Process $exe -PassThru
$deadline=(Get-Date).AddSeconds(20); do{Start-Sleep -Milliseconds 300;$p.Refresh()}until($p.MainWindowHandle -ne 0 -or (Get-Date) -gt $deadline)
$w=[Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
function Shot($n){Start-Sleep -Milliseconds 500;$r=New-Object W+R;[void][W]::GetWindowRect($p.MainWindowHandle,[ref]$r);$b=New-Object Drawing.Bitmap ($r.r-$r.l),($r.b-$r.t);$g=[Drawing.Graphics]::FromImage($b);$dc=$g.GetHdc();[void][W]::PrintWindow($p.MainWindowHandle,$dc,2);$g.ReleaseHdc($dc);$b.Save("$out\$n.png");$g.Dispose();$b.Dispose()}
function Click($n,$sec=5){$e=(Get-Date).AddSeconds($sec);$c=New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::NameProperty,$n);do{$x=$w.FindFirst('Descendants',$c);if($x -and $x.Current.IsEnabled){try{$x.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke();return}catch{}};Start-Sleep -Milliseconds 250}while((Get-Date) -lt $e);Write-Output "MISS $n"}
Shot home; Click 'Bắt đầu quét'; Shot scanning
Click 'Đúng tin rao' 30; Shot scan
foreach($n in @('Chạy tải','stress'),@('Màn hình','screen'),@('Bàn phím','keys'),@('Chuột, touchpad','touch'),@('Loa, micro','audio'),@('Webcam','cam'),@('Cổng, sạc, mạng','ports'),@('Ngoại hình','body')){Click $n[0];if($n[1] -in 'cam','ports'){Start-Sleep 3};Shot $n[1]}
Click 'Trầy, cấn nhẹ'; Click 'Cấu hình'; Click 'Quét lại'; Start-Sleep 9; Shot rescan; $q=Start-Process $exe -PassThru; Start-Sleep 8; $q.Refresh(); 'ban thu hai: ' + $q.MainWindowTitle; $q.Id | % { Stop-Process -Id $_ -Force -ErrorAction SilentlyContinue }; Click 'Kết luận'; Shot done
Click 'Chạy tải'; Click 'Bắt đầu chạy tải'; Start-Sleep 6; Shot running; Click 'Dừng'; Start-Sleep 4; Shot stopped
$w.GetCurrentPattern([Windows.Automation.WindowPattern]::Pattern).Close(); Start-Sleep 2; if(!$p.HasExited){'STILL OPEN';$p.Kill()}else{'closed ok'}
