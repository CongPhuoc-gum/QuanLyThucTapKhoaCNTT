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
    public DbSet<NhatKyHeThong> NhatKyHeThongs => Set<NhatKyHeThong>();
    public DbSet<LanImport> LanImports => Set<LanImport>();
    public DbSet<DotOjt> DotOjts => Set<DotOjt>();
    public DbSet<DanhMucKyNang> DanhMucKyNangs => Set<DanhMucKyNang>();
    public DbSet<BaiTuyenDung> BaiTuyenDungs => Set<BaiTuyenDung>();
    public DbSet<YeuCauKyNang> YeuCauKyNangs => Set<YeuCauKyNang>();
    public DbSet<YeuCauNgoaiNgu> YeuCauNgoaiNgus => Set<YeuCauNgoaiNgu>();
    public DbSet<HoSoUngTuyen> HoSoUngTuyens => Set<HoSoUngTuyen>();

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
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasOne(x => x.DoanhNghiep).WithMany()
                .HasForeignKey(x => x.MaDoanhNghiep);

            e.HasOne(x => x.NguoiDung).WithOne(n => n.NhanVienDn)
                .HasForeignKey<NhanVienDn>(x => x.MaNguoiDung);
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
            e.Property(x => x.NgayBatDauThucTap).HasColumnName("ngay_bat_dau_thuc_tap");
            e.Property(x => x.NgayKetThucThucTap).HasColumnName("ngay_ket_thuc_thuc_tap");
            e.Property(x => x.NgayCongBoDiem).HasColumnName("ngay_cong_bo_diem");
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(20).IsRequired();
            e.Property(x => x.TrongSoDiemDoanhNghiep).HasColumnName("trong_so_diem_doanh_nghiep");
            e.Property(x => x.TrongSoGiangVien).HasColumnName("trong_so_giang_vien");
            e.Property(x => x.NguoiTao).HasColumnName("nguoi_tao").HasColumnType("char(36)");
            e.Property(x => x.GhiChu).HasColumnName("ghi_chu").HasMaxLength(500);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasIndex(x => new { x.HocKy, x.NamHoc }).IsUnique();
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
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasOne(x => x.DoanhNghiep).WithMany()
                .HasForeignKey(x => x.MaDoanhNghiep);
            e.HasOne(x => x.DotOjt).WithMany()
                .HasForeignKey(x => x.MaDot);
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
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(20).IsRequired();
            e.Property(x => x.NgayNop).HasColumnName("ngay_nop");
            e.Property(x => x.NgayPhongVan).HasColumnName("ngay_phong_van");
            e.Property(x => x.HinhThucPhongVan).HasColumnName("hinh_thuc_phong_van").HasMaxLength(20);
            e.Property(x => x.KetQuaPhongVan).HasColumnName("ket_qua_phong_van").HasMaxLength(500);
            e.Property(x => x.NguoiQuyetDinh).HasColumnName("nguoi_quyet_dinh").HasColumnType("char(36)");
            e.Property(x => x.LyDoTuChoi).HasColumnName("ly_do_tu_choi").HasMaxLength(500);
            e.Property(x => x.NgayQuyetDinh).HasColumnName("ngay_quyet_dinh");
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasIndex(x => new { x.MaSinhVien, x.MaBai }).IsUnique();

            e.HasOne(x => x.BaiTuyenDung).WithMany()
                .HasForeignKey(x => x.MaBai);
            e.HasOne(x => x.SinhVien).WithMany()
                .HasForeignKey(x => x.MaSinhVien);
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
