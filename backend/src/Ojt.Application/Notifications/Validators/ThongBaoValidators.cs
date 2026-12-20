using FluentValidation;
using Ojt.Application.Notifications.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Application.Notifications.Validators;

public class ThongBaoQueryValidator : AbstractValidator<ThongBaoQuery>
{
    public ThongBaoQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage("Trang phải lớn hơn hoặc bằng 1.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200).WithMessage("Số dòng mỗi trang phải từ 1 đến 200.");

        RuleFor(x => x.LoaiSuKien)
            .Must(loai => string.IsNullOrWhiteSpace(loai) || LoaiSuKienThongBao.TatCa.Contains(loai))
            .WithMessage("Loại sự kiện không hợp lệ.");

        RuleFor(x => x.DenNgay)
            .Must((q, den) => !q.TuNgay.HasValue || !den.HasValue || den.Value >= q.TuNgay.Value)
            .WithMessage("Đến ngày phải lớn hơn hoặc bằng từ ngày.");
    }
}

public class GuiThongBaoRequestValidator : AbstractValidator<GuiThongBaoRequest>
{
    public GuiThongBaoRequestValidator()
    {
        RuleFor(x => x.TieuDe)
            .NotEmpty().WithMessage("Tiêu đề không được để trống.")
            .MaximumLength(150).WithMessage("Tiêu đề tối đa 150 ký tự.");

        RuleFor(x => x.NoiDung)
            .NotEmpty().WithMessage("Nội dung không được để trống.")
            .MaximumLength(1000).WithMessage("Nội dung tối đa 1000 ký tự.");

        RuleFor(x => x.UrlDiDen).MaximumLength(255).WithMessage("Đường dẫn tối đa 255 ký tự.");

        RuleFor(x => x.VaiTro)
            .Must(vaiTro => string.IsNullOrWhiteSpace(vaiTro) || VaiTro.TatCa.Contains(vaiTro))
            .WithMessage("Vai trò không hợp lệ.");

        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.MaNguoiDung)
                       || !string.IsNullOrWhiteSpace(x.VaiTro)
                       || (!string.IsNullOrWhiteSpace(x.MaDot) && !string.IsNullOrWhiteSpace(x.NhomTrienKhai)))
            .WithMessage("Phải chọn người nhận cụ thể, vai trò nhận, hoặc đợt + nhóm triển khai.")
            .OverridePropertyName("maNguoiDung");

        RuleFor(x => x.MaDot).MaximumLength(36).WithMessage("Mã đợt tối đa 36 ký tự.");
        RuleFor(x => x.NhomTrienKhai).MaximumLength(30).WithMessage("Nhóm triển khai tối đa 30 ký tự.");

        RuleFor(x => x)
            .Must(x => string.IsNullOrWhiteSpace(x.MaNguoiDung) || string.IsNullOrWhiteSpace(x.VaiTro))
            .WithMessage("Chỉ được chọn một trong hai: người nhận cụ thể hoặc vai trò.")
            .OverridePropertyName("vaiTro");
    }
}
