namespace Ojt.Domain.Entities;

/// <summary>Bảng yeu_cau_ky_nang — kỹ năng mà một bài tuyển dụng yêu cầu (P2.2).</summary>
public class YeuCauKyNang : BaseEntity, IDeleteAuditable
{
    public string MaBai { get; set; } = string.Empty;
    public string MaDanhMucKyNang { get; set; } = string.Empty;
    public short? MucDoToiThieu { get; set; }
    public bool BatBuoc { get; set; }

    public DanhMucKyNang? DanhMucKyNang { get; set; }
}
