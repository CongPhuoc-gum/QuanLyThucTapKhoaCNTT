import { AppstoreOutlined, CheckOutlined, DeleteOutlined, EditOutlined, PlusOutlined, ReloadOutlined } from '@ant-design/icons'
import { Alert, App as AntdApp, Button, Card, Col, Descriptions, Form, Input, Modal, Popconfirm, Row, Select, Space, Table, Tag } from 'antd'
import type { TableColumnsType } from 'antd'
import { useState } from 'react'
import { useAuth } from '../../auth/AuthContext'
import { DataTable } from '../../components/DataTable'
import { PageHeader } from '../../components/PageHeader'
import { StatusTag } from '../../components/StatusTag'
import { TRANG_THAI_DANH_GIA, optionsOf } from '../../constants/labels'
import { formatDateTime, formatScore } from '../../lib/format'
import { useAsync, usePagedList } from '../../lib/hooks'
import { http, toApiError } from '../../lib/http'
import { R, R_VAN_HANH } from '../../layout/navigation'
import type { PagedResult } from '../../types/api'
import type { DotOjt, PhieuDanhGia } from '../../types/models'
import { ChamDiemLuoiModal } from './ChamDiemLuoiModal'
import { PhieuChamModal } from './PhieuChamModal'

interface Props {
  loai: 'DN' | 'GV'
}

const CAU_HINH = {
  DN: {
    endpoint: '/danh-gia-thuc-tap',
    tieuDe: 'Chấm điểm quá trình (doanh nghiệp)',
    moTa:
      'Mentor doanh nghiệp chấm điểm quá trình thực tập theo bộ rubric loại DN. Điểm này là đề xuất, giảng viên quyết định điểm tổng kết.',
    vaiTroCham: [R.NhanVienDN],
  },
  GV: {
    endpoint: '/danh-gia-san-pham',
    tieuDe: 'Chấm điểm sản phẩm (giảng viên)',
    moTa:
      'Giảng viên hướng dẫn chấm điểm báo cáo/sản phẩm theo bộ rubric loại GV. Trưởng bộ môn xác nhận phiếu trước khi chốt điểm.',
    vaiTroCham: [R.GiangVien],
  },
} as const

/** Trang danh sách phiếu chấm dùng chung cho doanh nghiệp và giảng viên. */
export function DanhGiaPage({ loai }: Props) {
  const cauHinh = CAU_HINH[loai]
  const { hasRole } = useAuth()
  const { message } = AntdApp.useApp()

  const canCham = hasRole(...cauHinh.vaiTroCham)
  const canQuanLy = hasRole(...R_VAN_HANH)

  const [maDot, setMaDot] = useState<string | undefined>(undefined)
  const [trangThai, setTrangThai] = useState<string | undefined>(undefined)

  const [detail, setDetail] = useState<PhieuDanhGia | null>(null)
  const [formOpen, setFormOpen] = useState(false)
  const [luoiOpen, setLuoiOpen] = useState(false)
  const [editing, setEditing] = useState<PhieuDanhGia | null>(null)
  const [confirmTarget, setConfirmTarget] = useState<PhieuDanhGia | null>(null)
  const [confirmForm] = Form.useForm<{ xacNhan: boolean; ghiChu?: string }>()

  const dots = useAsync(() => http.get<PagedResult<DotOjt>>('/dot-ojt', { page: 1, pageSize: 100 }).then((r) => r.items), [])
  const list = usePagedList<PhieuDanhGia>(
    (page, pageSize) =>
      http.get<PagedResult<PhieuDanhGia>>(cauHinh.endpoint, { page, pageSize, maDot, trangThai }),
    [maDot, trangThai],
  )

  const submitConfirm = async (values: { xacNhan: boolean; ghiChu?: string }) => {
    if (!confirmTarget) return
    try {
      await http.patch(`${cauHinh.endpoint}/${confirmTarget.maDanhGia}/xac-nhan`, {
        xacNhan: values.xacNhan,
        ghiChu: values.ghiChu?.trim() || null,
      })
      message.success(values.xacNhan ? 'Đã xác nhận phiếu chấm' : 'Đã bỏ xác nhận phiếu chấm')
      setConfirmTarget(null)
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const remove = async (record: PhieuDanhGia) => {
    try {
      await http.del(`${cauHinh.endpoint}/${record.maDanhGia}`)
      message.success('Đã xóa phiếu chấm')
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const nguoiCham = (record: PhieuDanhGia) =>
    loai === 'DN' ? record.tenNhanVienCham ?? '—' : record.tenGiangVienCham ?? '—'

  const columns: TableColumnsType<PhieuDanhGia> = [
    {
      title: 'Sinh viên',
      key: 'sv',
      width: 145,
      render: (_, record) => (
        <div>
          <div style={{ fontWeight: 600 }}>{record.hoTenSinhVien ?? record.maSinhVien}</div>
          <div className="ojt-muted">
            {record.maSoSinhVien ?? '—'} · {record.tenDot ?? record.maDot}
          </div>
        </div>
      ),
    },
    { title: 'Doanh nghiệp', key: 'dn', width: 160, render: (_, record) => record.tenDoanhNghiep ?? '—' },
    {
      title: 'Bộ rubric',
      key: 'rubric',
      width: 170,
      render: (_, record) => (
        <div>
          <div>{record.tenBoRubric ?? '—'}</div>
          <div className="ojt-muted">{record.diemChiTiet.length} tiêu chí</div>
        </div>
      ),
    },
    {
      title: 'Điểm tổng',
      dataIndex: 'diemTong',
      width: 80,
      align: 'center',
      render: (value: number) => <Tag color="green">{formatScore(value)}</Tag>,
    },
    {
      title: 'Trạng thái',
      dataIndex: 'trangThai',
      width: 105,
      render: (value: string) => <StatusTag map={TRANG_THAI_DANH_GIA} value={value} />,
    },
    {
      title: 'Người chấm / ngày',
      key: 'nguoiCham',
      width: 170,
      render: (_, record) => (
        <div>
          <div>{nguoiCham(record)}</div>
          <div className="ojt-muted">{formatDateTime(record.ngayCham)}</div>
        </div>
      ),
    },
    {
      title: '',
      key: 'actions',
      width: 180,
      render: (_, record) => (
        <Space wrap>
          <Button size="small" onClick={() => setDetail(record)}>
            Chi tiết
          </Button>
          {canCham && record.trangThai !== 'DaXacNhan' ? (
            <Button
              size="small"
              icon={<EditOutlined />}
              onClick={() => {
                setEditing(record)
                setDetail(null)
                setFormOpen(true)
              }}
            >
              Sửa
            </Button>
          ) : null}
          {canQuanLy ? (
            <Button
              size="small"
              type={record.trangThai === 'DaXacNhan' ? 'default' : 'primary'}
              icon={<CheckOutlined />}
              onClick={() => {
                confirmForm.setFieldsValue({ xacNhan: record.trangThai !== 'DaXacNhan' })
                setDetail(null)
                setConfirmTarget(record)
              }}
            />
          ) : null}
          {canQuanLy && record.trangThai !== 'DaXacNhan' ? (
            <Popconfirm title="Xóa phiếu chấm?" okText="Xóa" cancelText="Hủy" onConfirm={() => void remove(record)}>
              <Button size="small" danger icon={<DeleteOutlined />} />
            </Popconfirm>
          ) : null}
        </Space>
      ),
    },
  ]

  return (
    <div>
      <PageHeader
        title={cauHinh.tieuDe}
        description={cauHinh.moTa}
        actions={
          <Space wrap>
            <Button icon={<ReloadOutlined />} onClick={list.reload}>
              Làm mới
            </Button>
            {canCham ? (
              <>
                <Button icon={<AppstoreOutlined />} onClick={() => setLuoiOpen(true)}>
                  Chấm dạng lưới theo đợt
                </Button>
                <Button
                  type="primary"
                  icon={<PlusOutlined />}
                  onClick={() => {
                    setEditing(null)
                    setFormOpen(true)
                  }}
                >
                  Chấm điểm
                </Button>
              </>
            ) : null}
          </Space>
        }
      />

      <Card>
        <Row gutter={[12, 12]} style={{ marginBottom: 16 }}>
          <Col xs={24} sm={10} md={6}>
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
          <Col xs={24} sm={10} md={5}>
            <Select
              allowClear
              placeholder="Trạng thái phiếu"
              style={{ width: '100%' }}
              value={trangThai}
              onChange={setTrangThai}
              options={optionsOf(TRANG_THAI_DANH_GIA)}
            />
          </Col>
          <Col>
            <Tag color="blue">Tổng: {list.total}</Tag>
          </Col>
          {canCham && !list.loading && list.items.length === 0 ? (
            <Col xs={24}>
              <Alert
                type="info"
                showIcon
                message="Chưa có phiếu chấm nào. Bấm “Chấm điểm” để tạo phiếu cho phiên thực tập."
              />
            </Col>
          ) : null}
        </Row>

        <DataTable
          list={list}
          columns={columns}
          rowKey="maDanhGia"
          scrollX={1010}
          emptyText="Chưa có phiếu chấm nào"
          renderMobileCard={(r) => (
            <div>
              <div style={{ fontWeight: 600 }}>{r.hoTenSinhVien ?? r.maSinhVien}</div>
              <div className="ojt-muted">
                {r.maSoSinhVien ?? '—'} · {r.tenDot ?? r.maDot} · {r.tenDoanhNghiep ?? '—'}
              </div>
              <div>
                Rubric: {r.tenBoRubric ?? '—'} ({r.diemChiTiet.length} tiêu chí)
              </div>
              <div>
                Người chấm: {nguoiCham(r)} · {formatDateTime(r.ngayCham)}
              </div>
              <Space wrap style={{ marginTop: 6 }}>
                <Tag color="green">{formatScore(r.diemTong)}</Tag>
                <StatusTag map={TRANG_THAI_DANH_GIA} value={r.trangThai} />
              </Space>
              <Space wrap style={{ marginTop: 8 }}>
                <Button size="small" onClick={() => setDetail(r)}>
                  Chi tiết
                </Button>
                {canCham && r.trangThai !== 'DaXacNhan' ? (
                  <Button
                    size="small"
                    icon={<EditOutlined />}
                    onClick={() => {
                      setEditing(r)
                      setDetail(null)
                      setFormOpen(true)
                    }}
                  >
                    Sửa
                  </Button>
                ) : null}
                {canQuanLy ? (
                  <Button
                    size="small"
                    type={r.trangThai === 'DaXacNhan' ? 'default' : 'primary'}
                    icon={<CheckOutlined />}
                    onClick={() => {
                      confirmForm.setFieldsValue({ xacNhan: r.trangThai !== 'DaXacNhan' })
                      setDetail(null)
                      setConfirmTarget(r)
                    }}
                  >
                    {r.trangThai === 'DaXacNhan' ? 'Bỏ xác nhận' : 'Xác nhận'}
                  </Button>
                ) : null}
                {canQuanLy && r.trangThai !== 'DaXacNhan' ? (
                  <Popconfirm title="Xóa phiếu chấm?" okText="Xóa" cancelText="Hủy" onConfirm={() => void remove(r)}>
                    <Button size="small" danger icon={<DeleteOutlined />}>
                      Xóa
                    </Button>
                  </Popconfirm>
                ) : null}
              </Space>
            </div>
          )}
        />
      </Card>

      <Modal open={Boolean(detail)} title="Chi tiết phiếu chấm" width="min(960px, 94vw)"
      centered
      styles={{ body: { maxHeight: "72vh", overflowY: "auto", padding: 24 } }} onCancel={() => setDetail(null)}
      footer={null}>
        {detail ? (
          <>
            <Descriptions column={{ xs: 1, sm: 1, md: 2 }} size="small" bordered style={{ marginBottom: 16 }}>
              <Descriptions.Item label="Sinh viên">
                {detail.hoTenSinhVien} ({detail.maSoSinhVien ?? '—'})
              </Descriptions.Item>
              <Descriptions.Item label="Doanh nghiệp">{detail.tenDoanhNghiep ?? '—'}</Descriptions.Item>
              <Descriptions.Item label="Đợt">{detail.tenDot ?? detail.maDot}</Descriptions.Item>
              <Descriptions.Item label="Bộ rubric">{detail.tenBoRubric ?? '—'}</Descriptions.Item>
              <Descriptions.Item label="Người chấm">{nguoiCham(detail)}</Descriptions.Item>
              <Descriptions.Item label="Ngày chấm">{formatDateTime(detail.ngayCham)}</Descriptions.Item>
              <Descriptions.Item label="Trạng thái">
                <StatusTag map={TRANG_THAI_DANH_GIA} value={detail.trangThai} />
              </Descriptions.Item>
              <Descriptions.Item label="Điểm tổng">
                <Tag color="green">{formatScore(detail.diemTong)}</Tag>
              </Descriptions.Item>
            </Descriptions>

            <Table
              rowKey="maTieuChi"
              size="small"
              pagination={false}
              scroll={{ x: 640 }}
              dataSource={detail.diemChiTiet}
              columns={[
                { title: 'Tiêu chí', dataIndex: 'tenTieuChi' },
                { title: 'Trọng số', dataIndex: 'trongSo', width: 100, align: 'center', render: (v: number) => `${v}%` },
                { title: 'Điểm', dataIndex: 'diem', width: 90, align: 'center', render: (v: number) => formatScore(v) },
                {
                  title: 'Quy đổi',
                  key: 'quyDoi',
                  width: 110,
                  align: 'center',
                  render: (_, record) => formatScore((Number(record.diem) * record.trongSo) / 100),
                },
              ]}
            />

            <div style={{ marginTop: 16 }}>
              <b>Nhận xét:</b>
              <div className="ojt-pre-wrap">{detail.nhanXet || '—'}</div>
            </div>
          </>
        ) : null}
      </Modal>

      <PhieuChamModal
        open={formOpen}
        loai={loai}
        record={editing}
        onClose={() => setFormOpen(false)}
        onSaved={list.reload}
      />

      {luoiOpen ? (
        <ChamDiemLuoiModal
          loai={loai}
          open={luoiOpen}
          onClose={() => setLuoiOpen(false)}
          onSaved={list.reload}
        />
      ) : null}

      <Modal
        open={Boolean(confirmTarget)}
        title={confirmTarget?.trangThai === 'DaXacNhan' ? 'Bỏ xác nhận phiếu chấm' : 'Xác nhận phiếu chấm'}
        okText="Lưu"
        cancelText="Hủy"
        onCancel={() => setConfirmTarget(null)}
        onOk={() => confirmForm.submit()}
        forceRender
      >
        <Form form={confirmForm} layout="vertical" onFinish={submitConfirm}>
          <Form.Item name="xacNhan" label="Quyết định" valuePropName="checked">
            <Select
              options={[
                { value: true, label: 'Xác nhận phiếu chấm' },
                { value: false, label: 'Bỏ xác nhận (cho phép sửa lại)' },
              ]}
            />
          </Form.Item>
          <Form.Item name="ghiChu" label="Ghi chú" rules={[{ max: 500 }]}>
            <Input.TextArea rows={2} maxLength={500} showCount />
          </Form.Item>
        </Form>
      </Modal>
    </div>
  )
}
