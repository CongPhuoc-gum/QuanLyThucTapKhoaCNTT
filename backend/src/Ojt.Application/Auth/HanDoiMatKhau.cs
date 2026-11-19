namespace Ojt.Application.Auth;

/// <summary>
/// Kết quả tính hạn đổi mật khẩu lần đầu. Chỉ có giá trị khi người dùng còn
/// <c>phai_doi_mat_khau = true</c> và tài khoản có ngày cấp.
/// </summary>
public sealed record HanDoiMatKhauKetQua
{
    /// <summary>Ngày cuối cùng phải đổi mật khẩu (ngày cấp + số ngày cấu hình).</summary>
    public DateOnly HanDoiMatKhau { get; init; }

    /// <summary>Số ngày còn lại; âm nghĩa là đã quá hạn.</summary>
    public int SoNgayConLai { get; init; }

    /// <summary>Đã quá hạn đổi mật khẩu (không khóa tài khoản, chỉ cảnh báo).</summary>
    public bool QuaHan { get; init; }

    /// <summary>Sắp tới hạn cảnh báo (còn 0..N ngày theo cấu hình).</summary>
    public bool SapHetHan { get; init; }

    /// <summary>Câu cảnh báo hiển thị cho người dùng, null nếu chưa cần nhắc.</summary>
    public string? CanhBao { get; init; }
}

/// <summary>
/// Quy tắc hạn đổi mật khẩu lần đầu (P1): mặc định 7 ngày kể từ ngày cấp tài khoản.
/// Quá hạn chỉ cảnh báo, <b>không</b> khóa tài khoản.
/// </summary>
public static class HanDoiMatKhau
{
    public const int SoNgayMacDinh = 7;
    public const int SoNgayCanhBaoMacDinh = 2;

    /// <summary>
    /// Tính hạn đổi mật khẩu. Trả null khi không áp dụng (đã đổi mật khẩu,
    /// không có ngày cấp, hoặc cấu hình số ngày &lt;= 0 để tắt quy tắc).
    /// </summary>
    public static HanDoiMatKhauKetQua? Tinh(
        bool phaiDoiMatKhau,
        DateOnly? ngayCapTaiKhoan,
        int soNgayDoiMatKhau,
        int soNgayCanhBaoTruocHan,
        DateOnly homNay)
    {
        if (!phaiDoiMatKhau || ngayCapTaiKhoan is null || soNgayDoiMatKhau <= 0)
            return null;

        var han = ngayCapTaiKhoan.Value.AddDays(soNgayDoiMatKhau);
        var conLai = han.DayNumber - homNay.DayNumber;
        var quaHan = conLai < 0;
        var soNgayCanhBao = Math.Max(0, soNgayCanhBaoTruocHan);
        var sapHetHan = !quaHan && conLai <= soNgayCanhBao;

        string? canhBao = null;

        if (quaHan)
        {
            canhBao = $"Tài khoản đã quá hạn đổi mật khẩu lần đầu {-conLai} ngày " +
                      $"(hạn {han:dd/MM/yyyy}). Vui lòng đổi mật khẩu ngay.";
        }
        else if (sapHetHan)
        {
            canhBao = conLai == 0
                ? $"Hôm nay ({han:dd/MM/yyyy}) là hạn cuối đổi mật khẩu lần đầu. Vui lòng đổi mật khẩu ngay."
                : $"Tài khoản sắp hết hạn đổi mật khẩu lần đầu, còn {conLai} ngày " +
                  $"(hạn {han:dd/MM/yyyy}). Vui lòng đổi mật khẩu.";
        }

        return new HanDoiMatKhauKetQua
        {
            HanDoiMatKhau = han,
            SoNgayConLai = conLai,
            QuaHan = quaHan,
            SapHetHan = sapHetHan,
            CanhBao = canhBao
        };
    }
}
