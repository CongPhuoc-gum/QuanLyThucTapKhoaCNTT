using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Ojt.Application.Common;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Data;

/// <summary>
/// DbContext ánh xạ entity PascalCase sang bảng/cột snake_case của PostgreSQL.
/// </summary>
public class AppDbContext : DbContext, IAppDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<NguoiDung> NguoiDungs => Set<NguoiDung>();
    public DbSet<SinhVien> SinhViens => Set<SinhVien>();
    public DbSet<GiangVien> GiangViens => Set<GiangVien>();
    public DbSet<GiaoVu> GiaoVus => Set<GiaoVu>();
    public DbSet<DoanhNghiep> DoanhNghieps => Set<DoanhNghiep>();
    public DbSet<NhanVienDn> NhanVienDns => Set<NhanVienDn>();
    public DbSet<DeXuatDoanhNghiep> DeXuatDoanhNghieps => Set<DeXuatDoanhNghiep>();
    public DbSet<YeuCauThemSlot> YeuCauThemSlots => Set<YeuCauThemSlot>();
    public DbSet<DonSv> DonSvs => Set<DonSv>();
    public DbSet<DiemThanhPhan> DiemThanhPhans => Set<DiemThanhPhan>();
    public DbSet<HoiDong> HoiDongs => Set<HoiDong>();
    public DbSet<HoiDongThanhVien> HoiDongThanhViens => Set<HoiDongThanhVien>();
    public DbSet<HoiDongSinhVien> HoiDongSinhViens => Set<HoiDongSinhVien>();
    public DbSet<DiemHoiDong> DiemHoiDongs => Set<DiemHoiDong>();
    public DbSet<FeedbackDn> FeedbackDns => Set<FeedbackDn>();
    public DbSet<LichSuThuDn> LichSuThuDns => Set<LichSuThuDn>();
    public DbSet<NhatKyHeThong> NhatKyHeThongs => Set<NhatKyHeThong>();
    public DbSet<LanImport> LanImports => Set<LanImport>();
    public DbSet<DotOjt> DotOjts => Set<DotOjt>();
    public DbSet<DotThanhPhanDiem> DotThanhPhanDiems => Set<DotThanhPhanDiem>();
    public DbSet<BieuMau> BieuMaus => Set<BieuMau>();
    public DbSet<MucBieuMau> MucBieuMaus => Set<MucBieuMau>();
    public DbSet<DanhMucKyNang> DanhMucKyNangs => Set<DanhMucKyNang>();
    public DbSet<BaiTuyenDung> BaiTuyenDungs => Set<BaiTuyenDung>();
    public DbSet<YeuCauKyNang> YeuCauKyNangs => Set<YeuCauKyNang>();
    public DbSet<YeuCauNgoaiNgu> YeuCauNgoaiNgus => Set<YeuCauNgoaiNgu>();
    public DbSet<HoSoUngTuyen> HoSoUngTuyens => Set<HoSoUngTuyen>();
    public DbSet<HoSoCaNhan> HoSoCaNhans => Set<HoSoCaNhan>();
    public DbSet<HocPhan> HocPhans => Set<HocPhan>();
    public DbSet<DangKyMon> DangKyMons => Set<DangKyMon>();
    public DbSet<Nganh> Nganhs => Set<Nganh>();

    // P3 — phiên thực tập, nhật ký, bài nộp, DN ngoài, hồ sơ SV
    public DbSet<PhienOjt> PhienOjts => Set<PhienOjt>();
    public DbSet<NhatKyTuan> NhatKyTuans => Set<NhatKyTuan>();
    public DbSet<LichBaoCao> LichBaoCaos => Set<LichBaoCao>();
    public DbSet<BaiNop> BaiNops => Set<BaiNop>();
    public DbSet<ToTrinhDoanhNghiepNgoai> ToTrinhDoanhNghiepNgoais => Set<ToTrinhDoanhNghiepNgoai>();
    public DbSet<ChungChiNgoaiNgu> ChungChiNgoaiNgus => Set<ChungChiNgoaiNgu>();
    public DbSet<KyNang> KyNangs => Set<KyNang>();
    public DbSet<KinhNghiem> KinhNghiems => Set<KinhNghiem>();

    // P4 — rubric & chấm điểm
    public DbSet<BoRubric> BoRubrics => Set<BoRubric>();
    public DbSet<TieuChiRubric> TieuChiRubrics => Set<TieuChiRubric>();
    public DbSet<DanhGiaThucTap> DanhGiaThucTaps => Set<DanhGiaThucTap>();
    public DbSet<DanhGiaSanPham> DanhGiaSanPhams => Set<DanhGiaSanPham>();
    public DbSet<DiemTongKet> DiemTongKets => Set<DiemTongKet>();

    // P5 - thong bao
    public DbSet<ThongBao> ThongBaos => Set<ThongBao>();
    public DbSet<HangDoiMail> HangDoiMails => Set<HangDoiMail>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<NguoiDung>(e =>
        {
            e.ToTable("nguoi_dung");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_nguoi_dung").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.HoTen).HasColumnName("ho_ten").HasMaxLength(100).IsRequired();
            e.Property(x => x.Email).HasColumnName("email").HasMaxLength(150).IsRequired();
            e.Property(x => x.VaiTro).HasColumnName("vai_tro").HasMaxLength(20).IsRequired();
            e.Property(x => x.VaiTroPhu).HasColumnName("vai_tro_phu").HasMaxLength(100);
            e.Property(x => x.MatKhauHash).HasColumnName("mat_khau_hash").HasMaxLength(255);
            e.Property(x => x.PhaiDoiMatKhau).HasColumnName("phai_doi_mat_khau");
            e.Property(x => x.GioiTinh).HasColumnName("gioi_tinh").HasMaxLength(10);
            e.Property(x => x.NgaySinh).HasColumnName("ngay_sinh");
            e.Property(x => x.Cccd).HasColumnName("cccd").HasMaxLength(12);
            e.Property(x => x.CccdNgayCap).HasColumnName("cccd_ngay_cap");
            e.Property(x => x.CccdNoiCap).HasColumnName("cccd_noi_cap").HasMaxLength(100);
            e.Property(x => x.SoDienThoai).HasColumnName("so_dien_thoai").HasMaxLength(15);
            e.Property(x => x.AnhDaiDien).HasColumnName("anh_dai_dien").HasMaxLength(255);
            e.Property(x => x.DiaChiThuongTru).HasColumnName("dia_chi_thuong_tru").HasMaxLength(255);
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(20).IsRequired();
            e.Property(x => x.MaGiaoVuCap).HasColumnName("ma_giao_vu_cap").HasColumnType("char(36)");
            e.Property(x => x.NgayCapTaiKhoan).HasColumnName("ngay_cap_tai_khoan");
            e.Property(x => x.MaNguoiKhoa).HasColumnName("ma_nguoi_khoa").HasColumnType("char(36)");
            e.Property(x => x.NgayKhoa).HasColumnName("ngay_khoa");
            e.Property(x => x.LyDoKhoa).HasColumnName("ly_do_khoa").HasMaxLength(300);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasIndex(x => x.Email).IsUnique();
        });

        b.Entity<Nganh>(e =>
        {
            e.ToTable("nganh");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_nganh").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.TenNganh).HasColumnName("ten_nganh").HasMaxLength(150).IsRequired();
            e.Property(x => x.TenKhoa).HasColumnName("ten_khoa").HasMaxLength(150);
            e.Property(x => x.ThuTu).HasColumnName("thu_tu");
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");
            e.HasIndex(x => x.TenNganh).IsUnique();
        });

        b.Entity<SinhVien>(e =>
        {
            e.ToTable("sinh_vien");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_sinh_vien").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaNguoiDung).HasColumnName("ma_nguoi_dung").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaSoSinhVien).HasColumnName("ma_so_sinh_vien").HasMaxLength(15).IsRequired();
            e.Property(x => x.Lop).HasColumnName("lop").HasMaxLength(15);
            e.Property(x => x.Khoa).HasColumnName("khoa").HasMaxLength(100);
            e.Property(x => x.NganhHoc).HasColumnName("nganh_hoc").HasMaxLength(100);
            e.Property(x => x.MaNganh).HasColumnName("ma_nganh").HasColumnType("char(36)");
            e.Property(x => x.HeDaoTao).HasColumnName("he_dao_tao").HasMaxLength(15);
            e.Property(x => x.DiemTichLuy).HasColumnName("diem_tich_luy").HasPrecision(4, 2);
            e.Property(x => x.UrlCv).HasColumnName("url_cv").HasMaxLength(255);
            e.Property(x => x.UrlAnhThe).HasColumnName("url_anh_the").HasMaxLength(255);
            e.Property(x => x.GhiChu).HasColumnName("ghi_chu").HasMaxLength(500);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasOne(x => x.NguoiDung).WithOne(n => n.SinhVien)
                .HasForeignKey<SinhVien>(x => x.MaNguoiDung).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Nganh).WithMany()
                .HasForeignKey(x => x.MaNganh).OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<GiangVien>(e =>
        {
            e.ToTable("giang_vien");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_giang_vien").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaNguoiDung).HasColumnName("ma_nguoi_dung").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaSoGiangVien).HasColumnName("ma_so_giang_vien").HasMaxLength(15).IsRequired();
            e.Property(x => x.HocVi).HasColumnName("hoc_vi").HasMaxLength(30);
            e.Property(x => x.BoMon).HasColumnName("bo_mon").HasMaxLength(100);
            e.Property(x => x.ChuyenMon).HasColumnName("chuyen_mon").HasMaxLength(100);
            e.Property(x => x.ChucVu).HasColumnName("chuc_vu").HasMaxLength(100);
            e.Property(x => x.SoSinhVienToiDa).HasColumnName("so_sinh_vien_toi_da");
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasOne(x => x.NguoiDung).WithOne(n => n.GiangVien)
                .HasForeignKey<GiangVien>(x => x.MaNguoiDung).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<GiaoVu>(e =>
        {
            e.ToTable("giao_vu");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_giao_vu").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaNguoiDung).HasColumnName("ma_nguoi_dung").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaSoCanBo).HasColumnName("ma_so_can_bo").HasMaxLength(15).IsRequired();
            e.Property(x => x.BoPhan).HasColumnName("bo_phan").HasMaxLength(100);
            e.Property(x => x.ChucVu).HasColumnName("chuc_vu").HasMaxLength(100);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasOne(x => x.NguoiDung).WithOne(n => n.GiaoVu)
                .HasForeignKey<GiaoVu>(x => x.MaNguoiDung).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<DoanhNghiep>(e =>
        {
            e.ToTable("doanh_nghiep");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_doanh_nghiep").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.TenDoanhNghiep).HasColumnName("ten_doanh_nghiep").HasMaxLength(150).IsRequired();
            e.Property(x => x.MaSoThue).HasColumnName("ma_so_thue").HasMaxLength(15).IsRequired();
            e.Property(x => x.LinhVuc).HasColumnName("linh_vuc").HasMaxLength(100);
            e.Property(x => x.Website).HasColumnName("website").HasMaxLength(200);
            e.Property(x => x.EmailLienHe).HasColumnName("email_lien_he").HasMaxLength(100);
            e.Property(x => x.SoDienThoaiLienHe).HasColumnName("so_dien_thoai_lien_he").HasMaxLength(15);
            e.Property(x => x.DiaChiTruSo).HasColumnName("dia_chi_tru_so").HasMaxLength(255);
            e.Property(x => x.DiaChiChiNhanhThucTap).HasColumnName("dia_chi_chi_nhanh_thuc_tap").HasMaxLength(255);
            e.Property(x => x.TinhThanh).HasColumnName("tinh_thanh").HasMaxLength(50);
            e.Property(x => x.AnhLogo).HasColumnName("anh_logo").HasMaxLength(255);
            e.Property(x => x.GioiThieu).HasColumnName("gioi_thieu").HasMaxLength(1000);
            e.Property(x => x.LoaiDoanhNghiep).HasColumnName("loai_doanh_nghiep").HasMaxLength(20);
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(20).IsRequired();
            e.Property(x => x.NgayBatDauHopTac).HasColumnName("ngay_bat_dau_hop_tac");
            e.Property(x => x.NgayKetThucHopTac).HasColumnName("ngay_ket_thuc_hop_tac");
            e.Property(x => x.MaGiaoVuPhuTrach).HasColumnName("ma_giao_vu_phu_trach").HasColumnType("char(36)");
            e.Property(x => x.GhiChu).HasColumnName("ghi_chu").HasMaxLength(500);
            e.Property(x => x.NguonGoc).HasColumnName("nguon_goc").HasMaxLength(20);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");
        });

        b.Entity<NhanVienDn>(e =>
        {
            e.ToTable("nhan_vien_dn");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_nhan_vien").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaDoanhNghiep).HasColumnName("ma_doanh_nghiep").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaNguoiDung).HasColumnName("ma_nguoi_dung").HasColumnType("char(36)");
            e.Property(x => x.ChucDanh).HasColumnName("chuc_danh").HasMaxLength(100);
            e.Property(x => x.BoPhan).HasColumnName("bo_phan").HasMaxLength(100);
            e.Property(x => x.NamKinhNghiem).HasColumnName("nam_kinh_nghiem");
            e.Property(x => x.SoSinhVienHuongDanToiDa).HasColumnName("so_sinh_vien_huong_dan_toi_da");
            e.Property(x => x.TrangThaiHuongDan).HasColumnName("trang_thai_huong_dan").HasMaxLength(20);
            e.Property(x => x.VaiTroNoiBo).HasColumnName("vai_tro_noi_bo").HasMaxLength(20).IsRequired();
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasOne(x => x.DoanhNghiep).WithMany()
                .HasForeignKey(x => x.MaDoanhNghiep);

            e.HasOne(x => x.NguoiDung).WithOne(n => n.NhanVienDn)
                .HasForeignKey<NhanVienDn>(x => x.MaNguoiDung);
        });

        b.Entity<DeXuatDoanhNghiep>(e =>
        {
            e.ToTable("de_xuat_doanh_nghiep");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_de_xuat").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaNguoiDeXuat).HasColumnName("ma_nguoi_de_xuat").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.TenDoanhNghiep).HasColumnName("ten_doanh_nghiep").HasMaxLength(150).IsRequired();
            e.Property(x => x.MaSoThue).HasColumnName("ma_so_thue").HasMaxLength(15).IsRequired();
            e.Property(x => x.DiaChi).HasColumnName("dia_chi").HasMaxLength(255);
            e.Property(x => x.EmailLienHe).HasColumnName("email_lien_he").HasMaxLength(100);
            e.Property(x => x.DienThoaiLienHe).HasColumnName("dien_thoai_lien_he").HasMaxLength(15);
            e.Property(x => x.NguoiLienHe).HasColumnName("nguoi_lien_he").HasMaxLength(150);
            e.Property(x => x.Website).HasColumnName("website").HasMaxLength(200);
            e.Property(x => x.HoTenHr).HasColumnName("ho_ten_hr").HasMaxLength(100).IsRequired();
            e.Property(x => x.EmailHr).HasColumnName("email_hr").HasMaxLength(150).IsRequired();
            e.Property(x => x.DienThoaiHr).HasColumnName("dien_thoai_hr").HasMaxLength(15);
            e.Property(x => x.HoTenMentor).HasColumnName("ho_ten_mentor").HasMaxLength(100);
            e.Property(x => x.EmailMentor).HasColumnName("email_mentor").HasMaxLength(150);
            e.Property(x => x.DienThoaiMentor).HasColumnName("dien_thoai_mentor").HasMaxLength(15);
            e.Property(x => x.SoSvDuKien).HasColumnName("so_sv_du_kien");
            e.Property(x => x.GhiChu).HasColumnName("ghi_chu").HasMaxLength(500);
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(20).IsRequired();
            e.Property(x => x.MaNguoiDuyet).HasColumnName("ma_nguoi_duyet").HasColumnType("char(36)");
            e.Property(x => x.NgayDuyet).HasColumnName("ngay_duyet");
            e.Property(x => x.LyDoTuChoi).HasColumnName("ly_do_tu_choi").HasMaxLength(500);
            e.Property(x => x.MaDoanhNghiep).HasColumnName("ma_doanh_nghiep").HasColumnType("char(36)");
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            // Mỗi doanh nghiệp chỉ được tạo từ tối đa 1 đề xuất đã duyệt.
            e.HasIndex(x => x.MaDoanhNghiep).IsUnique()
                .HasFilter("ma_doanh_nghiep IS NOT NULL AND da_xoa = FALSE");
            e.HasIndex(x => x.MaNguoiDeXuat).HasFilter("da_xoa = FALSE");
            e.HasIndex(x => x.TrangThai).HasFilter("da_xoa = FALSE");

            e.HasOne(x => x.NguoiDeXuat).WithMany()
                .HasForeignKey(x => x.MaNguoiDeXuat);
            e.HasOne(x => x.NguoiDuyet).WithMany()
                .HasForeignKey(x => x.MaNguoiDuyet);
            e.HasOne(x => x.DoanhNghiep).WithMany()
                .HasForeignKey(x => x.MaDoanhNghiep);
        });

        b.Entity<YeuCauThemSlot>(e =>
        {
            e.ToTable("yeu_cau_them_slot");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_yeu_cau").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaBai).HasColumnName("ma_bai").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaDot).HasColumnName("ma_dot").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaNguoiGui).HasColumnName("ma_nguoi_gui").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.SoLuongCanThem).HasColumnName("so_luong_can_them").IsRequired();
            e.Property(x => x.GhiChu).HasColumnName("ghi_chu").HasMaxLength(500);
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(20).IsRequired();
            e.Property(x => x.SoLuongThemThucTe).HasColumnName("so_luong_them_thuc_te");
            e.Property(x => x.LyDoTuChoi).HasColumnName("ly_do_tu_choi").HasMaxLength(500);
            e.Property(x => x.MaNguoiPhanHoi).HasColumnName("ma_nguoi_phan_hoi").HasColumnType("char(36)");
            e.Property(x => x.NgayPhanHoi).HasColumnName("ngay_phan_hoi");
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasIndex(x => x.MaBai).HasFilter("da_xoa = FALSE");
            e.HasIndex(x => x.MaDot).HasFilter("da_xoa = FALSE");

            e.HasOne(x => x.BaiTuyenDung).WithMany()
                .HasForeignKey(x => x.MaBai);
            e.HasOne(x => x.DotOjt).WithMany()
                .HasForeignKey(x => x.MaDot);
            e.HasOne(x => x.NguoiGui).WithMany()
                .HasForeignKey(x => x.MaNguoiGui);
            e.HasOne(x => x.NguoiPhanHoi).WithMany()
                .HasForeignKey(x => x.MaNguoiPhanHoi);
        });

        b.Entity<DonSv>(e =>
        {
            e.ToTable("don_sv");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_don").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaSinhVien).HasColumnName("ma_sinh_vien").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaDot).HasColumnName("ma_dot").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.LoaiDon).HasColumnName("loai_don").HasMaxLength(20).IsRequired();
            e.Property(x => x.MaPhienHienTai).HasColumnName("ma_phien_hien_tai").HasColumnType("char(36)");
            e.Property(x => x.MaBaiDnMoi).HasColumnName("ma_bai_dn_moi").HasColumnType("char(36)");
            e.Property(x => x.TenDnMoi).HasColumnName("ten_dn_moi").HasMaxLength(150);
            e.Property(x => x.LyDo).HasColumnName("ly_do").HasMaxLength(1000).IsRequired();
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(20).IsRequired();
            e.Property(x => x.MaNguoiDuyet).HasColumnName("ma_nguoi_duyet").HasColumnType("char(36)");
            e.Property(x => x.NgayDuyet).HasColumnName("ngay_duyet");
            e.Property(x => x.LyDoTuChoi).HasColumnName("ly_do_tu_choi").HasMaxLength(500);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasIndex(x => new { x.MaSinhVien, x.MaDot, x.LoaiDon }).HasFilter("da_xoa = FALSE");
            e.HasIndex(x => x.TrangThai).HasFilter("da_xoa = FALSE");

            e.HasOne(x => x.SinhVien).WithMany()
                .HasForeignKey(x => x.MaSinhVien).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.DotOjt).WithMany()
                .HasForeignKey(x => x.MaDot).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.PhienHienTai).WithMany()
                .HasForeignKey(x => x.MaPhienHienTai);
            e.HasOne(x => x.BaiDnMoi).WithMany()
                .HasForeignKey(x => x.MaBaiDnMoi);
            e.HasOne(x => x.NguoiDuyet).WithMany()
                .HasForeignKey(x => x.MaNguoiDuyet);
        });

        b.Entity<NhatKyHeThong>(e =>
        {
            e.ToTable("nhat_ky_he_thong");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_nhat_ky").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaNguoiDung).HasColumnName("ma_nguoi_dung").HasColumnType("char(36)");
            e.Property(x => x.HanhDong).HasColumnName("hanh_dong").HasMaxLength(20).IsRequired();
            e.Property(x => x.TenBang).HasColumnName("ten_bang").HasMaxLength(50).IsRequired();
            e.Property(x => x.MaBanGhi).HasColumnName("ma_ban_ghi").HasMaxLength(64).IsRequired();
            e.Property(x => x.MoTa).HasColumnName("mo_ta").HasMaxLength(500);
            e.Property(x => x.GiaTriCu).HasColumnName("gia_tri_cu").HasColumnType("json");
            e.Property(x => x.GiaTriMoi).HasColumnName("gia_tri_moi").HasColumnType("json");
            e.Property(x => x.DiaChiIp).HasColumnName("dia_chi_ip").HasMaxLength(45);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
        });

        b.Entity<LanImport>(e =>
        {
            e.ToTable("lan_import");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_lan_import").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.TenFile).HasColumnName("ten_file").HasMaxLength(255).IsRequired();
            e.Property(x => x.LoaiDuLieu).HasColumnName("loai_du_lieu").HasMaxLength(50).IsRequired();
            e.Property(x => x.TongSoDong).HasColumnName("tong_so_dong");
            e.Property(x => x.ThanhCong).HasColumnName("thanh_cong");
            e.Property(x => x.ThatBai).HasColumnName("that_bai");
            e.Property(x => x.FileKetQua).HasColumnName("file_ket_qua").HasMaxLength(255);
            e.Property(x => x.NguoiThucHien).HasColumnName("nguoi_thuc_hien").HasColumnType("char(36)");
            e.Property(x => x.NgayThucHien).HasColumnName("ngay_thuc_hien");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");
        });

        // -------------------------------------------------------------------
        // P2 — đợt thực tập, tuyển dụng, ứng tuyển
        // -------------------------------------------------------------------
        b.Entity<DotOjt>(e =>
        {
            e.ToTable("dot_ojt");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_dot").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.TenDot).HasColumnName("ten_dot").HasMaxLength(100).IsRequired();
            e.Property(x => x.HocKy).HasColumnName("hoc_ky").HasMaxLength(10).IsRequired();
            e.Property(x => x.NamHoc).HasColumnName("nam_hoc").HasMaxLength(10).IsRequired();
            e.Property(x => x.NgayBatDau).HasColumnName("ngay_bat_dau");
            e.Property(x => x.NgayKetThuc).HasColumnName("ngay_ket_thuc");
            e.Property(x => x.HanUngTuyen).HasColumnName("han_ung_tuyen");
            e.Property(x => x.NgayChotDanhSach).HasColumnName("ngay_chot_danh_sach");
            e.Property(x => x.NgayCongBoDiem).HasColumnName("ngay_cong_bo_diem");
            e.Property(x => x.HanNopDiem).HasColumnName("han_nop_diem");
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(20).IsRequired();
            e.Property(x => x.TrongSoDiemDoanhNghiep).HasColumnName("trong_so_diem_doanh_nghiep");
            e.Property(x => x.TrongSoGiangVien).HasColumnName("trong_so_giang_vien");
            e.Property(x => x.MaHocPhan).HasColumnName("ma_hoc_phan").HasColumnType("char(36)");
            e.HasOne(x => x.HocPhanLienKet).WithMany().HasForeignKey(x => x.MaHocPhan);
            e.Property(x => x.NguoiTao).HasColumnName("nguoi_tao").HasColumnType("char(36)");
            e.Property(x => x.GhiChu).HasColumnName("ghi_chu").HasMaxLength(500);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasIndex(x => new { x.HocKy, x.NamHoc, x.TenDot }).IsUnique();
        });

        b.Entity<DotThanhPhanDiem>(e =>
        {
            e.ToTable("dot_thanh_phan_diem");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_thanh_phan_diem").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaDot).HasColumnName("ma_dot").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.TenThanhPhan).HasColumnName("ten_thanh_phan").HasMaxLength(150).IsRequired();
            e.Property(x => x.LoaiNguoiCham).HasColumnName("loai_nguoi_cham").HasMaxLength(20).IsRequired();
            e.Property(x => x.TrongSo).HasColumnName("trong_so").IsRequired();
            e.Property(x => x.ThuTu).HasColumnName("thu_tu").IsRequired();
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasIndex(x => new { x.MaDot, x.TenThanhPhan }).IsUnique().HasFilter("da_xoa = FALSE");
            e.HasIndex(x => x.MaDot).HasFilter("da_xoa = FALSE");

            e.HasOne(x => x.DotOjt).WithMany()
                .HasForeignKey(x => x.MaDot).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<BieuMau>(e =>
        {
            e.ToTable("bieu_mau");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_bieu_mau").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.TenBieuMau).HasColumnName("ten_bieu_mau").HasMaxLength(150).IsRequired();
            e.Property(x => x.Loai).HasColumnName("loai").HasMaxLength(20).IsRequired();
            e.Property(x => x.FileUrl).HasColumnName("file_url").HasMaxLength(255);
            e.Property(x => x.GhiChu).HasColumnName("ghi_chu").HasMaxLength(500);
            e.Property(x => x.ThuTu).HasColumnName("thu_tu").IsRequired();
            e.Property(x => x.MaDot).HasColumnName("ma_dot").HasColumnType("char(36)");
            e.Property(x => x.MaMuc).HasColumnName("ma_muc").HasColumnType("char(36)");
            e.Property(x => x.TenFile).HasColumnName("ten_file").HasMaxLength(255);
            e.Property(x => x.ContentType).HasColumnName("content_type").HasMaxLength(100);
            e.Property(x => x.KichThuoc).HasColumnName("kich_thuoc");
            e.Property(x => x.DuLieu).HasColumnName("du_lieu").HasColumnType("bytea");
            e.Property(x => x.FileKey).HasColumnName("file_key").HasMaxLength(500);
            e.HasIndex(x => x.MaDot);
            e.HasIndex(x => x.MaMuc);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");
        });

        b.Entity<MucBieuMau>(e =>
        {
            e.ToTable("muc_bieu_mau");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_muc").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.TenMuc).HasColumnName("ten_muc").HasMaxLength(150).IsRequired();
            e.Property(x => x.LoaiMon).HasColumnName("loai_mon").HasMaxLength(30);
            e.Property(x => x.MoTa).HasColumnName("mo_ta").HasMaxLength(500);
            e.Property(x => x.ThuTu).HasColumnName("thu_tu").IsRequired();
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");
        });

        b.Entity<HocPhan>(e =>
        {
            e.ToTable("hoc_phan");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_hoc_phan").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.TenHocPhan).HasColumnName("ten_hoc_phan").HasMaxLength(150).IsRequired();
            e.Property(x => x.LoaiMon).HasColumnName("loai_mon").HasMaxLength(20).IsRequired();
            e.Property(x => x.HocKy).HasColumnName("hoc_ky").HasMaxLength(10);
            e.Property(x => x.NamHoc).HasColumnName("nam_hoc").HasMaxLength(10);
            e.Property(x => x.MaQldt).HasColumnName("ma_qldt").HasMaxLength(20);
            e.Property(x => x.MaCtdt).HasColumnName("ma_ctdt").HasMaxLength(20);
            e.Property(x => x.KhoaApDung).HasColumnName("khoa_ap_dung").HasMaxLength(100);
            e.Property(x => x.SoTinChi).HasColumnName("so_tin_chi");
            e.Property(x => x.NgayHieuLuc).HasColumnName("ngay_hieu_luc");

            e.HasIndex(x => new { x.TenHocPhan, x.LoaiMon, x.HocKy, x.NamHoc, x.KhoaApDung })
                .IsUnique().HasFilter("da_xoa = FALSE");

            // Mã QLDT duy nhất trong số học phần chưa xoá (bỏ qua bản ghi chưa có mã).
            e.HasIndex(x => x.MaQldt).IsUnique().HasFilter("da_xoa = FALSE AND ma_qldt IS NOT NULL");
            e.Property(x => x.MoTa).HasColumnName("mo_ta").HasMaxLength(500);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");
        });

        b.Entity<DangKyMon>(e =>
        {
            e.ToTable("dang_ky_mon");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_dang_ky").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaSinhVien).HasColumnName("ma_sinh_vien").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaHocPhan).HasColumnName("ma_hoc_phan").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaDot).HasColumnName("ma_dot").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(20).IsRequired();
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            // Mỗi sinh viên chỉ đăng ký một học phần trong một đợt.
            e.HasIndex(x => new { x.MaSinhVien, x.MaDot }).IsUnique().HasFilter("da_xoa = FALSE");
            e.HasIndex(x => x.MaDot);
            e.HasIndex(x => x.MaHocPhan);

            e.HasOne(x => x.SinhVien).WithMany()
                .HasForeignKey(x => x.MaSinhVien).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.HocPhan).WithMany()
                .HasForeignKey(x => x.MaHocPhan);
            e.HasOne(x => x.DotOjt).WithMany()
                .HasForeignKey(x => x.MaDot).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<DanhMucKyNang>(e =>
        {
            e.ToTable("danh_muc_ky_nang");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_danh_muc_ky_nang").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.TenKyNang).HasColumnName("ten_ky_nang").HasMaxLength(100).IsRequired();
            e.Property(x => x.NhomKyNang).HasColumnName("nhom_ky_nang").HasMaxLength(20);
            e.Property(x => x.MoTa).HasColumnName("mo_ta").HasMaxLength(500);
            e.Property(x => x.DangHoatDong).HasColumnName("dang_hoat_dong");
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasIndex(x => x.TenKyNang).IsUnique();
        });

        b.Entity<BaiTuyenDung>(e =>
        {
            e.ToTable("bai_tuyen_dung");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_bai").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaDot).HasColumnName("ma_dot").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaDoanhNghiep).HasColumnName("ma_doanh_nghiep").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaHrPhuTrach).HasColumnName("ma_hr_phu_trach").HasColumnType("char(36)");
            e.Property(x => x.MaNganh).HasColumnName("ma_nganh").HasColumnType("char(36)");
            e.Property(x => x.TenViTri).HasColumnName("ten_vi_tri").HasMaxLength(150).IsRequired();
            e.Property(x => x.MoTaCongViec).HasColumnName("mo_ta_cong_viec").HasMaxLength(1000);
            e.Property(x => x.YeuCauChung).HasColumnName("yeu_cau_chung").HasMaxLength(1000);
            e.Property(x => x.SoLuong).HasColumnName("so_luong");
            e.Property(x => x.SoLuongConLai).HasColumnName("so_luong_con_lai");
            e.Property(x => x.PhienBan).HasColumnName("phien_ban");
            e.Property(x => x.HanNopUngTuyen).HasColumnName("han_nop_ung_tuyen");
            e.Property(x => x.DiaDiem).HasColumnName("dia_diem").HasMaxLength(150);
            e.Property(x => x.LoaiHinhLamViec).HasColumnName("loai_hinh_lam_viec").HasMaxLength(20);
            e.Property(x => x.MucHoTro).HasColumnName("muc_ho_tro").HasMaxLength(100);
            e.Property(x => x.SoNamKinhNghiemToiThieu).HasColumnName("so_nam_kinh_nghiem_toi_thieu");
            e.Property(x => x.MoTaKinhNghiem).HasColumnName("mo_ta_kinh_nghiem").HasMaxLength(500);
            e.Property(x => x.TrangThaiDuyet).HasColumnName("trang_thai_duyet").HasMaxLength(20).IsRequired();
            e.Property(x => x.NguoiDuyet).HasColumnName("nguoi_duyet").HasColumnType("char(36)");
            e.Property(x => x.NgayDuyet).HasColumnName("ngay_duyet");
            e.Property(x => x.LyDoTraVe).HasColumnName("ly_do_tra_ve").HasMaxLength(500);
            e.Property(x => x.TrangThaiTuyen).HasColumnName("trang_thai_tuyen").HasMaxLength(20).IsRequired();
            e.Property(x => x.CanPhongVan).HasColumnName("can_phong_van").IsRequired();
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasOne(x => x.DoanhNghiep).WithMany()
                .HasForeignKey(x => x.MaDoanhNghiep);
            e.HasOne(x => x.DotOjt).WithMany()
                .HasForeignKey(x => x.MaDot);
            e.HasOne(x => x.HrPhuTrach).WithMany()
                .HasForeignKey(x => x.MaHrPhuTrach);
            e.HasOne(x => x.Nganh).WithMany()
                .HasForeignKey(x => x.MaNganh).OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<YeuCauKyNang>(e =>
        {
            e.ToTable("yeu_cau_ky_nang");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_yeu_cau").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaBai).HasColumnName("ma_bai").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaDanhMucKyNang).HasColumnName("ma_danh_muc_ky_nang").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MucDoToiThieu).HasColumnName("muc_do_toi_thieu");
            e.Property(x => x.BatBuoc).HasColumnName("bat_buoc");
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasOne<BaiTuyenDung>().WithMany(x => x.YeuCauKyNangs)
                .HasForeignKey(x => x.MaBai).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.DanhMucKyNang).WithMany()
                .HasForeignKey(x => x.MaDanhMucKyNang);
        });

        b.Entity<YeuCauNgoaiNgu>(e =>
        {
            e.ToTable("yeu_cau_ngoai_ngu");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_yeu_cau").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaBai).HasColumnName("ma_bai").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.NgonNgu).HasColumnName("ngon_ngu").HasMaxLength(20).IsRequired();
            e.Property(x => x.DiemToiThieu).HasColumnName("diem_toi_thieu").HasPrecision(4, 2);
            e.Property(x => x.CapDoToiThieu).HasColumnName("cap_do_toi_thieu").HasMaxLength(20);
            e.Property(x => x.BatBuoc).HasColumnName("bat_buoc");
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasOne<BaiTuyenDung>().WithMany(x => x.YeuCauNgoaiNgus)
                .HasForeignKey(x => x.MaBai).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<HoSoUngTuyen>(e =>
        {
            e.ToTable("ho_so_ung_tuyen");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_ho_so").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaSinhVien).HasColumnName("ma_sinh_vien").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaBai).HasColumnName("ma_bai").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaHoSoCaNhan).HasColumnName("ma_ho_so_ca_nhan").HasColumnType("char(36)");
            e.Property(x => x.MaMentor).HasColumnName("ma_mentor").HasColumnType("char(36)");
            e.Property(x => x.NgayGanMentor).HasColumnName("ngay_gan_mentor");
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(20).IsRequired();
            e.Property(x => x.NgayNop).HasColumnName("ngay_nop");
            e.Property(x => x.NgayPhongVan).HasColumnName("ngay_phong_van");
            e.Property(x => x.HinhThucPhongVan).HasColumnName("hinh_thuc_phong_van").HasMaxLength(20);
            e.Property(x => x.KetQuaPhongVan).HasColumnName("ket_qua_phong_van").HasMaxLength(500);
            e.Property(x => x.NguoiQuyetDinh).HasColumnName("nguoi_quyet_dinh").HasColumnType("char(36)");
            e.Property(x => x.LyDoTuChoi).HasColumnName("ly_do_tu_choi").HasMaxLength(500);
            e.Property(x => x.NgayQuyetDinh).HasColumnName("ngay_quyet_dinh");
            e.Property(x => x.NguonTiepNhan).HasColumnName("nguon_tiep_nhan").HasMaxLength(30);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasIndex(x => new { x.MaSinhVien, x.MaBai }).IsUnique();

            e.HasOne(x => x.BaiTuyenDung).WithMany()
                .HasForeignKey(x => x.MaBai);
            e.HasOne(x => x.SinhVien).WithMany()
                .HasForeignKey(x => x.MaSinhVien);
            e.HasOne(x => x.HoSoCaNhan).WithMany()
                .HasForeignKey(x => x.MaHoSoCaNhan);
            e.HasOne(x => x.Mentor).WithMany()
                .HasForeignKey(x => x.MaMentor);
        });

        b.Entity<HoSoCaNhan>(e =>
        {
            e.ToTable("ho_so_ca_nhan");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_ho_so_ca_nhan").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaSinhVien).HasColumnName("ma_sinh_vien").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.TieuDe).HasColumnName("tieu_de").HasMaxLength(150).IsRequired();
            e.Property(x => x.ViTriMongMuon).HasColumnName("vi_tri_mong_muon").HasMaxLength(150);
            e.Property(x => x.ThuGioiThieu).HasColumnName("thu_gioi_thieu").HasMaxLength(2000);
            e.Property(x => x.UrlFileCv).HasColumnName("url_file_cv").HasMaxLength(255);
            e.Property(x => x.UrlHoSoNangLucSo).HasColumnName("url_ho_so_nang_luc_so").HasMaxLength(500);
            e.Property(x => x.TenFileCv).HasColumnName("ten_file_cv").HasMaxLength(255);
            e.Property(x => x.LoaiFileCv).HasColumnName("loai_file_cv").HasMaxLength(100);
            e.Property(x => x.KichThuocFileCv).HasColumnName("kich_thuoc_file_cv");
            e.Property(x => x.DuLieuFileCv).HasColumnName("du_lieu_file_cv").HasColumnType("bytea");
            e.Property(x => x.FileKey).HasColumnName("file_key").HasMaxLength(500);
            e.Property(x => x.KyNangJson).HasColumnName("ky_nang").IsRequired();
            e.Property(x => x.KinhNghiemJson).HasColumnName("kinh_nghiem").IsRequired();
            e.Property(x => x.ChungChiJson).HasColumnName("chung_chi").IsRequired();
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasOne(x => x.SinhVien).WithMany()
                .HasForeignKey(x => x.MaSinhVien).OnDelete(DeleteBehavior.Cascade);
        });

        // -------------------------------------------------------------------
        // P3 — phiên thực tập, nhật ký tuần, lịch & bài nộp, DN ngoài, hồ sơ SV
        // -------------------------------------------------------------------
        b.Entity<PhienOjt>(e =>
        {
            e.ToTable("phien_ojt");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_phien").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaDot).HasColumnName("ma_dot").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaSinhVien).HasColumnName("ma_sinh_vien").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaDoanhNghiep).HasColumnName("ma_doanh_nghiep").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaNhanVien).HasColumnName("ma_nhan_vien").HasColumnType("char(36)");
            e.Property(x => x.MaGiangVien).HasColumnName("ma_giang_vien").HasColumnType("char(36)");
            e.Property(x => x.MaHoSoUngTuyen).HasColumnName("ma_ho_so_ung_tuyen").HasColumnType("char(36)");
            e.Property(x => x.LaPhienChinh).HasColumnName("la_phien_chinh").IsRequired();
            // Đợt 2B: ma_don_sv là FK tới don_sv (cột thêm ở 2A không có FK).
            e.Property(x => x.MaDonSv).HasColumnName("ma_don_sv").HasColumnType("char(36)");
            e.Property(x => x.ViTriThucTap).HasColumnName("vi_tri_thuc_tap").HasMaxLength(100);
            e.Property(x => x.NgayBatDau).HasColumnName("ngay_bat_dau");
            e.Property(x => x.NgayKetThuc).HasColumnName("ngay_ket_thuc");
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(20).IsRequired();
            e.Property(x => x.LyDoNghi).HasColumnName("ly_do_nghi").HasMaxLength(500);
            e.Property(x => x.NgayNghi).HasColumnName("ngay_nghi");
            e.Property(x => x.NguoiXacNhan).HasColumnName("nguoi_xac_nhan").HasColumnType("char(36)");
            e.Property(x => x.GhiChu).HasColumnName("ghi_chu").HasMaxLength(500);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            // Đợt 2A: partial unique — mỗi SV tối đa 1 phiên CHÍNH trong đợt (phiên phụ không giới hạn).
            e.HasIndex(x => new { x.MaSinhVien, x.MaDot }).IsUnique()
                .HasFilter("la_phien_chinh AND da_xoa = FALSE");
            e.HasIndex(x => new { x.MaSinhVien, x.MaDot }).HasDatabaseName("idx_phien_ojt_sv_dot")
                .HasFilter("da_xoa = FALSE");

            e.HasOne(x => x.DotOjt).WithMany()
                .HasForeignKey(x => x.MaDot).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.SinhVien).WithMany()
                .HasForeignKey(x => x.MaSinhVien).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.DoanhNghiep).WithMany()
                .HasForeignKey(x => x.MaDoanhNghiep).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.NhanVien).WithMany()
                .HasForeignKey(x => x.MaNhanVien);
            e.HasOne(x => x.GiangVien).WithMany()
                .HasForeignKey(x => x.MaGiangVien);
            e.HasOne<HoSoUngTuyen>().WithMany()
                .HasForeignKey(x => x.MaHoSoUngTuyen);
            e.HasOne<DonSv>().WithMany()
                .HasForeignKey(x => x.MaDonSv);
        });

        b.Entity<NhatKyTuan>(e =>
        {
            e.ToTable("nhat_ky_tuan");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_nhat_ky").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaPhien).HasColumnName("ma_phien").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.Tuan).HasColumnName("tuan").IsRequired();
            e.Property(x => x.NgayNop).HasColumnName("ngay_nop");
            e.Property(x => x.NoiDungCongViec).HasColumnName("noi_dung_cong_viec").HasMaxLength(2000);
            e.Property(x => x.ThanhTichDuoc).HasColumnName("thanh_tich_duoc_duoc").HasMaxLength(1000);
            e.Property(x => x.VanDeKhoKhan).HasColumnName("van_de_kho_khan").HasMaxLength(1000);
            e.Property(x => x.KeHoachTuanSau).HasColumnName("ke_hoach_tuan_sau").HasMaxLength(1000);
            e.Property(x => x.UrlFileKy).HasColumnName("url_file_ky").HasMaxLength(255);
            e.Property(x => x.TenFileDinhKem).HasColumnName("ten_file_dinh_kem").HasMaxLength(150);
            e.Property(x => x.ContentTypeFileDinhKem).HasColumnName("content_type_file_dinh_kem").HasMaxLength(100);
            e.Property(x => x.DuLieuFileDinhKem).HasColumnName("du_lieu_file_dinh_kem").HasColumnType("bytea");
            e.Property(x => x.TrangThaiDuyet).HasColumnName("trang_thai_duyet").HasMaxLength(20).IsRequired();
            e.Property(x => x.NguoiDuyet).HasColumnName("nguoi_duyet").HasColumnType("char(36)");
            e.Property(x => x.NgayDuyet).HasColumnName("ngay_duyet");
            e.Property(x => x.DanhGiaMentor).HasColumnName("danh_gia_mentor");
            e.Property(x => x.NhanXetMentor).HasColumnName("nhan_xet_mentor").HasMaxLength(500);
            e.Property(x => x.DanhGiaGiangVien).HasColumnName("danh_gia_giang_vien");
            e.Property(x => x.NhanXetGiangVien).HasColumnName("nhan_xet_giang_vien").HasMaxLength(500);
            e.Property(x => x.LaDuyetThay).HasColumnName("la_duyet_thay");
            e.Property(x => x.LyDoDuyetThay).HasColumnName("ly_do_duyet_thay").HasMaxLength(500);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasIndex(x => new { x.MaPhien, x.Tuan }).IsUnique();

            e.HasOne(x => x.PhienOjt).WithMany()
                .HasForeignKey(x => x.MaPhien).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<LichBaoCao>(e =>
        {
            e.ToTable("lich_bao_cao");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_lich").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaDot).HasColumnName("ma_dot").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaGiangVien).HasColumnName("ma_giang_vien").HasColumnType("char(36)");
            e.Property(x => x.MaBieuMau).HasColumnName("ma_bieu_mau").HasColumnType("char(36)");
            e.Property(x => x.Loai).HasColumnName("loai").HasMaxLength(20).IsRequired();
            e.Property(x => x.TieuDe).HasColumnName("tieu_de").HasMaxLength(150).IsRequired();
            e.Property(x => x.MoTa).HasColumnName("mo_ta").HasMaxLength(500);
            e.Property(x => x.FileMauUrl).HasColumnName("file_mau_url").HasMaxLength(255);
            e.Property(x => x.NgayBatDauNop).HasColumnName("ngay_bat_dau_nop");
            e.Property(x => x.HanNop).HasColumnName("han_nop").IsRequired();
            e.Property(x => x.BatBuoc).HasColumnName("bat_buoc");
            e.Property(x => x.DaKhoa).HasColumnName("da_khoa");
            e.Property(x => x.NguoiTao).HasColumnName("nguoi_tao").HasColumnType("char(36)");
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            // Đợt 2A: 1 mốc chung / (đợt, loại) và 1 lịch riêng / (đợt, loại, GVHD).
            e.HasIndex(x => new { x.MaDot, x.Loai }).IsUnique().HasDatabaseName("ux_lich_chung_dot_loai")
                .HasFilter("ma_giang_vien IS NULL AND da_xoa = FALSE");
            e.HasIndex(x => new { x.MaDot, x.Loai, x.MaGiangVien }).IsUnique().HasDatabaseName("ux_lich_rieng_dot_loai_gv")
                .HasFilter("ma_giang_vien IS NOT NULL AND da_xoa = FALSE");

            e.HasOne(x => x.DotOjt).WithMany()
                .HasForeignKey(x => x.MaDot).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.GiangVien).WithMany()
                .HasForeignKey(x => x.MaGiangVien);
            e.HasOne(x => x.BieuMau).WithMany()
                .HasForeignKey(x => x.MaBieuMau);
        });

        b.Entity<BaiNop>(e =>
        {
            e.ToTable("bai_nop");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_bai_nop").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaPhien).HasColumnName("ma_phien").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaLich).HasColumnName("ma_lich").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.PhienBan).HasColumnName("phien_ban").IsRequired();
            e.Property(x => x.LaPhienBanHienTai).HasColumnName("la_phien_ban_hien_tai");
            e.Property(x => x.TenGocFile).HasColumnName("ten_goc_file").HasMaxLength(150);
            e.Property(x => x.UrlFile).HasColumnName("url_file").HasMaxLength(255);
            e.Property(x => x.ContentType).HasColumnName("content_type").HasMaxLength(100);
            e.Property(x => x.DuLieu).HasColumnName("du_lieu").HasColumnType("bytea");
            e.Property(x => x.FileKey).HasColumnName("file_key").HasMaxLength(500);
            e.Property(x => x.NgayNop).HasColumnName("ngay_nop").IsRequired();
            e.Property(x => x.TrangThaiNop).HasColumnName("trang_thai_nop").HasMaxLength(20).IsRequired();
            e.Property(x => x.TrangThaiDuyet).HasColumnName("trang_thai_duyet").HasMaxLength(20).IsRequired();
            e.Property(x => x.NguoiDuyet).HasColumnName("nguoi_duyet").HasColumnType("char(36)");
            e.Property(x => x.NgayDuyet).HasColumnName("ngay_duyet");
            e.Property(x => x.NhanXet).HasColumnName("nhan_xet").HasMaxLength(1000);
            e.Property(x => x.Diem).HasColumnName("diem").HasPrecision(5, 2);
            e.Property(x => x.NguoiCham).HasColumnName("nguoi_cham").HasColumnType("char(36)");
            e.Property(x => x.NgayCham).HasColumnName("ngay_cham");
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasIndex(x => new { x.MaPhien, x.MaLich, x.PhienBan }).IsUnique();

            e.HasOne(x => x.PhienOjt).WithMany()
                .HasForeignKey(x => x.MaPhien).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.LichBaoCao).WithMany()
                .HasForeignKey(x => x.MaLich);
        });

        b.Entity<ToTrinhDoanhNghiepNgoai>(e =>
        {
            e.ToTable("to_trinh_doanh_nghiep_ngoai");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_to_trinh").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaSinhVien).HasColumnName("ma_sinh_vien").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaDot).HasColumnName("ma_dot").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.TenDoanhNghiep).HasColumnName("ten_doanh_nghiep").HasMaxLength(150).IsRequired();
            e.Property(x => x.MaSoThue).HasColumnName("ma_so_thue").HasMaxLength(15);
            e.Property(x => x.DiaChi).HasColumnName("dia_chi").HasMaxLength(255);
            e.Property(x => x.LinhVuc).HasColumnName("linh_vuc").HasMaxLength(100);
            e.Property(x => x.ViTriThucTap).HasColumnName("vi_tri_thuc_tap").HasMaxLength(100);
            e.Property(x => x.NguoiHuongDan).HasColumnName("nguoi_huong_dan").HasMaxLength(100);
            e.Property(x => x.ChucVuNguoiHuongDan).HasColumnName("chuc_vu_nguoi_huong_dan").HasMaxLength(100);
            e.Property(x => x.EmailNguoiHuongDan).HasColumnName("email_nguoi_huong_dan").HasMaxLength(100);
            e.Property(x => x.SoDienThoaiNguoiHuongDan).HasColumnName("so_dien_thoai_nguoi_huong_dan").HasMaxLength(15);
            e.Property(x => x.LyDoChon).HasColumnName("ly_do_chon").HasMaxLength(1000);
            e.Property(x => x.TrangThaiDuyet).HasColumnName("trang_thai_duyet").HasMaxLength(20).IsRequired();
            e.Property(x => x.NguoiDuyet).HasColumnName("nguoi_duyet").HasColumnType("char(36)");
            e.Property(x => x.NgayDuyet).HasColumnName("ngay_duyet");
            e.Property(x => x.GhiChuKiemTra).HasColumnName("ghi_chu_kiem_tra").HasMaxLength(500);
            e.Property(x => x.MaDoanhNghiep).HasColumnName("ma_doanh_nghiep").HasColumnType("char(36)");
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasOne(x => x.SinhVien).WithMany()
                .HasForeignKey(x => x.MaSinhVien).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.DotOjt).WithMany()
                .HasForeignKey(x => x.MaDot).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.DoanhNghiep).WithMany()
                .HasForeignKey(x => x.MaDoanhNghiep);
        });

        b.Entity<ChungChiNgoaiNgu>(e =>
        {
            e.ToTable("chung_chi_ngoai_ngu");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_chung_chi").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaSinhVien).HasColumnName("ma_sinh_vien").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.TenChungChi).HasColumnName("ten_chung_chi").HasMaxLength(60);
            e.Property(x => x.NgonNgu).HasColumnName("ngon_ngu").HasMaxLength(20);
            e.Property(x => x.SoDiem).HasColumnName("so_diem").HasPrecision(4, 2);
            e.Property(x => x.CapDo).HasColumnName("cap_do").HasMaxLength(20);
            e.Property(x => x.NgayCap).HasColumnName("ngay_cap");
            e.Property(x => x.NgayHetHan).HasColumnName("ngay_het_han");
            e.Property(x => x.NoiCap).HasColumnName("noi_cap").HasMaxLength(100);
            e.Property(x => x.UrlFileScan).HasColumnName("url_file_scan").HasMaxLength(255);
            e.Property(x => x.TenFileScan).HasColumnName("ten_file_scan").HasMaxLength(150);
            e.Property(x => x.ContentTypeFileScan).HasColumnName("content_type_file_scan").HasMaxLength(100);
            e.Property(x => x.DuLieuFileScan).HasColumnName("du_lieu_file_scan").HasColumnType("bytea");
            e.Property(x => x.TrangThaiXacMinh).HasColumnName("trang_thai_xac_minh").HasMaxLength(20);
            e.Property(x => x.NguoiXacMinh).HasColumnName("nguoi_xac_minh").HasColumnType("char(36)");
            e.Property(x => x.GhiChu).HasColumnName("ghi_chu").HasMaxLength(500);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasOne(x => x.SinhVien).WithMany()
                .HasForeignKey(x => x.MaSinhVien).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<KyNang>(e =>
        {
            e.ToTable("ky_nang");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_ky_nang").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaSinhVien).HasColumnName("ma_sinh_vien").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaDanhMucKyNang).HasColumnName("ma_danh_muc_ky_nang").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MucDo).HasColumnName("muc_do");
            e.Property(x => x.SoNamKinhNghiem).HasColumnName("so_nam_kinh_nghiem").HasPrecision(3, 1);
            e.Property(x => x.MoTa).HasColumnName("mo_ta").HasMaxLength(500);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasIndex(x => new { x.MaSinhVien, x.MaDanhMucKyNang }).IsUnique();

            e.HasOne(x => x.SinhVien).WithMany()
                .HasForeignKey(x => x.MaSinhVien).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.DanhMucKyNang).WithMany()
                .HasForeignKey(x => x.MaDanhMucKyNang);
        });

        b.Entity<KinhNghiem>(e =>
        {
            e.ToTable("kinh_nghiem");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_kinh_nghiem").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaSinhVien).HasColumnName("ma_sinh_vien").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.TenCongTy).HasColumnName("ten_cong_ty").HasMaxLength(150);
            e.Property(x => x.ViTriLamViec).HasColumnName("vi_tri_lam_viec").HasMaxLength(100);
            e.Property(x => x.LinhVuc).HasColumnName("linh_vuc").HasMaxLength(100);
            e.Property(x => x.TuNgay).HasColumnName("tu_ngay");
            e.Property(x => x.DenNgay).HasColumnName("den_ngay");
            e.Property(x => x.MoTaCongViec).HasColumnName("mo_ta_cong_viec").HasMaxLength(1000);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasOne(x => x.SinhVien).WithMany()
                .HasForeignKey(x => x.MaSinhVien).OnDelete(DeleteBehavior.Cascade);
        });

        // -------------------------------------------------------------------
        // P4 — rubric & chấm điểm
        // -------------------------------------------------------------------
        b.Entity<BoRubric>(e =>
        {
            e.ToTable("bo_rubric");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_bo_rubric").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaDot).HasColumnName("ma_dot").HasColumnType("char(36)");
            e.Property(x => x.Loai).HasColumnName("loai").HasMaxLength(20).IsRequired();
            e.Property(x => x.TenBo).HasColumnName("ten_bo").HasMaxLength(150).IsRequired();
            e.Property(x => x.MoTa).HasColumnName("mo_ta").HasMaxLength(500);
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(20).IsRequired();
            e.Property(x => x.NguoiTao).HasColumnName("nguoi_tao").HasColumnType("char(36)");
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasIndex(x => new { x.MaDot, x.Loai });

            e.HasOne(x => x.DotOjt).WithMany()
                .HasForeignKey(x => x.MaDot).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.TieuChis).WithOne(x => x.BoRubric!)
                .HasForeignKey(x => x.MaBoRubric).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<TieuChiRubric>(e =>
        {
            e.ToTable("tieu_chi_rubric");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_tieu_chi").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaBoRubric).HasColumnName("ma_bo_rubric").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.TenTieuChi).HasColumnName("ten_tieu_chi").HasMaxLength(150).IsRequired();
            e.Property(x => x.MoTa).HasColumnName("mo_ta").HasMaxLength(500);
            e.Property(x => x.TrongSo).HasColumnName("trong_so").IsRequired();
            e.Property(x => x.ThuTu).HasColumnName("thu_tu").IsRequired();
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasIndex(x => x.MaBoRubric);
        });

        b.Entity<DanhGiaThucTap>(e =>
        {
            e.ToTable("danh_gia_thuc_tap");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_danh_gia").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaPhien).HasColumnName("ma_phien").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaBoRubric).HasColumnName("ma_bo_rubric").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaNhanVienCham).HasColumnName("ma_nhan_vien_cham").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.DiemChiTiet).HasColumnName("diem_chi_tiet").HasColumnType("json");
            e.Property(x => x.DiemTong).HasColumnName("diem_tong").HasPrecision(5, 2);
            e.Property(x => x.NhanXet).HasColumnName("nhan_xet").HasMaxLength(1000);
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(20).IsRequired();
            e.Property(x => x.NgayCham).HasColumnName("ngay_cham");
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasIndex(x => x.MaPhien).IsUnique();

            e.HasOne(x => x.PhienOjt).WithMany()
                .HasForeignKey(x => x.MaPhien).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.BoRubric).WithMany()
                .HasForeignKey(x => x.MaBoRubric);
            e.HasOne(x => x.NhanVienCham).WithMany()
                .HasForeignKey(x => x.MaNhanVienCham);
        });

        b.Entity<DanhGiaSanPham>(e =>
        {
            e.ToTable("danh_gia_san_pham");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_danh_gia").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaPhien).HasColumnName("ma_phien").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaBoRubric).HasColumnName("ma_bo_rubric").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaGiangVienCham).HasColumnName("ma_giang_vien_cham").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.DiemChiTiet).HasColumnName("diem_chi_tiet").HasColumnType("json");
            e.Property(x => x.DiemTong).HasColumnName("diem_tong").HasPrecision(5, 2);
            e.Property(x => x.NhanXet).HasColumnName("nhan_xet").HasMaxLength(1000);
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(20).IsRequired();
            e.Property(x => x.NgayCham).HasColumnName("ngay_cham");
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasIndex(x => x.MaPhien).IsUnique();

            e.HasOne(x => x.PhienOjt).WithMany()
                .HasForeignKey(x => x.MaPhien).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.BoRubric).WithMany()
                .HasForeignKey(x => x.MaBoRubric);
            e.HasOne(x => x.GiangVienCham).WithMany()
                .HasForeignKey(x => x.MaGiangVienCham);
        });

        b.Entity<DiemTongKet>(e =>
        {
            e.ToTable("diem_tong_ket");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_diem").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaDot).HasColumnName("ma_dot").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaSinhVien).HasColumnName("ma_sinh_vien").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.DiemThucTap).HasColumnName("diem_thuc_tap").HasPrecision(5, 2);
            e.Property(x => x.DiemSanPham).HasColumnName("diem_san_pham").HasPrecision(5, 2);
            e.Property(x => x.TrongSoDoanhNghiep).HasColumnName("trong_so_doanh_nghiep").IsRequired();
            e.Property(x => x.TrongSoGiangVien).HasColumnName("trong_so_giang_vien").IsRequired();
            // Đợt 3A: diem_tong là cột thường do service tính lại trong transaction (không còn GENERATED).
            e.Property(x => x.DiemTong).HasColumnName("diem_tong").HasPrecision(5, 2);
            e.Property(x => x.DiemTongDieuChinh).HasColumnName("diem_tong_dieu_chinh").HasPrecision(5, 2);
            e.Property(x => x.XepLoai).HasColumnName("xep_loai").HasMaxLength(2);
            e.Property(x => x.TrangThaiKhoa).HasColumnName("trang_thai_khoa").HasMaxLength(20).IsRequired();
            e.Property(x => x.NguoiKhoa).HasColumnName("nguoi_khoa").HasColumnType("char(36)");
            e.Property(x => x.NgayKhoa).HasColumnName("ngay_khoa");
            e.Property(x => x.LyDoSuaDiem).HasColumnName("ly_do_sua_diem").HasMaxLength(500);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasIndex(x => new { x.MaSinhVien, x.MaDot }).IsUnique();
            e.HasIndex(x => x.MaDot);
            e.HasIndex(x => x.MaSinhVien);

            e.HasOne(x => x.DotOjt).WithMany()
                .HasForeignKey(x => x.MaDot).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.SinhVien).WithMany()
                .HasForeignKey(x => x.MaSinhVien).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.NguoiKhoaNavigation).WithMany()
                .HasForeignKey(x => x.NguoiKhoa);
        });

        b.Entity<DiemThanhPhan>(e =>
        {
            e.ToTable("diem_thanh_phan");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_diem_thanh_phan").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaDiemTongKet).HasColumnName("ma_diem_tong_ket").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaThanhPhan).HasColumnName("ma_thanh_phan").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaNguoiNhap).HasColumnName("ma_nguoi_nhap").HasColumnType("char(36)");
            e.Property(x => x.Diem).HasColumnName("diem").HasPrecision(5, 2).IsRequired();
            e.Property(x => x.GhiChu).HasColumnName("ghi_chu").HasMaxLength(500);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            // UNIQUE toàn phần như danh_gia_* — code khôi phục bản ghi xoá mềm thay vì insert trùng.
            e.HasIndex(x => new { x.MaDiemTongKet, x.MaThanhPhan }).IsUnique();

            e.HasOne(x => x.DiemTongKet).WithMany()
                .HasForeignKey(x => x.MaDiemTongKet).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.ThanhPhan).WithMany()
                .HasForeignKey(x => x.MaThanhPhan);
            e.HasOne(x => x.NguoiNhap).WithMany()
                .HasForeignKey(x => x.MaNguoiNhap);
        });

        // -------------------------------------------------------------------
        // Đợt 3B — hội đồng chấm điểm + feedback doanh nghiệp
        // -------------------------------------------------------------------
        b.Entity<HoiDong>(e =>
        {
            e.ToTable("hoi_dong");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_hoi_dong").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaDot).HasColumnName("ma_dot").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.TenHoiDong).HasColumnName("ten_hoi_dong").HasMaxLength(150).IsRequired();
            e.Property(x => x.Phong).HasColumnName("phong").HasMaxLength(100);
            e.Property(x => x.GhiChu).HasColumnName("ghi_chu").HasMaxLength(500);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasIndex(x => new { x.MaDot, x.TenHoiDong }).IsUnique().HasFilter("da_xoa = FALSE");
            e.HasOne(x => x.DotOjt).WithMany()
                .HasForeignKey(x => x.MaDot).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<HoiDongThanhVien>(e =>
        {
            e.ToTable("hoi_dong_thanh_vien");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_hoi_dong_thanh_vien").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaHoiDong).HasColumnName("ma_hoi_dong").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaGiangVien).HasColumnName("ma_giang_vien").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasIndex(x => new { x.MaHoiDong, x.MaGiangVien }).IsUnique();

            e.HasOne(x => x.HoiDong).WithMany(x => x.ThanhViens)
                .HasForeignKey(x => x.MaHoiDong).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.GiangVien).WithMany()
                .HasForeignKey(x => x.MaGiangVien);
        });

        b.Entity<HoiDongSinhVien>(e =>
        {
            e.ToTable("hoi_dong_sinh_vien");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_hoi_dong_sinh_vien").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaHoiDong).HasColumnName("ma_hoi_dong").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaSinhVien).HasColumnName("ma_sinh_vien").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaDot).HasColumnName("ma_dot").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasIndex(x => new { x.MaSinhVien, x.MaDot }).IsUnique();

            e.HasOne(x => x.HoiDong).WithMany(x => x.SinhViens)
                .HasForeignKey(x => x.MaHoiDong).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.SinhVien).WithMany()
                .HasForeignKey(x => x.MaSinhVien).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.DotOjt).WithMany()
                .HasForeignKey(x => x.MaDot).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<DiemHoiDong>(e =>
        {
            e.ToTable("diem_hoi_dong");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_diem_hoi_dong").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaDiemTongKet).HasColumnName("ma_diem_tong_ket").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaGiangVien).HasColumnName("ma_giang_vien").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.Diem).HasColumnName("diem").HasPrecision(4, 2).IsRequired();
            e.Property(x => x.GhiChu).HasColumnName("ghi_chu").HasMaxLength(500);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasIndex(x => new { x.MaDiemTongKet, x.MaGiangVien }).IsUnique();

            e.HasOne(x => x.DiemTongKet).WithMany()
                .HasForeignKey(x => x.MaDiemTongKet).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.GiangVien).WithMany()
                .HasForeignKey(x => x.MaGiangVien);
        });

        b.Entity<FeedbackDn>(e =>
        {
            e.ToTable("feedback_dn");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_feedback").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaPhien).HasColumnName("ma_phien").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaSinhVien).HasColumnName("ma_sinh_vien").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaDoanhNghiep).HasColumnName("ma_doanh_nghiep").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.DiemHaiLong).HasColumnName("diem_hai_long").IsRequired();
            e.Property(x => x.NhanXet).HasColumnName("nhan_xet").HasMaxLength(500);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasIndex(x => x.MaPhien).IsUnique();

            e.HasOne(x => x.PhienOjt).WithMany()
                .HasForeignKey(x => x.MaPhien).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.SinhVien).WithMany()
                .HasForeignKey(x => x.MaSinhVien).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.DoanhNghiep).WithMany()
                .HasForeignKey(x => x.MaDoanhNghiep).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<LichSuThuDn>(e =>
        {
            e.ToTable("lich_su_thu_dn");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_thu").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaDoanhNghiep).HasColumnName("ma_doanh_nghiep").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaNguoiGui).HasColumnName("ma_nguoi_gui").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.TenNguoiGui).HasColumnName("ten_nguoi_gui").HasMaxLength(200).IsRequired();
            e.Property(x => x.ChucVuNguoiGui).HasColumnName("chuc_vu_nguoi_gui").HasMaxLength(200);
            e.Property(x => x.EmailDich).HasColumnName("email_dich").HasMaxLength(150).IsRequired();
            e.Property(x => x.TieuDe).HasColumnName("tieu_de").HasMaxLength(255).IsRequired();
            e.Property(x => x.NoiDung).HasColumnName("noi_dung").HasMaxLength(4000).IsRequired();
            e.Property(x => x.Kenh).HasColumnName("kenh").HasMaxLength(20).IsRequired();
            e.Property(x => x.MauThu).HasColumnName("mau_thu").HasMaxLength(30).IsRequired();
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(20).IsRequired();
            e.Property(x => x.NgayGui).HasColumnName("ngay_gui").IsRequired();
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasIndex(x => x.MaDoanhNghiep).HasFilter("da_xoa = FALSE");

            e.HasOne(x => x.DoanhNghiep).WithMany()
                .HasForeignKey(x => x.MaDoanhNghiep).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.NguoiGui).WithMany()
                .HasForeignKey(x => x.MaNguoiGui);
        });

        // -------------------------------------------------------------------
        // P5 — thông báo trong ứng dụng
        // -------------------------------------------------------------------
        b.Entity<ThongBao>(e =>
        {
            e.ToTable("thong_bao");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_thong_bao").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaNguoiDung).HasColumnName("ma_nguoi_dung").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaNguoiGui).HasColumnName("ma_nguoi_gui").HasColumnType("char(36)");
            e.Property(x => x.LoaiSuKien).HasColumnName("loai_su_kien").HasMaxLength(40).IsRequired();
            e.Property(x => x.TieuDe).HasColumnName("tieu_de").HasMaxLength(150).IsRequired();
            e.Property(x => x.NoiDung).HasColumnName("noi_dung").HasMaxLength(1000).IsRequired();
            e.Property(x => x.UrlDiDen).HasColumnName("url_di_den").HasMaxLength(255);
            e.Property(x => x.DaDoc).HasColumnName("da_doc");
            e.Property(x => x.DaGuiMail).HasColumnName("da_gui_mail");
            e.Property(x => x.NgayMoMail).HasColumnName("ngay_mo_mail");
            e.Property(x => x.NgayClickMail).HasColumnName("ngay_click_mail");
            e.Property(x => x.NgayDoc).HasColumnName("ngay_doc");
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasIndex(x => new { x.MaNguoiDung, x.DaDoc });
            e.HasIndex(x => x.NgayTao);

            e.HasOne(x => x.NguoiDung).WithMany()
                .HasForeignKey(x => x.MaNguoiDung).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.NguoiGui).WithMany()
                .HasForeignKey(x => x.MaNguoiGui).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<HangDoiMail>(e =>
        {
            e.ToTable("hang_doi_mail");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_hang_doi").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaThongBao).HasColumnName("ma_thong_bao").HasColumnType("char(36)");
            e.Property(x => x.DenEmail).HasColumnName("den_email").HasMaxLength(150).IsRequired();
            e.Property(x => x.TieuDe).HasColumnName("tieu_de").HasMaxLength(150).IsRequired();
            e.Property(x => x.NoiDung).HasColumnName("noi_dung").HasMaxLength(1000).IsRequired();
            e.Property(x => x.UrlDiDen).HasColumnName("url_di_den").HasMaxLength(255);
            e.Property(x => x.TenNguoiNhan).HasColumnName("ten_nguoi_nhan").HasMaxLength(150);
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(20).IsRequired();
            e.Property(x => x.SoLanThu).HasColumnName("so_lan_thu").IsRequired();
            e.Property(x => x.LanThuTiepTheo).HasColumnName("lan_thu_tiep_theo");
            e.Property(x => x.NgayGuiThanhCong).HasColumnName("ngay_gui_thanh_cong");
            e.Property(x => x.LoiCuoi).HasColumnName("loi_cuoi").HasMaxLength(500);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasIndex(x => new { x.TrangThai, x.LanThuTiepTheo });
        });

        ApDungSoftDelete(b);
    }

    /// <summary>EF global query filter: bỏ qua bản ghi đã xoá mềm.</summary>
    private static void ApDungSoftDelete(ModelBuilder b)
    {
        foreach (var entityType in b.Model.GetEntityTypes())
        {
            if (!typeof(IDeleteAuditable).IsAssignableFrom(entityType.ClrType)) continue;

            var param = Expression.Parameter(entityType.ClrType, "e");
            var body = Expression.Equal(
                Expression.Property(param, nameof(IDeleteAuditable.DaXoa)),
                Expression.Constant(false));
            b.Entity(entityType.ClrType).HasQueryFilter(Expression.Lambda(body, param));
        }
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                if (entry.Entity.NgayTao == default) entry.Entity.NgayTao = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.NgaySua = now;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
