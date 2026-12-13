using Ojt.Domain.Constants;

namespace Ojt.Application.Scoring;

/// <summary>Điểm một tiêu chí đã chấm (lưu trong cột JSON <c>diem_chi_tiet</c>).</summary>
public sealed record DiemTieuChiRubric(string MaTieuChi, string TenTieuChi, int TrongSo, decimal Diem);

/// <summary>
/// Quy tắc tính điểm rubric P4: chấm từng tiêu chí thang 0–10, điểm tổng quy đổi 0–100
/// theo trọng số. Tách thành hàm thuần để unit test không cần DB.
/// </summary>
public static class ChamDiemRubric
{
    /// <summary>
    /// Điểm tổng = Σ(điểm × trọng số) / (10 × Σ trọng số) × 100.
    /// Với bộ rubric hợp lệ (Σ trọng số = 100) công thức tương đương Σ(điểm × trọng số) / 10.
    /// </summary>
    public static decimal TinhDiemTong(IReadOnlyCollection<DiemTieuChiRubric> ds)
    {
        if (ds.Count == 0) return 0m;

        var tongTrongSo = ds.Sum(x => x.TrongSo);
        if (tongTrongSo <= 0) return 0m;

        var tongCoTrongSo = ds.Sum(x => x.Diem * x.TrongSo);
        return Math.Round(tongCoTrongSo * 10m / tongTrongSo, 2, MidpointRounding.AwayFromZero);
    }
}

/// <summary>
/// Quy tắc xếp loại & điểm cuối cùng (P4.4):
/// điểm cuối cùng = điểm giảng viên điều chỉnh (nếu có), ngược lại là điểm tổng tự động.
/// W = rút/ngừng, I = chưa đủ điểm (thiếu điểm DN hoặc điểm GV).
/// </summary>
public static class XepLoaiDiem
{
    /// <summary>Điểm tổng tự động 0–100; null khi thiếu một trong hai đầu điểm.</summary>
    public static decimal? TinhDiemTuDong(decimal? diemThucTap, decimal? diemSanPham, int trongSoDn, int trongSoGv)
        => TinhDiemTuDongTuThanhPhan(new[]
        {
            (trongSoDn, diemThucTap),
            (trongSoGv, diemSanPham)
        });

    /// <summary>
    /// Điểm tổng tự động theo trọng số động N thành phần (Đợt 3A):
    /// null nếu BẤT KỲ thành phần có trọng số > 0 nào thiếu điểm;
    /// ngược lại = Σ(trọng số × điểm) / 100, làm tròn 2 chữ số AwayFromZero như công thức cũ.
    /// </summary>
    public static decimal? TinhDiemTuDongTuThanhPhan(IReadOnlyList<(int TrongSo, decimal? Diem)> thanhPhan)
    {
        decimal tong = 0m;
        foreach (var (trongSo, diem) in thanhPhan)
        {
            if (trongSo <= 0) continue;
            if (diem is null) return null;
            tong += diem.Value * trongSo;
        }

        return Math.Round(tong / 100m, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>Điểm cuối cùng dùng để xếp loại và công bố.</summary>
    public static decimal? TinhDiemCuoiCung(decimal? diemTuDong, decimal? diemDieuChinh)
        => diemDieuChinh ?? diemTuDong;

    /// <summary>
    /// Xếp loại theo ngưỡng đã chốt: A ≥ 85, B ≥ 70, C ≥ 55, D ≥ 40, F &lt; 40.
    /// Ưu tiên W khi sinh viên rút/ngừng, sau đó I khi chưa đủ điểm.
    /// </summary>
    public static string Tinh(decimal? diemCuoiCung, bool rutHoacNgung)
    {
        if (rutHoacNgung) return XepLoai.W;
        if (diemCuoiCung is null) return XepLoai.I;

        var diem = diemCuoiCung.Value;

        if (diem >= XepLoai.NguongA) return XepLoai.A;
        if (diem >= XepLoai.NguongB) return XepLoai.B;
        if (diem >= XepLoai.NguongC) return XepLoai.C;
        if (diem >= XepLoai.NguongD) return XepLoai.D;
        return XepLoai.F;
    }
}
