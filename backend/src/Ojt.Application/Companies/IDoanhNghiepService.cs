using Ojt.Application.Companies.Dtos;

namespace Ojt.Application.Companies;

/// <summary>Tra cứu doanh nghiệp dùng chung cho các ô chọn trong hệ thống.</summary>
public interface IDoanhNghiepService
{
    Task<List<DoanhNghiepLookupResponse>> DanhSachAsync(
        string? tuKhoa,
        CancellationToken cancellationToken = default);
}
