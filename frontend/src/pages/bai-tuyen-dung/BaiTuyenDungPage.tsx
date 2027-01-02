import {
  DeleteOutlined,
  EditOutlined,
  PlusOutlined,
  ReloadOutlined,
  StopOutlined,
  UserAddOutlined,
} from '@ant-design/icons'
import { App as AntdApp, Button, Card, Col, Input, Popconfirm, Row, Select, Space, Tag } from 'antd'
import type { TableColumnsType } from 'antd'
import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useAuth } from '../../auth/AuthContext'
import { DataTable } from '../../components/DataTable'
import { PageHeader } from '../../components/PageHeader'
import { StatusTag } from '../../components/StatusTag'
import { TRANG_THAI_DUYET_BAI, TRANG_THAI_TUYEN, optionsOf } from '../../constants/labels'
import { formatDate } from '../../lib/format'
import { useAsync, usePagedList } from '../../lib/hooks'
import { http, toApiError } from '../../lib/http'
import { nganhOptions, useNganhs } from '../../lib/nganh'
import { R, R_VAN_HANH } from '../../layout/navigation'
import type { PagedResult } from '../../types/api'
import type { BaiTuyenDung, DotOjt } from '../../types/models'
import { BaiTuyenDungDetail } from './BaiTuyenDungDetail'
import { BaiTuyenDungForm } from './BaiTuyenDungForm'
import { ThemSinhVienModal } from './ThemSinhVienModal'

/** Danh sách bài tuyển dụng: DN đăng bài, Trưởng bộ môn duyệt, sinh viên ứng tuyển. */
export function BaiTuyenDungPage() {
  const { user, hasRole } = useAuth()
  const { message } = AntdApp.useApp()
  const navigate = useNavigate()

  const [maDot, setMaDot] = useState<string | undefined>(undefined)
  const [trangThaiDuyet, setTrangThaiDuyet] = useState<string | undefined>(undefined)
  const [trangThaiTuyen, setTrangThaiTuyen] = useState<string | undefined>(undefined)
  const [maNganh, setMaNganh] = useState<string | undefined>(undefined)
  const [tuKhoa, setTuKhoa] = useState('')

  const [detail, setDetail] = useState<BaiTuyenDung | null>(null)
  const [editing, setEditing] = useState<BaiTuyenDung | null>(null)
  const [formOpen, setFormOpen] = useState(false)
  const [themBai, setThemBai] = useState<BaiTuyenDung | null>(null)

  const laHrDn =
    hasRole(R.NhanVienDN) && (user?.vaiTroNoiBo === 'HR' || user?.vaiTroNoiBo === 'CaHai')
  const canCreate = laHrDn

  const dots = useAsync(() => http.get<PagedResult<DotOjt>>('/dot-ojt', { page: 1, pageSize: 100 }).then((r) => r.items), [])
  const nganhs = useNganhs()
  const list = usePagedList<BaiTuyenDung>(
    (page, pageSize) =>
      http.get<PagedResult<BaiTuyenDung>>('/bai-tuyen-dung', {
        page,
        pageSize,
        maDot,
        maNganh,
        trangThaiDuyet,
        trangThaiTuyen,
        tuKhoa: tuKhoa || undefined,
      }),
    [maDot, maNganh, trangThaiDuyet, trangThaiTuyen, tuKhoa],
  )

  const remove = async (record: BaiTuyenDung) => {
    try {
      await http.del(`/bai-tuyen-dung/${record.maBai}`)
      message.success('Đã xóa bài tuyển dụng')
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const dongBai = async (record: BaiTuyenDung) => {
    try {
      await http.patch(`/bai-tuyen-dung/${record.maBai}/dong`, {})
      message.success('Đã đóng bài tuyển dụng')
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const columns: TableColumnsType<BaiTuyenDung> = [
    {
      title: 'Vị trí tuyển dụng',
      dataIndex: 'tenViTri',
      render: (_, record) => (
        <div>
          <div style={{ fontWeight: 600 }}>{record.tenViTri}</div>
          <div className="ojt-muted">
            {record.tenDoanhNghiep ?? record.maDoanhNghiep} · {record.tenDot ?? record.maDot}
          </div>
          <div style={{ marginTop: 4 }}>
            <Tag color={record.tenNganh ? 'blue' : 'default'}>{record.tenNganh ?? 'Mọi ngành'}</Tag>
          </div>
        </div>
      ),
    },
    {
      title: 'Số lượng',
      key: 'soLuong',
      width: 120,
      render: (_, record) => (
        <span>
          {record.soLuongConLai}/{record.soLuong}
          <div className="ojt-muted">còn lại</div>
        </span>
      ),
    },
    { title: 'Hạn nộp', dataIndex: 'hanNopUngTuyen', width: 120, render: (value: string | null) => formatDate(value) },
    {
      title: 'Duyệt',
      dataIndex: 'trangThaiDuyet',
      width: 130,
      render: (value: string) => <StatusTag map={TRANG_THAI_DUYET_BAI} value={value} />,
    },
    {
      title: 'Tuyển',
      dataIndex: 'trangThaiTuyen',
      width: 120,
      render: (value: string) => <StatusTag map={TRANG_THAI_TUYEN} value={value} />,
    },
    {
      title: 'Hồ sơ',
      dataIndex: 'soHoSoUngTuyen',
      width: 90,
      align: 'center',
      render: (value: number, record) =>
        value > 0 && (hasRole(R.NhanVienDN) || hasRole(...R_VAN_HANH)) ? (
          <Button type="link" size="small" onClick={() => navigate(`/ung-tuyen?maBai=${record.maBai}`)}>
            {value}
          </Button>
        ) : (
          value
        ),
    },
    {
      title: '',
      key: 'actions',
      width: 220,
      fixed: 'right' as const,
      render: (_, record) => {
        const isOwner = laHrDn && user?.maDoanhNghiep === record.maDoanhNghiep
        const editable = isOwner && ['ChoDuyet', 'TraVe'].includes(record.trangThaiDuyet)
        const deletable = hasRole(...R_VAN_HANH) || isOwner
        const coTheThemSinhVien =
          hasRole(R.GiangVien, ...R_VAN_HANH) && record.trangThaiDuyet === 'DaDuyet'
        const coTheDong =
          record.trangThaiDuyet === 'DaDuyet' &&
          record.trangThaiTuyen === 'DangTuyen' &&
          (hasRole(...R_VAN_HANH) || (isOwner && record.soLuongConLai <= 0))
        return (
          <Space>
            <Button size="small" onClick={() => setDetail(record)}>
              Chi tiết
            </Button>
            {coTheThemSinhVien ? (
              <Button
                size="small"
                icon={<UserAddOutlined />}
                title="Thêm sinh viên vào bài tuyển dụng"
                onClick={() => setThemBai(record)}
              />
            ) : null}
            {coTheDong ? (
              <Popconfirm
                title="Đóng bài tuyển dụng?"
                description={
                  hasRole(...R_VAN_HANH)
                    ? 'Sinh viên sẽ không còn thấy bài này (dùng khi bài sai nội dung/spam).'
                    : 'Bài đã tuyển đủ số lượng nên có thể đóng.'
                }
                okText="Đóng"
                cancelText="Hủy"
                onConfirm={() => void dongBai(record)}
              >
                <Button size="small" icon={<StopOutlined />} title="Đóng tuyển" />
              </Popconfirm>
            ) : null}
            {editable ? (
              <Button
                size="small"
                title="Sửa" icon={<EditOutlined />}
                onClick={() => {
                  setEditing(record)
                  setFormOpen(true)
                }}
              />
            ) : null}
            {deletable ? (
              <Popconfirm title="Xóa bài tuyển dụng?" okText="Xóa" cancelText="Hủy" onConfirm={() => void remove(record)}>
                <Button size="small" danger title="Xóa" icon={<DeleteOutlined />} />
              </Popconfirm>
            ) : null}
          </Space>
        )
      },
    },
  ]

  return (
    <div>
      <PageHeader
        title="Bài tuyển dụng thực tập"
        description="Doanh nghiệp đăng vị trí thực tập, Trưởng bộ môn duyệt, sinh viên ứng tuyển."
        actions={
          <Space wrap>
            <Button icon={<ReloadOutlined />} onClick={list.reload}>
              Làm mới
            </Button>
            {canCreate ? (
              <Button
                type="primary"
                icon={<PlusOutlined />}
                onClick={() => {
                  setEditing(null)
                  setFormOpen(true)
                }}
              >
                Đăng bài
              </Button>
            ) : null}
          </Space>
        }
      />

      <Card>
        <Row gutter={[12, 12]} style={{ marginBottom: 16 }}>
          <Col xs={24} sm={12} md={7}>
            <Input.Search placeholder="Vị trí, doanh nghiệp…" allowClear onSearch={setTuKhoa} />
          </Col>
          <Col xs={12} sm={6} md={5}>
            <Select
              allowClear
              placeholder="Đợt thực tập"
              style={{ width: '100%' }}
              value={maDot}
              onChange={setMaDot}
              loading={dots.loading}
              options={(dots.data ?? []).map((item) => ({ value: item.maDot, label: item.tenDot }))}
            />
          </Col>
          <Col xs={12} sm={6} md={4}>
            <Select
              allowClear
              placeholder="Trạng thái duyệt"
              style={{ width: '100%' }}
              value={trangThaiDuyet}
              onChange={setTrangThaiDuyet}
              options={optionsOf(TRANG_THAI_DUYET_BAI)}
            />
          </Col>
          <Col xs={12} sm={6} md={4}>
            <Select
              allowClear
              placeholder="Trạng thái tuyển"
              style={{ width: '100%' }}
              value={trangThaiTuyen}
              onChange={setTrangThaiTuyen}
              options={optionsOf(TRANG_THAI_TUYEN)}
            />
          </Col>
          <Col xs={24} sm={12} md={4}>
            <Select
              allowClear
              showSearch
              optionFilterProp="label"
              placeholder="Ngành tuyển dụng"
              style={{ width: '100%' }}
              value={maNganh}
              onChange={setMaNganh}
              loading={nganhs.loading}
              options={nganhOptions(nganhs.data)}
            />
          </Col>
          <Col xs={12} sm={6} md={4}>
            <Tag color="blue">Tổng: {list.total}</Tag>
          </Col>
        </Row>

        <DataTable
          list={list}
          columns={columns}
          rowKey="maBai"
          scrollX={1000}
          emptyText="Chưa có bài tuyển dụng nào"
          renderMobileCard={(r) => (
            <div>
              <div style={{ fontWeight: 600 }}>{r.tenViTri}</div>
              <div className="ojt-muted">
                {r.tenDoanhNghiep ?? r.maDoanhNghiep} · {r.tenDot ?? r.maDot}
              </div>
              <div>
                Còn {r.soLuongConLai}/{r.soLuong} · Hạn nộp: {formatDate(r.hanNopUngTuyen)} · Hồ sơ: {r.soHoSoUngTuyen}
              </div>
              <Space wrap style={{ marginTop: 6 }}>
                <StatusTag map={TRANG_THAI_DUYET_BAI} value={r.trangThaiDuyet} />
                <StatusTag map={TRANG_THAI_TUYEN} value={r.trangThaiTuyen} />
              </Space>
              <Space wrap style={{ marginTop: 8 }}>
                <Button size="small" onClick={() => setDetail(r)}>
                  Chi tiết
                </Button>
                {r.soHoSoUngTuyen > 0 && (hasRole(R.NhanVienDN) || hasRole(...R_VAN_HANH)) ? (
                  <Button type="link" size="small" onClick={() => navigate(`/ung-tuyen?maBai=${r.maBai}`)}>
                    Xem {r.soHoSoUngTuyen} hồ sơ
                  </Button>
                ) : null}
                {hasRole(R.GiangVien, ...R_VAN_HANH) && r.trangThaiDuyet === 'DaDuyet' ? (
                  <Button size="small" icon={<UserAddOutlined />} onClick={() => setThemBai(r)}>
                    Thêm sinh viên
                  </Button>
                ) : null}
              </Space>
            </div>
          )}
        />
      </Card>

      <BaiTuyenDungDetail
        record={detail}
        onClose={() => setDetail(null)}
        onChanged={list.reload}
        onEdit={(record) => {
          setDetail(null)
          setEditing(record)
          setFormOpen(true)
        }}
      />

      <BaiTuyenDungForm
        open={formOpen}
        record={editing}
        dots={dots.data ?? []}
        onClose={() => setFormOpen(false)}
        onSaved={list.reload}
      />

      {themBai ? (
        <ThemSinhVienModal bai={themBai} onClose={() => setThemBai(null)} onSaved={list.reload} />
      ) : null}
    </div>
  )
}
