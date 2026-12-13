using Ojt.Application.Internship.Dtos;

namespace Ojt.Application.Internship;

/// <summary>Danh mục biểu mẫu (link ngoài) — đọc cho mọi vai trò đăng nhập, ghi cho GiáoVu/Admin.</summary>
public interface IBieuMauService
{
    Task<List<BieuMauResponse>> DanhSachAsync(CancellationToken cancellationToken = default);
    Task<BieuMauResponse> TaoAsync(TaoBieuMauRequest request, CancellationToken cancellationToken = default);
    Task<BieuMauResponse> SuaAsync(string maBieuMau, SuaBieuMauRequest request, CancellationToken cancellationToken = default);
    Task XoaAsync(string maBieuMau, CancellationToken cancellationToken = default);
}
