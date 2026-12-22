import {
  DeleteOutlined,
  DownloadOutlined,
  EditOutlined,
  FolderOpenOutlined,
  LinkOutlined,
  PlusOutlined,
  ReloadOutlined,
  SwapOutlined,
  UploadOutlined,
} from '@ant-design/icons'
import {
  App as AntdApp,
  Button,
  Card,
  Form,
  Input,
  InputNumber,
  Modal,
  Popconfirm,
  Select,
  Space,
  Table,
  Tabs,
  Tag,
  Upload,
} from 'antd'
import type { TableColumnsType, UploadProps } from 'antd'
import { useState } from 'react'
import { useAuth } from '../auth/AuthContext'
import { PageHeader } from '../components/PageHeader'
import { StatusTag } from '../components/StatusTag'
import { LOAI_BIEU_MAU, optionsOf } from '../constants/labels'
import { taiFileApi } from '../lib/download'
import { useAsync } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { R_VAN_HANH, R_TRUONG_BO_MON_ADMIN } from '../layout/navigation'
import type { PagedResult } from '../types/api'
import type { BieuMau, DotOjt, MucBieuMau } from '../types/models'

const LOAI_MON_OPTIONS = [
  { value: '', label: 'Không gắn loại học phần' },
  { value: 'HocKyDoanhNghiep', label: 'Học kỳ doanh nghiệp (HKDN)' },
  { value: 'ThucTapTotNghiep', label: 'Thực tập tốt nghiệp (TTTN)' },
  { value: 'TTCM', label: 'Thực tập chuyên môn (TTCM)' },
]

interface BieuMauFormValues {
  tenBieuMau: string
  loai: string
  maMuc?: string | null
  fileUrl?: string | null
  ghiChu?: string | null
  thuTu: number
}

interface MucFormValues {
  tenMuc: string
  loaiMon?: string | null
  moTa?: string | null
  thuTu: number
}

function dinhDangKichThuoc(bytes: number | null): string {
  if (!bytes) return ''
  if (bytes < 1024) return `${bytes} B`
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(0)} KB`
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`
}

/** Biểu mẫu theo mục (HKDN/TTTN/TTCM…): mẫu chuẩn dùng chung + bản riêng đã nhân cho từng đợt; tải file thật hoặc link ngoài. */
export function BieuMauPage() {
  const { hasRole } = useAuth()
  const { message } = AntdApp.useApp()
  const canManage = hasRole(...R_VAN_HANH)
  const canClone = hasRole(...R_VAN_HANH, ...R_TRUONG_BO_MON_ADMIN)

  const [tabMuc, setTabMuc] = useState<string>('all')
  const [locDot, setLocDot] = useState<string>('')
  const [tuKhoa, setTuKhoa] = useState('')

  const mucs = useAsync(() => http.get<MucBieuMau[]>('/bieu-mau/muc'), [])
  const dots = useAsync(
    () => http.get<PagedResult<DotOjt>>('/dot-ojt', { page: 1, pageSize: 100 }).then((r) => r.items),
    [],
  )
  const forms = useAsync(() => http.get<BieuMau[]>('/bieu-mau'), [])

  const [bmForm] = Form.useForm<BieuMauFormValues>()
  const [mucForm] = Form.useForm<MucFormValues>()
  const [openBm, setOpenBm] = useState(false)
  const [editingBm, setEditingBm] = useState<BieuMau | null>(null)
  const [openMuc, setOpenMuc] = useState(false)
  const [editingMuc, setEditingMuc] = useState<MucBieuMau | null>(null)
  const [saving, setSaving] = useState(false)
  const [cloneLoading, setCloneLoading] = useState(false)

  const tenDotTheoMa = new Map((dots.data ?? []).map((d) => [d.maDot, d.tenDot]))
  const mucDangChon = (mucs.data ?? []).find((m) => m.maMuc === tabMuc)

  const danhSachLoc = (forms.data ?? []).filter((f) => {
    if (tabMuc === 'none' && f.maMuc) return false
    if (tabMuc !== 'all' && tabMuc !== 'none' && f.maMuc !== tabMuc) return false
    if (locDot === 'mauChuan' && f.maDot) return false
    if (locDot && locDot !== 'mauChuan' && f.maDot !== locDot) return false
    if (tuKhoa && !`${f.tenBieuMau} ${f.tenFile ?? ''}`.toLowerCase().includes(tuKhoa.toLowerCase())) return false
    return true
  })

  const taiFile = async (record: BieuMau) => {
    try {
      await taiFileApi(`/bieu-mau/${record.maBieuMau}/file`, undefined, record.tenFile ?? 'bieu-mau')
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const uploadProps = (record: BieuMau): UploadProps => ({
    showUploadList: false,
    accept: '.pdf,.doc,.docx,.dot,.dotx,.xls,.xlsx',
    beforeUpload: (file) => {
      if (file.size > 5 * 1024 * 1024) {
        message.error('File biểu mẫu tối đa 5 MB.')
        return Upload.LIST_IGNORE
      }
      return true
    },
    customRequest: async ({ file, onSuccess, onError }) => {
      try {
        const fd = new FormData()
        fd.append('file', file as File)
        await http.post(`/bieu-mau/${record.maBieuMau}/file`, fd)
        message.success(`Đã tải lên file cho biểu mẫu "${record.tenBieuMau}".`)
        forms.reload()
        onSuccess?.(null)
      } catch (err) {
        message.error(toApiError(err).message)
        onError?.(err as Error)
      }
    },
  })

  const moTaoBieuMau = () => {
    setEditingBm(null)
    bmForm.resetFields()
    bmForm.setFieldsValue({
      loai: 'BaoCao',
      thuTu: (forms.data?.length ?? 0) + 1,
      maMuc: tabMuc !== 'all' && tabMuc !== 'none' ? tabMuc : undefined,
    })
    setOpenBm(true)
  }

  const moSuaBieuMau = (record: BieuMau) => {
    setEditingBm(record)
    bmForm.setFieldsValue({
      tenBieuMau: record.tenBieuMau,
      loai: record.loai,
      maMuc: record.maMuc ?? undefined,
      fileUrl: record.fileUrl ?? undefined,
      ghiChu: record.ghiChu ?? undefined,
      thuTu: record.thuTu,
    })
    setOpenBm(true)
  }

  const submitBieuMau = async (values: BieuMauFormValues) => {
    setSaving(true)
    try {
      const payload = {
        tenBieuMau: values.tenBieuMau.trim(),
        loai: values.loai,
        maMuc: values.maMuc || null,
        fileUrl: values.fileUrl?.trim() || null,
        ghiChu: values.ghiChu?.trim() || null,
        thuTu: values.thuTu,
      }
      if (editingBm) {
        await http.put(`/bieu-mau/${editingBm.maBieuMau}`, payload)
        message.success('Đã cập nhật biểu mẫu.')
      } else {
        await http.post('/bieu-mau', payload)
        message.success('Đã thêm biểu mẫu.')
      }
      setOpenBm(false)
      forms.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const moTaoMuc = () => {
    setEditingMuc(null)
    mucForm.resetFields()
    mucForm.setFieldsValue({ thuTu: (mucs.data?.length ?? 0) + 1, loaiMon: '' })
    setOpenMuc(true)
  }

  const moSuaMuc = (muc: MucBieuMau) => {
    setEditingMuc(muc)
    mucForm.setFieldsValue({
      tenMuc: muc.tenMuc,
      loaiMon: muc.loaiMon ?? '',
      moTa: muc.moTa ?? undefined,
      thuTu: muc.thuTu,
    })
    setOpenMuc(true)
  }

  const submitMuc = async (values: MucFormValues) => {
    setSaving(true)
    try {
      const payload = {
        tenMuc: values.tenMuc.trim(),
        loaiMon: values.loaiMon?.trim() || null,
        moTa: values.moTa?.trim() || null,
        thuTu: values.thuTu,
      }
      if (editingMuc) {
        await http.put(`/bieu-mau/muc/${editingMuc.maMuc}`, payload)
        message.success('Đã cập nhật mục biểu mẫu.')
      } else {
        await http.post('/bieu-mau/muc', payload)
        message.success('Đã tạo mục biểu mẫu mới.')
      }
      setOpenMuc(false)
      mucs.reload()
      forms.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const nhanBanChoDot = async () => {
    if (!locDot || locDot === 'mauChuan') return
    setCloneLoading(true)
    try {
      const data = await http.post<{ daNhanBan: number; daCoSan: number }>(`/bieu-mau/dot/${locDot}/clone-chuan`)
      message.success(
        `Đã nhân bản ${data.daNhanBan} biểu mẫu chuẩn cho đợt (${data.daCoSan} biểu mẫu đã có sẵn trong đợt).`,
      )
      forms.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setCloneLoading(false)
    }
  }

  const columns: TableColumnsType<BieuMau> = [
    {
      title: 'Biểu mẫu',
      dataIndex: 'tenBieuMau',
      key: 'tenBieuMau',
      render: (value: string, record) => (
        <div>
          <div>{value}</div>
          {record.ghiChu ? <div className="ojt-muted">{record.ghiChu}</div> : null}
          {!record.maDot && !record.coFile && !record.fileUrl ? (
            <div className="ojt-muted">Chưa có file — hãy tải lên file biểu mẫu.</div>
          ) : null}
        </div>
      ),
    },
    {
      title: 'Loại',
      dataIndex: 'loai',
      key: 'loai',
      width: 140,
      render: (value: string) => <StatusTag map={LOAI_BIEU_MAU} value={value} />,
    },
    {
      title: 'Mục',
      dataIndex: 'tenMuc',
      key: 'tenMuc',
      width: 170,
      render: (_: string | null, record) =>
        record.tenMuc ? <Tag color="blue">{record.tenMuc}</Tag> : <Tag>Dùng cho mọi mục</Tag>,
    },
    {
      title: 'Phạm vi',
      dataIndex: 'maDot',
      key: 'maDot',
      width: 220,
      render: (value: string | null) =>
        value ? (
          <span>{tenDotTheoMa.get(value) ?? value}</span>
        ) : (
          <Tag color="geekblue">Mẫu chuẩn dùng chung</Tag>
        ),
    },
    {
      title: 'File',
      key: 'file',
      width: 230,
      render: (_: unknown, record) => (
        <Space direction="vertical" size={0}>
          {record.coFile ? (
            <span>
              {record.tenFile} {record.kichThuoc ? <span className="ojt-muted">({dinhDangKichThuoc(record.kichThuoc)})</span> : null}
            </span>
          ) : null}
          {record.fileUrl ? (
            <a href={record.fileUrl} target="_blank" rel="noreferrer">
              <LinkOutlined /> Link ngoài
            </a>
          ) : null}
          {!record.coFile && !record.fileUrl ? <span className="ojt-muted">—</span> : null}
        </Space>
      ),
    },
    {
      title: 'Thao tác',
      key: 'thaoTac',
      width: 250,
      render: (_: unknown, record) => (
        <Space wrap>
          {record.coFile ? (
            <Button size="small" icon={<DownloadOutlined />} onClick={() => void taiFile(record)}>
              Tải file
            </Button>
          ) : null}
          {canManage && !record.maDot ? (
            <>
              <Upload {...uploadProps(record)}>
                <Button size="small" icon={<UploadOutlined />}>
                  {record.coFile ? 'Thay file' : 'Tải file lên'}
                </Button>
              </Upload>
              <Button size="small" icon={<EditOutlined />} onClick={() => moSuaBieuMau(record)}>
                Sửa
              </Button>
              <Popconfirm
                title={`Xoá biểu mẫu "${record.tenBieuMau}"?`}
                description="Biểu mẫu đã xoá mềm sẽ không còn trong danh sách chọn khi tạo lịch."
                onConfirm={async () => {
                  try {
                    await http.del(`/bieu-mau/${record.maBieuMau}`)
                    message.success('Đã xoá biểu mẫu.')
                    forms.reload()
                  } catch (err) {
                    message.error(toApiError(err).message)
                  }
                }}
              >
                <Button size="small" danger icon={<DeleteOutlined />}>
                  Xoá
                </Button>
              </Popconfirm>
            </>
          ) : null}
        </Space>
      ),
    },
  ]

  const tabItems = [
    { key: 'all', label: `Tất cả (${forms.data?.length ?? 0})` },
    ...(mucs.data ?? []).map((m) => ({
      key: m.maMuc,
      label: `${m.tenMuc} (${(forms.data ?? []).filter((f) => f.maMuc === m.maMuc).length})`,
    })),
    { key: 'none', label: `Chưa phân mục (${(forms.data ?? []).filter((f) => !f.maMuc).length})` },
  ]

  return (
    <div>
      <PageHeader
        title="Biểu mẫu thực tập"
        description="Biểu mẫu chia theo mục (Học kỳ doanh nghiệp, Thực tập tốt nghiệp, TTCM…): mẫu chuẩn dùng chung, khi tạo đợt hệ thống nhân bản thành bản riêng của đợt. Tạo lịch báo cáo sẽ gắn biểu mẫu của đợt vào từng mốc nộp."
        extra={
          <Space wrap>
            <Input.Search
              allowClear
              placeholder="Tìm theo tên biểu mẫu/file"
              style={{ width: 230 }}
              value={tuKhoa}
              onChange={(e) => setTuKhoa(e.target.value)}
            />
            <Select
              allowClear
              showSearch
              optionFilterProp="label"
              placeholder="Lọc theo đợt"
              style={{ width: 260 }}
              value={locDot || undefined}
              onChange={(v) => setLocDot(v ?? '')}
              options={[
                { value: 'mauChuan', label: 'Mẫu chuẩn dùng chung' },
                ...(dots.data ?? []).map((d) => ({ value: d.maDot, label: d.tenDot })),
              ]}
            />
            <Button icon={<ReloadOutlined />} onClick={() => { mucs.reload(); forms.reload() }}>
              Làm mới
            </Button>
            {canManage ? (
              <>
                <Button icon={<FolderOpenOutlined />} onClick={moTaoMuc}>
                  Tạo mục mới
                </Button>
                <Button type="primary" icon={<PlusOutlined />} onClick={moTaoBieuMau}>
                  Thêm biểu mẫu
                </Button>
              </>
            ) : null}
          </Space>
        }
      />

      <Card>
        <Tabs activeKey={tabMuc} onChange={setTabMuc} items={tabItems} />
        {mucDangChon ? (
          <div style={{ marginBottom: 12 }}>
            <Space wrap>
              <span>
                <strong>{mucDangChon.tenMuc}</strong>
                {mucDangChon.loaiMon ? <span className="ojt-muted"> · Mã loại: {mucDangChon.loaiMon}</span> : null}
                {mucDangChon.moTa ? <span className="ojt-muted"> · {mucDangChon.moTa}</span> : null}
              </span>
              {canManage ? (
                <>
                  <Button size="small" icon={<EditOutlined />} onClick={() => moSuaMuc(mucDangChon)}>
                    Sửa mục
                  </Button>
                  <Popconfirm
                    title={`Xoá mục "${mucDangChon.tenMuc}"?`}
                    description="Mục đang có biểu mẫu sẽ bị chặn xoá."
                    onConfirm={async () => {
                      try {
                        await http.del(`/bieu-mau/muc/${mucDangChon.maMuc}`)
                        message.success('Đã xoá mục biểu mẫu.')
                        setTabMuc('all')
                        mucs.reload()
                        forms.reload()
                      } catch (err) {
                        message.error(toApiError(err).message)
                      }
                    }}
                  >
                    <Button size="small" danger icon={<DeleteOutlined />}>
                      Xoá mục
                    </Button>
                  </Popconfirm>
                </>
              ) : null}
            </Space>
          </div>
        ) : null}

        {canClone && locDot && locDot !== 'mauChuan' ? (
          <div style={{ marginBottom: 12 }}>
            <Button icon={<SwapOutlined />} loading={cloneLoading} onClick={() => void nhanBanChoDot()}>
              Nhân bản bộ biểu mẫu chuẩn cho đợt này
            </Button>
            <span className="ojt-muted" style={{ marginLeft: 8 }}>
              Tạo đợt mới tự động nhân bản; nút này dành cho đợt đã tạo trước (bỏ qua biểu mẫu đã có trong đợt).
            </span>
          </div>
        ) : null}

        <Table<BieuMau>
          rowKey="maBieuMau"
          columns={columns}
          dataSource={danhSachLoc}
          loading={forms.loading}
          pagination={false}
          scroll={{ x: 980 }}
          locale={{ emptyText: 'Chưa có biểu mẫu nào trong mục/lọc này.' }}
        />
        <div className="ojt-muted" style={{ marginTop: 8 }}>
          Cập nhật lần cuối theo danh sách hiện tại; biểu mẫu của đợt được tạo khi tạo đợt (hoặc bấm nhân bản ở trên) và
          được gắn vào từng mốc ở trang Lịch nộp báo cáo.
        </div>
      </Card>

      <Modal
        open={openBm}
        title={editingBm ? 'Cập nhật biểu mẫu' : 'Thêm biểu mẫu'}
        okText="Lưu"
        cancelText="Hủy"
        width="min(640px, calc(100vw - 32px))"
        confirmLoading={saving}
        onCancel={() => setOpenBm(false)}
        onOk={() => bmForm.submit()}
        destroyOnHidden
      >
        <Form<BieuMauFormValues> form={bmForm} layout="vertical" onFinish={submitBieuMau}>
          <Form.Item name="tenBieuMau" label="Tên biểu mẫu" rules={[{ required: true, message: 'Nhập tên biểu mẫu.' }, { max: 150 }]}>
            <Input maxLength={150} placeholder="PL.06 — Báo cáo thực tập" />
          </Form.Item>
          <Form.Item name="loai" label="Loại biểu mẫu" rules={[{ required: true, message: 'Chọn loại biểu mẫu.' }]}>
            <Select options={optionsOf(LOAI_BIEU_MAU)} />
          </Form.Item>
          <Form.Item
            name="maMuc"
            label="Thuộc mục"
            extra="Chọn mục để biểu mẫu chỉ xuất hiện trong mục đó (VD: mục Học kỳ doanh nghiệp, Thực tập tốt nghiệp, TTCM). Để trống = dùng cho mọi mục."
          >
            <Select
              allowClear
              placeholder="Dùng cho mọi mục"
              options={(mucs.data ?? []).map((m) => ({ value: m.maMuc, label: m.tenMuc }))}
            />
          </Form.Item>
          <Form.Item name="fileUrl" label="Link file ngoài (nếu có)" rules={[{ max: 255 }]}>
            <Input placeholder="https://…" maxLength={255} />
          </Form.Item>
          <Form.Item name="ghiChu" label="Ghi chú" rules={[{ max: 500 }]}>
            <Input.TextArea rows={2} maxLength={500} showCount />
          </Form.Item>
          <Form.Item name="thuTu" label="Thứ tự hiển thị">
            <InputNumber min={0} style={{ width: '100%' }} />
          </Form.Item>
        </Form>
      </Modal>

      <Modal
        open={openMuc}
        title={editingMuc ? 'Cập nhật mục biểu mẫu' : 'Tạo mục biểu mẫu mới'}
        okText="Lưu"
        cancelText="Hủy"
        width="min(560px, calc(100vw - 32px))"
        confirmLoading={saving}
        onCancel={() => setOpenMuc(false)}
        onOk={() => mucForm.submit()}
        destroyOnHidden
      >
        <Form<MucFormValues> form={mucForm} layout="vertical" onFinish={submitMuc}>
          <Form.Item name="tenMuc" label="Tên mục" rules={[{ required: true, message: 'Nhập tên mục.' }, { max: 150 }]}>
            <Input maxLength={150} placeholder="VD: Thực tập chuyên môn — Công nghệ mới" />
          </Form.Item>
          <Form.Item
            name="loaiMon"
            label="Gắn với loại học phần"
            extra="Khi tạo đợt từ học phần thuộc loại này, hệ thống chỉ nhân bản biểu mẫu của mục tương ứng (+ mẫu dùng chung mọi mục)."
          >
            <Select options={LOAI_MON_OPTIONS} />
          </Form.Item>
          <Form.Item name="moTa" label="Mô tả" rules={[{ max: 500 }]}>
            <Input.TextArea rows={2} maxLength={500} showCount />
          </Form.Item>
          <Form.Item name="thuTu" label="Thứ tự hiển thị">
            <InputNumber min={0} style={{ width: '100%' }} />
          </Form.Item>
        </Form>
      </Modal>
    </div>
  )
}
