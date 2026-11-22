using FluentValidation;
using Ojt.Application.Scoring.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Application.Scoring.Validators;

/// <summary>Quy tắc chung cho danh sách điểm tiêu chí gửi lên khi chấm.</summary>
internal static class KiemTraDiemChiTiet
{
    public static void ApDung(AbstractValidator<ChamDiemRequest> validator)
    {
        validator.RuleFor(x => x.DiemChiTiet)
            .NotEmpty().WithMessage("Phải chấm đủ các tiêu chí của bộ rubric.")
            .OverridePropertyName("diemChiTiet");

        validator.RuleForEach(x => x.DiemChiTiet).ChildRules(item =>
        {
            item.RuleFor(x => x.MaTieuChi).NotEmpty().WithMessage("Mã tiêu chí không được để trống.");

            item.RuleFor(x => x.Diem)
                .InclusiveBetween(GioiHanP4.DiemTieuChiNhoNhat, GioiHanP4.DiemTieuChiLonNhat)
                .WithMessage($"Điểm mỗi tiêu chí phải từ {GioiHanP4.DiemTieuChiNhoNhat} đến {GioiHanP4.DiemTieuChiLonNhat}.");
        });

        validator.RuleFor(x => x.DiemChiTiet)
            .Must(ds => ds.Select(d => d.MaTieuChi).Distinct().Count() == ds.Count)
            .WithMessage("Mỗi tiêu chí chỉ được chấm một lần.")
            .When(x => x.DiemChiTiet.Count > 0)
            .OverridePropertyName("diemChiTiet");
    }

    public static void ApDung(AbstractValidator<SuaDiemRequest> validator)
    {
        validator.RuleFor(x => x.DiemChiTiet)
            .NotEmpty().WithMessage("Phải chấm đủ các tiêu chí của bộ rubric.")
            .OverridePropertyName("diemChiTiet");

        validator.RuleForEach(x => x.DiemChiTiet).ChildRules(item =>
        {
            item.RuleFor(x => x.MaTieuChi).NotEmpty().WithMessage("Mã tiêu chí không được để trống.");

            item.RuleFor(x => x.Diem)
                .InclusiveBetween(GioiHanP4.DiemTieuChiNhoNhat, GioiHanP4.DiemTieuChiLonNhat)
                .WithMessage($"Điểm mỗi tiêu chí phải từ {GioiHanP4.DiemTieuChiNhoNhat} đến {GioiHanP4.DiemTieuChiLonNhat}.");
        });

        validator.RuleFor(x => x.DiemChiTiet)
            .Must(ds => ds.Select(d => d.MaTieuChi).Distinct().Count() == ds.Count)
            .WithMessage("Mỗi tiêu chí chỉ được chấm một lần.")
            .When(x => x.DiemChiTiet.Count > 0)
            .OverridePropertyName("diemChiTiet");
    }
}

public class ChamDiemRequestValidator : AbstractValidator<ChamDiemRequest>
{
    public ChamDiemRequestValidator()
    {
        RuleFor(x => x.MaPhien).NotEmpty().WithMessage("Phiên thực tập không được để trống.");
        RuleFor(x => x.MaBoRubric).NotEmpty().WithMessage("Bộ rubric không được để trống.");
        RuleFor(x => x.NhanXet).MaximumLength(1000).WithMessage("Nhận xét tối đa 1000 ký tự.");

        KiemTraDiemChiTiet.ApDung(this);
    }
}

public class SuaDiemRequestValidator : AbstractValidator<SuaDiemRequest>
{
    public SuaDiemRequestValidator()
    {
        RuleFor(x => x.MaBoRubric).NotEmpty().WithMessage("Bộ rubric không được để trống.");
        RuleFor(x => x.NhanXet).MaximumLength(1000).WithMessage("Nhận xét tối đa 1000 ký tự.");

        KiemTraDiemChiTiet.ApDung(this);
    }
}

public class XacNhanDanhGiaRequestValidator : AbstractValidator<XacNhanDanhGiaRequest>
{
    public XacNhanDanhGiaRequestValidator()
    {
        RuleFor(x => x.GhiChu).MaximumLength(500).WithMessage("Ghi chú tối đa 500 ký tự.");
    }
}
