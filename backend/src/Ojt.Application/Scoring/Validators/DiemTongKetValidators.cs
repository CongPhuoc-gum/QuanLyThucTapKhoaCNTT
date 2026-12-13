using FluentValidation;
using Ojt.Application.Scoring.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Application.Scoring.Validators;

public class ChotDiemRequestValidator : AbstractValidator<ChotDiemRequest>
{
    public ChotDiemRequestValidator()
    {
        RuleFor(x => x.MaPhien).NotEmpty().WithMessage("Phiên thực tập không được để trống.");
    }
}

public class DieuChinhDiemRequestValidator : AbstractValidator<DieuChinhDiemRequest>
{
    public DieuChinhDiemRequestValidator()
    {
        RuleFor(x => x.DiemTongDieuChinh)
            .InclusiveBetween(0m, 100m)
            .WithMessage("Điểm điều chỉnh phải từ 0 đến 100.")
            .When(x => x.DiemTongDieuChinh.HasValue);

        RuleFor(x => x.LyDoSuaDiem)
            .MaximumLength(500).WithMessage("Lý do sửa điểm tối đa 500 ký tự.")
            .NotEmpty().WithMessage("Phải ghi lý do khi điều chỉnh điểm tổng kết.")
            .When(x => x.DiemTongDieuChinh.HasValue);
    }
}

public class NhapThanhPhanRequestValidator : AbstractValidator<NhapThanhPhanRequest>
{
    public NhapThanhPhanRequestValidator()
    {
        RuleFor(x => x.Diem).InclusiveBetween(0m, 100m)
            .WithMessage("Điểm thành phần phải từ 0 đến 100.");
        RuleFor(x => x.GhiChu).MaximumLength(500).WithMessage("Ghi chú tối đa 500 ký tự.");
    }
}

public class KhoaDiemRequestValidator : AbstractValidator<KhoaDiemRequest>
{
    public KhoaDiemRequestValidator()
    {
        RuleFor(x => x.GhiChu).MaximumLength(500).WithMessage("Ghi chú tối đa 500 ký tự.");
    }
}

public class DashboardDiemQueryValidator : AbstractValidator<DashboardDiemQuery>
{
    public DashboardDiemQueryValidator()
    {
        RuleFor(x => x.MaDot).NotEmpty().WithMessage("Đợt thực tập không được để trống.");
    }
}

public class DiemTongKetQueryValidator : AbstractValidator<DiemTongKetQuery>
{
    public DiemTongKetQueryValidator()
    {
        RuleFor(x => x.XepLoai)
            .Must(x => string.IsNullOrWhiteSpace(x) || XepLoai.TatCa.Contains(x))
            .WithMessage("Xếp loại không hợp lệ.");

        RuleFor(x => x.TrangThaiKhoa)
            .Must(x => string.IsNullOrWhiteSpace(x) || TrangThaiKhoaDiem.TatCa.Contains(x))
            .WithMessage("Trạng thái khóa không hợp lệ.");
    }
}
