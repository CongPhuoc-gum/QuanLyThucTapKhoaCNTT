import { Spin } from 'antd'
import { Suspense, lazy, type ComponentType } from 'react'
import { BrowserRouter, Route, Routes } from 'react-router-dom'
import { AuthProvider } from './auth/AuthContext'
import { RequireAuth, RequireRole } from './auth/Guards'
import { ResponsiveTableLabels } from './components/ResponsiveTableLabels'
import { AppLayout } from './layout/AppLayout'
import { PublicLayout } from './layout/PublicLayout'
import { R, R_QUAN_LY, R_VAN_HANH, R_XEM_TOAN_BO } from './layout/navigation'

/** Nạp trang theo nhu cầu để bundle đầu vào nhỏ, mỗi màn hình là một chunk riêng. */
function page<T extends Record<string, ComponentType>>(loader: () => Promise<T>, name: keyof T) {
  return lazy(() => loader().then((module) => ({ default: module[name] })))
}

const BaiNopPage = page(() => import('./pages/BaiNopPage'), 'BaiNopPage')
const BaiTuyenDungPage = page(() => import('./pages/bai-tuyen-dung/BaiTuyenDungPage'), 'BaiTuyenDungPage')
const BangTinPage = page(() => import('./pages/bang-tin/BangTinPage'), 'BangTinPage')
const ChamDiemDoanhNghiepPage = page(() => import('./pages/cham-diem/ChamDiemPages'), 'ChamDiemDoanhNghiepPage')
const ChamDiemSanPhamPage = page(() => import('./pages/cham-diem/ChamDiemPages'), 'ChamDiemSanPhamPage')
const DangKyCuaToiPage = page(() => import('./pages/DangKyCuaToiPage'), 'DangKyCuaToiPage')
const DangKyMonDotPage = page(() => import('./pages/DangKyMonDotPage'), 'DangKyMonDotPage')
const DashboardPage = page(() => import('./pages/DashboardPage'), 'DashboardPage')
const DeXuatDoanhNghiepPage = page(() => import('./pages/DeXuatDoanhNghiepPage'), 'DeXuatDoanhNghiepPage')
const DoanhNghiepPage = page(() => import('./pages/DoanhNghiepPage'), 'DoanhNghiepPage')
const DonSvPage = page(() => import('./pages/DonSvPage'), 'DonSvPage')
const PhanCongPage = page(() => import('./pages/PhanCongPage'), 'PhanCongPage')
const HoiDongPage = page(() => import('./pages/HoiDongPage'), 'HoiDongPage')
const DiemCuaToiPage = page(() => import('./pages/DiemCuaToiPage'), 'DiemCuaToiPage')
const DiemTongKetPage = page(() => import('./pages/DiemTongKetPage'), 'DiemTongKetPage')
const DoiMatKhauPage = page(() => import('./pages/DoiMatKhauPage'), 'DoiMatKhauPage')
const DotOjtPage = page(() => import('./pages/DotOjtPage'), 'DotOjtPage')
const ForbiddenPage = page(() => import('./pages/ErrorPages'), 'ForbiddenPage')
const HoSoSinhVienPage = page(() => import('./pages/HoSoSinhVienPage'), 'HoSoSinhVienPage')
const HoSoCaNhanPage = page(() => import('./pages/HoSoCaNhanPage'), 'HoSoCaNhanPage')
const HomePage = page(() => import('./pages/HomePage'), 'HomePage')
const LichBaoCaoPage = page(() => import('./pages/LichBaoCaoPage'), 'LichBaoCaoPage')
const BieuMauPage = page(() => import('./pages/BieuMauPage'), 'BieuMauPage')
const CanXuLyPage = page(() => import('./pages/CanXuLyPage'), 'CanXuLyPage')
const TrungTamChamPage = page(() => import('./pages/TrungTamChamPage'), 'TrungTamChamPage')
const LoginPage = page(() => import('./pages/LoginPage'), 'LoginPage')
const NguoiDungPage = page(() => import('./pages/NguoiDungPage'), 'NguoiDungPage')
const NhatKyHeThongPage = page(() => import('./pages/NhatKyHeThongPage'), 'NhatKyHeThongPage')
const NhatKyTuanPage = page(() => import('./pages/NhatKyTuanPage'), 'NhatKyTuanPage')
const NotFoundPage = page(() => import('./pages/ErrorPages'), 'NotFoundPage')
const PhienOjtPage = page(() => import('./pages/PhienOjtPage'), 'PhienOjtPage')
const TienDoPage = page(() => import('./pages/TienDoPage'), 'TienDoPage')
const RubricPage = page(() => import('./pages/RubricPage'), 'RubricPage')
const TaiKhoanPage = page(() => import('./pages/TaiKhoanPage'), 'TaiKhoanPage')
const ThongBaoPage = page(() => import('./pages/ThongBaoPage'), 'ThongBaoPage')
const GuiThongBaoPage = page(() => import('./pages/GuiThongBaoPage'), 'GuiThongBaoPage')
const GuiMailPage = page(() => import('./pages/GuiMailPage'), 'GuiMailPage')
const ThongKeDiemPage = page(() => import('./pages/ThongKeDiemPage'), 'ThongKeDiemPage')
const ToTrinhPage = page(() => import('./pages/ToTrinhPage'), 'ToTrinhPage')
const UngTuyenPage = page(() => import('./pages/UngTuyenPage'), 'UngTuyenPage')
const XacMinhChungChiPage = page(() => import('./pages/XacMinhChungChiPage'), 'XacMinhChungChiPage')

function RouteFallback() {
  return (
    <div style={{ minHeight: 320, display: 'grid', placeItems: 'center' }}>
      <Spin size="large" />
    </div>
  )
}

export default function App() {
  return (
    <AuthProvider>
      <BrowserRouter>
        <ResponsiveTableLabels />
        <Suspense fallback={<RouteFallback />}>
          <Routes>
            <Route element={<PublicLayout />}>
              <Route path="/" element={<HomePage />} />
            </Route>

            <Route path="/login" element={<LoginPage />} />
            <Route
              path="/doi-mat-khau"
              element={
                <RequireAuth>
                  <DoiMatKhauPage />
                </RequireAuth>
              }
            />
            <Route path="/403" element={<ForbiddenPage />} />

            <Route
              element={
                <RequireAuth>
                  <AppLayout />
                </RequireAuth>
              }
            >
              <Route path="/tong-quan" element={<DashboardPage />} />

              {/* Tuyển dụng */}
              <Route path="/dot-ojt" element={<DotOjtPage />} />
              <Route
                path="/dot-ojt/:maDot/dang-ky-mon"
                element={
                  <RequireRole roles={[...R_VAN_HANH, R.GiangVien, ...R_XEM_TOAN_BO]}>
                    <DangKyMonDotPage />
                  </RequireRole>
                }
              />
              <Route
                path="/dang-ky-cua-toi"
                element={
                  <RequireRole roles={[R.SinhVien]}>
                    <DangKyCuaToiPage />
                  </RequireRole>
                }
              />
              <Route
                path="/bang-tin"
                element={
                  <RequireRole roles={[R.SinhVien]}>
                    <BangTinPage />
                  </RequireRole>
                }
              />
              <Route
                path="/bai-tuyen-dung"
                element={
                  <RequireRole
                    roles={[
                      R.NhanVienDN,
                      R.GiangVien,
                      ...R_VAN_HANH,
                      R.LanhDaoKhoa,
                      R.TrungKhoa,
                      R.TrungBoMon,
                    ]}
                  >
                    <BaiTuyenDungPage />
                  </RequireRole>
                }
              />
              <Route
                path="/ung-tuyen"
                element={
                  <RequireRole roles={[R.SinhVien, R.NhanVienDN, ...R_VAN_HANH]}>
                    <UngTuyenPage />
                  </RequireRole>
                }
              />

              <Route
                path="/de-xuat-doanh-nghiep"
                element={
                  <RequireRole roles={[R.GiangVien, ...R_VAN_HANH, R.TrungBoMon, R.LanhDaoKhoa]}>
                    <DeXuatDoanhNghiepPage />
                  </RequireRole>
                }
              />
              <Route
                path="/doanh-nghiep"
                element={
                  <RequireRole roles={[R.GiangVien, R.NhanVienDN, ...R_XEM_TOAN_BO]}>
                    <DoanhNghiepPage />
                  </RequireRole>
                }
              />

              <Route
                path="/phan-cong"
                element={
                  <RequireRole roles={[R.TrungBoMon, R.LanhDaoKhoa, R.Admin]}>
                    <PhanCongPage />
                  </RequireRole>
                }
              />
              <Route
                path="/hoi-dong"
                element={
                  <RequireRole roles={[R.GiangVien, ...R_VAN_HANH, R.TrungBoMon, R.LanhDaoKhoa, R.TrungKhoa]}>
                    <HoiDongPage />
                  </RequireRole>
                }
              />
              <Route
                path="/don-sv"
                element={
                  <RequireRole roles={[R.SinhVien, ...R_VAN_HANH, R.TrungBoMon, R.LanhDaoKhoa]}>
                    <DonSvPage />
                  </RequireRole>
                }
              />

              {/* Quá trình thực tập */}
              <Route path="/phien-ojt" element={<PhienOjtPage />} />
              <Route
                path="/tien-do"
                element={
                  <RequireRole roles={[R.GiangVien, R.TrungBoMon, R.TrungKhoa, R.LanhDaoKhoa, R.Admin]}>
                    <TienDoPage />
                  </RequireRole>
                }
              />
              <Route path="/nhat-ky" element={<NhatKyTuanPage />} />
              <Route
                path="/lich-bao-cao"
                element={
                  <RequireRole roles={[R.SinhVien, R.GiangVien, ...R_VAN_HANH, R.TrungBoMon, R.TrungKhoa, R.LanhDaoKhoa]}>
                    <LichBaoCaoPage />
                  </RequireRole>
                }
              />
              <Route path="/bieu-mau" element={<BieuMauPage />} />
              <Route
                path="/can-xu-ly"
                element={
                  <RequireRole
                    roles={[R.GiangVien, R.NhanVienDN, R.TrungBoMon, R.TrungKhoa, R.LanhDaoKhoa]}
                  >
                    <CanXuLyPage />
                  </RequireRole>
                }
              />
              <Route
                path="/trung-tam-cham"
                element={
                  <RequireRole
                    roles={[R.GiangVien, R.NhanVienDN, R.TrungBoMon, R.TrungKhoa, R.LanhDaoKhoa]}
                  >
                    <TrungTamChamPage />
                  </RequireRole>
                }
              />
              <Route
                path="/bai-nop"
                element={
                  <RequireRole roles={[R.SinhVien, R.GiangVien, R.NhanVienDN, ...R_VAN_HANH]}>
                    <BaiNopPage />
                  </RequireRole>
                }
              />
              <Route
                path="/to-trinh"
                element={
                  <RequireRole
                    roles={[R.SinhVien, ...R_VAN_HANH, R.LanhDaoKhoa, R.TrungKhoa, R.TrungBoMon]}
                  >
                    <ToTrinhPage />
                  </RequireRole>
                }
              />

              {/* Đánh giá & điểm */}
              <Route
                path="/rubric"
                element={
                  <RequireRole roles={[R.NhanVienDN, R.GiangVien, ...R_VAN_HANH]}>
                    <RubricPage />
                  </RequireRole>
                }
              />
              <Route
                path="/cham-diem-doanh-nghiep"
                element={
                  <RequireRole roles={[R.NhanVienDN, R.Admin, R.SinhVien]} noiBo={['Mentor', 'CaHai']}>
                    <ChamDiemDoanhNghiepPage />
                  </RequireRole>
                }
              />
              <Route
                path="/cham-diem-san-pham"
                element={
                  <RequireRole roles={[R.GiangVien, R.SinhVien, ...R_VAN_HANH]}>
                    <ChamDiemSanPhamPage />
                  </RequireRole>
                }
              />
              <Route
                path="/diem-tong-ket"
                element={
                  <RequireRole roles={[R.GiangVien, ...R_VAN_HANH, R.LanhDaoKhoa, R.TrungKhoa, R.TrungBoMon]}>
                    <DiemTongKetPage />
                  </RequireRole>
                }
              />
              <Route
                path="/thong-ke-diem"
                element={
                  <RequireRole roles={R_XEM_TOAN_BO}>
                    <ThongKeDiemPage />
                  </RequireRole>
                }
              />
              <Route
                path="/diem-cua-toi"
                element={
                  <RequireRole roles={[R.SinhVien]}>
                    <DiemCuaToiPage />
                  </RequireRole>
                }
              />

              {/* Hồ sơ & quản trị */}
              <Route
                path="/ho-so"
                element={
                  <RequireRole roles={[R.SinhVien]}>
                    <HoSoSinhVienPage />
                  </RequireRole>
                }
              />
              <Route
                path="/ho-so-ca-nhan"
                element={
                  <RequireRole roles={[R.SinhVien]}>
                    <HoSoCaNhanPage />
                  </RequireRole>
                }
              />
              <Route
                path="/xac-minh-chung-chi"
                element={
                  <RequireRole roles={[R.GiangVien, ...R_VAN_HANH]}>
                    <XacMinhChungChiPage />
                  </RequireRole>
                }
              />
              <Route
                path="/nguoi-dung"
                element={
                  <RequireRole roles={R_QUAN_LY}>
                    <NguoiDungPage />
                  </RequireRole>
                }
              />
              <Route
                path="/nhat-ky-he-thong"
                element={
                  <RequireRole roles={R_QUAN_LY}>
                    <NhatKyHeThongPage />
                  </RequireRole>
                }
              />

              <Route path="/thong-bao" element={<ThongBaoPage />} />
              <Route
                path="/trien-khai-thong-bao"
                element={
                  <RequireRole roles={[R.GiaoVu, R.TrungBoMon, R.GiangVien, R.Admin]}>
                    <GuiThongBaoPage />
                  </RequireRole>
                }
              />
              <Route
                path="/gui-mail"
                element={
                  <RequireRole roles={[R.GiaoVu, R.TrungBoMon, R.Admin]}>
                    <GuiMailPage />
                  </RequireRole>
                }
              />
              <Route path="/tai-khoan" element={<TaiKhoanPage />} />
            </Route>

            <Route path="*" element={<NotFoundPage />} />
          </Routes>
        </Suspense>
      </BrowserRouter>
    </AuthProvider>
  )
}
