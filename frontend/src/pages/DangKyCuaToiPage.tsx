import { BookOutlined, ReloadOutlined } from '@ant-design/icons'
import { Alert, Button, Card, Space, Spin, Table, Tag } from 'antd'
import type { TableColumnsType } from 'antd'
import { PageHeader } from '../components/PageHeader'
import { EmptyState } from '../components/EmptyState'
import { LOAI_HOC_PHAN, TRANG_THAI_DANG_KY, meta } from '../constants/labels'
import { formatDateTime } from '../lib/format'
import { useAsync } from '../lib/hooks'
import { http } from '../lib/http'
import type { DangKyCuaToi } from '../types/models'

/** Sinh viên xem các học phần mình đã đăng ký theo từng đợt thực tập. */
export function DangKyCuaToiPage() {
  const state = useAsync(() => http.get<DangKyCuaToi[]>('/dang-ky-mon/cua-toi'), [])

  const danhSach = state.data ?? []

  const columns: TableColumnsType<DangKyCuaToi> = [
    {
      title: 'Đợt thực tập',
      key: 'dot',
      width: 280,
      render: (_, record) => (
        <div>
          <div style={{ fontWeight: 600 }}>{record.tenDot}</div>
          <div className="ojt-muted">
            {record.hocKy} · {record.namHoc}
          </div>
        </div>
      ),
    },
    {
      title: 'Học phần đã đăng ký',
      key: 'hocPhan',
      width: 300,
      render: (_, record) => (
        <Space direction="vertical" size={2}>
          <Tag color={meta(LOAI_HOC_PHAN, record.loaiMon).color}>
            {meta(LOAI_HOC_PHAN, record.loaiMon).label}
          </Tag>
          <span>
            {record.tenHocPhan}
            {record.soTinChi ? ` · ${record.soTinChi} tín chỉ` : ''}
          </span>
        </Space>
      ),
    },
    {
      title: 'Trạng thái',
      dataIndex: 'trangThai',
      width: 140,
      render: (value: string) => (
        <Tag color={meta(TRANG_THAI_DANG_KY, value).color}>{meta(TRANG_THAI_DANG_KY, value).label}</Tag>
      ),
    },
    {
      title: 'Ngày đăng ký',
      dataIndex: 'ngayDangKy',
      width: 170,
      render: (value: string) => formatDateTime(value),
    },
  ]

  return (
    <div>
      <PageHeader
        title="Học phần đã đăng ký"
        description="Giáo vụ đăng ký học phần cho bạn theo danh sách của Khoa. Mỗi đợt bạn chỉ đăng ký một học phần."
        actions={
          <Button icon={<ReloadOutlined />} onClick={state.reload}>
            Làm mới
          </Button>
        }
      />

      {state.loading && !state.data ? (
        <div style={{ padding: 48, textAlign: 'center' }}>
          <Spin />
        </div>
      ) : state.error ? (
        <Alert type="error" showIcon message="Không tải được đăng ký học phần" description={state.error} />
      ) : !danhSach.length ? (
        <Card>
          <EmptyState
            icon={<BookOutlined style={{ fontSize: 56, color: '#94a3b8' }} />}
            title="Bạn chưa được đăng ký học phần nào. Liên hệ giáo vụ khoa nếu danh sách của bạn bị thiếu."
          />
        </Card>
      ) : (
        <Space direction="vertical" size={16} style={{ width: '100%' }}>
          <Alert
            type="info"
            showIcon
            message={
              danhSach.length === 1
                ? `Bạn đã đăng ký: ${meta(LOAI_HOC_PHAN, danhSach[0].loaiMon).label} — đợt ${danhSach[0].tenDot}.`
                : `Bạn đã đăng ký ${danhSach.length} học phần theo đợt.`
            }
            description="Nếu học phần hoặc đợt không đúng, liên hệ giáo vụ khoa để điều chỉnh trước khi đợt chốt danh sách."
          />

          <Card>
            <Table<DangKyCuaToi>
              rowKey="maDangKy"
              columns={columns}
              dataSource={danhSach}
              pagination={false}
              scroll={{ x: 900 }}
            />
          </Card>
        </Space>
      )}
    </div>
  )
}
