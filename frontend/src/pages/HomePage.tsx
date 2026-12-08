import {
  ArrowRightOutlined,
  BankOutlined,
  BookOutlined,
  CalendarOutlined,
  CheckCircleFilled,
  ClockCircleOutlined,
  EnvironmentOutlined,
  IdcardOutlined,
  LoginOutlined,
  ReadOutlined,
  SafetyCertificateOutlined,
  SolutionOutlined,
  TeamOutlined,
  TrophyOutlined,
} from '@ant-design/icons'
import { Alert, Button, Empty, Skeleton, Tag } from 'antd'
import dayjs from 'dayjs'
import { useEffect } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { SCHOOL_NAME_FULL, SYSTEM_NAME } from '../constants/brand'
import { TRANG_THAI_DOT, meta } from '../constants/labels'
import { formatDate } from '../lib/format'
import { useAsync } from '../lib/hooks'
import { http } from '../lib/http'
import type { BaiTuyenDungCongKhai, DotOjtCongKhai, TongQuanCongKhai } from '../types/public'

interface DuLieuTrangChu {
  tongQuan: TongQuanCongKhai
  dotOjt: DotOjtCongKhai[]
  baiTuyenDung: BaiTuyenDungCongKhai[]
}

const SO_NGAY_SAP_HET_HAN = 7

/** Số ngày còn lại tới hạn nộp (âm = đã quá hạn). */
function soNgayConLai(han?: string | null): number | null {
  if (!han) return null
  return dayjs(han).startOf('day').diff(dayjs().startOf('day'), 'day')
}

function HanNop({ han }: { han?: string | null }) {
  if (!han) {
    return (
      <span className="ojt-chip">
        <ClockCircleOutlined /> Chưa đặt hạn
      </span>
    )
  }

  const conLai = soNgayConLai(han)
  const sapHet = conLai !== null && conLai <= SO_NGAY_SAP_HET_HAN
  const nhan =
    conLai === null
      ? `Hạn nộp ${formatDate(han)}`
      : conLai < 0
        ? 'Đã hết hạn'
        : conLai === 0
          ? 'Hạn nộp hôm nay'
          : `Còn ${conLai} ngày`

  return (
    <span className={`ojt-deadline${sapHet ? ' is-urgent' : ''}`}>
      <ClockCircleOutlined /> {nhan} · {formatDate(han)}
    </span>
  )
}

const VAI_TRO_CONG_KHAI = [
  {
    key: 'sinh-vien',
    title: 'Sinh viên',
    description:
      'Tra cứu đợt thực tập, chọn CV và ứng tuyển doanh nghiệp, nộp nhật ký tuần và theo dõi điểm.',
    icon: <ReadOutlined />,
    tone: 'ojt-tone-0',
    href: '/login',
    action: 'Đăng nhập để ứng tuyển',
  },
  {
    key: 'doanh-nghiep',
    title: 'Doanh nghiệp',
    description:
      'Đăng bài tuyển dụng, tiếp nhận hồ sơ, phân công mentor và chấm điểm quá trình thực tập.',
    icon: <BankOutlined />,
    tone: 'ojt-tone-1',
    href: '/login',
    action: 'Đăng nhập dành cho doanh nghiệp',
  },
  {
    key: 'giang-vien',
    title: 'Giảng viên & Giáo vụ',
    description:
      'Quản lý đợt và đăng ký học phần, duyệt nhật ký, chấm điểm sản phẩm và công bố kết quả.',
    icon: <SolutionOutlined />,
    tone: 'ojt-tone-2',
    href: '/login',
    action: 'Đăng nhập dành cho giảng viên',
  },
]

const QUY_TRINH = [
  {
    title: 'Đăng ký học phần',
    description:
      'Sinh viên đăng ký học phần Học kỳ doanh nghiệp hoặc Thực tập tốt nghiệp theo từng đợt.',
    icon: <BookOutlined />,
  },
  {
    title: 'Ứng tuyển doanh nghiệp',
    description:
      'Chọn CV, ứng tuyển vào bài tuyển dụng đã được duyệt và theo dõi kết quả phỏng vấn.',
    icon: <IdcardOutlined />,
  },
  {
    title: 'Thực tập & nộp nhật ký',
    description:
      'Cập nhật nhật ký tuần, nộp báo cáo theo lịch; mentor và giảng viên hướng dẫn duyệt trực tuyến.',
    icon: <CalendarOutlined />,
  },
  {
    title: 'Chấm điểm & công bố',
    description:
      'Doanh nghiệp chấm quá trình, giảng viên chấm sản phẩm và công bố điểm tổng kết cho sinh viên.',
    icon: <TrophyOutlined />,
  },
]

/** Trang chủ công khai: giới thiệu hệ thống và hiển thị dữ liệu thật đã được công bố. */
export function HomePage() {
  const { user } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()

  const { data, loading, error, reload } = useAsync<DuLieuTrangChu>(async () => {
    const [tongQuan, dotOjt, baiTuyenDung] = await Promise.all([
      http.get<TongQuanCongKhai>('/cong-khai/tong-quan'),
      http.get<DotOjtCongKhai[]>('/cong-khai/dot-ojt', { limit: 6 }),
      http.get<BaiTuyenDungCongKhai[]>('/cong-khai/bai-tuyen-dung', { limit: 6 }),
    ])
    return { tongQuan, dotOjt, baiTuyenDung }
  }, [])

  useEffect(() => {
    document.title = `${SYSTEM_NAME} – ${SCHOOL_NAME_FULL}`
  }, [])

  // Hỗ trợ link dạng /#viec-lam khi quay lại trang chủ từ trang khác.
  useEffect(() => {
    if (!location.hash) return
    const element = document.getElementById(location.hash.slice(1))
    if (element) {
      window.requestAnimationFrame(() => element.scrollIntoView({ behavior: 'smooth', block: 'start' }))
    }
  }, [location.hash])

  const goLogin = () => navigate(user ? '/tong-quan' : '/login')
  const goJobs = () => document.getElementById('viec-lam')?.scrollIntoView({ behavior: 'smooth', block: 'start' })

  const dot = data?.dotOjt[0]
  const tongQuan = data?.tongQuan

  return (
    <>
      <section className="ojt-hero">
        <div className="ojt-container ojt-hero-inner">
          <div>
            <span className="ojt-hero-eyebrow">
              <SafetyCertificateOutlined /> Cổng thông tin thực tập tốt nghiệp
            </span>
            <h1 className="ojt-hero-title">
              Kết nối sinh viên với <em>doanh nghiệp</em>
            </h1>
            <p className="ojt-hero-sub">
              Tra cứu đợt thực tập, tìm vị trí phù hợp, nộp nhật ký và theo dõi kết quả trên một hệ thống duy nhất
              của Khoa Công nghệ thông tin.
            </p>

            <div className="ojt-hero-actions">
              <Button type="primary" size="large" icon={<LoginOutlined />} onClick={goLogin}>
                {user ? 'Vào hệ thống' : 'Đăng nhập hệ thống'}
              </Button>
              <Button size="large" ghost onClick={goJobs}>
                Xem việc làm thực tập
              </Button>
            </div>

            <div className="ojt-hero-stats" aria-label="Số liệu hệ thống">
              <div>
                <div className="ojt-hero-stat-value">{tongQuan ? tongQuan.soSinhVien : '—'}</div>
                <div className="ojt-hero-stat-label">Sinh viên</div>
              </div>
              <div>
                <div className="ojt-hero-stat-value">{tongQuan ? tongQuan.soDoanhNghiep : '—'}</div>
                <div className="ojt-hero-stat-label">Doanh nghiệp</div>
              </div>
              <div>
                <div className="ojt-hero-stat-value">{tongQuan ? tongQuan.soBaiDangTuyen : '—'}</div>
                <div className="ojt-hero-stat-label">Việc làm đang tuyển</div>
              </div>
            </div>
          </div>

          <aside className="ojt-hero-panel" aria-label="Đợt thực tập đang mở">
            <div className="ojt-hero-panel-label">Đợt đang mở</div>
            {loading ? (
              <Skeleton active paragraph={{ rows: 4 }} title={{ width: '80%' }} style={{ marginTop: 12 }} />
            ) : dot ? (
              <>
                <div className="ojt-hero-panel-title">{dot.tenDot}</div>
                <div className="ojt-hero-panel-meta">
                  {dot.hocKy} · Năm học {dot.namHoc}
                </div>
                <div className="ojt-hero-panel-divider" />
                <div className="ojt-hero-panel-row">
                  <span>Thời gian thực tập</span>
                  <strong>
                    {formatDate(dot.ngayBatDauThucTap)} – {formatDate(dot.ngayKetThucThucTap)}
                  </strong>
                </div>
                <div className="ojt-hero-panel-row">
                  <span>Hạn ứng tuyển</span>
                  <strong>{formatDate(dot.hanUngTuyen)}</strong>
                </div>
                <div className="ojt-hero-panel-row">
                  <span>Vị trí đang tuyển</span>
                  <strong>{dot.soBaiTuyenDung}</strong>
                </div>
              </>
            ) : (
              <>
                <div className="ojt-hero-panel-title">Chưa có đợt đang mở</div>
                <div className="ojt-hero-panel-meta">Các đợt thực tập mới sẽ được công bố tại đây.</div>
              </>
            )}
          </aside>
        </div>
      </section>

      <div className="ojt-role-section">
        <div className="ojt-container">
          <div className="ojt-role-grid">
            {VAI_TRO_CONG_KHAI.map((item) => (
              <article className="ojt-role-card" key={item.key}>
                <span className={`ojt-role-icon ${item.tone}`}>{item.icon}</span>
                <h2 className="ojt-role-title">{item.title}</h2>
                <p className="ojt-role-desc">{item.description}</p>
                <Link className="ojt-role-link" to={item.href}>
                  {item.action} <ArrowRightOutlined />
                </Link>
              </article>
            ))}
          </div>
        </div>
      </div>

      <section className="ojt-section" id="viec-lam">
        <div className="ojt-container">
          <div className="ojt-section-head">
            <div>
              <h2 className="ojt-section-title">Việc làm thực tập</h2>
              <p className="ojt-section-desc">
                Các vị trí đã được nhà trường duyệt, còn chỉ tiêu và còn hạn nhận hồ sơ.
              </p>
            </div>
            <Button type="link" onClick={goLogin} style={{ fontWeight: 600 }}>
              Đăng nhập để ứng tuyển <ArrowRightOutlined />
            </Button>
          </div>

          {error ? (
            <Alert
              type="error"
              showIcon
              message="Không tải được dữ liệu trang chủ"
              description={error}
              action={
                <Button size="small" onClick={reload}>
                  Thử lại
                </Button>
              }
            />
          ) : (
            <div className="ojt-job-layout">
              <div className="ojt-job-list">
                {loading ? (
                  [0, 1, 2].map((item) => (
                    <div className="ojt-job-card" key={item}>
                      <Skeleton.Avatar active shape="square" size={54} />
                      <Skeleton active title={{ width: '50%' }} paragraph={{ rows: 2 }} />
                    </div>
                  ))
                ) : data && data.baiTuyenDung.length > 0 ? (
                  data.baiTuyenDung.map((job) => (
                    <article className="ojt-job-card" key={job.maBai}>
                      <span className="ojt-job-logo">
                        {job.anhLogo ? (
                          <img src={job.anhLogo} alt={`Logo ${job.tenDoanhNghiep}`} />
                        ) : (
                          <BankOutlined />
                        )}
                      </span>
                      <div className="ojt-job-body">
                        <h3 className="ojt-job-title">{job.tenViTri}</h3>
                        <div className="ojt-job-company">{job.tenDoanhNghiep}</div>
                        <div className="ojt-job-tags">
                          {job.diaDiem ? (
                            <span className="ojt-chip">
                              <EnvironmentOutlined /> {job.diaDiem}
                            </span>
                          ) : null}
                          {job.loaiHinhLamViec ? <span className="ojt-chip">{job.loaiHinhLamViec}</span> : null}
                          {job.linhVuc ? <span className="ojt-chip">{job.linhVuc}</span> : null}
                          <span className="ojt-chip">
                            <TeamOutlined /> Còn {job.soLuongConLai}/{job.soLuong} chỉ tiêu
                          </span>
                        </div>
                        <div className="ojt-job-meta">
                          <span>
                            <CalendarOutlined /> {job.tenDot}
                          </span>
                          {job.mucHoTro ? (
                            <span>
                              <CheckCircleFilled style={{ color: '#0f7a4d' }} /> {job.mucHoTro}
                            </span>
                          ) : null}
                          <HanNop han={job.hanNopUngTuyen} />
                        </div>
                      </div>
                    </article>
                  ))
                ) : (
                  <div
                    style={{
                      padding: 28,
                      border: '1px solid #e6ebf3',
                      borderRadius: 14,
                      background: '#fff',
                    }}
                  >
                    <Empty
                      image={Empty.PRESENTED_IMAGE_SIMPLE}
                      description="Hiện chưa có bài tuyển dụng nào đang mở."
                    />
                  </div>
                )}
              </div>

              <aside className="ojt-side-card" id="dot-thuc-tap">
                <h2 className="ojt-side-title">Đợt thực tập</h2>
                <p style={{ margin: '0 0 6px', color: '#5b6779', fontSize: 12.5, lineHeight: 1.6 }}>
                  Thông tin công khai của các đợt đang mở hoặc đang diễn ra.
                </p>

                {loading ? (
                  <Skeleton active paragraph={{ rows: 4 }} title={false} style={{ marginTop: 12 }} />
                ) : data && data.dotOjt.length > 0 ? (
                  data.dotOjt.map((item) => {
                    const trangThai = meta(TRANG_THAI_DOT, item.trangThai)
                    return (
                      <div className="ojt-dot-item" key={item.maDot}>
                        <div className="ojt-dot-name">{item.tenDot}</div>
                        <div className="ojt-dot-meta">
                          {item.hocKy} · {item.namHoc}
                        </div>
                        <div className="ojt-dot-meta">
                          <CalendarOutlined /> {formatDate(item.ngayBatDau)} – {formatDate(item.ngayKetThuc)}
                        </div>
                        <div style={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: 6, marginTop: 8 }}>
                          <Tag color={trangThai.color} style={{ marginInlineEnd: 0 }}>
                            {trangThai.label}
                          </Tag>
                          <span className="ojt-chip">{item.soBaiTuyenDung} vị trí đang tuyển</span>
                        </div>
                      </div>
                    )
                  })
                ) : (
                  <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="Chưa có đợt đang mở." />
                )}
              </aside>
            </div>
          )}
        </div>
      </section>

      <section className="ojt-process-section" id="quy-trinh">
        <div className="ojt-container">
          <div className="ojt-section-head">
            <div>
              <h2 className="ojt-section-title">Quy trình thực tập</h2>
              <p className="ojt-section-desc">Bốn bước chính từ đăng ký học phần đến công bố điểm tổng kết.</p>
            </div>
          </div>

          <div className="ojt-process-grid">
            {QUY_TRINH.map((step, index) => (
              <article className="ojt-step" key={step.title}>
                <span className="ojt-step-num">{index + 1}</span>
                <h3 className="ojt-step-title">
                  {step.icon} {step.title}
                </h3>
                <p className="ojt-step-desc">{step.description}</p>
              </article>
            ))}
          </div>
        </div>
      </section>

      <div className="ojt-container">
        <div className="ojt-cta">
          <div>
            <h2 className="ojt-cta-title">Bạn đã có tài khoản?</h2>
            <p className="ojt-cta-desc">
              Đăng nhập để ứng tuyển, cập nhật nhật ký và theo dõi kết quả thực tập của mình.
            </p>
          </div>
          <Button type="primary" size="large" icon={<LoginOutlined />} onClick={goLogin}>
            {user ? 'Vào hệ thống' : 'Đăng nhập ngay'}
          </Button>
        </div>
      </div>
    </>
  )
}
