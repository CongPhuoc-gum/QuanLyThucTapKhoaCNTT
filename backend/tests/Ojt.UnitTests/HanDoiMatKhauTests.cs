using Ojt.Application.Auth;

namespace Ojt.UnitTests;

/// <summary>Kiểm tra quy tắc hạn đổi mật khẩu lần đầu (7 ngày, chỉ cảnh báo).</summary>
public class HanDoiMatKhauTests
{
    private static readonly DateOnly HomNay = new(2026, 11, 19);

    [Fact]
    public void QuaHan_TraVeSoNgayAm_VaCanhBao()
    {
        var ketQua = HanDoiMatKhau.Tinh(
            phaiDoiMatKhau: true,
            ngayCapTaiKhoan: new DateOnly(2026, 11, 1),
            soNgayDoiMatKhau: 7,
            soNgayCanhBaoTruocHan: 2,
            homNay: HomNay);

        Assert.NotNull(ketQua);
        Assert.Equal(new DateOnly(2026, 11, 8), ketQua!.HanDoiMatKhau);
        Assert.Equal(-11, ketQua.SoNgayConLai);
        Assert.True(ketQua.QuaHan);
        Assert.False(ketQua.SapHetHan);
        Assert.Contains("quá hạn", ketQua.CanhBao);
        Assert.Contains("11 ngày", ketQua.CanhBao);
    }

    [Fact]
    public void SapHetHan_Con1Ngay_TraVeCanhBaoSom()
    {
        var ketQua = HanDoiMatKhau.Tinh(
            true, new DateOnly(2026, 11, 13), 7, 2, HomNay);

        Assert.NotNull(ketQua);
        Assert.Equal(new DateOnly(2026, 11, 20), ketQua!.HanDoiMatKhau);
        Assert.Equal(1, ketQua.SoNgayConLai);
        Assert.False(ketQua.QuaHan);
        Assert.True(ketQua.SapHetHan);
        Assert.Contains("còn 1 ngày", ketQua.CanhBao);
    }

    [Fact]
    public void DungNgayHan_CoiNhuSapHetHan_VaCanhBaoHomNay()
    {
        var ketQua = HanDoiMatKhau.Tinh(
            true, new DateOnly(2026, 11, 12), 7, 2, HomNay);

        Assert.NotNull(ketQua);
        Assert.Equal(0, ketQua!.SoNgayConLai);
        Assert.True(ketQua.SapHetHan);
        Assert.False(ketQua.QuaHan);
        Assert.Contains("hạn cuối", ketQua.CanhBao);
        Assert.Contains("19/11/2026", ketQua.CanhBao);
    }

    [Fact]
    public void ConNhieuNgay_KhongCanhBao()
    {
        var ketQua = HanDoiMatKhau.Tinh(
            true, new DateOnly(2026, 11, 19), 7, 2, HomNay);

        Assert.NotNull(ketQua);
        Assert.Equal(7, ketQua!.SoNgayConLai);
        Assert.False(ketQua.QuaHan);
        Assert.False(ketQua.SapHetHan);
        Assert.Null(ketQua.CanhBao);
    }

    [Fact]
    public void KhongPhaiDoiMatKhau_TraVeNull()
    {
        var ketQua = HanDoiMatKhau.Tinh(
            phaiDoiMatKhau: false,
            ngayCapTaiKhoan: new DateOnly(2026, 1, 1),
            soNgayDoiMatKhau: 7,
            soNgayCanhBaoTruocHan: 2,
            homNay: HomNay);

        Assert.Null(ketQua);
    }

    [Fact]
    public void KhongCoNgayCap_TraVeNull()
    {
        var ketQua = HanDoiMatKhau.Tinh(true, null, 7, 2, HomNay);

        Assert.Null(ketQua);
    }

    [Fact]
    public void CauHinhSoNgayBang0_TatQuyTac()
    {
        var ketQua = HanDoiMatKhau.Tinh(true, new DateOnly(2026, 1, 1), 0, 2, HomNay);

        Assert.Null(ketQua);
    }

    [Fact]
    public void CauHinhCanhBao0_ChiCanhBaoDungNgayHan()
    {
        var con1Ngay = HanDoiMatKhau.Tinh(true, new DateOnly(2026, 11, 13), 7, 0, HomNay);
        var dungNgay = HanDoiMatKhau.Tinh(true, new DateOnly(2026, 11, 12), 7, 0, HomNay);

        Assert.False(con1Ngay!.SapHetHan);
        Assert.Null(con1Ngay.CanhBao);
        Assert.True(dungNgay!.SapHetHan);
        Assert.NotNull(dungNgay.CanhBao);
    }
}
