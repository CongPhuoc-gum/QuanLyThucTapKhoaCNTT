using Ojt.Application.Internship.Dtos;

namespace Ojt.Application.Internship;

/// <summary>Hồ sơ sinh viên: chứng chỉ ngoại ngữ, kỹ năng, kinh nghiệm (P3.7).</summary>
public interface IHoSoSinhVienService
{
    // Chứng chỉ ngoại ngữ
    Task<List<ChungChiResponse>> DanhSachChungChiAsync(ChungChiQuery query, CancellationToken cancellationToken = default);
    Task<ChungChiResponse> TaoChungChiAsync(TaoChungChiRequest request, CancellationToken cancellationToken = default);
    Task<ChungChiResponse> SuaChungChiAsync(string maChungChi, SuaChungChiRequest request, CancellationToken cancellationToken = default);
    Task<ChungChiResponse> XacMinhChungChiAsync(string maChungChi, XacMinhChungChiRequest request, CancellationToken cancellationToken = default);
    Task XoaChungChiAsync(string maChungChi, CancellationToken cancellationToken = default);
    Task<ChungChiResponse> UploadFileChungChiAsync(string maChungChi, string tenFile, string? contentType, byte[] duLieu, CancellationToken cancellationToken = default);
    Task<FileChungChiResult> LayFileChungChiAsync(string maChungChi, CancellationToken cancellationToken = default);

    // Kỹ năng
    Task<List<KyNangResponse>> DanhSachKyNangAsync(KyNangQuery query, CancellationToken cancellationToken = default);
    Task<KyNangResponse> TaoKyNangAsync(TaoKyNangRequest request, CancellationToken cancellationToken = default);
    Task<KyNangResponse> SuaKyNangAsync(string maKyNang, SuaKyNangRequest request, CancellationToken cancellationToken = default);
    Task XoaKyNangAsync(string maKyNang, CancellationToken cancellationToken = default);

    // Thông tin cơ bản (ngành)
    Task<ThongTinSinhVienResponse> ThongTinSinhVienAsync(CancellationToken cancellationToken = default);
    Task<ThongTinSinhVienResponse> CapNhatNganhAsync(CapNhatNganhRequest request, CancellationToken cancellationToken = default);

    // Kinh nghiệm
    Task<List<KinhNghiemResponse>> DanhSachKinhNghiemAsync(KinhNghiemQuery query, CancellationToken cancellationToken = default);
    Task<KinhNghiemResponse> TaoKinhNghiemAsync(TaoKinhNghiemRequest request, CancellationToken cancellationToken = default);
    Task<KinhNghiemResponse> SuaKinhNghiemAsync(string maKinhNghiem, SuaKinhNghiemRequest request, CancellationToken cancellationToken = default);
    Task XoaKinhNghiemAsync(string maKinhNghiem, CancellationToken cancellationToken = default);
}
