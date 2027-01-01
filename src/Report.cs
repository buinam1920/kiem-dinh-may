using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace KiemDinh
{
    public static class Report
    {
        static string H(string s) { return WebUtility.HtmlEncode(s ?? ""); }
        static string Cls(Lv l) { return l == Lv.Fail ? "f" : l == Lv.Warn ? "w" : l == Lv.Pass ? "p" : "i"; }
        public static string Word(Lv l) { return l == Lv.Fail ? "Lỗi" : l == Lv.Warn ? "Chú ý" : l == Lv.Pass ? "Tốt" : l == Lv.NA ? "Máy không có" : l == Lv.Info ? "Thông tin" : "Chưa kiểm"; }

        public static string Save(Session s)
        {
            string name = Regex.Replace(s.Title, @"[^\w\-]+", "_"); if (name.Length > 50) name = name.Substring(0, 50);
            string path = Path.Combine(Util.ReportsDir(), name + "_" + s.Started.ToString("yyyyMMdd_HHmmss") + ".html");
            string tmp = path + ".tmp"; File.WriteAllText(tmp, Html(s), new UTF8Encoding(false));
            if (File.Exists(path)) File.Delete(path); File.Move(tmp, path);
            return path;
        }

        static string Html(Session s)
        {
            var v = s.Judge(); var b = new StringBuilder();
            b.Append("<!doctype html><html lang=vi><meta charset=utf-8><meta name=viewport content='width=device-width,initial-scale=1'><title>Kiểm định " + H(s.Title) + "</title><style>");
            b.Append("body{font:16px/1.5 'Segoe UI',system-ui,sans-serif;color:#17212b;background:#f3f5f7;margin:0}main{max-width:820px;margin:0 auto;padding:24px 16px}h1{font-size:28px;margin:0}h2{font-size:18px;margin:28px 0 8px}.v{background:#fff;border-left:8px solid;padding:18px 20px;border-radius:6px}.v p{margin:6px 0 0}.f{border-color:#b91c1c}.w{border-color:#b45309}.p{border-color:#15803d}.i{border-color:#0b5cad}table{width:100%;border-collapse:collapse;background:#fff;border-radius:6px}td{padding:9px 12px;border-bottom:1px solid #e3e8ed;vertical-align:top;overflow-wrap:anywhere}td:first-child{width:34%;color:#52606d}.t{font-weight:600}td.s{width:110px;font-weight:600}.s.f{color:#b91c1c}.s.w{color:#b45309}.s.p{color:#15803d}.s.i{color:#52606d}small{color:#52606d;font-size:14px}button{font:inherit;padding:8px 14px;margin-top:14px}@media print{body{background:#fff}button{display:none}}</style><main>");
            b.Append("<div class='v " + Cls(v.Level) + "'><h1>" + H(v.Title) + "</h1><p>" + H(v.Text) + "</p></div>");
            b.Append("<p><span class=t>" + H(s.Title) + "</span><br><small>Kiểm lúc " + s.Started.ToString("HH:mm dd/MM/yyyy") + (s.Price.Trim() != "" ? ", giá rao: " + H(s.Price) : "") + "</small></p><button onclick=print()>In hoặc lưu PDF</button>");
            var bad = s.AllFindings().Where(f => f.Level == Lv.Fail || f.Level == Lv.Warn).OrderByDescending(f => f.Level).ToList();
            if (bad.Count > 0) { b.Append("<h2>Vấn đề tìm thấy</h2><table>"); foreach (var f in bad) b.Append("<tr><td class='s " + Cls(f.Level) + "'>" + Word(f.Level) + "<td><span class=t>" + H(f.Title) + "</span><br><small>" + H(f.Detail) + "</small>"); b.Append("</table>"); }
            b.Append("<h2>Các mục kiểm tra</h2><table>");
            foreach (var c in s.Checks) b.Append("<tr><td class='s " + Cls(c.Shown) + "'>" + Word(c.Shown) + "<td><span class=t>" + H(c.Name) + "</span><br><small>" + H(((c.Choice != "" ? (c.Title != c.Head ? c.Title : c.Shown == Lv.Warn && c.Status == Lv.Pass ? "Đã tự thử, có cảnh báo kèm theo" : c.Choice) + ". " : "") + s.Say(c) + " " + (c.Past != "" ? "Đã lỗi ở lần chạy trước: " + c.Past + " " : "") + c.Note).Trim()) + "</small>");
            b.Append("</table><h2>Cấu hình</h2><table>"); foreach (var r in s.Specs) b.Append("<tr><td>" + H(r.K) + "<td>" + H(r.V));
            b.Append("</table><h2>Thông tin thêm</h2><table>"); foreach (var r in s.Raw) b.Append("<tr><td>" + H(r.K) + "<td>" + H(r.V));
            foreach (var f in s.Checks.SelectMany(c => c.Extra).Concat(s.ScanFindings).Where(f => f.Level == Lv.Info || f.Level == Lv.Pass)) b.Append("<tr><td>" + H(f.Cat) + "<td>" + H(f.Title + ". " + f.Detail));
            b.Append("</table><p><small>Kết quả phản ánh tình trạng máy lúc kiểm tra, không thay cho bảo hành. CPU không có cảm biến nhiệt đọc được nếu không cài driver, nên app dựa vào mức tụt tốc độ.</small></p></main>");
            return b.ToString();
        }
    }
}
