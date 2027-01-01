# Chạy lại toàn bộ kiểm tra, so với kết quả mẫu trong tests\mau. Chạy build.ps1 trước.
# Dùng:  powershell -ExecutionPolicy Bypass -File tests\chay.ps1 [-Anh]     (-Anh: mở app thật và chụp mọi trang)
param([switch]$Anh)
$ErrorActionPreference = "Stop"; $root = Split-Path $PSScriptRoot; $tmp = Join-Path $PSScriptRoot "tam"; $bad = 0
if (Test-Path $tmp) { Remove-Item $tmp -Recurse -Force }
New-Item -ItemType Directory $tmp | Out-Null
function New-Copy($name, $from) { $d = "$tmp\$name"; New-Item -ItemType Directory -Force "$d\anh" | Out-Null; Copy-Item $from "$d\KiemDinhMay.exe"; $d }
function Start-Part($name, $exeFrom) {
    $d = New-Copy $name $exeFrom
    Start-Process powershell -PassThru -WindowStyle Hidden -RedirectStandardOutput "$d\kq.txt" -RedirectStandardError "$d\loi.txt" -ArgumentList "-NoProfile -NonInteractive -ExecutionPolicy Bypass -File `"$PSScriptRoot\$name.ps1`" `"$d\KiemDinhMay.exe`" `"$d\anh`"" }
function Read-Lines($f) { @([IO.File]::ReadAllLines($f, [Text.Encoding]::UTF8) | ForEach-Object { $_.Replace($env:COMPUTERNAME, "MAY").Replace(($env:COMPUTERNAME -replace '\W+', '_'), "MAY") -replace '\d{18}', 'SO' } | ForEach-Object { $_.TrimEnd() }) }
function Test-Part($name) {
    $diff = Compare-Object (Read-Lines "$PSScriptRoot\mau\$name.txt") (Read-Lines "$tmp\$name\kq.txt")
    if ($diff) { $script:bad++; "KHÁC  $name"; $diff | ForEach-Object { "   $($_.SideIndicator) $($_.InputObject)" } } else { "ĐÚNG  $name" } }

# Bản giả lập pin: cùng mã nguồn, chỉ thay hàm đọc tình trạng sạc
$fake = "$tmp\gia-lap"; New-Item -ItemType Directory $fake | Out-Null; Copy-Item "$root\src" $fake -Recurse; Copy-Item "$root\build.ps1" $fake
$n = [IO.File]::ReadAllText("$fake\src\Native.cs"); $old = '[DllImport("kernel32.dll")] public static extern bool GetSystemPowerStatus(out POWER p);'
if (!$n.Contains($old)) { throw "Native.cs đã đổi dòng GetSystemPowerStatus, hãy sửa chay.ps1" }
[IO.File]::WriteAllText("$fake\src\Native.cs", $n.Replace($old, 'public static byte FF=0, FP=8, FA=1; public static bool GetSystemPowerStatus(out POWER p) { p = new POWER { AC = FA, Flag = FF, Pct = FP }; return true; }'), (New-Object Text.UTF8Encoding $true))
powershell -NoProfile -ExecutionPolicy Bypass -File "$fake\build.ps1" | Out-Null; if ($LASTEXITCODE) { throw "không dựng được bản giả lập pin" }

$exe = "$root\dist\KiemDinhMay.exe"
# sap-may chạy riêng: các bài nạp app qua PowerShell dùng chung một thư mục nhật ký
foreach ($group in @(, 'sap-may'), @('logic', 'parse', 'laptop', 'sac')) {
    $ps = foreach ($g in $group) { Start-Part $g $(if ($g -eq 'sac') { "$fake\dist\KiemDinhMay.exe" } else { $exe }) }
    foreach ($p in $ps) { if (!$p.WaitForExit(120000)) { $p.Kill() } }
    foreach ($g in $group) { Test-Part $g } }

# Cố tình tạo lỗi phần cứng: app phải bắt được. Chạy lần lượt để không tranh tài nguyên.
foreach ($k in 'cpu', 'ram', 'vram', 'gpu', 'nowmi') {
    $d = New-Copy "loi-$k" $exe; $only = if ($k -eq 'nowmi') { 'combo' } else { $k }; $want = if ($k -eq 'nowmi') { 0 } else { 1 }
    $p = Start-Process "$d\KiemDinhMay.exe" -PassThru -ArgumentList "--selftest --inject=$k --sec=4 --only=$only `"--out=$d\kq.txt`""; $null = $p.Handle
    if (!$p.WaitForExit(90000)) { $p.Kill(); $p.WaitForExit() }
    if ($p.ExitCode -eq $want) { "ĐÚNG  tạo lỗi $k" } else { $bad++; "SAI   tạo lỗi $k (mã $($p.ExitCode), cần $want)" } }

if ($Anh) {
    $d = New-Copy 'chup' $exe
    & "$PSScriptRoot\chup.ps1" "$d\KiemDinhMay.exe" "$d\anh"
    python "$PSScriptRoot\ghep-anh.py" "$root\dist\anh" "$d\anh" "$tmp\laptop\anh" "$tmp\sac\anh"
    if ($LASTEXITCODE) { $bad++; "SAI   ghep-anh.py" } else { "Ảnh: $root\dist\anh" }
}
if (Get-ChildItem $tmp -Recurse -Filter 'loi-app*') { $bad++; "SAI   có loi-app.txt" }
if ($bad) { "CÓ $bad MỤC CẦN XEM"; exit 1 } else { "TẤT CẢ ĐÚNG" }
