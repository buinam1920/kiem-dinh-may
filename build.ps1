# Tạo dist\KiemDinhMay.exe bằng trình biên dịch có sẵn của Windows
$ErrorActionPreference = "Stop"
$src = "$PSScriptRoot\src"; $fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$out = Join-Path $PSScriptRoot "dist"; New-Item -ItemType Directory -Force $out | Out-Null
python "$src\build_assets.py"; if ($LASTEXITCODE) { exit 1 }
$a = @("/nologo", "/target:winexe", "/platform:x64", "/optimize+", "/unsafe", "/warn:3", "/codepage:65001", "/out:$out\KiemDinhMay.exe", "/win32icon:$src\obj\app.ico", "/win32manifest:$src\app.manifest", "/resource:$src\Style.xaml,Style.xaml")
foreach ($r in "WPF\PresentationCore", "WPF\PresentationFramework", "WPF\WindowsBase", "WPF\UIAutomationTypes", "System.Xaml", "System.Management", "System.Xml", "System.Xml.Linq", "System.Core", "System") { $a += "/reference:$fw\$r.dll" }
foreach ($c in Get-ChildItem "$src\obj\*.cso") { $a += "/resource:$($c.FullName),$($c.Name)" }
foreach ($c in Get-ChildItem "$src\*.cs") { $a += $c.FullName }
& "$fw\csc.exe" $a; if ($LASTEXITCODE) { exit 1 }
Get-Item "$out\KiemDinhMay.exe" | Select-Object Length, FullName | Format-List
