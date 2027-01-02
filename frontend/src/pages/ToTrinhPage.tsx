import { DeleteOutlined, EditOutlined, PlusOutlined, ReloadOutlined } from '@ant-design/icons'
import { Alert, App as AntdApp, Button, Card, Col, Descriptions, Form, Input, Modal, Popconfirm, Row, Select, Space, Tag } from 'antd'
import type { TableColumnsType } from 'antd'
import { useState } from 'react'
import { useAuth } from '../auth/AuthContext'
import { DataTable } from '../components/DataTable'
import { PageHeader } from '../components/PageHeader'
import { StatusTag } from '../components/StatusTag'
import { TRANG_THAI_TO_TRINH, optionsOf } from '../constants/labels'
import { formatDateTime } from '../lib/format'
import { useAsync, usePagedList } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { R, R_DUYET_TO_TRINH } from '../layout/navigation'
import type { PagedResult } from '../types/api'
import type { DotOjt, ToTrinhDnNgoai } from '../types/models'

interface ToTrinhFormValues {
  maDot: string
  tenDoanhNghiep: string
  maSoThue?: string
  diaChi?: string
  linhVuc?: string
  viTriThucTap?: string
  nguoiHuongDan?: string
  chucVuNguoiHuongDan?: string
  emailNguoiHuongDan?: string
  soDienThoaiNguoiHuongDan?: string
  lyDoChon?: string
}

/**
 * Tờ trình xin thực tập tại doanh nghiệp ngoài (P3.6):
 * sinh viên khai biểu mẫu, Trưởng bộ môn/Trưởng khoa duyệt — duyệt xong hệ thống tự tạo doanh nghiệp.
 */
export function ToTrinhPage() {
  const { hasRole } = useAuth()
  const { message } = AntdApp.useApp()
  const isStudent = hasRole(R.SinhVien)
  const canApprove = hasRole(...R_DUYET_TO_TRINH)

  const [maDot, setMaDot] = useState<string | undefined>(undefined)
  const [trangThaiDuyet, setTrangThaiDuyet] = useState<string | undefined>(undefined)
  const [tuKhoa, setTuKhoa] = useState('')

  const [formOpen, setFormOpen] = useState(false)
  const [editing, setEditing] = useState<ToTrinhDnNgoai | null>(null)
  const [saving, setSaving] = useState(false)
  const [form] = Form.useForm<ToTrinhFormValues>()

  const [detail, setDetail] = useState<ToTrinhDnNgoai | null>(null)
  const [approveTarget, setApproveTarget] = useState<ToTrinhDnNgoai | null>(null)
  const [approveForm] = Form.useForm<{ duyet: boolean; ghiChuKiemTra?: string }>()

  const dots = useAsync(() => http.get<PagedResult<DotOjt>>('/dot-ojt', { page: 1, pageSize: 100 }).then((r) => r.items), [])
  const list = usePagedList<ToTrinhDnNgoai>(
    (page, pageSize) =>
      http.get<PagedResult<ToTrinhDnNgoai>>('/to-trinh-dn-ngoai', {
        page,
        pageSize,
        maDot,
        trangThaiDuyet,
        tuKhoa: tuKhoa || undefined,
      }),
    [maDot, trangThaiDuyet, tuKhoa],
  )

  const openCreate = () => {
    setEditing(null)
    form.resetFields()
    form.setFieldsValue({ maDot: dots.data?.[0]?.maDot })
    setFormOpen(true)
  }

  const openEdit = (record: ToTrinhDnNgoai) => {
    setEditing(record)
    form.setFieldsValue({
      maDot: record.maDot,
      tenDoanhNghiep: record.tenDoanhNghiep,
      maSoThue: record.maSoThue ?? undefined,
      diaChi: record.diaChi ?? undefined,
      linhVuc: record.linhVuc ?? undefined,
      viTriThucTap: record.viTriThucTap ?? undefined,
      nguoiHuongDan: record.nguoiHuongDan ?? undefined,
      chucVuNguoiHuongDan: record.chucVuNguoiHuongDan ?? undefined,
      emailNguoiHuongDan: record.emailNguoiHuongDan ?? undefined,
      soDienThoaiNguoiHuongDan: record.soDienThoaiNguoiHuongDan ?? undefined,
      lyDoChon: record.lyDoChon ?? undefined,
    })
    setDetail(null)
    setFormOpen(true)
  }

  const submit = async (values: ToTrinhFormValues) => {
    const payload = {
      tenDoanhNghiep: values.tenDoanhNghiep.trim(),
      maSoThue: values.maSoThue?.trim() || null,
      diaChi: values.diaChi?.trim() || null,
      linhVuc: values.linhVuc?.trim() || null,
      viTriThucTap: values.viTriThucTap?.trim() || null,
      nguoiHuongDan: values.nguoiHuongDan?.trim() || null,
      chucVuNguoiHuongDan: values.chucVuNguoiHuongDan?.trim() || null,
      emailNguoiHuongDan: values.emailNguoiHuongDan?.trim() || null,
      soDienThoaiNguoiHuongDan: values.soDienThoaiNguoiHuongDan?.trim() || null,
      lyDoChon: values.lyDoChon?.trim() || null,
    }
    setSaving(true)
    try {
      if (editing) {
        await http.put(`/to-trinh-dn-ngoai/${editing.maToTrinh}`, payload)
        message.success('Đã cập nhật tờ trình')
      } else {
        await http.post('/to-trinh-dn-ngoai', { maDot: values.maDot, ...payload })
        message.success('Đã nộp tờ trình doanh nghiệp ngoài, chờ Trưởng bộ môn/Trưởng khoa duyệt')
      }
      setFormOpen(false)
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const remove = async (record: ToTrinhDnNgoai) => {
    try {
      await http.del(`/to-trinh-dn-ngoai/${record.maToTrinh}`)
      message.success('Đã xóa tờ trình')
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const submitApprove = async (values: { duyet: boolean; ghiChuKiemTra?: string }) => {
    if (!approveTarget) return
    setSaving(true)
    try {
      await http.patch(`/to-trinh-dn-ngoai/${approveTarget.maToTrinh}/duyet`, {
        duyet: values.duyet,
        ghiChuKiemTra: values.ghiChuKiemTra?.trim() || null,
      })
      message.success(values.duyet ? 'Đã duyệt tờ trình và tạo doanh nghiệp' : 'Đã từ chối tờ trình')
      setApproveTarget(null)
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const columns: TableColumnsType<ToTrinhDnNgoai> = [
    {
      title: 'Doanh nghiệp',
      dataIndex: 'tenDoanhNghiep',
      width: 220,
      render: (_, record) => (
        <div>
          <div style={{ fontWeight: 600 }}>{record.tenDoanhNghiep}</div>
          <div className="ojt-muted">
            MST: {record.maSoThue ?? '—'} · {record.linhVuc ?? '—'}
          </div>
        </div>
      ),
    },
    ...(isStudent
      ? []
      : [
          {
            title: 'Sinh viên',
            key: 'sv',
            width: 120,
            render: (_: unknown, record: ToTrinhDnNgoai) => (
              <div>
                <div>{record.hoTenSinhVien ?? '—'}</div>
                <div className="ojt-muted">{record.maSoSinhVien ?? ''}</div>
              </div>
            ),
          },
        ]),
    { title: 'Đợt', key: 'dot', width: 160, render: (_, record) => record.tenDot ?? record.maDot },
    {
      title: 'Vị trí / người hướng dẫn',
      key: 'viTri',
      width: 170,
      render: (_, record) => (
        <div>
          <div>{record.viTriThucTap ?? '—'}</div>
          <div className="ojt-muted">{record.nguoiHuongDan ?? '—'}</div>
        </div>
      ),
    },
    {
      title: 'Trạng thái',
      dataIndex: 'trangThaiDuyet',
      width: 140,
      render: (value: string, record) => (
        <div>
          <StatusTag map={TRANG_THAI_TO_TRINH} value={value} />
          <div className="ojt-muted" style={{ marginTop: 4 }}>
            {formatDateTime(record.ngayTao)}
          </div>
        </div>
      ),
    },
    {
      title: '',
      key: 'actions',
      width: 200,
      render: (_, record) => (
        <Space wrap>
          <Button size="small" onClick={() => setDetail(record)}>
            Chi tiết
          </Button>
          {isStudent && record.trangThaiDuyet === 'ChoDuyet' ? (
            <>
              <Button size="small" title="Sửa" icon={<EditOutlined />} onClick={() => openEdit(record)} />
              <Popconfirm title="Xóa tờ trình?" okText="Xóa" cancelText="Hủy" onConfirm={() => void remove(record)}>
                <Button size="small" danger title="Xóa" icon={<DeleteOutlined />} />
              </Popconfirm>
            </>
          ) : null}
          {canApprove && record.trangThaiDuyet === 'ChoDuyet' ? (
            <Button
              size="small"
              type="primary"
              onClick={() => {
                approveForm.setFieldsValue({ duyet: true })
                setDetail(null)
                setApproveTarget(record)
              }}
            >
              Kiểm tra
            </Button>
          ) : null}
        </Space>
      ),
    },
  ]

  return (
    <div>
      <PageHeader
        title="Tờ trình doanh nghiệp ngoài"
        description="Sinh viên xin thực tập tại doanh nghiệp chưa liên kết; Trưởng bộ môn/Trưởng khoa kiểm tra, duyệt và hệ thống tự tạo doanh nghiệp."
        actions={
          <Space wrap>
            <Button icon={<ReloadOutlined />} onClick={list.reload}>
              Làm mới
            </Button>
            {isStudent ? (
              <Button type="primary" icon={<PlusOutlined />} onClick={openCreate} disabled={!dots.data?.length}>
                Nộp tờ trình
              </Button>
            ) : null}
          </Space>
        }
      />

      <Card>
        <Row gutter={[12, 12]} style={{ marginBottom: 16 }}>
          <Col xs={24} sm={12} md={7}>
            <Input.Search placeholder="Tên doanh nghiệp, MST…" allowClear onSearch={setTuKhoa} />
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
              placeholder="Trạng thái"
              style={{ width: '100%' }}
              value={trangThaiDuyet}
              onChange={setTrangThaiDuyet}
              options={optionsOf(TRANG_THAI_TO_TRINH)}
            />
          </Col>
          <Col>
            <Tag color="blue">Tổng: {list.total}</Tag>
          </Col>
        </Row>

        <DataTable list={list} columns={columns} rowKey="maToTrinh" scrollX={1010} emptyText="Chưa có tờ trình nào" />
      </Card>

      <Modal
        open={Boolean(detail)}
        title="Chi tiết tờ trình"
        width="min(960px, 94vw)"
      centered
      styles={{ body: { maxHeight: "72vh", overflowY: "auto", padding: 24 } }}
        onCancel={() => setDetail(null)}
      
      footer={null}>
        {detail ? (
          <>
          <Space wrap style={{ marginBottom: 16 }}>
              {isStudent && detail.trangThaiDuyet === 'ChoDuyet' ? (
                <>
                  <Button onClick={() => openEdit(detail)}>Sửa</Button>
                  <Popconfirm
                    title="Xóa tờ trình?"
                    okText="Xóa"
                    cancelText="Hủy"
                    onConfirm={async () => {
                      await remove(detail)
                      setDetail(null)
                    }}
                  >
                    <Button danger>Xóa</Button>
                  </Popconfirm>
                </>
              ) : null}
              {canApprove && detail.trangThaiDuyet === 'ChoDuyet' ? (
                <Button
                  type="primary"
                  onClick={() => {
                    approveForm.setFieldsValue({ duyet: true })
                    const current = detail
                    setDetail(null)
                    setApproveTarget(current)
                  }}
                >
                  Kiểm tra & duyệt
                </Button>
              ) : null}
            </Space>
          <Descriptions column={1} size="small" bordered>
            <Descriptions.Item label="Trạng thái">
              <StatusTag map={TRANG_THAI_TO_TRINH} value={detail.trangThaiDuyet} />
            </Descriptions.Item>
            <Descriptions.Item label="Sinh viên">
              {detail.hoTenSinhVien ?? '—'} ({detail.maSoSinhVien ?? '—'})
            </Descriptions.Item>
            <Descriptions.Item label="Đợt">{detail.tenDot ?? detail.maDot}</Descriptions.Item>
            <Descriptions.Item label="Doanh nghiệp">{detail.tenDoanhNghiep}</Descriptions.Item>
            <Descriptions.Item label="Mã số thuế">{detail.maSoThue ?? '—'}</Descriptions.Item>
            <Descriptions.Item label="Địa chỉ">{detail.diaChi ?? '—'}</Descriptions.Item>
            <Descriptions.Item label="Lĩnh vực">{detail.linhVuc ?? '—'}</Descriptions.Item>
            <Descriptions.Item label="Vị trí thực tập">{detail.viTriThucTap ?? '—'}</Descriptions.Item>
            <Descriptions.Item label="Người hướng dẫn">
              {detail.nguoiHuongDan ?? '—'}
              {detail.chucVuNguoiHuongDan ? ` — ${detail.chucVuNguoiHuongDan}` : ''}
            </Descriptions.Item>
            <Descriptions.Item label="Liên hệ người hướng dẫn">
              {detail.emailNguoiHuongDan ?? '—'} · {detail.soDienThoaiNguoiHuongDan ?? '—'}
            </Descriptions.Item>
            <Descriptions.Item label="Lý do chọn">{detail.lyDoChon ?? '—'}</Descriptions.Item>
            <Descriptions.Item label="Ngày nộp">{formatDateTime(detail.ngayTao)}</Descriptions.Item>
            <Descriptions.Item label="Người duyệt">{detail.nguoiDuyet ?? '—'}</Descriptions.Item>
            <Descriptions.Item label="Ngày duyệt">{formatDateTime(detail.ngayDuyet)}</Descriptions.Item>
            <Descriptions.Item label="Ghi chú kiểm tra">{detail.ghiChuKiemTra ?? '—'}</Descriptions.Item>
            <Descriptions.Item label="Doanh nghiệp được tạo">
              {detail.tenDoanhNghiepDaTao ?? '—'}
            </Descriptions.Item>
          </Descriptions>
          </>
        ) : null}
      </Modal>

      <Modal
        open={formOpen}
        title={editing ? 'Cập nhật tờ trình' : 'Nộp tờ trình doanh nghiệp ngoài'}
        okText={editing ? 'Lưu' : 'Nộp tờ trình'}
        cancelText="Hủy"
        width={"min(760px, calc(100vw - 32px))"}
        confirmLoading={saving}
        onCancel={() => setFormOpen(false)}
        onOk={() => form.submit()}
        forceRender
      >
        <Alert
          type="info"
          showIcon
          style={{ marginBottom: 16 }}
          message="Mỗi đợt chỉ nộp một tờ trình (trừ tờ trình bị từ chối). Doanh nghiệp ngoài bắt buộc có mã số thuế khi duyệt."
        />
        <Form<ToTrinhFormValues> form={form} layout="vertical" onFinish={submit}>
          <Row gutter={12}>
            <Col xs={24} md={12}>
              <Form.Item name="maDot" label="Đợt thực tập" rules={[{ required: true, message: 'Chọn đợt.' }]}>
                <Select
                  disabled={Boolean(editing)}
                  options={(dots.data ?? []).map((item) => ({ value: item.maDot, label: item.tenDot }))}
                />
              </Form.Item>
            </Col>
            <Col xs={24} md={12}>
              <Form.Item
                name="tenDoanhNghiep"
                label="Tên doanh nghiệp"
                rules={[{ required: true, message: 'Nhập tên doanh nghiệp.' }, { max: 150 }]}
              >
                <Input maxLength={150} />
              </Form.Item>
            </Col>
          </Row>
          <Row gutter={12}>
            <Col xs={24} md={8}>
              <Form.Item name="maSoThue" label="Mã số thuế" rules={[{ max: 15 }]}>
                <Input maxLength={15} placeholder="Bắt buộc khi duyệt" />
              </Form.Item>
            </Col>
            <Col xs={24} md={8}>
              <Form.Item name="linhVuc" label="Lĩnh vực" rules={[{ max: 100 }]}>
                <Input maxLength={100} />
              </Form.Item>
            </Col>
            <Col xs={24} md={8}>
              <Form.Item name="viTriThucTap" label="Vị trí thực tập" rules={[{ max: 100 }]}>
                <Input maxLength={100} />
              </Form.Item>
            </Col>
          </Row>
          <Form.Item name="diaChi" label="Địa chỉ" rules={[{ max: 255 }]}>
            <Input maxLength={255} />
          </Form.Item>
          <Row gutter={12}>
            <Col xs={24} md={8}>
              <Form.Item name="nguoiHuongDan" label="Người hướng dẫn" rules={[{ max: 100 }]}>
                <Input maxLength={100} />
              </Form.Item>
            </Col>
            <Col xs={24} md={8}>
              <Form.Item name="chucVuNguoiHuongDan" label="Chức vụ" rules={[{ max: 100 }]}>
                <Input maxLength={100} />
              </Form.Item>
            </Col>
            <Col xs={24} md={8}>
              <Form.Item name="soDienThoaiNguoiHuongDan" label="Số điện thoại" rules={[{ max: 15 }]}>
                <Input maxLength={15} />
              </Form.Item>
            </Col>
          </Row>
          <Form.Item
            name="emailNguoiHuongDan"
            label="Email người hướng dẫn"
            rules={[{ type: 'email', message: 'Email không đúng định dạng.' }, { max: 100 }]}
          >
            <Input maxLength={100} />
          </Form.Item>
          <Form.Item name="lyDoChon" label="Lý do chọn doanh nghiệp" rules={[{ max: 1000 }]}>
            <Input.TextArea rows={3} maxLength={1000} showCount />
          </Form.Item>
        </Form>
      </Modal>

      <Modal
        open={Boolean(approveTarget)}
        title={`Duyệt tờ trình: ${approveTarget?.tenDoanhNghiep ?? ''}`}
        okText="Lưu"
        cancelText="Hủy"
        confirmLoading={saving}
        onCancel={() => setApproveTarget(null)}
        onOk={() => approveForm.submit()}
        forceRender
      >
        <Form form={approveForm} layout="vertical" onFinish={submitApprove} initialValues={{ duyet: true }}>
          <Form.Item name="duyet" label="Quyết định" valuePropName="checked">
            <Select
              options={[
                { value: true, label: 'Duyệt — tạo doanh nghiệp trong hệ thống' },
                { value: false, label: 'Từ chối tờ trình' },
              ]}
            />
          </Form.Item>
          <Form.Item name="ghiChuKiemTra" label="Ghi chú kiểm tra" rules={[{ max: 500 }]}>
            <Input.TextArea rows={3} maxLength={500} showCount />
          </Form.Item>
          <Alert
            type="warning"
            showIcon
            message="Khi duyệt, nếu chưa có mã doanh nghiệp hệ thống sẽ tự tạo mới từ thông tin tờ trình (bắt buộc MST)."
          />
        </Form>
      </Modal>
    </div>
  )
}
