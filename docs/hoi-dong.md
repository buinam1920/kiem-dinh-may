<!-- Đề bài gửi cho hội đồng và thay đổi của từng vòng. Ảnh tạo bằng tests/chay.ps1 -Anh. Xem TIEP-TUC.md để biết việc tiếp theo. -->
# READ-ONLY review (edit nothing, start no subagents)

Product: a single portable KiemDinhMay.exe on a USB stick, used by a NON-TECHNICAL Vietnamese buyer to inspect a used laptop/PC (often gaming) at the seller's home in ~20 minutes. User's bar: "1 portable app, easy to use, and checks thoroughly". The seller's Windows may be stripped or broken, so the app should open and degrade per item, never crash, and never say "Tốt" for something not really tested.

Everything is in this folder: README.md, AGENTS.md, all of src/*.cs, src/shaders.hlsl, src/Style.xaml, build.ps1, and screenshots dist/anh/sheet_a.png, sheet_b.png, sheet_c.png. Read all of it.

Focus: correctness (false PASS; false FAIL that kills a good deal; crashes; hangs; D3D11 vtable indexes and struct layouts; IOCTL/SMART parsing; threading; leaks; process/hook cleanup; DPI; .NET 4.6 API availability), thoroughness gaps that matter to a buyer and are feasible without drivers or third-party libraries, and ease of use (wording, flow, button clarity).

Already verified here (Intel HD620 NUC, no battery, no NVIDIA, non-admin): builds; all tests run; injected CPU/RAM/VRAM/GPU faults are each detected; works with WMI faked absent; NVMe/ATA/battery parsers on synthetic data; simulated crash journal gives FAIL; every page opened via UI automation. NOT verified: NVIDIA/AMD cards, real battery, admin SMART/raw disk read.

You may run ONE short self-test at a time (8 GB machine, others are working): copy the exe to your own temp folder first, then `KiemDinhMay.exe --selftest --sec=5 --only=cpu --out=kq.txt`. Do not launch the GUI (the user's desktop is live).

Report in under 700 words: score X/10 for the user's bar and "HÀI LÒNG: có/không". Then findings ranked P0/P1/P2 with file:line, concrete failure scenario, minimal fix. Only real problems, no padding. Do not ask for permanent unit tests; do not deduct for the missing code-signing certificate or for hardware that cannot be tested here; flag over-engineering if you see it.

# Round 2
Round 1 scores were Opus 6, Astra 7, Gemini 7.5. Since then (source and screenshots here are the new version):
- Crash journal: only the instance that wrote it deletes it; crashes move to sap-may.txt and persist across restarts/admin relaunch until the user says they powered off themselves.
- A failed test stays a FAIL in the session even if a rerun passes (Check.Past).
- Hidden/disabled/driverless NVIDIA/AMD card (PnP CC_03, plus registry Enum\PCI for a card no longer present on laptops) blocks vram/gpu/combo from passing.
- GPU hang = only Display 4101 and nvlddmkm 153. Discrete detection uses D3D11 OPTIONS2 UMA flag, discrete sorted first, combo uses it.
- SMART: missing key attributes => not concluded; SATA SSD wear; NVMe property 50 then 49; MSFT_StorageReliabilityCounter fallback; every internal disk must be read. Windows HealthStatus 1 => Warn.
- Battery is a required check with manual fallback. Company-managed/Absolute => separate verdict "Chưa được trả tiền".
- CPU floating-point kernel bounded; speed drop reported only when measured; CPU % of base clock via WMI; combo tracks CPU rate; on-battery runs are not accepted for cpu/gpu/combo.
- GPU calibration warms up first; no stackalloc inside loops. RAM coverage checked before running. Disk reads on a worker thread with 30 s hang detection; access denied separated from data errors; slow-disk thresholds.
- Manual steps: cheap repairs are Warn; "Tốt" asks for confirmation if the step was not exercised; hook failure message; mic 8/16-bit; ports page warns not to unplug the app's USB; body checklist shown while load runs.
- Each scan step isolated; RunStress uses finally.
Declined: BitLocker notice (buyer reinstalls Windows anyway); persisting a full session across relaunch (the app warns instead).
Verify these fixes against the source, look for regressions, and only list remaining REAL problems that would mislead a buyer, crash the app, or confuse a non-technical user. Say "HÀI LÒNG: có" if none of P0/P1 level remain.

# Round 3
Round 2 scores were Opus 7.5, Astra 7.5, Gemini 8 (all "không"). Source, exe and screenshots here are the new version. Changes since:
- Laptop: must answer "pin có phồng không" before any load; swollen = FAIL and load is blocked.
- RAM/CPU worker threads always joined before memory is freed; thread-start failure tolerated.
- Hidden card detection covers NVIDIA+AMD, Basic Display Adapter, code 22/43, registry traces incl. discrete AMD; AMD iGPU beside a working discrete card is only Info; trace-only case can be dismissed by the user. Discrete card that vanishes after the scan => not concluded + Warn.
- Pressing Stop no longer erases a GPU FAIL; runtime WHEA/GPU hang => the check itself is Fail; `Check.Shown` keeps past failures red in sidebar, load page and report.
- SMART: reliability-counter fallback needs read errors (and wear for non-HDD), counts write errors; HealthStatus 1 alone is not a read; spin attributes => HDD; life attribute 0xCA value 0 accepted; external/virtual/SD buses excluded; manual "Không xem được" => Warn.
- Absolute also in SysWOW64; MdmUrl regex anchored; invariant date in the event query; nvidia-smi warning only with an NVIDIA adapter.
- "Quét lại" keeps results, resets GPU/disk tests if that hardware changed. Single-instance mutex released for admin relaunch. Journal files are per machine.
- Conclusion heading is "Lý do" on Fail; the scan page says "Chưa được trả tiền" for company machines; ports "Tốt" also wants charger plug/unplug on battery machines.
Re-verified here: 4 injected faults detected, WMI absent, killed app => warning persists across two restarts, second instance shows a message box, all pages, rescan, laptop states rendered with a faked laptop session.
Declined again: BitLocker notice; full session persistence.
Verify against source, look for regressions, list only remaining REAL problems. Say "HÀI LÒNG: có" if no P0/P1 remains.

# Round 4
Round 3 scores were Opus 8, Astra 7.8, Gemini 8.5 (all "không", small P1 list). Every finding was checked in source and fixed, except one sub-suggestion:
- Swollen battery: RunStress itself refuses when Swell == 2, for any machine type. Body page and load page keep Swell and the body choice in sync both ways; "Pin phồng" is hidden only when the machine is a confirmed desktop (battery check = NA); counted once.
- Rescan (Carry): SMART/battery FAIL is remembered as Past; when the new scan cannot read, the old result stays but takes the new warnings. Manual SMART/battery answers can be corrected afterwards.
- ATA: damage evidence is judged first, then completeness. SSD without a wear figure => Windows counter (only if Wear > 0), else Warn "Không rõ độ hao mòn của ổ SSD". Missing attributes are no longer printed as 0. Attribute A9 is NOT used: its meaning differs per vendor (remaining life vs bad block count), so it could give a false warning.
- Stop: disk read errors found before Stop => FAIL; Windows events are read even after Stop.
- WHEA/driver hang is folded into the check's own detail, so one cause = one failure.
- Intel Arc A/B (by device id) is treated as a discrete card; code 45 devices no longer hide the registry trace.
- CPU load always stopped in finally; CpuClock null-safe in combo.
- Dismissing a trace-only card turns its finding into Info and survives a rescan.
- RAM coverage < 50% => Warn "Mới kiểm được X% RAM". Scan headline is blue "Chưa thấy lỗi, nhưng còn mục chưa đọc được" if SMART/battery/specs are missing. Keyboard "Tốt" names the keys not received.
Re-verified: 4 injected faults, WMI absent, synthetic SMART tables, rescan/dismiss/Stop logic, swollen battery toggles via real button clicks, all pages.
Verify, look for regressions, list only remaining REAL problems. "HÀI LÒNG: có" if no P0/P1 remains.

# Round 5
Round 4 scores were Opus 8.7 (không, one P1), Astra 8.2 (không, three P1), Gemini 9 (có). All findings of all three were fixed:
- `Scanner.Reliability`: errors judged before completeness (always Fail); Wear = 0 on anything but NVMe = unknown => Warn, never "còn 100%". Used both as fallback and for SATA SSDs without a wear attribute.
- SMART + counter run per disk on a worker thread with a copy of DiskInfo and a 15 s limit; on timeout the disk is "not read" plus a Warn; late results cannot touch the session.
- Swollen battery question is asked (and enforced in RunStress through Session.AskSwell) unless the machine is a confirmed desktop (battery check NA); uncertain machines also get "Máy bàn, không có pin".
- Rescan: "Đúng tin rao" is reset when CPU/RAM/card/disk rows change; a discrete card that vanished between scans gives a Warn that later rescans keep (Finding.Keep).
- Manual CrystalDiskInfo step names every internal disk, button "Mọi ổ đều Good"; the report prints real words.
- Blue "còn mục chưa đọc được" headline if any of CPU, RAM, Card, Ổ is missing from specs.
- SMART headline says "hao mòn" if any disk is really worn. F1-F12 hint about Fn. Silent mic no longer counts as tested.
- RAM coverage < 50% is Info, not a bargaining point; the verdict text adds "Lưu ý: mới kiểm được X% RAM".
Re-verified: 11 synthetic counter cases, rescan/vanished card/config change logic, button clicks for the uncertain-machine path, 4 injected faults, WMI absent, all pages.
Verify, look for regressions, list only remaining REAL problems. "HÀI LÒNG: có" if no P0/P1 remains.

# Round 6
Round 5 scores were Opus 9 (có), Astra 8.6 (không, three P1), Gemini 9.2 (có). All P1 and P2 findings were fixed:
- Rescan keeps every FAIL finding, keeps ownership warnings unless the new scan really got an answer (Session.OwnOk: ComputerSystem read AND dsregcmd answered), keeps event-log warnings unless the log was readable (LogOk). Same finding with a different count is not duplicated. Exception: a code 43 card that works again after a rescan becomes a persistent Warn (driver reinstall is a legitimate cure; the card tests then decide).
- If ownership could not be checked, an Info finding says so and where to look.
- A PnP/registry card without a name gets a fallback label, so HiddenGpu always blocks.
- Desktop must be proven: desktop chassis type or PCSystemType 1/3, and no laptop evidence (laptop chassis, PCSystemType 2, battery). Otherwise battery stays undecided and the swollen-battery question is asked.
- Disks with Size 0 => named as not tested, check not passed. Left and right speaker must both be played. "Đúng tin rao" asks for confirmation naming the spec parts the app could not read.
- Admin relaunch warns when any manual answer exists. SMART headline: "đã hao mòn" only for real wear, "có cảnh báo" for other warnings, "Không rõ độ hao mòn của ổ cứng" when unknown. Hours omitted when unknown. Per-disk reason shown to admins. Battery reporting exactly design capacity with 0 cycles gets a hint. Radeon Pro regex, NA sort order, empty disk list wording.
Re-verified: logic cases for each rescan rule, 4 injected faults, WMI absent, real button clicks, all pages.
Verify, look for regressions, list only remaining REAL problems. "HÀI LÒNG: có" if no P0/P1 remains.

# Round 7
Round 6 scores were Opus 9.2 (có), Astra 8.8 (không, three P1), Gemini 9.3 (có). All findings were fixed, mostly by replacing the rescan rules with one simpler rule:
- Rescan may only add, never delete or downgrade what was seen: every Fail, log-history, disk and Keep finding stays, and on a duplicate title (numbers ignored) the more severe one wins. The crash finding (`Carry` list), serial and known machine type are inherited when the new scan lacks them. LogOk is gone.
- Only two things can be resolved: a company-managed warning when OwnOk, and a code 43 card when that exact PCI vendor/device id is enumerated by DXGI again (persistent Warn). Works for integrated cards too; another card working does not count. "Chưa thể test card", missing driver and "1 thanh RAM" describe the present state, so they follow the new scan.
- Ownership not checkable / log not readable are `Limit` findings: the verdict text adds "Lưu ý: ..."; headline is blue if ownership is unknown.
- USB page: an empty WMI answer is a failed query and changes nothing.
- Unknown machine type: "Pin ổn/Tụt nhanh" marks it as a laptop; "Máy bàn, không có pin" marks it as a desktop and fills the battery item; until then the body page shows the laptop list with a note.
- A single internal disk of size 0 is named instead of "Không thấy ổ cứng".
Re-verified: each rescan rule with synthetic sessions, USB query with WMI faked absent, 4 injected faults, button clicks, all pages.
Verify, look for regressions, list only remaining REAL problems. "HÀI LÒNG: có" if no P0/P1 remains.

# Round 8
Round 7 scores were Opus 9.3 (có), Astra 8.8 (không, three P1), Gemini 9.4 (có). All findings were fixed:
- SSD life (`Scanner.LifeCode`): one attribute per brand, checked against smartmontools drivedb.h: Samsung B1, Crucial/Micron CA, Intel E9, Kingston/PNY/Patriot/Corsair/Gigabyte/SPCC/Goodram/Apacer E7. Any other model (WD, SanDisk, unknown) => unknown, then the Windows counter, else Warn "Không rõ độ hao mòn".
- Machine type: `KindSure` = hardware evidence. Swollen-battery question and the "Pin phồng" choice disappear only when `Desk` (IsDesktop and not IsLaptop). On an uncertain machine the battery answer sets the type both ways ("Laptop mất pin" vs "Máy bàn, không có pin") and can be corrected; correcting to laptop asks the swelling question again. A detected battery overrides a desktop chassis.
- Rescan: SMART and battery warnings from earlier scans are carried into `Extra` even if the new reading is better or the disk list changed; only "Không rõ…/Chưa xác minh…" is dropped once a real reading exists. Numbers are ignored in duplicate matching only for log history. "Nhật ký Windows sạch" is removed while an older history finding is kept. The NVIDIA no-response finding is kept.
- Crash journal: an empty serial (WMI slow after reboot) matches the same machine name, in both directions; two different known serials never match.
- USB page says so when counting is impossible. HTML report lists Info findings of the checks.
Re-verified: brand table with synthetic SMART data, every rescan rule, journal cases, type correction by real button clicks, 4 injected faults, WMI absent, all pages.
Verify, look for regressions, list only remaining REAL problems. "HÀI LÒNG: có" if no P0/P1 remains.

# Round 9
Round 8 scores were Opus 9.3 (có), Astra 8.8 (không, three P1), Gemini 9.5 (có). All findings were fixed:
- Rerunning a stress test keeps earlier warnings (`Check.Aged`/`AddAged`), labelled "(lần chạy trước)", without duplicates; also when a rescan resets a test because hardware changed.
- An untestable integrated GPU is a `Limit`, named, and appears in the verdict (once).
- Machine type: desktop chassis plus a detected battery (UPS, or a mislabelled laptop) => both flags cleared, `KindSure=false`, the user is asked. `HasBat` stops a rescan from copying the old type when a battery newly appears, and an old "Máy bàn" battery answer is dropped unless the machine is still a desktop.
- "Laptop không nhận pin" only when Windows confirms there is no battery. RAM row says the module count is unreadable when WMI is missing. Disk read errors are evaluated before "denied".
- Crash journal: a match by machine name only (one side has no serial) is a Warn "Có thể máy này từng…", never rewrites files or the serial. Dismissing it hides it for this run only and does not delete the file, because it may belong to another machine. An exact match is still Fail. Several records can be shown.
- Choosing "Máy bàn, không có pin" clears a mistaken swollen-battery answer. SMART text punctuation fixed.
Re-verified: the cases above with synthetic data and real button clicks, all earlier logic cases, 4 injected faults, WMI absent, all pages.
Verify, look for regressions, list only remaining REAL problems. "HÀI LÒNG: có" if no P0/P1 remains.

# Round 10
Round 9 scores were Opus 9.2 (không, one P1), Astra 8.8 (không, three P1), Gemini 9.2 (không, one P1). All findings were fixed:
- RAM: `Scanner.RamLost` warns (`Keep`) when Windows can use less than installed by at least 90% of the smallest stick; the RAM row shows the usable amount.
- Intel integrated GPU broken or disabled with no working discrete card and no other working Intel adapter => code 43 is Fail, otherwise "Chưa thể test card". With a working discrete card it stays Info and is a `Limit`.
- Registry-only card trace: soft warning unless the machine is known to be a desktop (`!s.Desk`).
- Crash journal: placeholder serials ("To be filled by O.E.M.", zeros…) count as missing (`Util.Known`). Only a real serial on both sides is an exact match; everything else is a Warn with two buttons ("Đúng là máy này" raises it to Fail; "Không phải máy này…" hides it for this run). Each record has its own buttons. Hiding an uncertain record does not hide it once the serial matches. A non-matching journal file is read but never converted or deleted.
- Swollen battery: a stop banner on every page, no charging or battery instructions, warning kept in the verdict and in the finding.
- Desktop on a UPS: no "unplug the charger" instruction; UPS figures removed after answering "Máy bàn". Webcam counts as tried only if something opened. No duplicate "Card rời biến mất".
Re-verified: the cases above with synthetic data and real button clicks, all earlier logic cases, 4 injected faults, WMI absent, all pages.
Verify, look for regressions, list only remaining REAL problems. "HÀI LÒNG: có" if no P0/P1 remains.

# Round 11
Round 10 scores were Opus 9.2 (không, one P1), Astra 8.8 (không, three P1), Gemini 9.3 (không, one P1). All findings were fixed:
- RAM: `Scanner.RamCheck` runs after `GpuInfo` and subtracts the dedicated memory of every adapter not proven discrete before comparing with 90% of the smallest stick. No adapter readable => the usable amount is shown, no warning.
- Rescan: an internal disk that disappears (fewer internal disks, counted per model) adds a `Keep` warning. An empty disk list is treated as "Windows did not answer".
- ATA SSD: a life value alone no longer passes; an error attribute is needed (05/C5/C6, or C4/BB when those are missing). Otherwise the Windows counter is asked, else "chưa đủ dữ liệu". Life <= 20% still warns.
- `Check.Hint` holds "plug in / run on battery" advice, shown through `Session.Say` only when the battery is not swollen (pages, findings, report).
- Battery box on a confirmed desktop only offers "Tôi chọn nhầm". UPS figures stay removed after a rescan.
- Crash journal: without a real serial, journal files get a unique name and are never converted. Three buttons: "Đúng là máy này" (Fail, kept by rescan and passed to the admin relaunch with `--same=`), "Máy này, nhưng do tôi tự tắt" (deletes), "Không phải máy này" (hides for this run, file kept).
- Integrated GPU: speed-drop threshold 50% instead of 25%, no CPU-clock warning in the combined test (shared power budget). Discrete thresholds unchanged.
- `HiddenCards` compares PCI device ids, not vendors.
Re-verified: the cases above with synthetic data and real button clicks, all earlier logic cases, 4 injected faults, WMI absent, all pages. Not testable here: the admin relaunch argument, AMD/NVIDIA hardware.
Verify, look for regressions, list only remaining REAL problems. "HÀI LÒNG: có" if no P0/P1 remains.

# Round 12
Round 11 scores were Opus 9.3 (có), Astra 8.8 (không, three P1), Gemini 9.5 (có). All findings were fixed:
- Battery: when Windows gives a reading, the page still offers "Pin tụt nhanh" (and undo). It is added as a warning beside the measured result and survives a rescan.
- `Reliability`: wear >= 80% warns even when the read-error counter is missing ("không rõ số lỗi đọc").
- `Session.Inner`: the last non-empty list of internal disks is the baseline for the disappeared-disk warning.
- The CPU throttling warning no longer suggests trying a charger. The microphone test file is saved next to the app; TEMP only if Windows cannot save there, deleted right after reading.
- Combined test: the "CPU tụt" warning only applies with a discrete card.
- RAM: entries under 256 MB or of type Flash are ignored.
- Losing one of two identical discrete cards is detected (rescan and before each GPU test).
- Crash records match across the `dang-test-`/`sap-may-` rename. `Hint` is cleared when a rescan resets a test. `HiddenCards` checks Arc too; "RX Vega 2-11" is an integrated GPU.
Re-verified: the cases above with synthetic data and real button clicks, all earlier logic cases, 4 injected faults, WMI absent, all pages. Not testable here: a real microphone recording, AMD/NVIDIA hardware, a real battery, admin.
Verify, look for regressions, list only remaining REAL problems. "HÀI LÒNG: có" if no P0/P1 remains.

# Round 13
Round 12 scores were Opus 9.4 (có), Astra 9.0 (không, two P1), Gemini 9.6 (có). All findings were fixed:
- GPU list: same-named adapters are told apart by PCI address (`GpuSensor.Slot`, D3DKMT ADAPTERADDRESS). Virtual display duplicates have no address and are dropped; WMI is only the fallback. Checked on this NUC, which has a real HD 620 (0.2.0) plus a Parsec duplicate (no address): 1 card with and without WMI.
- Verdict: if SMART was answered "Không xem được", or any `Limit` exists, the text says "Đã làm hết các mục kiểm được" instead of "Đã kiểm tra đủ"; unknown disk health is stated explicitly with the advice to price in a disk.
- `Check.Shown`: a Pass with warnings shows as Chú ý. With "Pin tụt nhanh" recorded the measured line reads "Windows báo pin còn X%" (Info).
- The battery trial box appears only when the machine is known or chosen to be a laptop.
- `Discrete()` also knows Radeon 520-550 / 610-639 (not 610M etc.), RX550-style names and FirePro. RAM slots count system-memory arrays only; Flash types 9 and 11 excluded.
- "Cắm sạc rồi chạy lại" is dropped when the result becomes Fail.
Re-verified: the cases above, all earlier logic cases, 4 injected faults, WMI absent, all pages. Not testable here: AMD/NVIDIA hardware, a real battery, a real microphone, admin.
Verify, look for regressions, list only remaining REAL problems. "HÀI LÒNG: có" if no P0/P1 remains.

# Round 14
Round 13 scores were Opus 9.5 (có), Astra 9.1 (không, two P1), Gemini 9.7 (có). All findings were fixed:
- An integrated GPU seen at scan time but missing when vram/gpu run adds a named `Limit` finding.
- A load test that ran on battery drops only performance warnings; measured temperature warnings ("nóng tới") stay and are carried to the next run.
- "Unplug the charger" instructions (ports page, battery hint) need `IsLaptop`. On an undecided machine the ports page asks to answer laptop/desktop first, and the battery box says "Nếu là laptop: …".
- Swollen battery takes priority in the quick-scan title.
- If only SMART and disk read are missing and the app is not admin, the verdict says so and advises pricing in a disk (level unchanged).
- `Discrete()` excludes "R5 Graphics"-style and "HD 8610G"-style integrated names. An empty GPU list is asked again once after 2 s.
- "Mọi ổ đều Good" clears "Không rõ…" disk warnings only.
Re-verified: the cases above, all earlier logic cases, 4 injected faults, WMI absent, all pages. The battery-run filter was checked on its condition only, since this PC has no battery. Not testable here: AMD/NVIDIA hardware, a real battery, a real microphone, admin.
Verify, look for regressions, list only remaining REAL problems. "HÀI LÒNG: có" if no P0/P1 remains.

# Round 15
Round 14 scores were Opus 9.5 (có), Astra 9.1 (không), Gemini 9.7 (có). Changes made:
- A discrete card that appears after the scan stops the GPU tests with "Bấm Quét lại", so no earlier test silently skips it.
- Pressing Stop during a GPU test keeps the warnings already collected and a measured temperature of 87°C or more; status is "not done".
- ATA attribute BB (reported uncorrectable) is checked even when C6 exists (HDDs and recognised SSD brands) and gives a warning.
- An integrated GPU present before a rescan but missing after it adds a named `Limit` finding, removed if it returns.
- The user's "Mọi ổ đều Good" answer survives a rescan of the same disks unless the new result is a Fail or a real warning.
- Admin, and only the disk read test is missing for a reason other than Stop: the verdict says re-running usually will not help and advises pricing in a disk.
- With warnings present, the title says "Các chỉ số khác của ổ bình thường" instead of "Ổ cứng khỏe".
Re-verified: BB cases, iGPU lost/still lost/returned, "Good" across 5 rescan results, Stop result, all earlier logic/crash/parse/laptop cases, 4 injected faults, WMI absent, all pages. Not run: a discrete card appearing late and the hot-card-on-Stop message (read through only). Not testable here: AMD/NVIDIA hardware, a real battery, a real microphone, admin.
Verify, look for regressions, list only remaining REAL problems. "HÀI LÒNG: có" if no P0/P1 remains.

# Round 16
Round 15 scores were Opus 9.6 (có), Astra 9.1 (không, two P1), Gemini 9.8 (có). Changes made:
- `Session.Late` remembers a discrete card that appeared after the scan. vram/gpu/combo refuse to run until a rescan. If the rescan does not show that card, a kept warning "Card rời biến mất giữa chừng" is added.
- The rescan comparison separates the active card list from `HiddenGpu`, so an only card that becomes disabled resets the GPU tests. Card and disk lists are sorted, so enumeration order no longer matters.
- The "Card nóng tới X°C" check (87°C or more) is in one place in `RunAll`, covering vram, gpu, combo, Stop and failed runs.
- Speed-drop warnings measured on battery are dropped whatever the result status; measured temperature and other warnings stay.
- Missing write-error counter: text says "0 lỗi đọc không sửa được, không rõ số lỗi ghi".
Re-verified: disabled only card, changed card/disk order, late card (retry refused, rescan without it, second rescan, rescan with it), missing write counter, all earlier logic/crash/parse/laptop cases, 4 injected faults, WMI absent, all pages. Not run: first detection of a late card, the 87°C path and the battery filter (read through only). Not testable here: AMD/NVIDIA hardware, a real battery, a real microphone, admin.
Verify, look for regressions, list only remaining REAL problems. "HÀI LÒNG: có" if no P0/P1 remains.

# Round 17
Round 16 scores were Opus 9.6 (có), Astra 9.2 (không, two P1), Gemini 9.8 (có). Changes made:
- `Gpu.Open` finds the adapter by LUID instead of by index, so a changed enumeration order cannot test another card. If the card is gone the test is "not done".
- Battery report: each battery is judged separately. If some report no capacity, measured wear is kept; a good partial result is "not done" with a self-test hint instead of "Pin tốt".
- Slow disk: a separate warning per disk, kept when another disk is refused or Stop is pressed.
- SMART or battery that failed before and passes now is shown as information "Lần này chưa thấy lỗi", without a green "khỏe".
- The "Card nóng tới" limit is 97°C for integrated GPUs (shared die with the CPU) and still 87°C for discrete cards.
- The configuration comparison on rescan is sorted. HDD "Wear" values are ignored.
Declined: `using` for one registry key in Manual.cs (no user effect).
Re-verified: two-battery cases (45%+unknown, unknown+96%, both unknown, both good), HDD wear, title after an earlier failure, configuration order, a GPU with an unknown LUID refused, all earlier logic/crash/parse/laptop cases, 4 injected faults, WMI absent, all pages. One observation: with a 4 s CPU test and a GPU test running at the same time, the injected CPU fault was missed once because the load threads have low priority; alone it was caught 3 of 3 times. The app runs its tests one after another, and the CPU test takes at least 45 s. Not run: the slow-disk warning (needs admin), the 87/97°C path, a real change of adapter order. Not testable here: AMD/NVIDIA hardware, a real battery, a real microphone, admin.
Verify, look for regressions, list only remaining REAL problems. "HÀI LÒNG: có" if no P0/P1 remains.

# Round 18
Round 17 scores were Opus 9.6 (có), Astra 9.3 (không, one P1), Gemini 9.8 (có). Changes made:
- A rescan that finds an extra battery with no capacity replaces an earlier "Pin tốt" (an answer the user gave by hand is kept). The unread battery is a `Limit` finding, or a warning "Một viên pin có thể đã chết" when design capacity is known and full capacity is 0. Both survive the user's "Pin ổn" and reach the verdict.
- Stop on a disk that already had more than 2 slow reads, or one read stuck for over 10 s, keeps a slow-disk warning.
- `AddAged` compares disk warnings by exact title, so models that differ only in digits are not merged.
- CPU and combo tests need every load thread to finish at least 72 kernels (all 24 patterns three times); otherwise "not done, machine busy". A detected error is still a Fail.
- With several NVIDIA cards, nvidia-smi rows are matched by PCI bus, so two cards with the same name do not mix temperatures.
Declined: desktop whose power status is unknown still shows the battery question (very rare, and "Máy bàn, không có pin" is one of the buttons).
Re-verified: partial/dead battery, rescans in both directions, hand answer kept and verdict text, two disks with similar names, temperature warning not duplicated, load started and stopped at once is not "full", all earlier logic/crash/parse/laptop cases, 4 injected faults, WMI absent, all pages. Not run: slow-disk Stop path (needs admin), nvidia-smi matching (no NVIDIA card). Not testable here: AMD/NVIDIA hardware, a real battery, a real microphone, admin.
Verify, look for regressions, list only remaining REAL problems. "HÀI LÒNG: có" if no P0/P1 remains.

# Round 19
Round 18 scores were Opus 9.6 (có), Astra 9.3 (không, one P1), Gemini 9.8 (có). All findings were fixed:
- Battery capacity: a real 0 is now distinct from a missing field. An only battery with full capacity 0 is a warning "Pin có thể đã chết" and replaces an earlier "Pin tốt". In that state the app no longer tells the user to unplug the charger (hint, self-test box, ports page).
- `Limit` findings of battery and SMART survive a rescan that could not read. A rescan that sees fewer batteries than before adds a kept warning. On a desktop (UPS) none of this is added.
- "Pin ổn" next to a battery warning is shown as "Dùng thử pin ổn", information level.
- `Reader.Max` records the longest read. Over 10 s gives the slow-disk warning both at a normal finish and on Stop.
- Two NVIDIA cards with the same name and no PCI address: nvidia-smi is not used, only the LUID sensor.
- Combo not finished because the PC was busy drops its speed warnings; measured temperature stays.
Re-verified: dead single battery, good then dead, missing field, "Pin ổn" then powercfg failure, battery lost and a second rescan, UPS on a desktop, self-test box hidden for a dead battery, all earlier logic/crash/parse/laptop cases, 4 injected faults, WMI absent, all pages. Not run: stalled disk (needs admin), two NVIDIA cards, ports page with a dead battery (read through only). Not testable here: AMD/NVIDIA hardware, a real battery, a real microphone, admin.
Verify, look for regressions, list only remaining REAL problems. "HÀI LÒNG: có" if no P0/P1 remains.

# Round 20
Round 19 scores were Opus 9.6 (có), Astra 9.3 (không, one P1), Gemini 9.8 (có). Changes made:
- One condition, `Session.WeakBat`, decides every "unplug the charger" instruction (hint, both battery boxes, ports page): strongest battery below 15%, or a dead-battery headline, or that warning kept from an earlier scan. In that state every place shows the same "Đừng rút sạc…" text (`dist/anh/pin_chet.png`). `Session.Best` keeps the lowest value over rescans.
- Full capacity 0 counts as possibly dead even when design capacity is missing. When both are 0 (usually no data) the battery stays "not read", but the unplug instruction is still replaced.
- `Limit` findings are kept on a rescan that could not read, also when the earlier result was not done.
- VRAM: a failed budget query is now distinct from a budget with nothing left; the second gives "bộ nhớ card đang bận".
- HTML report prints the same neutral title as the app. Event log query uses milliseconds.
Declined: resetting "pin phồng" when a rescan decides the PC is a desktop. It is the user's own safety observation, BIOS chassis data can be wrong, and "Tôi bấm nhầm" clears it in one click.
Re-verified: 2% battery, full 0 without design, both 0, both missing, 2%+90%, dead then good, unread battery then powercfg failure, report text, both pages with a dead battery, normal VRAM run, all earlier logic/crash/parse/laptop cases, 4 injected faults, WMI absent, all pages. Not run: full VRAM on a discrete card. Not testable here: AMD/NVIDIA hardware, a real battery, a real microphone, admin.
Verify, look for regressions, list only remaining REAL problems. "HÀI LÒNG: có" if no P0/P1 remains.

# Round 21
Round 20 scores were Opus 9.6 (có), Astra 9.3 (không, two P1), Gemini 9.8 (có). All findings were fixed:
- `Session.PlugNote(flag, pct)` is the only place that decides whether the user may be told to unplug. It covers: user said no battery or Windows reported a missing one, Windows sees no battery, weak or dead battery, and charge below 20%. Empty text means unplugging is fine. The hint, both battery boxes and the ports page all use it.
- "Pin ổn" chosen by the user ends the weak state; the dead-battery warning itself stays in the verdict.
- An automatic "Pin tốt" followed by a scan that reads 0/0 becomes "not read", with the old figure as information. 0/0 followed by a real reading no longer leaves a false "do not unplug". A measured low value is still kept.
- The "Dùng thử pin" box is hidden when the battery is already flagged as weak.
- VRAM budget 0 from a successful query means busy; only a failed query skips the limit.
- Webcam text no longer claims there is no webcam when Windows returned nothing.
Re-verified: `PlugNote` for 5 battery states × 4 power states, 95% then 0/0, 0/0 then 92%, 2% then 92%, 95% then unreadable, all earlier logic/crash/parse/laptop cases, 4 injected faults, WMI absent, all pages (`dist/anh/pin_chet.png`; this PC has no battery, so it shows the "Windows không thấy pin" text). Not testable here: AMD/NVIDIA hardware, a real battery, a real microphone, admin.
Verify, look for regressions, list only remaining REAL problems. "HÀI LÒNG: có" if no P0/P1 remains.

# Round 22
Round 21 scores were Opus 9.4 (không, one P1), Gemini 9.8 (có). The third reviewer's run failed before giving a score. Changes made:
- `ChargeWatch` follows charging on the ports page whenever a laptop has a battery Windows can see, also when unplugging is not advised. It is satisfied when the percentage rises on the charger, or when both plugged and unplugged states were seen. Below 50% and plugged in but not charging is shown in red and does not count as working.
- "Tốt" without a working charge test asks a specific question first. If the user still grades the page (anything except "Không nhận sạc"), a `Limit` finding "Chưa thử được sạc pin" reaches the verdict. This also covers a PC not yet known to be a laptop or desktop. A successful test is remembered in `Session.Charged`.
- The "Dùng thử pin" box is hidden whenever the battery is in the weak state.
Re-verified: `ChargeWatch` in 10 sequences; the ports page in a test build with simulated power status (stuck at 8%, 8% to 9%, undecided machine: `dist/anh/sac.png`) including the question and the `Limit` finding; all earlier logic/crash/parse/laptop cases, 4 injected faults, WMI absent, all pages. Not testable here: AMD/NVIDIA hardware, a real battery or charger, a real microphone, admin.
Verify, look for regressions, list only remaining REAL problems. "HÀI LÒNG: có" if no P0/P1 remains.

# Round 23
Round 22 scores were Opus 9.4 (không, one P1), Gemini 9.7 (có). The third reviewer had not run that round. Changes made:
- `ChargeWatch` only counts charging as working while Windows reports "charging", or when the battery is at least 95% full on the charger. Plugged in but idle at 50% or more shows neutral text about maker charge limits and does not count.
- Below 50% and not charging for 3 ticks resets an earlier success, and `Session.Charged` with it. A failed `GetSystemPowerStatus` is treated as unknown, not as a state change.
- The `Limit` finding "Chưa thử được sạc pin" is computed in `AllFindings()` from the current state, so it cannot go stale when the user charges later, changes the answer, or rescans.
- A laptop whose power status Windows cannot give shows a self-check box on the ports page and gets the same `Limit` finding.
Re-verified: `ChargeWatch` sequences including 70% idle, 80% idle, long stop after success, replug; the `Limit` finding in each of those orders; the ports page with simulated power status (`dist/anh/sac.png`: 8% stuck, 8% to 9%, 70% idle, unknown status); all earlier logic/crash/parse/laptop cases, 4 injected faults, WMI absent, all pages. Not testable here: AMD/NVIDIA hardware, a real battery or charger, a real microphone, admin.
Verify, look for regressions, list only remaining REAL problems. "HÀI LÒNG: có" if no P0/P1 remains.

# After round 23
Round 23 scores were Opus 9.6 (có), Gemini 9.7 (có). The third reviewer has not seen rounds 21 to 23. The remaining P2 findings were fixed:
- `NeedCharge` stores only the hardware fact (a battery is present, or the power status is unknown). `AllFindings()` applies the desktop and swelling conditions, so correcting a wrong "Máy bàn" answer brings the note back.
- "Sạc hoạt động đúng" and the green colour are shown only while on the charger. "% pin phải tăng" is not shown at 95% or more.
Re-verified with `tests/chay.ps1`: all parts match, all injected faults detected.

# Visual refresh after round 23
Presentation only: no change to wording, checks or verdict logic.
- `Style.xaml` now also styles progress bars, text boxes, radio buttons and vertical scroll bars. Buttons have hover/pressed overlays and a keyboard-only focus outline.
- The step list shows the number in a circle, replaced by the result mark once the step has a result.
- Swollen battery, "Nên mở bằng quyền Admin" and the final verdict use a tinted card. Same colours as before, always with text.
- On the scan page the Admin button sits in the same row as "Quét lại".
Re-verified with `tests/chay.ps1`: all parts match, all injected faults detected. Screenshots in `dist/anh` are from this version. Also checked at the minimum window size (800 x 520).

# Round 24
Only the GPT reviewer ran: 9.4 (không, two P1, one P2). All three findings were confirmed in the source and fixed:
- `ChargeWatch.Ok` now belongs to the current plug-in. Unplugging clears it; after replugging it needs "charging" or at least 95%. Plugged in again but not charging for 3 ticks also clears `Session.Charged`. Unplugging alone does not, so a proven charger stays proven.
- `ChargeWatch.Keep` is set whenever `PlugNote` has something to say; the advice to drain the battery below 50% is then left out.
- The hint under the charging line is refreshed on every tick, so its percentage matches.
No rule was added to `Carry`. New cases in `tests/logic.ps1` ("vong 24") and `tests/sac.ps1`.

# Round 25
Round 24 fixes and the visual refresh above are new. Re-verified with `tests/chay.ps1 -Anh`: all parts match, all injected faults detected, screenshots regenerated. Not testable here: AMD/NVIDIA hardware, a real battery or charger, a real microphone, admin.
Verify, look for regressions, list only remaining REAL problems. "HÀI LÒNG: có" if no P0/P1 remains.

# Round 26
Round 25 scores were Opus 9.6 (có), GPT 9.4 (không, two P1), Gemini 9.7 (có). All findings were checked in source and fixed:
- After a replug that is not charging, `Session.Charged` is dropped on the first tick (`ChargeWatch.Lost`), so pressing "Tốt" at once cannot keep the old success. The red text and colour wait for 3 ticks; until then the page says "Đang chờ pin nạp, đợi vài giây". Green is `ChargeWatch.Good`.
- When the power status cannot be read, the hint says to keep the charger plugged in instead of "Rút sạc ra rồi cắm lại".
- The low battery hint uses the same 20% as the condition, and "% pin phải tăng" disappears once charging is proven.
- RAM test: machines under 6 GB reserve max(400 MB, 1/8 of RAM) instead of 800 MB, so a 4 GB machine can finish. 8 GB and larger are unchanged.
- `Win32_ComputerSystem.AdminPasswordStatus == 1` gives a warning about a BIOS password. Other values are ignored. Not seen on real hardware (this PC reports 3, unknown).
- With a swollen battery the "Tiếp theo" button is no longer the primary one.
- Two low-value test lines removed. No rule added to `Carry`.
Re-verified with `tests/chay.ps1 -Anh`: all parts match, all injected faults detected, screenshots regenerated. Not testable here: AMD/NVIDIA hardware, a real battery or charger, a real microphone, admin, a 4 GB machine.
Verify, look for regressions, list only remaining REAL problems. "HÀI LÒNG: có" if no P0/P1 remains.

# Round 27
Round 26 scores were Opus 9.6 (có), GPT 9.4 (không, two P1), Gemini 9.7 (có). Changes:
- `PlugNote` now covers an unreadable battery level for every page: keep the charger in, test the battery last. The ports page shows one charging card in that case, not two.
- "Sạc hoạt động đúng" is shown only while charging or at 95% and above. After a proven charge that pauses, the page says so in neutral text. If the level falls 2% from where charging stopped while still plugged in, the success is withdrawn and the text turns red.
- While waiting for Windows to report charging, the hint says "Cứ để sạc cắm yên." instead of asking to unplug.
- BIOS password: wording says to check with the seller first, and the verdict adds "Chưa trả tiền khi chưa rõ mật khẩu BIOS."
- Two more low-value test lines removed.
Declined: keeping the BIOS warning when a later rescan cannot read WMI. It needs WMI to work once and then fail, and it would add another rule to `Carry`, which all three reviewers asked to freeze.
Re-verified with `tests/chay.ps1 -Anh`: all parts match, all injected faults detected, screenshots regenerated. Not testable here: AMD/NVIDIA hardware, a real battery or charger, a real microphone, admin, a 4 GB machine, a machine with a BIOS password.
Verify, look for regressions, list only remaining REAL problems. "HÀI LÒNG: có" if no P0/P1 remains.

# Round 28
Round 27 scores were Opus 9.6 (có), GPT 9.4 (không, two P1), Gemini 9.7 (có). `ChargeWatch` was rewritten as one small state machine instead of patched again, and is meant to be frozen after this:
- Every conclusion belongs to the current plug-in; unplugging resets it. Green needs Windows to report charging. A battery at 95% or more that is not charging shows neutral text ("Pin gần đầy nên không nạp thêm"); after an unplug and replug it is enough to avoid the "chưa thử được sạc" note, but it is never called working.
- The level where charging stopped (or the third tick after plugging in, so one late reading cannot trigger it) is the baseline. A 2% fall while plugged in turns red at any level, also above 95%.
- A charging fault seen on the ports page is stored as a Warn in that check's `Extra`, so it reaches the sidebar, verdict and report even if "Tốt" was already chosen. It is removed only when charging is seen again.
- BIOS password: verdict title is now "Khoan trả tiền", and the scan page has a button "Đã mở BIOS, không đòi mật khẩu".
- Ports page: when both the machine type and the power status are unknown, the buyer is asked for the machine type and "Tốt" asks about charging.
- Charge test cases print states instead of full sentences; one duplicate removed.
`Carry` was not touched. Re-verified with `tests/chay.ps1 -Anh`: all parts match, all injected faults detected, screenshots regenerated. Not testable here: AMD/NVIDIA hardware, a real battery or charger, a real microphone, admin, a 4 GB machine, a machine with a BIOS password.
Verify, look for regressions, list only remaining REAL problems. "HÀI LÒNG: có" if no P0/P1 remains.

# Round 29
Round 28 scores were Opus 9.6 (có), GPT 9.4 (không, one P1), Gemini 9.7 (có). Changes:
- BIOS password: the buyer is told to open the Security page and look for Admin or Supervisor Password showing Not Set or Disabled; opening the BIOS alone is not enough. The button that clears the warning says the same.
- A charging fault below 50% turns red after 3 ticks as before, but goes into the verdict only after 7 ticks (about 10 s). A 2% fall is stored at once.
- With a swollen battery, a stored charging fault no longer adds "try another charger" advice.
- When charging was not proven, the text says the app has not seen the level rise or that replugging was not tried, instead of claiming it saw no charging.
- Verdict page heading is "Cần chú ý" when the verdict is "Khoan trả tiền". In the report, a check marked good by hand that also has a stored warning no longer prints "Tốt".
- The 70% charge test starts from a clean state; one duplicate case removed; cases added for the 7-tick delay and the swollen battery.
Open, for the user to decide: with a write-protected USB, reports fall back to the TEMP folder of the inspected PC, which the home page says. Known and listed in docs/TIEP-TUC.md. Recorded for real-hardware testing, not patched: a level that falls while Windows still says "charging" and then rises 1%.
`Carry` was not touched. Re-verified with `tests/chay.ps1 -Anh`: all parts match, all injected faults detected, screenshots regenerated. Not testable here: AMD/NVIDIA hardware, a real battery or charger, a real microphone, admin, a 4 GB machine, a machine with a BIOS password.
Verify, look for regressions, list only remaining REAL problems. "HÀI LÒNG: có" if no P0/P1 remains.

# Closed after round 29
Round 29 scores were Opus 9.6 (có), GPT 9.6 (có), Gemini 9.7 (có): 3/3, no P0/P1. Only the P2 items were fixed afterwards, and these fixes were not reviewed again:
- With a BIOS password and checks still missing, the verdict also says to settle the password before paying, and the list heading is "Cần chú ý".
- Charger accepted only because the battery is nearly full: the verdict notes that charging was not seen.
- Exactly one power loss in 30 days is shown as neutral information, not as a clean log.
- Swollen battery: a stored charging fault stays listed, without the advice to try another charger, so the report has no unexplained "Chú ý".
Kept: the slow 7-tick case in `tests/sac.ps1`, because it is the only one that checks the page itself. Next step is real hardware, not another round.
