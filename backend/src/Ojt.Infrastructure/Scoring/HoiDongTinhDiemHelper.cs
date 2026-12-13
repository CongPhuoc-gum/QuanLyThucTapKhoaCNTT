namespace Ojt.Infrastructure.Scoring;

/// <summary>
/// Tính trung bình điểm hội đồng dùng CHUNG cho đường nhập điểm (DiemTongKetService)
/// và đường đồng bộ thành viên (HoiDongService.SuaAsync) — tránh hai nơi lệch công thức.
/// </summary>
internal static class HoiDongTinhDiemHelper
{
    /// <summary>
    /// Đủ người khi MỌI thành viên hiện hành đều đã có điểm; TB quy 100 = Round(avg(0–10) × 10, 2, AwayFromZero).
    /// Điểm của GV không (còn) là thành viên không được tính.
    /// </summary>
    public static (bool DaDu, decimal? TrungBinh100) TinhTrungBinh(
        IReadOnlyCollection<string> cacMaGvThanhVien,
        IReadOnlyCollection<(string MaGiangVien, decimal Diem)> cacDiem)
    {
        var cacMaGv = new HashSet<string>(cacMaGvThanhVien, StringComparer.Ordinal);
        if (cacMaGv.Count == 0) return (false, null);

        var diemTheoGv = new Dictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var (maGv, diem) in cacDiem)
        {
            if (cacMaGv.Contains(maGv) && !diemTheoGv.ContainsKey(maGv))
                diemTheoGv[maGv] = diem;
        }

        if (diemTheoGv.Count != cacMaGv.Count) return (false, null);

        var trungBinh100 = Math.Round(diemTheoGv.Values.Average() * 10m, 2, MidpointRounding.AwayFromZero);
        return (true, trungBinh100);
    }
}
