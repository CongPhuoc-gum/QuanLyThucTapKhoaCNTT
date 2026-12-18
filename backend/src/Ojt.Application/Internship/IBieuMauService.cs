using Ojt.Application.Internship.Dtos;

namespace Ojt.Application.Internship;

/// <summary>Danh mục biểu mẫu (link ngoài/file tải lên) — đọc cho mọi vai trò đăng nhập, ghi cho GiáoVu/Admin.</summary>
public interface IBieuMauService
{
    /// <summary>Danh sách biểu mẫu; khi truyền maDot thì gồm mẫu chuẩn + biểu mẫu của đợt đó.</summary>
    Task<List<BieuMauResponse>> DanhSachAsync(string? maDot = null, CancellationToken cancellationToken = default);
    Task<BieuMauResponse> TaoAsync(TaoBieuMauRequest request, CancellationToken cancellationToken = default);
    Task<BieuMauResponse> SuaAsync(string maBieuMau, SuaBieuMauRequest request, CancellationToken cancellationToken = default);
    Task XoaAsync(string maBieuMau, CancellationToken cancellationToken = default);

    /// <summary>Tải lên/thay file thật cho biểu mẫu (GiáoVu/Admin); tối đa 5 MB, kiểm tra đuôi + magic bytes.</summary>
    Task<BieuMauResponse> UploadFileAsync(string maBieuMau, string tenFile, string? contentType, byte[] duLieu, CancellationToken cancellationToken = default);

    /// <summary>Lấy nội dung file để tải xuống; biểu mẫu không có file tải lên → 404.</summary>
    Task<FileBieuMauResult> LayFileAsync(string maBieuMau, CancellationToken cancellationToken = default);

    /// <summary>Nhân bản các biểu mẫu chuẩn còn thiếu thành bản riêng của đợt (bỏ qua mẫu đã có trong đợt).
    /// Khi biết loại môn của đợt (HKDN/TTTN) thì chỉ nhân mẫu thuộc mục đó + mẫu dùng chung.</summary>
    Task<CloneBieuMauChuanResponse> NhanBanChuanChoDotAsync(string maDot, string? loaiMon = null, CancellationToken cancellationToken = default);

    // Mục biểu mẫu (HKDN/TTTN/TTCM…, tạo thêm mục mới khi có loại đợt mới)
    Task<List<MucBieuMauResponse>> DanhSachMucAsync(CancellationToken cancellationToken = default);
    Task<MucBieuMauResponse> TaoMucAsync(MucBieuMauRequest request, CancellationToken cancellationToken = default);
    Task<MucBieuMauResponse> SuaMucAsync(string maMuc, MucBieuMauRequest request, CancellationToken cancellationToken = default);
    Task XoaMucAsync(string maMuc, CancellationToken cancellationToken = default);
}
