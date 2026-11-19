using FluentValidation;
using Ojt.Application.Internship.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Application.Internship.Validators;

public class TaoPhienOjtRequestValidator : AbstractValidator<TaoPhienOjtRequest>
{
    public TaoPhienOjtRequestValidator()
    {
        RuleFor(x => x.MaDot).NotEmpty().WithMessage("Đợt thực tập không được để trống.");
        RuleFor(x => x.MaSinhVien).NotEmpty().WithMessage("Sinh viên không được để trống.");
        RuleFor(x => x.MaDoanhNghiep).NotEmpty().WithMessage("Doanh nghiệp không được để trống.");

        RuleFor(x => x.ViTriThucTap).MaximumLength(100).WithMessage("Vị trí thực tập tối đa 100 ký tự.");
        RuleFor(x => x.GhiChu).MaximumLength(500).WithMessage("Ghi chú tối đa 500 ký tự.");

        RuleFor(x => x)
            .Must(x => !x.NgayBatDau.HasValue || !x.NgayKetThuc.HasValue || x.NgayKetThuc > x.NgayBatDau)
            .WithMessage("Ngày kết thúc phải sau ngày bắt đầu.")
            .OverridePropertyName("ngayKetThuc");
    }
}

public class SuaPhienOjtRequestValidator : AbstractValidator<SuaPhienOjtRequest>
{
    public SuaPhienOjtRequestValidator()
    {
        RuleFor(x => x.MaDoanhNghiep).NotEmpty().WithMessage("Doanh nghiệp không được để trống.");
        RuleFor(x => x.ViTriThucTap).MaximumLength(100).WithMessage("Vị trí thực tập tối đa 100 ký tự.");
        RuleFor(x => x.GhiChu).MaximumLength(500).WithMessage("Ghi chú tối đa 500 ký tự.");

        RuleFor(x => x)
            .Must(x => !x.NgayBatDau.HasValue || !x.NgayKetThuc.HasValue || x.NgayKetThuc > x.NgayBatDau)
            .WithMessage("Ngày kết thúc phải sau ngày bắt đầu.")
            .OverridePropertyName("ngayKetThuc");
    }
}

public class DoiTrangThaiPhienRequestValidator : AbstractValidator<DoiTrangThaiPhienRequest>
{
    public DoiTrangThaiPhienRequestValidator()
    {
        RuleFor(x => x.TrangThai).NotEmpty().WithMessage("Trạng thái không được để trống.")
            .Must(t => TrangThaiPhienOjt.TatCa.Contains(t)).WithMessage("Trạng thái phiên thực tập không hợp lệ.");

        RuleFor(x => x.LyDoNghi).MaximumLength(500).WithMessage("Lý do tối đa 500 ký tự.");

        RuleFor(x => x.LyDoNghi)
            .NotEmpty()
            .WithMessage("Phải ghi lý do khi rút hoặc ngừng thực tập.")
            .When(x => x.TrangThai is TrangThaiPhienOjt.Rut or TrangThaiPhienOjt.Ngung)
            .OverridePropertyName("lyDoNghi");
    }
}
