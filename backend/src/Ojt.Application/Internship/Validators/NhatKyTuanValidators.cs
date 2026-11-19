using FluentValidation;
using Ojt.Application.Internship.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Application.Internship.Validators;

public class TaoNhatKyTuanRequestValidator : AbstractValidator<TaoNhatKyTuanRequest>
{
    public TaoNhatKyTuanRequestValidator()
    {
        RuleFor(x => x.MaPhien).NotEmpty().WithMessage("Phiên thực tập không được để trống.");

        RuleFor(x => x.Tuan)
            .InclusiveBetween(GioiHanP3.TuanNhoNhat, GioiHanP3.TuanLonNhat)
            .WithMessage($"Tuần phải trong khoảng {GioiHanP3.TuanNhoNhat}–{GioiHanP3.TuanLonNhat}.");

        RuleFor(x => x.NoiDungCongViec).NotEmpty().WithMessage("Nội dung công việc không được để trống.")
            .MaximumLength(2000).WithMessage("Nội dung công việc tối đa 2000 ký tự.");

        RuleFor(x => x.ThanhTichDuoc).MaximumLength(1000).WithMessage("Thành tích tối đa 1000 ký tự.");
        RuleFor(x => x.VanDeKhoKhan).MaximumLength(1000).WithMessage("Vấn đề khó khăn tối đa 1000 ký tự.");
        RuleFor(x => x.KeHoachTuanSau).MaximumLength(1000).WithMessage("Kế hoạch tuần sau tối đa 1000 ký tự.");
        RuleFor(x => x.UrlFileKy).MaximumLength(255).WithMessage("Đường dẫn file tối đa 255 ký tự.");
    }
}

public class SuaNhatKyTuanRequestValidator : AbstractValidator<SuaNhatKyTuanRequest>
{
    public SuaNhatKyTuanRequestValidator()
    {
        RuleFor(x => x.NoiDungCongViec).NotEmpty().WithMessage("Nội dung công việc không được để trống.")
            .MaximumLength(2000).WithMessage("Nội dung công việc tối đa 2000 ký tự.");

        RuleFor(x => x.ThanhTichDuoc).MaximumLength(1000).WithMessage("Thành tích tối đa 1000 ký tự.");
        RuleFor(x => x.VanDeKhoKhan).MaximumLength(1000).WithMessage("Vấn đề khó khăn tối đa 1000 ký tự.");
        RuleFor(x => x.KeHoachTuanSau).MaximumLength(1000).WithMessage("Kế hoạch tuần sau tối đa 1000 ký tự.");
        RuleFor(x => x.UrlFileKy).MaximumLength(255).WithMessage("Đường dẫn file tối đa 255 ký tự.");
    }
}

public class DuyetNhatKyRequestValidator : AbstractValidator<DuyetNhatKyRequest>
{
    public DuyetNhatKyRequestValidator()
    {
        RuleFor(x => x.DanhGia)
            .Must(v => !v.HasValue || (v >= GioiHanP3.DiemDanhGiaNhoNhat && v <= GioiHanP3.DiemDanhGiaLonNhat))
            .WithMessage($"Điểm đánh giá phải trong khoảng {GioiHanP3.DiemDanhGiaNhoNhat}–{GioiHanP3.DiemDanhGiaLonNhat}.");

        RuleFor(x => x.DanhGia)
            .Must(v => v.HasValue)
            .WithMessage("Phải nhập điểm đánh giá khi duyệt nhật ký.")
            .When(x => x.Duyet)
            .OverridePropertyName("danhGia");

        RuleFor(x => x.NhanXet)
            .NotEmpty()
            .WithMessage("Phải ghi nhận xét khi không duyệt nhật ký.")
            .When(x => !x.Duyet)
            .OverridePropertyName("nhanXet");

        RuleFor(x => x.NhanXet).MaximumLength(500).WithMessage("Nhận xét tối đa 500 ký tự.");
    }
}

public class DuyetThayNhatKyRequestValidator : AbstractValidator<DuyetThayNhatKyRequest>
{
    public DuyetThayNhatKyRequestValidator()
    {
        RuleFor(x => x.DanhGia)
            .Must(v => v.HasValue)
            .WithMessage("Phải nhập điểm đánh giá khi duyệt thay.");

        RuleFor(x => x.DanhGia)
            .Must(v => !v.HasValue || (v >= GioiHanP3.DiemDanhGiaNhoNhat && v <= GioiHanP3.DiemDanhGiaLonNhat))
            .WithMessage($"Điểm đánh giá phải trong khoảng {GioiHanP3.DiemDanhGiaNhoNhat}–{GioiHanP3.DiemDanhGiaLonNhat}.");

        RuleFor(x => x.LyDo).NotEmpty().WithMessage("Lý do duyệt thay không được để trống.")
            .MaximumLength(500).WithMessage("Lý do duyệt thay tối đa 500 ký tự.");
    }
}

public class DanhGiaGiangVienRequestValidator : AbstractValidator<DanhGiaGiangVienRequest>
{
    public DanhGiaGiangVienRequestValidator()
    {
        RuleFor(x => x.DanhGia)
            .InclusiveBetween((short)GioiHanP3.DiemDanhGiaNhoNhat, (short)GioiHanP3.DiemDanhGiaLonNhat)
            .WithMessage($"Điểm đánh giá phải trong khoảng {GioiHanP3.DiemDanhGiaNhoNhat}–{GioiHanP3.DiemDanhGiaLonNhat}.");

        RuleFor(x => x.NhanXet).MaximumLength(500).WithMessage("Nhận xét tối đa 500 ký tự.");
    }
}
