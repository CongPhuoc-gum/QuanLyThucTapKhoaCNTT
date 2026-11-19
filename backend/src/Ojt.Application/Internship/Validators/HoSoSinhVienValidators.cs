using FluentValidation;
using Ojt.Application.Internship.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Application.Internship.Validators;

public class TaoChungChiRequestValidator : AbstractValidator<TaoChungChiRequest>
{
    public TaoChungChiRequestValidator()
    {
        RuleFor(x => x.TenChungChi).NotEmpty().WithMessage("Tên chứng chỉ không được để trống.")
            .MaximumLength(60).WithMessage("Tên chứng chỉ tối đa 60 ký tự.");

        RuleFor(x => x.NgonNgu).MaximumLength(20).WithMessage("Ngôn ngữ tối đa 20 ký tự.");
        RuleFor(x => x.CapDo).MaximumLength(20).WithMessage("Cấp độ tối đa 20 ký tự.");
        RuleFor(x => x.NoiCap).MaximumLength(100).WithMessage("Nơi cấp tối đa 100 ký tự.");
        RuleFor(x => x.UrlFileScan).MaximumLength(255).WithMessage("Đường dẫn file scan tối đa 255 ký tự.");

        // numeric(4,2): tối đa 99.99
        RuleFor(x => x.SoDiem)
            .Must(d => !d.HasValue || (d.Value >= 0m && d.Value <= 99.99m))
            .WithMessage("Điểm chứng chỉ phải trong khoảng 0–99.99.");

        RuleFor(x => x)
            .Must(x => !x.NgayCap.HasValue || !x.NgayHetHan.HasValue || x.NgayHetHan >= x.NgayCap)
            .WithMessage("Ngày hết hạn phải sau hoặc bằng ngày cấp.")
            .OverridePropertyName("ngayHetHan");
    }
}

public class SuaChungChiRequestValidator : AbstractValidator<SuaChungChiRequest>
{
    public SuaChungChiRequestValidator()
    {
        Include(new TaoChungChiRequestValidator());
    }
}

public class XacMinhChungChiRequestValidator : AbstractValidator<XacMinhChungChiRequest>
{
    public XacMinhChungChiRequestValidator()
    {
        RuleFor(x => x.GhiChu).MaximumLength(500).WithMessage("Ghi chú tối đa 500 ký tự.");

        RuleFor(x => x.GhiChu)
            .NotEmpty()
            .WithMessage("Phải ghi lý do khi từ chối chứng chỉ.")
            .When(x => !x.Duyet)
            .OverridePropertyName("ghiChu");
    }
}

public class TaoKyNangRequestValidator : AbstractValidator<TaoKyNangRequest>
{
    public TaoKyNangRequestValidator()
    {
        RuleFor(x => x.MaDanhMucKyNang).NotEmpty().WithMessage("Danh mục kỹ năng không được để trống.");

        RuleFor(x => x.MucDo)
            .Must(m => !m.HasValue || (m.Value >= 1 && m.Value <= 10))
            .WithMessage("Mức độ kỹ năng phải trong khoảng 1–10.");

        // numeric(3,1): tối đa 99.9
        RuleFor(x => x.SoNamKinhNghiem)
            .Must(s => !s.HasValue || (s.Value >= 0m && s.Value <= 99.9m))
            .WithMessage("Số năm kinh nghiệm phải trong khoảng 0–99.9.");

        RuleFor(x => x.MoTa).MaximumLength(500).WithMessage("Mô tả tối đa 500 ký tự.");
    }
}

public class SuaKyNangRequestValidator : AbstractValidator<SuaKyNangRequest>
{
    public SuaKyNangRequestValidator()
    {
        RuleFor(x => x.MucDo)
            .Must(m => !m.HasValue || (m.Value >= 1 && m.Value <= 10))
            .WithMessage("Mức độ kỹ năng phải trong khoảng 1–10.");

        RuleFor(x => x.SoNamKinhNghiem)
            .Must(s => !s.HasValue || (s.Value >= 0m && s.Value <= 99.9m))
            .WithMessage("Số năm kinh nghiệm phải trong khoảng 0–99.9.");

        RuleFor(x => x.MoTa).MaximumLength(500).WithMessage("Mô tả tối đa 500 ký tự.");
    }
}

public class TaoKinhNghiemRequestValidator : AbstractValidator<TaoKinhNghiemRequest>
{
    public TaoKinhNghiemRequestValidator()
    {
        RuleFor(x => x.TenCongTy).MaximumLength(150).WithMessage("Tên công ty tối đa 150 ký tự.");
        RuleFor(x => x.ViTriLamViec).MaximumLength(100).WithMessage("Vị trí làm việc tối đa 100 ký tự.");
        RuleFor(x => x.LinhVuc).MaximumLength(100).WithMessage("Lĩnh vực tối đa 100 ký tự.");
        RuleFor(x => x.MoTaCongViec).MaximumLength(1000).WithMessage("Mô tả công việc tối đa 1000 ký tự.");

        RuleFor(x => x)
            .Must(x => !x.TuNgay.HasValue || !x.DenNgay.HasValue || x.DenNgay >= x.TuNgay)
            .WithMessage("Ngày kết thúc phải sau hoặc bằng ngày bắt đầu.")
            .OverridePropertyName("denNgay");
    }
}

public class SuaKinhNghiemRequestValidator : AbstractValidator<SuaKinhNghiemRequest>
{
    public SuaKinhNghiemRequestValidator()
    {
        Include(new TaoKinhNghiemRequestValidator());
    }
}
