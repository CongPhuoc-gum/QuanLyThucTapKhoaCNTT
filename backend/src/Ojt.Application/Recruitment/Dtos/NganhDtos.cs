namespace Ojt.Application.Recruitment.Dtos;

/// <summary>Một ngành đào tạo trong danh mục nganh (DN tuyển theo ngành, SV thuộc ngành).</summary>
public class NganhResponse
{
    public string MaNganh { get; set; } = string.Empty;
    public string TenNganh { get; set; } = string.Empty;
    public string? TenKhoa { get; set; }
}
