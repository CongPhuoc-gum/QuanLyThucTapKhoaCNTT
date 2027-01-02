import { DeleteOutlined, EditOutlined, EyeOutlined, PlusOutlined, ReloadOutlined, UploadOutlined } from '@ant-design/icons'
import {
  Alert,
  App as AntdApp,
  Button,
  Card,
  Col,
  DatePicker,
  Descriptions,
  Form,
  Input,
  InputNumber,
  Modal,
  Popconfirm,
  Row,
  Select,
  Space,
  Spin,
  Table,
  Tabs,
  Tag,
  Upload,
} from 'antd'
import type { TableColumnsType } from 'antd'
import dayjs from 'dayjs'
import { useEffect, useState } from 'react'
import { PageHeader } from '../components/PageHeader'
import { EmptyState } from '../components/EmptyState'
import { StatusTag } from '../components/StatusTag'
import { TRANG_THAI_XAC_MINH } from '../constants/labels'
import { formatDate, toDateOnly } from '../lib/format'
import { useAsync } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { nganhOptions, useNganhs } from '../lib/nganh'
import type { ChungChi, DanhMucKyNang, KinhNghiem, KyNangSinhVien, ThongTinSinhVien } from '../types/models'

interface ChungChiValues {
  tenChungChi: string
  ngonNgu?: string
  soDiem?: number | null
  capDo?: string
  ngayCap?: dayjs.Dayjs | null
  ngayHetHan?: dayjs.Dayjs | null
  noiCap?: string
  urlFileScan?: string
}

interface KyNangValues {
  maDanhMucKyNang: string
  mucDo?: number | null
  soNamKinhNghiem?: number | null
  moTa?: string
}

interface KinhNghiemValues {
  tenCongTy?: string
  viTriLamViec?: string
  linhVuc?: string
  thoiGian?: [dayjs.Dayjs, dayjs.Dayjs] | null
  moTaCongViec?: string
}

/** Hồ sơ cá nhân sinh viên: chứng chỉ ngoại ngữ, kỹ năng và kinh nghiệm làm việc (P3.7). */
export function HoSoSinhVienPage() {
  const { message } = AntdApp.useApp()

  const thongTin = useAsync(() => http.get<ThongTinSinhVien>('/ho-so-sinh-vien/thong-tin'), [])
  const nganhs = useNganhs()
  const [maNganhChon, setMaNganhChon] = useState<string | undefined>(undefined)
  const [luuNganh, setLuuNganh] = useState(false)
  useEffect(() => {
    // oxlint-disable-next-line react/set-state-in-effect
    setMaNganhChon(thongTin.data?.maNganh ?? undefined)
  }, [thongTin.data])

  const chungChis = useAsync(() => http.get<ChungChi[]>('/ho-so-sinh-vien/chung-chi'), [])
  const kyNangs = useAsync(() => http.get<KyNangSinhVien[]>('/ho-so-sinh-vien/ky-nang'), [])
  const kinhNghiems = useAsync(() => http.get<KinhNghiem[]>('/ho-so-sinh-vien/kinh-nghiem'), [])
  const danhMuc = useAsync(() => http.get<DanhMucKyNang[]>('/bai-tuyen-dung/ky-nang'), [])

  const [saving, setSaving] = useState(false)

  // ----- Chứng chỉ -----
  const [ccOpen, setCcOpen] = useState(false)
  const [ccEditing, setCcEditing] = useState<ChungChi | null>(null)
  const [ccForm] = Form.useForm<ChungChiValues>()

  const openChungChi = (record: ChungChi | null) => {
    setCcEditing(record)
    if (record) {
      ccForm.setFieldsValue({
        tenChungChi: record.tenChungChi ?? '',
        ngonNgu: record.ngonNgu ?? undefined,
        soDiem: record.soDiem ?? null,
        capDo: record.capDo ?? undefined,
        ngayCap: record.ngayCap ? dayjs(record.ngayCap) : null,
        ngayHetHan: record.ngayHetHan ? dayjs(record.ngayHetHan) : null,
        noiCap: record.noiCap ?? undefined,
        urlFileScan: record.urlFileScan ?? undefined,
      })
    } else {
      ccForm.resetFields()
    }
    setCcOpen(true)
  }

  const submitChungChi = async (values: ChungChiValues) => {
    const payload = {
      tenChungChi: values.tenChungChi.trim(),
      ngonNgu: values.ngonNgu?.trim() || null,
      soDiem: values.soDiem ?? null,
      capDo: values.capDo?.trim() || null,
      ngayCap: toDateOnly(values.ngayCap ?? null),
      ngayHetHan: toDateOnly(values.ngayHetHan ?? null),
      noiCap: values.noiCap?.trim() || null,
      urlFileScan: values.urlFileScan?.trim() || null,
    }
    setSaving(true)
    try {
      if (ccEditing) {
        await http.put(`/ho-so-sinh-vien/chung-chi/${ccEditing.maChungChi}`, payload)
        message.success('Đã cập nhật chứng chỉ, chờ xác minh lại')
      } else {
        await http.post('/ho-so-sinh-vien/chung-chi', payload)
        message.success('Đã thêm chứng chỉ, chờ Khoa xác minh')
      }
      setCcOpen(false)
      chungChis.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const xoaChungChi = async (record: ChungChi) => {
    try {
      await http.del(`/ho-so-sinh-vien/chung-chi/${record.maChungChi}`)
      message.success('Đã xóa chứng chỉ')
      chungChis.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  // ----- Kỹ năng -----
  const [knOpen, setKnOpen] = useState(false)
  const [knEditing, setKnEditing] = useState<KyNangSinhVien | null>(null)
  const [knForm] = Form.useForm<KyNangValues>()

  const openKyNang = (record: KyNangSinhVien | null) => {
    setKnEditing(record)
    if (record) {
      knForm.setFieldsValue({
        maDanhMucKyNang: record.maDanhMucKyNang,
        mucDo: record.mucDo ?? null,
        soNamKinhNghiem: record.soNamKinhNghiem ?? null,
        moTa: record.moTa ?? undefined,
      })
    } else {
      knForm.resetFields()
      knForm.setFieldsValue({ mucDo: 5 })
    }
    setKnOpen(true)
  }

  const submitKyNang = async (values: KyNangValues) => {
    setSaving(true)
    try {
      if (knEditing) {
        await http.put(`/ho-so-sinh-vien/ky-nang/${knEditing.maKyNang}`, {
          mucDo: values.mucDo ?? null,
          soNamKinhNghiem: values.soNamKinhNghiem ?? null,
          moTa: values.moTa?.trim() || null,
        })
        message.success('Đã cập nhật kỹ năng')
      } else {
        await http.post('/ho-so-sinh-vien/ky-nang', {
          maDanhMucKyNang: values.maDanhMucKyNang,
          mucDo: values.mucDo ?? null,
          soNamKinhNghiem: values.soNamKinhNghiem ?? null,
          moTa: values.moTa?.trim() || null,
        })
        message.success('Đã thêm kỹ năng')
      }
      setKnOpen(false)
      kyNangs.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const xoaKyNang = async (record: KyNangSinhVien) => {
    try {
      await http.del(`/ho-so-sinh-vien/ky-nang/${record.maKyNang}`)
      message.success('Đã xóa kỹ năng')
      kyNangs.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  // ----- Kinh nghiệm -----
  const [kn2Open, setKn2Open] = useState(false)
  const [kn2Editing, setKn2Editing] = useState<KinhNghiem | null>(null)
  const [kn2Form] = Form.useForm<KinhNghiemValues>()

  const openKinhNghiem = (record: KinhNghiem | null) => {
    setKn2Editing(record)
    if (record) {
      kn2Form.setFieldsValue({
        tenCongTy: record.tenCongTy ?? undefined,
        viTriLamViec: record.viTriLamViec ?? undefined,
        linhVuc: record.linhVuc ?? undefined,
        thoiGian:
          record.tuNgay && record.denNgay
            ? [dayjs(record.tuNgay), dayjs(record.denNgay)]
            : record.tuNgay
              ? [dayjs(record.tuNgay), dayjs()]
              : undefined,
        moTaCongViec: record.moTaCongViec ?? undefined,
      })
    } else {
      kn2Form.resetFields()
    }
    setKn2Open(true)
  }

  const submitKinhNghiem = async (values: KinhNghiemValues) => {
    const payload = {
      tenCongTy: values.tenCongTy?.trim() || null,
      viTriLamViec: values.viTriLamViec?.trim() || null,
      linhVuc: values.linhVuc?.trim() || null,
      tuNgay: toDateOnly(values.thoiGian?.[0] ?? null),
      denNgay: toDateOnly(values.thoiGian?.[1] ?? null),
      moTaCongViec: values.moTaCongViec?.trim() || null,
    }
    setSaving(true)
    try {
      if (kn2Editing) {
        await http.put(`/ho-so-sinh-vien/kinh-nghiem/${kn2Editing.maKinhNghiem}`, payload)
        message.success('Đã cập nhật kinh nghiệm')
      } else {
        await http.post('/ho-so-sinh-vien/kinh-nghiem', payload)
        message.success('Đã thêm kinh nghiệm')
      }
      setKn2Open(false)
      kinhNghiems.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const xoaKinhNghiem = async (record: KinhNghiem) => {
    try {
      await http.del(`/ho-so-sinh-vien/kinh-nghiem/${record.maKinhNghiem}`)
      message.success('Đã xóa kinh nghiệm')
      kinhNghiems.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const xemFileScan = async (record: ChungChi) => {
    try {
      const { blob } = await http.download(`/ho-so-sinh-vien/chung-chi/${record.maChungChi}/file`)
      window.open(URL.createObjectURL(blob), '_blank')
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const taiLenFileScan = async (record: ChungChi, file: File) => {
    const fd = new FormData()
    fd.append('file', file)
    try {
      await http.post(`/ho-so-sinh-vien/chung-chi/${record.maChungChi}/file`, fd)
      message.success('Đã tải lên file scan chứng chỉ')
      chungChis.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const chungChiColumns: TableColumnsType<ChungChi> = [
    {
      title: 'Chứng chỉ',
      dataIndex: 'tenChungChi',
      render: (_, record) => (
        <div>
          <div style={{ fontWeight: 600 }}>{record.tenChungChi}</div>
          <div className="ojt-muted">
            {record.ngonNgu ?? '—'} · {record.capDo ?? '—'}
          </div>
        </div>
      ),
    },
    {
      title: 'Điểm',
      dataIndex: 'soDiem',
      width: 90,
      align: 'center',
      render: (value: number | null) => (value === null ? '—' : value),
    },
    { title: 'Ngày cấp', dataIndex: 'ngayCap', width: 120, render: (value: string | null) => formatDate(value) },
    { title: 'Hết hạn', dataIndex: 'ngayHetHan', width: 120, render: (value: string | null) => formatDate(value) },
    { title: 'Nơi cấp', dataIndex: 'noiCap', width: 170, ellipsis: true },
    {
      title: 'Xác minh',
      dataIndex: 'trangThaiXacMinh',
      width: 140,
      render: (value: string) => <StatusTag map={TRANG_THAI_XAC_MINH} value={value} />,
    },
    {
      title: '',
      key: 'actions',
      width: 210,
      render: (_, record) =>
        record.trangThaiXacMinh === 'DaXacMinh' ? (
          <Space wrap>
            {record.coFileScan ? (
              <Button size="small" icon={<EyeOutlined />} onClick={() => void xemFileScan(record)}>Scan</Button>
            ) : (
              <span className="ojt-muted">Đã khóa sửa</span>
            )}
          </Space>
        ) : (
          <Space wrap>
            {record.coFileScan ? (
              <Button size="small" icon={<EyeOutlined />} onClick={() => void xemFileScan(record)}>Scan</Button>
            ) : null}
            <Upload
              showUploadList={false}
              accept=".pdf,.png,.jpg,.jpeg"
              beforeUpload={(file) => {
                void taiLenFileScan(record, file as File)
                return false
              }}
            >
              <Button size="small" icon={<UploadOutlined />}>Đính kèm</Button>
            </Upload>
            <Button size="small" title="Sửa" icon={<EditOutlined />} onClick={() => openChungChi(record)} />
            <Popconfirm title="Xóa chứng chỉ?" okText="Xóa" cancelText="Hủy" onConfirm={() => void xoaChungChi(record)}>
              <Button size="small" danger title="Xóa" icon={<DeleteOutlined />} />
            </Popconfirm>
          </Space>
        ),
    },
  ]

  const kyNangColumns: TableColumnsType<KyNangSinhVien> = [
    {
      title: 'Kỹ năng',
      dataIndex: 'tenKyNang',
      render: (_, record) => (
        <div>
          <div style={{ fontWeight: 600 }}>{record.tenKyNang ?? record.maDanhMucKyNang}</div>
          <div className="ojt-muted">{record.nhomKyNang ?? '—'}</div>
        </div>
      ),
    },
    {
      title: 'Mức độ',
      dataIndex: 'mucDo',
      width: 130,
      render: (value: number | null) => (value ? <Tag color="blue">{value}/10</Tag> : '—'),
    },
    {
      title: 'Số năm',
      dataIndex: 'soNamKinhNghiem',
      width: 110,
      render: (value: number | null) => (value === null ? '—' : `${value} năm`),
    },
    { title: 'Mô tả', dataIndex: 'moTa', ellipsis: true },
    {
      title: '',
      key: 'actions',
      width: 110,
      render: (_, record) => (
        <Space>
          <Button size="small" title="Sửa" icon={<EditOutlined />} onClick={() => openKyNang(record)} />
          <Popconfirm title="Xóa kỹ năng?" okText="Xóa" cancelText="Hủy" onConfirm={() => void xoaKyNang(record)}>
            <Button size="small" danger title="Xóa" icon={<DeleteOutlined />} />
          </Popconfirm>
        </Space>
      ),
    },
  ]

  const kinhNghiemColumns: TableColumnsType<KinhNghiem> = [
    {
      title: 'Công ty',
      dataIndex: 'tenCongTy',
      render: (_, record) => (
        <div>
          <div style={{ fontWeight: 600 }}>{record.tenCongTy ?? '—'}</div>
          <div className="ojt-muted">{record.viTriLamViec ?? '—'}</div>
        </div>
      ),
    },
    { title: 'Lĩnh vực', dataIndex: 'linhVuc', width: 160 },
    {
      title: 'Thời gian',
      key: 'thoiGian',
      width: 200,
      render: (_, record) => `${formatDate(record.tuNgay)} → ${formatDate(record.denNgay)}`,
    },
    { title: 'Mô tả', dataIndex: 'moTaCongViec', ellipsis: true },
    {
      title: '',
      key: 'actions',
      width: 110,
      render: (_, record) => (
        <Space>
          <Button size="small" title="Sửa" icon={<EditOutlined />} onClick={() => openKinhNghiem(record)} />
          <Popconfirm
            title="Xóa kinh nghiệm?"
            okText="Xóa"
            cancelText="Hủy"
            onConfirm={() => void xoaKinhNghiem(record)}
          >
            <Button size="small" danger title="Xóa" icon={<DeleteOutlined />} />
          </Popconfirm>
        </Space>
      ),
    },
  ]

  const renderList = <T extends object>(
    state: ReturnType<typeof useAsync<T[]>>,
    columns: TableColumnsType<T>,
    rowKey: keyof T & string,
    emptyText: string,
  ) => {
    if (state.loading && !state.data) {
      return (
        <div style={{ padding: 32, textAlign: 'center' }}>
          <Spin />
        </div>
      )
    }
    if (state.error) return <Alert type="error" showIcon message={state.error} />
    if (!state.data?.length) return <EmptyState title={emptyText} />
    return (
      <Table<T>
        rowKey={rowKey}
        columns={columns}
        dataSource={state.data}
        pagination={false}
        size="middle"
      />
    )
  }

  return (
    <div>
      <PageHeader
        title="Hồ sơ cá nhân"
        description="Khai báo chứng chỉ ngoại ngữ, kỹ năng và kinh nghiệm để doanh nghiệp đối chiếu khi tuyển thực tập."
        actions={
          <Button
            icon={<ReloadOutlined />}
            onClick={() => {
              chungChis.reload()
              kyNangs.reload()
              kinhNghiems.reload()
            }}
          >
            Làm mới
          </Button>
        }
      />

      <Card style={{ marginBottom: 16 }} title="Thông tin sinh viên">
        {thongTin.loading ? (
          <div className="ojt-muted">Đang tải thông tin…</div>
        ) : thongTin.error ? (
          <Alert type="error" showIcon message="Không tải được thông tin sinh viên" description={thongTin.error} />
        ) : thongTin.data ? (
          <>
            <Descriptions column={{ xs: 1, sm: 2 }} size="small" bordered style={{ marginBottom: 12 }}>
              <Descriptions.Item label="Họ tên">{thongTin.data.hoTen ?? '—'}</Descriptions.Item>
              <Descriptions.Item label="Mã sinh viên">{thongTin.data.maSoSinhVien}</Descriptions.Item>
              <Descriptions.Item label="Lớp">{thongTin.data.lop ?? '—'}</Descriptions.Item>
              <Descriptions.Item label="Hệ đào tạo">{thongTin.data.heDaoTao ?? '—'}</Descriptions.Item>
              <Descriptions.Item label="Ngành hiện tại">
                {thongTin.data.tenNganh ?? 'Chưa chọn ngành'}
              </Descriptions.Item>
              <Descriptions.Item label="Khoa">{thongTin.data.khoa ?? '—'}</Descriptions.Item>
            </Descriptions>
            <Space wrap>
              <Select
                allowClear
                showSearch
                optionFilterProp="label"
                placeholder="Chọn ngành đào tạo của bạn"
                style={{ minWidth: 320, maxWidth: '100%' }}
                value={maNganhChon}
                onChange={setMaNganhChon}
                loading={nganhs.loading}
                options={nganhOptions(nganhs.data)}
              />
              <Button
                type="primary"
                loading={luuNganh}
                onClick={async () => {
                  setLuuNganh(true)
                  try {
                    await http.put('/ho-so-sinh-vien/thong-tin/nganh', { maNganh: maNganhChon || null })
                    message.success('Đã cập nhật ngành đào tạo.')
                    thongTin.reload()
                  } catch (err) {
                    message.error(toApiError(err).message)
                  } finally {
                    setLuuNganh(false)
                  }
                }}
              >
                Lưu ngành
              </Button>
            </Space>
          </>
        ) : null}
      </Card>

      <Card>
        <Tabs
          items={[
            {
              key: 'chung-chi',
              label: `Ngoại ngữ (${chungChis.data?.length ?? 0})`,
              children: (
                <>
                  <Space wrap style={{ marginBottom: 12 }}>
                    <Button type="primary" icon={<PlusOutlined />} onClick={() => openChungChi(null)}>
                      Thêm chứng chỉ
                    </Button>
                    <span className="ojt-muted">Sau khi thêm/sửa, chứng chỉ quay về trạng thái chờ xác minh.</span>
                  </Space>
                  {renderList(chungChis, chungChiColumns, 'maChungChi', 'Bạn chưa khai chứng chỉ ngoại ngữ nào')}
                </>
              ),
            },
            {
              key: 'ky-nang',
              label: `Kỹ năng (${kyNangs.data?.length ?? 0})`,
              children: (
                <>
                  <Space wrap style={{ marginBottom: 12 }}>
                    <Button
                      type="primary"
                      icon={<PlusOutlined />}
                      onClick={() => openKyNang(null)}
                      disabled={!danhMuc.data?.length}
                    >
                      Thêm kỹ năng
                    </Button>
                  </Space>
                  {renderList(kyNangs, kyNangColumns, 'maKyNang', 'Bạn chưa khai kỹ năng nào')}
                </>
              ),
            },
            {
              key: 'kinh-nghiem',
              label: `Kinh nghiệm (${kinhNghiems.data?.length ?? 0})`,
              children: (
                <>
                  <Space wrap style={{ marginBottom: 12 }}>
                    <Button type="primary" icon={<PlusOutlined />} onClick={() => openKinhNghiem(null)}>
                      Thêm kinh nghiệm
                    </Button>
                  </Space>
                  {renderList(kinhNghiems, kinhNghiemColumns, 'maKinhNghiem', 'Bạn chưa khai kinh nghiệm làm việc')}
                </>
              ),
            },
          ]}
        />
      </Card>

      <Modal
        open={ccOpen}
        title={ccEditing ? 'Cập nhật chứng chỉ ngoại ngữ' : 'Thêm chứng chỉ ngoại ngữ'}
        okText="Lưu"
        cancelText="Hủy"
        width={680}
        confirmLoading={saving}
        onCancel={() => setCcOpen(false)}
        onOk={() => ccForm.submit()}
        forceRender
      >
        <Form<ChungChiValues> form={ccForm} layout="vertical" onFinish={submitChungChi}>
          <Row gutter={12}>
            <Col xs={24} md={12}>
              <Form.Item
                name="tenChungChi"
                label="Tên chứng chỉ"
                rules={[{ required: true, message: 'Nhập tên chứng chỉ.' }, { max: 60 }]}
              >
                <Input placeholder="IELTS, TOEIC, JLPT…" maxLength={60} />
              </Form.Item>
            </Col>
            <Col xs={12} md={6}>
              <Form.Item name="ngonNgu" label="Ngôn ngữ" rules={[{ max: 20 }]}>
                <Input placeholder="Tiếng Anh" maxLength={20} />
              </Form.Item>
            </Col>
            <Col xs={12} md={6}>
              <Form.Item name="capDo" label="Cấp độ" rules={[{ max: 20 }]}>
                <Input placeholder="B2, N3…" maxLength={20} />
              </Form.Item>
            </Col>
          </Row>
          <Row gutter={12}>
            <Col xs={12} md={8}>
              <Form.Item name="soDiem" label="Điểm" rules={[{ type: 'number', min: 0, max: 99.99 }]}>
                <InputNumber style={{ width: '100%' }} min={0} max={99.99} step={0.5} />
              </Form.Item>
            </Col>
            <Col xs={12} md={8}>
              <Form.Item name="ngayCap" label="Ngày cấp">
                <DatePicker style={{ width: '100%' }} format="DD/MM/YYYY" />
              </Form.Item>
            </Col>
            <Col xs={12} md={8}>
              <Form.Item name="ngayHetHan" label="Ngày hết hạn">
                <DatePicker style={{ width: '100%' }} format="DD/MM/YYYY" />
              </Form.Item>
            </Col>
          </Row>
          <Form.Item name="noiCap" label="Nơi cấp" rules={[{ max: 100 }]}>
            <Input maxLength={100} />
          </Form.Item>
          <Form.Item name="urlFileScan" label="Đường dẫn file scan" rules={[{ max: 255 }]}>
            <Input placeholder="https://… hoặc /files/…" maxLength={255} />
          </Form.Item>
        </Form>
      </Modal>

      <Modal
        open={knOpen}
        title={knEditing ? 'Cập nhật kỹ năng' : 'Thêm kỹ năng'}
        okText="Lưu"
        cancelText="Hủy"
        confirmLoading={saving}
        onCancel={() => setKnOpen(false)}
        onOk={() => knForm.submit()}
        forceRender
      >
        <Form<KyNangValues> form={knForm} layout="vertical" onFinish={submitKyNang}>
          <Form.Item
            name="maDanhMucKyNang"
            label="Danh mục kỹ năng"
            rules={[{ required: true, message: 'Chọn kỹ năng.' }]}
          >
            <Select
              showSearch
              optionFilterProp="label"
              disabled={Boolean(knEditing)}
              loading={danhMuc.loading}
              options={(danhMuc.data ?? []).map((item) => ({
                value: item.maDanhMucKyNang,
                label: item.nhomKyNang ? `${item.tenKyNang} (${item.nhomKyNang})` : item.tenKyNang,
              }))}
            />
          </Form.Item>
          <Row gutter={12}>
            <Col xs={12}>
              <Form.Item name="mucDo" label="Mức độ (1–10)">
                <InputNumber min={1} max={10} style={{ width: '100%' }} />
              </Form.Item>
            </Col>
            <Col xs={12}>
              <Form.Item name="soNamKinhNghiem" label="Số năm kinh nghiệm">
                <InputNumber min={0} max={99.9} step={0.5} style={{ width: '100%' }} />
              </Form.Item>
            </Col>
          </Row>
          <Form.Item name="moTa" label="Mô tả" rules={[{ max: 500 }]}>
            <Input.TextArea rows={3} maxLength={500} showCount />
          </Form.Item>
        </Form>
      </Modal>

      <Modal
        open={kn2Open}
        title={kn2Editing ? 'Cập nhật kinh nghiệm' : 'Thêm kinh nghiệm làm việc'}
        okText="Lưu"
        cancelText="Hủy"
        confirmLoading={saving}
        onCancel={() => setKn2Open(false)}
        onOk={() => kn2Form.submit()}
        forceRender
      >
        <Form<KinhNghiemValues> form={kn2Form} layout="vertical" onFinish={submitKinhNghiem}>
          <Row gutter={12}>
            <Col xs={24} md={14}>
              <Form.Item name="tenCongTy" label="Tên công ty" rules={[{ max: 150 }]}>
                <Input maxLength={150} />
              </Form.Item>
            </Col>
            <Col xs={24} md={10}>
              <Form.Item name="viTriLamViec" label="Vị trí" rules={[{ max: 100 }]}>
                <Input maxLength={100} />
              </Form.Item>
            </Col>
          </Row>
          <Row gutter={12}>
            <Col xs={24} md={12}>
              <Form.Item name="linhVuc" label="Lĩnh vực" rules={[{ max: 100 }]}>
                <Input maxLength={100} />
              </Form.Item>
            </Col>
            <Col xs={24} md={12}>
              <Form.Item name="thoiGian" label="Thời gian làm việc">
                <DatePicker.RangePicker style={{ width: '100%' }} format="DD/MM/YYYY" />
              </Form.Item>
            </Col>
          </Row>
          <Form.Item name="moTaCongViec" label="Mô tả công việc" rules={[{ max: 1000 }]}>
            <Input.TextArea rows={3} maxLength={1000} showCount />
          </Form.Item>
        </Form>
      </Modal>
    </div>
  )
}
