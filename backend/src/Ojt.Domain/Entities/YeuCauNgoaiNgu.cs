namespace Ojt.Domain.Entities;

/// <summary>Bảng yeu_cau_ngoai_ngu — yêu cầu ngoại ngữ của bài tuyển dụng (P2.2).</summary>
public class YeuCauNgoaiNgu : BaseEntity, IDeleteAuditable
{
    public string MaBai { get; set; } = string.Empty;
    public string NgonNgu { get; set; } = string.Empty;
    public decimal? DiemToiThieu { get; set; }
    public string? CapDoToiThieu { get; set; }
    public bool BatBuoc { get; set; }
}
