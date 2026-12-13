using Ojt.Domain.Constants;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Recruitment;

/// <summary>
/// Helper trừ slot dùng chung cho random chốt danh sách (2B) và duyệt đơn SV:
/// kiểm tra tin còn đủ điều kiện tiếp nhận, trừ 1 slot và tự đóng tin khi về 0.
/// </summary>
internal static class SlotTiepNhanHelper
{
    /// <summary>Lý do không đủ điều kiện nhận thêm SV, hoặc null nếu còn nhận được.</summary>
    public static string? LyDoKhongDuDieuKien(BaiTuyenDung bai, string? trangThaiDn)
    {
        if (bai.TrangThaiTuyen != TrangThaiTuyen.DangTuyen) return "Tin đã đóng tuyển.";
        if (bai.SoLuongConLai <= 0) return "Tin đã hết chỉ tiêu.";
        if (trangThaiDn is not null && trangThaiDn != TrangThaiDoanhNghiep.DangHopTac) return "Doanh nghiệp đã ngừng hợp tác.";
        return null;
    }

    /// <summary>Trừ 1 slot; về 0 thì đóng tin. Trả false nếu đã hết slot (không trừ).</summary>
    public static bool TruMotSlot(BaiTuyenDung bai)
    {
        if (bai.SoLuongConLai <= 0) return false;

        bai.SoLuongConLai -= 1;
        bai.PhienBan += 1;
        if (bai.SoLuongConLai == 0)
            bai.TrangThaiTuyen = TrangThaiTuyen.DaDong;
        bai.NgaySua = DateTime.UtcNow;
        return true;
    }
}
