using Ojt.Application.Recruitment.Dtos;

namespace Ojt.Application.Recruitment;

/// <summary>Danh mục ngành đào tạo của trường (chỉ đọc).</summary>
public interface INganhService
{
    Task<IReadOnlyList<NganhResponse>> DanhSachAsync(CancellationToken cancellationToken = default);
}
