using FluentValidation;
using Ojt.Application.Scoring.Dtos;

namespace Ojt.Application.Scoring.Validators;

public class TaoHoiDongRequestValidator : AbstractValidator<TaoHoiDongRequest>
{
    public TaoHoiDongRequestValidator()
    {
        RuleFor(x => x.MaDot).NotEmpty().WithMessage("Đợt thực tập không được để trống.");
        RuleFor(x => x.TenHoiDong).NotEmpty().WithMessage("Tên hội đồng không được để trống.")
            .MaximumLength(150).WithMessage("Tên hội đồng tối đa 150 ký tự.");
        RuleFor(x => x.Phong).MaximumLength(100).WithMessage("Phòng tối đa 100 ký tự.");
        RuleFor(x => x.GhiChu).MaximumLength(500).WithMessage("Ghi chú tối đa 500 ký tự.");
        RuleFor(x => x.MaCacGiangVien).NotEmpty().WithMessage("Hội đồng cần ít nhất 1 giảng viên thành viên.");
    }
}

public class TaoHangLoatHoiDongRequestValidator : AbstractValidator<TaoHangLoatHoiDongRequest>
{
    public TaoHangLoatHoiDongRequestValidator()
    {
        RuleFor(x => x.MaDot).NotEmpty().WithMessage("Đợt thực tập không được để trống.");
        RuleFor(x => x.CacHoiDong).NotEmpty().WithMessage("Danh sách hội đồng không được để trống.");
        RuleForEach(x => x.CacHoiDong).ChildRules(hd =>
        {
            hd.RuleFor(x => x.TenHoiDong).NotEmpty().WithMessage("Tên hội đồng không được để trống.")
                .MaximumLength(150).WithMessage("Tên hội đồng tối đa 150 ký tự.");
            hd.RuleFor(x => x.Phong).MaximumLength(100).WithMessage("Phòng tối đa 100 ký tự.");
            hd.RuleFor(x => x.MaCacGiangVien).NotEmpty().WithMessage("Hội đồng cần ít nhất 1 giảng viên thành viên.");
        });
    }
}

public class SuaHoiDongRequestValidator : AbstractValidator<SuaHoiDongRequest>
{
    public SuaHoiDongRequestValidator()
    {
        RuleFor(x => x.TenHoiDong).NotEmpty().WithMessage("Tên hội đồng không được để trống.")
            .MaximumLength(150).WithMessage("Tên hội đồng tối đa 150 ký tự.");
        RuleFor(x => x.Phong).MaximumLength(100).WithMessage("Phòng tối đa 100 ký tự.");
        RuleFor(x => x.GhiChu).MaximumLength(500).WithMessage("Ghi chú tối đa 500 ký tự.");
        RuleFor(x => x.MaCacGiangVien).NotEmpty().WithMessage("Hội đồng cần ít nhất 1 giảng viên thành viên.");
    }
}

public class GanSinhVienHoiDongRequestValidator : AbstractValidator<GanSinhVienHoiDongRequest>
{
    public GanSinhVienHoiDongRequestValidator()
    {
        RuleFor(x => x.MaCacSinhVien).NotEmpty().WithMessage("Danh sách sinh viên không được để trống.");
    }
}

public class NhapDiemHoiDongRequestValidator : AbstractValidator<NhapDiemHoiDongRequest>
{
    public NhapDiemHoiDongRequestValidator()
    {
        RuleFor(x => x.Diem).InclusiveBetween(0m, 10m)
            .WithMessage("Điểm hội đồng phải từ 0 đến 10.");
        RuleFor(x => x.GhiChu).MaximumLength(500).WithMessage("Ghi chú tối đa 500 ký tự.");
    }
}
