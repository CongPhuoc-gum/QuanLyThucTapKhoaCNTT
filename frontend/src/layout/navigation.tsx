import {
  AuditOutlined,
  BankOutlined,
  BarChartOutlined,
  BellOutlined,
  BookOutlined,
  CalendarOutlined,
  CheckSquareOutlined,
  DashboardOutlined,
  DatabaseOutlined,
  FileDoneOutlined,
  FileProtectOutlined,
  FileTextOutlined,
  FormOutlined,
  FolderOpenOutlined,
  IdcardOutlined,
  MailOutlined,
  ProfileOutlined,
  ReadOutlined,
  SafetyCertificateOutlined,
  SendOutlined,
  SolutionOutlined,
  SwapOutlined,
  StarOutlined,
  TeamOutlined,
  TrophyOutlined,
  UserOutlined,
} from '@ant-design/icons'
import type { ReactNode } from 'react'

/** Mã vai trò (khớp CHECK constraint bảng nguoi_dung). */
export const R = {
  SinhVien: 'SinhVien',
  GiangVien: 'GiangVien',
  GiaoVu: 'GiaoVu',
  NhanVienDN: 'NhanVienDN',
  Admin: 'Admin',
  LanhDaoKhoa: 'LanhDaoKhoa',
  TrungKhoa: 'TrungKhoa',
  TrungBoMon: 'TrungBoMon',
} as const

/** Vai trò quản lý đào tạo (giáo vụ + admin). CHỈ còn dùng cho: Tài khoản người dùng (cấp/đặt lại mật khẩu) + Nhật ký hệ thống. */
export const R_QUAN_LY: string[] = [R.GiaoVu, R.Admin]

/** Vai trò vận hành đợt (Trưởng bộ môn + Admin): các chức năng trước đây của Giáo vụ đã chuyển sang TBM. */
export const R_VAN_HANH: string[] = [R.TrungBoMon, R.Admin]

/**
 * Hằng riêng cho các hành động Đợt 0 (không đổi nghĩa R_QUAN_LY dùng chung ở nơi khác).
 * hasRole hợp nhất vai trò chính + vai trò phụ (kiêm nhiệm).
 */
export const R_TRUONG_BO_MON_ADMIN: string[] = [R.TrungBoMon, R.Admin]
export const R_DUYET_TIN: string[] = [R.TrungBoMon, R.Admin]
export const R_DUYET_TO_TRINH: string[] = [R.TrungBoMon, R.LanhDaoKhoa, R.Admin]
export const R_KHOA_DIEM: string[] = [R.LanhDaoKhoa, R.Admin]

/** Vai trò được gửi thư cho doanh nghiệp nhân danh khoa/bộ môn (gồm kiêm nhiệm qua hasRole hợp nhất). */
export const R_GUI_THU: string[] = [R.LanhDaoKhoa, R.TrungKhoa, R.TrungBoMon, R.Admin]

/** Vai trò xem toàn bộ dữ liệu (không phải dữ liệu của riêng mình). */
export const R_XEM_TOAN_BO: string[] = [R.Admin, R.GiaoVu, R.LanhDaoKhoa, R.TrungKhoa, R.TrungBoMon]

/** Toàn bộ vai trò. */
export const R_ALL: string[] = Object.values(R)

/** Giáo vụ: chỉ import/bổ sung SV vào đợt và cấp lại mật khẩu cho SV. */
export const R_GIAO_VU_CHI_HAI: string[] = [R.GiaoVu, R.Admin]

export interface NavItem {
  path: string
  label: string
  icon: ReactNode
  /** Rỗng = mọi vai trò đã đăng nhập. */
  roles: string[]
  /**
   * Giới hạn thêm theo loại nhân viên doanh nghiệp (HR / Mentor / CaHai).
   * Chỉ áp dụng cho tài khoản NhanVienDN; vai trò khác bỏ qua điều kiện này.
   */
  noiBo?: string[]
}

export interface NavGroup {
  key: string
  label: string
  items: NavItem[]
}

/** Giáo vụ chỉ dùng 2 màn hình: bổ sung SV vào đợt (/dot-ojt) và cấp lại mật khẩu SV (/nguoi-dung). */
export const ROLES_GIAO_VU_HIEN_THI = ['/dot-ojt', '/nguoi-dung'];

export const NAV_GROUPS: NavGroup[] = [
  {
    key: 'tong-quan',
    label: 'Tổng quan',
    items: [
      { path: '/tong-quan', label: 'Tổng quan', icon: <DashboardOutlined />, roles: [] },
      { path: '/thong-bao', label: 'Thông báo', icon: <BellOutlined />, roles: [] },
      {
        path: '/trien-khai-thong-bao',
        label: 'Triển khai thông báo',
        icon: <SendOutlined />,
        roles: [R.GiaoVu, R.TrungBoMon, R.GiangVien, R.Admin],
      },
      {
        path: '/gui-mail',
        label: 'Gửi mail theo mẫu',
        icon: <MailOutlined />,
        roles: [R.GiaoVu, R.TrungBoMon, R.Admin],
      },
    ],
  },
  {
    key: 'tuyen-dung',
    label: 'Tuyển dụng thực tập',
    items: [
      { path: '/dot-ojt', label: 'Đợt thực tập', icon: <CalendarOutlined />, roles: [] },
      {
        path: '/dang-ky-cua-toi',
        label: 'Học phần đã đăng ký',
        icon: <BookOutlined />,
        roles: [R.SinhVien],
      },
      {
        path: '/bang-tin',
        label: 'Bảng tin thực tập',
        icon: <ReadOutlined />,
        roles: [R.SinhVien],
      },
      {
        path: '/bai-tuyen-dung',
        label: 'Bài tuyển dụng',
        icon: <FileTextOutlined />,
        roles: [
          R.NhanVienDN,
          R.GiangVien,
          ...R_VAN_HANH,
          R.LanhDaoKhoa,
          R.TrungKhoa,
          R.TrungBoMon,
        ],
        // Mentor thuần không đăng bài tuyển dụng — ẩn menu này với Mentor, HR/CaHai vẫn thấy.
        noiBo: ['HR', 'CaHai'],
      },
      {
        path: '/ung-tuyen',
        label: 'Hồ sơ ứng tuyển',
        icon: <SolutionOutlined />,
        roles: [R.SinhVien, R.NhanVienDN, ...R_VAN_HANH],
      },
      {
        path: '/de-xuat-doanh-nghiep',
        label: 'Đề xuất doanh nghiệp',
        icon: <BankOutlined />,
        roles: [R.GiangVien, ...R_VAN_HANH, R.TrungBoMon, R.LanhDaoKhoa],
      },
      {
        path: '/doanh-nghiep',
        label: 'Doanh nghiệp',
        icon: <DatabaseOutlined />,
        roles: [R.GiangVien, R.NhanVienDN, ...R_XEM_TOAN_BO],
      },
      {
        path: '/phan-cong',
        label: 'Phân công đợt',
        icon: <SwapOutlined />,
        roles: [R.TrungBoMon, R.LanhDaoKhoa, R.Admin],
      },
      {
        path: '/don-sv',
        label: 'Đơn của sinh viên',
        icon: <SolutionOutlined />,
        roles: [R.SinhVien, ...R_VAN_HANH, R.TrungBoMon, R.LanhDaoKhoa],
      },
      {
        path: '/hoi-dong',
        label: 'Hội đồng chấm điểm',
        icon: <SafetyCertificateOutlined />,
        roles: [R.GiangVien, ...R_VAN_HANH, R.TrungBoMon, R.LanhDaoKhoa, R.TrungKhoa],
      },
      {
        path: '/ho-so-ca-nhan',
        label: 'CV ứng tuyển',
        icon: <FileDoneOutlined />,
        roles: [R.SinhVien],
      },
    ],
  },
  {
    key: 'thuc-tap',
    label: 'Quá trình thực tập',
    items: [
      { path: '/phien-ojt', label: 'Phiên thực tập', icon: <IdcardOutlined />, roles: [] },
      {
        path: '/tien-do',
        label: 'Tiến độ thực tập',
        icon: <BarChartOutlined />,
        roles: [R.GiangVien, R.TrungBoMon, R.TrungKhoa, R.LanhDaoKhoa, R.Admin],
      },
      { path: '/nhat-ky', label: 'Nhật ký tuần', icon: <BookOutlined />, roles: [] },
      {
        path: '/can-xu-ly',
        label: 'Việc cần xử lý',
        icon: <CheckSquareOutlined />,
        roles: [R.GiangVien, R.NhanVienDN, R.TrungBoMon, R.TrungKhoa, R.LanhDaoKhoa],
      },
      {
        path: '/lich-bao-cao',
        label: 'Lịch nộp báo cáo',
        icon: <CalendarOutlined />,
        roles: [R.SinhVien, R.GiangVien, ...R_VAN_HANH, R.TrungBoMon, R.TrungKhoa, R.LanhDaoKhoa],
      },
      {
        path: '/bieu-mau',
        label: 'Biểu mẫu',
        icon: <FolderOpenOutlined />,
        roles: [R.SinhVien, R.GiangVien, R.NhanVienDN, ...R_VAN_HANH, R.TrungKhoa, R.LanhDaoKhoa],
      },
      {
        path: '/bai-nop',
        label: 'Bài nộp',
        icon: <FormOutlined />,
        roles: [R.SinhVien, R.GiangVien, R.NhanVienDN, ...R_VAN_HANH],
      },
      {
        path: '/to-trinh',
        label: 'Tờ trình DN ngoài',
        icon: <BankOutlined />,
        roles: [R.SinhVien, ...R_VAN_HANH, R.LanhDaoKhoa, R.TrungKhoa, R.TrungBoMon],
      },
    ],
  },
  {
    key: 'diem',
    label: 'Đánh giá & điểm',
    items: [
      {
        path: '/trung-tam-cham',
        label: 'Trung tâm chấm điểm',
        icon: <StarOutlined />,
        roles: [R.GiangVien, R.NhanVienDN, R.TrungBoMon, R.TrungKhoa, R.LanhDaoKhoa],
        noiBo: ['Mentor', 'CaHai'],
      },
      {
        path: '/rubric',
        label: 'Bộ rubric',
        icon: <ProfileOutlined />,
        roles: [R.NhanVienDN, R.GiangVien, ...R_VAN_HANH],
        noiBo: ['Mentor', 'CaHai'],
      },
      {
        path: '/cham-diem-doanh-nghiep',
        label: 'Chấm điểm quá trình',
        icon: <CheckSquareOutlined />,
        roles: [R.NhanVienDN, R.Admin, R.SinhVien],
        noiBo: ['Mentor', 'CaHai'],
      },
      {
        path: '/cham-diem-san-pham',
        label: 'Chấm điểm sản phẩm',
        icon: <StarOutlined />,
        roles: [R.GiangVien, R.SinhVien, ...R_VAN_HANH],
      },
      {
        path: '/diem-tong-ket',
        label: 'Điểm tổng kết',
        icon: <TrophyOutlined />,
        roles: [R.GiangVien, ...R_VAN_HANH, R.LanhDaoKhoa, R.TrungKhoa, R.TrungBoMon],
      },
      {
        path: '/thong-ke-diem',
        label: 'Thống kê điểm',
        icon: <BarChartOutlined />,
        roles: R_XEM_TOAN_BO,
      },
      {
        path: '/diem-cua-toi',
        label: 'Điểm của tôi',
        icon: <TrophyOutlined />,
        roles: [R.SinhVien],
      },
    ],
  },
  {
    key: 'ho-so',
    label: 'Hồ sơ & quản trị',
    items: [
      { path: '/ho-so', label: 'Hồ sơ sinh viên', icon: <UserOutlined />, roles: [R.SinhVien] },
      {
        path: '/xac-minh-chung-chi',
        label: 'Xác minh chứng chỉ',
        icon: <SafetyCertificateOutlined />,
        roles: R_VAN_HANH,
      },
      { path: '/nguoi-dung', label: 'Tài khoản người dùng', icon: <TeamOutlined />, roles: R_QUAN_LY },
      {
        path: '/nhat-ky-he-thong',
        label: 'Nhật ký hệ thống',
        icon: <DatabaseOutlined />,
        roles: [R.Admin],
      },
      { path: '/tai-khoan', label: 'Tài khoản của tôi', icon: <FileProtectOutlined />, roles: [] },
    ],
  },
]

/** Tìm tiêu đề trang theo đường dẫn (dùng cho breadcrumb + tiêu đề tab). */
export function findNavItem(pathname: string): NavItem | undefined {
  const all = NAV_GROUPS.flatMap((group) => group.items)
  return all.find((item) => item.path === pathname) ?? all.find((item) => pathname.startsWith(`${item.path}/`))
}

/** Tìm nhóm menu chứa trang hiện tại (dùng cho breadcrumb). */
export function findNavGroup(pathname: string): NavGroup | undefined {
  const item = findNavItem(pathname)
  if (!item) return undefined
  return NAV_GROUPS.find((group) => group.items.some((entry) => entry.path === item.path))
}

export const APP_ICON = <AuditOutlined />
export const FILE_ICON = <FileDoneOutlined />
