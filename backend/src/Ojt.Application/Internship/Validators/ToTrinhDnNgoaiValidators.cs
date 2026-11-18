using FluentValidation;
using Ojt.Application.Internship.Dtos;

namespace Ojt.Application.Internship.Validators;

public class TaoToTrinhDnNgoaiRequestValidator : AbstractValidator<TaoToTrinhDnNgoaiRequest>
{
    public TaoToTrinhDnNgoaiRequestValidator()
    {
        RuleFor(x => x.MaDot).NotEmpty().WithMessage("Đợt thực tập không được để trống.");

        RuleFor(x => x.TenDoanhNghiep).NotEmpty().WithMessage("Tên doanh nghiệp không được để trống.")
            .MaximumLength(150).WithMessage("Tên doanh nghiệp tối đa 150 ký tự.");

        RuleFor(x => x.MaSoThue).MaximumLength(15).WithMessage("Mã số thuế tối đa 15 ký tự.");
        RuleFor(x => x.DiaChi).MaximumLength(255).WithMessage("Địa chỉ tối đa 255 ký tự.");
        RuleFor(x => x.LinhVuc).MaximumLength(100).WithMessage("Lĩnh vực tối đa 100 ký tự.");
        RuleFor(x => x.ViTriThucTap).MaximumLength(100).WithMessage("Vị trí thực tập tối đa 100 ký tự.");
        RuleFor(x => x.NguoiHuongDan).MaximumLength(100).WithMessage("Người hướng dẫn tối đa 100 ký tự.");
        RuleFor(x => x.ChucVuNguoiHuongDan).MaximumLength(100).WithMessage("Chức vụ tối đa 100 ký tự.");

        RuleFor(x => x.EmailNguoiHuongDan)
            .MaximumLength(100).WithMessage("Email người hướng dẫn tối đa 100 ký tự.")
            .EmailAddress().WithMessage("Email người hướng dẫn không hợp lệ.")
            .When(x => !string.IsNullOrWhiteSpace(x.EmailNguoiHuongDan));

        RuleFor(x => x.SoDienThoaiNguoiHuongDan).MaximumLength(15).WithMessage("Số điện thoại tối đa 15 ký tự.");
        RuleFor(x => x.LyDoChon).MaximumLength(1000).WithMessage("Lý do chọn tối đa 1000 ký tự.");
    }
}

public class SuaToTrinhDnNgoaiRequestValidator : AbstractValidator<SuaToTrinhDnNgoaiRequest>
{
    public SuaToTrinhDnNgoaiRequestValidator()
    {
        RuleFor(x => x.TenDoanhNghiep).NotEmpty().WithMessage("Tên doanh nghiệp không được để trống.")
            .MaximumLength(150).WithMessage("Tên doanh nghiệp tối đa 150 ký tự.");

        RuleFor(x => x.MaSoThue).MaximumLength(15).WithMessage("Mã số thuế tối đa 15 ký tự.");
        RuleFor(x => x.DiaChi).MaximumLength(255).WithMessage("Địa chỉ tối đa 255 ký tự.");
        RuleFor(x => x.LinhVuc).MaximumLength(100).WithMessage("Lĩnh vực tối đa 100 ký tự.");
        RuleFor(x => x.ViTriThucTap).MaximumLength(100).WithMessage("Vị trí thực tập tối đa 100 ký tự.");
        RuleFor(x => x.NguoiHuongDan).MaximumLength(100).WithMessage("Người hướng dẫn tối đa 100 ký tự.");
        RuleFor(x => x.ChucVuNguoiHuongDan).MaximumLength(100).WithMessage("Chức vụ tối đa 100 ký tự.");

        RuleFor(x => x.EmailNguoiHuongDan)
            .MaximumLength(100).WithMessage("Email người hướng dẫn tối đa 100 ký tự.")
            .EmailAddress().WithMessage("Email người hướng dẫn không hợp lệ.")
            .When(x => !string.IsNullOrWhiteSpace(x.EmailNguoiHuongDan));

        RuleFor(x => x.SoDienThoaiNguoiHuongDan).MaximumLength(15).WithMessage("Số điện thoại tối đa 15 ký tự.");
        RuleFor(x => x.LyDoChon).MaximumLength(1000).WithMessage("Lý do chọn tối đa 1000 ký tự.");
    }
}

public class DuyetToTrinhRequestValidator : AbstractValidator<DuyetToTrinhRequest>
{
    public DuyetToTrinhRequestValidator()
    {
        RuleFor(x => x.GhiChuKiemTra).MaximumLength(500).WithMessage("Ghi chú kiểm tra tối đa 500 ký tự.");

        RuleFor(x => x.GhiChuKiemTra)
            .NotEmpty()
            .WithMessage("Phải ghi lý do khi từ chối tờ trình.")
            .When(x => !x.Duyet)
            .OverridePropertyName("ghiChuKiemTra");
    }
}
