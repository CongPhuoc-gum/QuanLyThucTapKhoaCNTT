using System.IO.Compression;
using System.Text;
using System.Xml.Linq;

namespace Ojt.Infrastructure.Scoring;

/// <summary>
/// Ghi file .xlsx tối thiểu bằng thư viện nén sẵn có của .NET (System.IO.Compression) —
/// backend không có sẵn ClosedXML/EPPlus và đợt này không thêm package mới.
/// Cấu trúc: workbook 1 sheet, ô chuỗi dùng inlineStr, ô số ghi dạng number; Excel/LibreOffice mở trực tiếp.
/// </summary>
internal static class MiniXlsxWriter
{
    private const string NsMain = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string NsRels = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

    public static byte[] Ghi(List<List<object?>> cacHang, string tenSheet = "Sheet1")
    {
        var sheetXml = TaoSheetXml(cacHang);
        var workbookXml = TaoWorkbookXml(tenSheet);
        const string contentTypes =
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>"
            + "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">"
            + "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>"
            + "<Default Extension=\"xml\" ContentType=\"application/xml\"/>"
            + "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>"
            + "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>"
            + "</Types>";
        const string relsGoc =
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>"
            + "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">"
            + "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>"
            + "</Relationships>";
        const string relsWorkbook =
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>"
            + "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">"
            + "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/>"
            + "</Relationships>";

        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            GhiVaoZip(zip, "[Content_Types].xml", contentTypes);
            GhiVaoZip(zip, "_rels/.rels", relsGoc);
            GhiVaoZip(zip, "xl/workbook.xml", workbookXml);
            GhiVaoZip(zip, "xl/_rels/workbook.xml.rels", relsWorkbook);
            GhiVaoZip(zip, "xl/worksheets/sheet1.xml", sheetXml);
        }

        return ms.ToArray();
    }

    private static void GhiVaoZip(ZipArchive zip, string duongDan, string noiDung)
    {
        var entry = zip.CreateEntry(duongDan);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        writer.Write(noiDung);
    }

    private static string TaoWorkbookXml(string tenSheet)
    {
        var doc = new XDocument(
            new XElement(XName.Get("workbook", NsMain),
                new XAttribute(XNamespace.Xmlns + "r", NsRels),
                new XElement(XName.Get("sheets", NsMain),
                    new XElement(XName.Get("sheet", NsMain),
                        new XAttribute("name", tenSheet),
                        new XAttribute("sheetId", "1"),
                        new XAttribute(XName.Get("id", NsRels), "rId1")))));
        return doc.ToString();
    }

    private static string TaoSheetXml(List<List<object?>> cacHang)
    {
        var hangXml = new List<string>(cacHang.Count);
        for (var i = 0; i < cacHang.Count; i++)
        {
            var o = cacHang[i];
            var cacO = new StringBuilder();
            for (var j = 0; j < o.Count; j++)
            {
                var v = o[j];
                if (v is null) continue;
                var diaChi = $"{TenCot(j + 1)}{i + 1}";
                switch (v)
                {
                    case string s:
                        cacO.Append($"<c r=\"{diaChi}\" t=\"inlineStr\"><is><t xml:space=\"preserve\">{Escape(s)}</t></is></c>");
                        break;
                    case decimal d:
                        cacO.Append($"<c r=\"{diaChi}\"><v>{d.ToString(System.Globalization.CultureInfo.InvariantCulture)}</v></c>");
                        break;
                    case int n:
                        cacO.Append($"<c r=\"{diaChi}\"><v>{n}</v></c>");
                        break;
                    default:
                        cacO.Append($"<c r=\"{diaChi}\" t=\"inlineStr\"><is><t xml:space=\"preserve\">{Escape(v.ToString() ?? string.Empty)}</t></is></c>");
                        break;
                }
            }

            hangXml.Add($"<row r=\"{i + 1}\">{cacO}</row>");
        }

        return "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>"
               + $"<worksheet xmlns=\"{NsMain}\" xmlns:r=\"{NsRels}\"><sheetData>{string.Concat(hangXml)}</sheetData></worksheet>";
    }

    private static string TenCot(int chiSo) // 1-based: 1=A, 27=AA
    {
        var sb = new StringBuilder();
        var n = chiSo;
        while (n > 0)
        {
            n--;
            sb.Insert(0, (char)('A' + n % 26));
            n /= 26;
        }

        return sb.ToString();
    }

    private static string Escape(string s)
    {
        // Lọc ký tự điều khiển không hợp lệ trong XML 1.0 (giữ tab/newline/CR hợp lệ) trước khi escape.
        var daLoc = new string(s.Where(c =>
            c == '\t' || c == '\n' || c == '\r'
            || (c >= 0x20 && c != '\uFFFE' && c != '\uFFFF')).ToArray());
        return daLoc.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;")
            .Replace("\"", "&quot;").Replace("'", "&apos;");
    }
}
