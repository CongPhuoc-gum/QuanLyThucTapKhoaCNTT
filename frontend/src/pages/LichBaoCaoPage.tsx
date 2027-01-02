import { DeleteOutlined, DownloadOutlined, EditOutlined, LockOutlined, PlusOutlined, ReloadOutlined, UnlockOutlined } from '@ant-design/icons'
import {
  App as AntdApp,
  Button,
  Card,
  Col,
  DatePicker,
  Form,
  Input,
  Modal,
  Popconfirm,
  Row,
  Select,
  Space,
  Switch,
  Tag,
} from 'antd'
import type { TableColumnsType } from 'antd'
import dayjs from 'dayjs'
import { useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { DataTable } from '../components/DataTable'
import { PageHeader } from '../components/PageHeader'
import { StatusTag } from '../components/StatusTag'
import { LOAI_LICH_BAO_CAO, optionsOf } from '../constants/labels'
import { taiFileApi } from '../lib/download'
import { formatDateTime, toDateOnly, toIso } from '../lib/format'
import { useAsync, usePagedList } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { R, R_TRUONG_BO_MON_ADMIN } from '../layout/navigation'
import type { PagedResult } from '../types/api'
import type { BieuMau, DotOjt, LichBaoCao } from '../types/models'

interface LichFormValues {
  maDot: string
  loai: string
  tieuDe: string
  moTa?: string
  fileMauUrl?: string
  maBieuMau?: string
  ngayBatDauNop?: dayjs.Dayjs | null
  hanNop: dayjs.Dayjs
  batBuoc: boolean
}

/** Lịch nộp báo cáo của đợt (P3.4) — dùng cho nhắc hạn nộp và phiên bản bài nộp. */
export function LichBaoCaoPage() {
  const { user, hasRole } = useAuth()
  const { message } = AntdApp.useApp()
  const canManage = hasRole(...R_TRUONG_BO_MON_ADMIN)
  const laGiangVien = hasRole(R.GiangVien)

  const [searchParams] = useSearchParams()
  const [maDot, setMaDot] = useState<string | undefined>(() => searchParams.get('maDot') ?? undefined)
  const [loai, setLoai] = useState<string | undefined>(undefined)
  const [daKhoa, setDaKhoa] = useState<string | undefined>(undefined)

  const [formOpen, setFormOpen] = useState(false)
  const [caNhanMode, setCaNhanMode] = useState(false)
  const [editing, setEditing] = useState<LichBaoCao | null>(null)
  const [saving, setSaving] = useState(false)
  const [form] = Form.useForm<LichFormValues>()

  const dots = useAsync(() => http.get<PagedResult<DotOjt>>('/dot-ojt', { page: 1, pageSize: 100 }).then((r) => r.items), [])
  const bieuMaus = useAsync(() => http.get<BieuMau[]>('/bieu-mau'), [])
  const maDotTrongForm = Form.useWatch('maDot', form)

  /** Ưu tiên biểu mẫu riêng của đợt đã chọn; chưa có thì dùng mẫu chuẩn dùng chung. */
  const optionsBieuMau = (() => {
    const cuaDot = (bieuMaus.data ?? []).filter((b) => b.maDot && b.maDot === maDotTrongForm)
    const mauChuan = (bieuMaus.data ?? []).filter((b) => !b.maDot)
    return cuaDot.length > 0 ? cuaDot : mauChuan
  })()

  const timBieuMauGoiY = (maDotChon: string | undefined, loaiLich: string | undefined): BieuMau | undefined => {
    const mapLoai: Record<string, string> = {
      DeCuong: 'KeHoach',
      NhatKy: 'NhatKy',
      BaoCao: 'BaoCao',
      BieuMauKy: 'GiayGioiThieu',
    }
    const loaiGoiY = loaiLich ? mapLoai[loaiLich] : undefined
    if (!loaiGoiY) return undefined
    const poolCuaDot = (bieuMaus.data ?? []).filter((b) => b.maDot && b.maDot === maDotChon)
    const poolChuan = (bieuMaus.data ?? []).filter((b) => !b.maDot)
    return poolCuaDot.find((b) => b.loai === loaiGoiY) ?? poolChuan.find((b) => b.loai === loaiGoiY)
  }

  const khiDoiFormLich = (changed: Partial<LichFormValues>) => {
    if (editing) return
    if (changed.loai === undefined && changed.maDot === undefined) return
    const loaiMoi = (changed.loai ?? form.getFieldValue('loai')) as string | undefined
    const dotMoi = (changed.maDot ?? form.getFieldValue('maDot')) as string | undefined
    const goiY = timBieuMauGoiY(dotMoi, loaiMoi)
    if (goiY) form.setFieldValue('maBieuMau', goiY.maBieuMau)
  }

  const taiBieuMauCuaLich = async (record: LichBaoCao) => {
    if (!record.maBieuMau) return
    const bm = (bieuMaus.data ?? []).find((b) => b.maBieuMau === record.maBieuMau)
    try {
      await taiFileApi(`/bieu-mau/${record.maBieuMau}/file`, undefined, bm?.tenFile ?? 'bieu-mau')
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }
  const list = usePagedList<LichBaoCao>(
    (page, pageSize) =>
      http.get<PagedResult<LichBaoCao>>('/lich-bao-cao', {
        page,
        pageSize,
        maDot,
        loai,
        daKhoa: daKhoa === undefined ? undefined : daKhoa === 'true',
      }),
    [maDot, loai, daKhoa],
  )

  const openCreate = () => {
    setEditing(null)
    setCaNhanMode(false)
    form.resetFields()
    form.setFieldsValue({ batBuoc: true, loai: 'BaoCao', hanNop: dayjs().add(7, 'day').hour(17).minute(0), maDot: dots.data?.[0]?.maDot })
    setFormOpen(true)
  }

  const openCreateCaNhan = () => {
    setEditing(null)
    setCaNhanMode(true)
    form.resetFields()
    form.setFieldsValue({ batBuoc: true, loai: 'BaoCao', hanNop: dayjs().add(7, 'day').hour(17).minute(0), maDot: dots.data?.[0]?.maDot })
    setFormOpen(true)
  }

  const openEdit = (record: LichBaoCao, modeCaNhan = false) => {
    setEditing(record)
    setCaNhanMode(modeCaNhan)
    form.setFieldsValue({
      maDot: record.maDot,
      loai: record.loai,
      tieuDe: record.tieuDe,
      moTa: record.moTa ?? undefined,
      fileMauUrl: record.fileMauUrl ?? undefined,
      maBieuMau: record.maBieuMau ?? undefined,
      ngayBatDauNop: record.ngayBatDauNop ? dayjs(record.ngayBatDauNop) : null,
      hanNop: dayjs(record.hanNop),
      batBuoc: record.batBuoc,
    })
    setFormOpen(true)
  }

  const submit = async (values: LichFormValues) => {
    const payload = {
      maDot: values.maDot,
      loai: values.loai,
      tieuDe: values.tieuDe.trim(),
      moTa: values.moTa?.trim() || null,
      fileMauUrl: values.fileMauUrl?.trim() || null,
      maBieuMau: values.maBieuMau ?? null,
      ngayBatDauNop: toDateOnly(values.ngayBatDauNop ?? null),
      hanNop: toIso(values.hanNop),
      batBuoc: values.batBuoc,
    }
    setSaving(true)
    try {
      if (editing && caNhanMode) {
        await http.put(`/lich-bao-cao/ca-nhan/${editing.maLich}`, payload)
        message.success('Đã cập nhật lịch riêng')
      } else if (editing) {
        await http.put(`/lich-bao-cao/${editing.maLich}`, payload)
        message.success('Đã cập nhật lịch nộp')
      } else if (caNhanMode) {
        await http.post('/lich-bao-cao/ca-nhan', payload)
        message.success('Đã tạo lịch riêng cho nhóm của bạn')
      } else {
        await http.post('/lich-bao-cao', payload)
        message.success('Đã tạo lịch nộp báo cáo')
      }
      setFormOpen(false)
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const toggleLock = async (record: LichBaoCao) => {
    try {
      await http.patch(`/lich-bao-cao/${record.maLich}/khoa`, { daKhoa: !record.daKhoa })
      message.success(record.daKhoa ? 'Đã mở khóa lịch nộp' : 'Đã khóa lịch nộp')
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const remove = async (record: LichBaoCao) => {
    try {
      await http.del(`/lich-bao-cao/${record.maLich}`)
      message.success('Đã xóa lịch nộp')
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const removeCaNhan = async (record: LichBaoCao) => {
    try {
      await http.del(`/lich-bao-cao/ca-nhan/${record.maLich}`)
      message.success('Đã xóa lịch riêng')
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const laLichRiengCuaToi = (record: LichBaoCao) =>
    laGiangVien && Boolean(record.maGiangVien) && record.maGiangVien === user?.maGiangVien

  const columns: TableColumnsType<LichBaoCao> = [
    {
      title: 'Tiêu đề',
      dataIndex: 'tieuDe',
      render: (_, record) => {
        const bm = record.maBieuMau
          ? (bieuMaus.data ?? []).find((b) => b.maBieuMau === record.maBieuMau)
          : undefined
        return (
          <div>
            <div style={{ fontWeight: 600 }}>{record.tieuDe}</div>
            <div className="ojt-muted">
              {record.tenDot ?? record.maDot} · {record.soBaiNop} bài nộp
              {record.maGiangVien ? ` · Lịch riêng: ${record.tenGiangVien ?? ''}` : ' · Mốc chung'}
              {record.tenBieuMau ? ` · ${record.tenBieuMau}` : ''}
            </div>
            {bm?.coFile ? (
              <Button
                type="link"
                size="small"
                icon={<DownloadOutlined />}
                style={{ paddingLeft: 0 }}
                onClick={() => void taiBieuMauCuaLich(record)}
              >
                Tải biểu mẫu{bm.tenFile ? `: ${bm.tenFile}` : ''}
              </Button>
            ) : bm?.fileUrl ? (
              <a href={bm.fileUrl} target="_blank" rel="noreferrer">
                Mở biểu mẫu
              </a>
            ) : record.fileMauUrl ? (
              <a href={record.fileMauUrl} target="_blank" rel="noreferrer">
                Mở file mẫu
              </a>
            ) : null}
          </div>
        )
      },
    },
    {
      title: 'Loại',
      dataIndex: 'loai',
      width: 130,
      render: (value: string) => <StatusTag map={LOAI_LICH_BAO_CAO} value={value} />,
    },
    {
      title: 'Hạn nộp',
      dataIndex: 'hanNop',
      width: 180,
      render: (value: string) => (
        <span>
          {formatDateTime(value)}
          {dayjs(value).isBefore(dayjs()) ? (
            <Tag color="red" style={{ marginLeft: 6 }}>
              Quá hạn
            </Tag>
          ) : null}
        </span>
      ),
    },
    { title: 'Bắt buộc', dataIndex: 'batBuoc', width: 100, align: 'center', render: (v: boolean) => (v ? 'Có' : 'Không') },
    {
      title: 'Trạng thái',
      dataIndex: 'daKhoa',
      width: 120,
      render: (value: boolean) => <Tag color={value ? 'default' : 'green'}>{value ? 'Đã khóa' : 'Đang mở'}</Tag>,
    },
    ...(canManage || laGiangVien
      ? [
          {
            title: '',
            key: 'actions',
            width: 150,
            fixed: 'right' as const,
            render: (_: unknown, record: LichBaoCao) => {
              const lichRiengCuaToi = laLichRiengCuaToi(record) && !canManage
              return (
                <Space>
                  {canManage ? (
                    <>
                      <Button size="small" title="Sửa" icon={<EditOutlined />} onClick={() => openEdit(record)} />
                      <Button
                        size="small"
                        icon={record.daKhoa ? <UnlockOutlined /> : <LockOutlined />}
                        onClick={() => void toggleLock(record)}
                      />
                      <Popconfirm title="Xóa lịch nộp?" okText="Xóa" cancelText="Hủy" onConfirm={() => void remove(record)}>
                        <Button size="small" danger title="Xóa" icon={<DeleteOutlined />} />
                      </Popconfirm>
                    </>
                  ) : lichRiengCuaToi ? (
                    <>
                      <Button size="small" title="Sửa" icon={<EditOutlined />} onClick={() => openEdit(record, true)} />
                      <Popconfirm title="Xóa lịch riêng này?" okText="Xóa" cancelText="Hủy" onConfirm={() => void removeCaNhan(record)}>
                        <Button size="small" danger title="Xóa" icon={<DeleteOutlined />} />
                      </Popconfirm>
                    </>
                  ) : null}
                </Space>
              )
            },
          },
        ]
      : []),
  ]

  return (
    <div>
      <PageHeader
        title="Lịch nộp báo cáo"
        description="Trưởng bộ môn/Admin tạo mốc chung; giảng viên hướng dẫn tạo lịch riêng cho nhóm mình (không muộn hơn mốc chung)."
        actions={
          <Space wrap>
            <Button icon={<ReloadOutlined />} onClick={list.reload}>
              Làm mới
            </Button>
            {laGiangVien ? (
              <Button icon={<PlusOutlined />} onClick={openCreateCaNhan}>
                Tạo lịch cho nhóm của tôi
              </Button>
            ) : null}
            {canManage ? (
              <Button type="primary" icon={<PlusOutlined />} onClick={openCreate}>
                Tạo lịch nộp
              </Button>
            ) : null}
          </Space>
        }
      />

      <Card>
        <Row gutter={[12, 12]} style={{ marginBottom: 16 }}>
          <Col xs={24} sm={8} md={6}>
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
          <Col xs={12} sm={8} md={4}>
            <Select
              allowClear
              placeholder="Loại lịch"
              style={{ width: '100%' }}
              value={loai}
              onChange={setLoai}
              options={optionsOf(LOAI_LICH_BAO_CAO)}
            />
          </Col>
          <Col xs={12} sm={8} md={4}>
            <Select
              allowClear
              placeholder="Khóa"
              style={{ width: '100%' }}
              value={daKhoa}
              onChange={setDaKhoa}
              options={[
                { value: 'false', label: 'Đang mở' },
                { value: 'true', label: 'Đã khóa' },
              ]}
            />
          </Col>
        </Row>

        <DataTable
          list={list}
          columns={columns}
          rowKey="maLich"
          scrollX={1000}
          emptyText="Chưa có lịch nộp nào"
          renderMobileCard={(r) => {
            const lichRiengCuaToi = laLichRiengCuaToi(r) && !canManage
            const bm = r.maBieuMau ? (bieuMaus.data ?? []).find((b) => b.maBieuMau === r.maBieuMau) : undefined
            return (
              <div>
                <div style={{ fontWeight: 600 }}>{r.tieuDe}</div>
                <div className="ojt-muted">
                  {r.tenDot ?? r.maDot} · {r.soBaiNop} bài nộp
                  {r.maGiangVien ? ` · Lịch riêng: ${r.tenGiangVien ?? ''}` : ' · Mốc chung'}
                </div>
                <div>
                  Hạn: {formatDateTime(r.hanNop)}
                  {dayjs(r.hanNop).isBefore(dayjs()) ? <Tag color="red" style={{ marginLeft: 6 }}>Quá hạn</Tag> : null}
                </div>
                <Space wrap style={{ marginTop: 6 }}>
                  <StatusTag map={LOAI_LICH_BAO_CAO} value={r.loai} />
                  <Tag color={r.daKhoa ? 'default' : 'green'}>{r.daKhoa ? 'Đã khóa' : 'Đang mở'}</Tag>
                  <Tag>{r.batBuoc ? 'Bắt buộc' : 'Không bắt buộc'}</Tag>
                </Space>
                {bm?.coFile ? (
                  <div style={{ marginTop: 6 }}>
                    <Button type="link" size="small" icon={<DownloadOutlined />} style={{ paddingLeft: 0 }} onClick={() => void taiBieuMauCuaLich(r)}>
                      Tải biểu mẫu
                    </Button>
                  </div>
                ) : null}
                {canManage ? (
                  <Space wrap style={{ marginTop: 8 }}>
                    <Button size="small" icon={<EditOutlined />} onClick={() => openEdit(r)}>
                      Sửa
                    </Button>
                    <Button size="small" icon={r.daKhoa ? <UnlockOutlined /> : <LockOutlined />} onClick={() => void toggleLock(r)}>
                      {r.daKhoa ? 'Mở khóa' : 'Khóa'}
                    </Button>
                    <Popconfirm title="Xóa lịch nộp?" okText="Xóa" cancelText="Hủy" onConfirm={() => void remove(r)}>
                      <Button size="small" danger icon={<DeleteOutlined />}>
                        Xóa
                      </Button>
                    </Popconfirm>
                  </Space>
                ) : lichRiengCuaToi ? (
                  <Space wrap style={{ marginTop: 8 }}>
                    <Button size="small" icon={<EditOutlined />} onClick={() => openEdit(r, true)}>
                      Sửa
                    </Button>
                    <Popconfirm title="Xóa lịch riêng này?" okText="Xóa" cancelText="Hủy" onConfirm={() => void removeCaNhan(r)}>
                      <Button size="small" danger icon={<DeleteOutlined />}>
                        Xóa
                      </Button>
                    </Popconfirm>
                  </Space>
                ) : null}
              </div>
            )
          }}
        />
      </Card>

      <Modal
        open={formOpen}
        title={editing ? 'Cập nhật lịch nộp' : caNhanMode ? 'Tạo lịch cho nhóm của tôi' : 'Tạo lịch nộp báo cáo'}
        okText="Lưu"
        cancelText="Hủy"
        width="min(720px, calc(100vw - 32px))"
        confirmLoading={saving}
        onCancel={() => setFormOpen(false)}
        onOk={() => form.submit()}
        forceRender
      >
        <Form<LichFormValues> form={form} layout="vertical" onFinish={submit} onValuesChange={(changed) => khiDoiFormLich(changed as Partial<LichFormValues>)}>
          <Row gutter={12}>
            <Col xs={24} md={14}>
              <Form.Item name="maDot" label="Đợt thực tập" rules={[{ required: true, message: 'Chọn đợt.' }]}>
                <Select
                  disabled={Boolean(editing)}
                  options={(dots.data ?? []).map((item) => ({ value: item.maDot, label: item.tenDot }))}
                />
              </Form.Item>
            </Col>
            <Col xs={24} md={10}>
              <Form.Item name="loai" label="Loại lịch" rules={[{ required: true, message: 'Chọn loại.' }]}>
                <Select options={optionsOf(LOAI_LICH_BAO_CAO)} />
              </Form.Item>
            </Col>
          </Row>
          <Form.Item name="tieuDe" label="Tiêu đề" rules={[{ required: true, message: 'Nhập tiêu đề.' }, { max: 150 }]}>
            <Input maxLength={150} />
          </Form.Item>
          <Row gutter={12}>
            <Col xs={12} md={8}>
              <Form.Item name="ngayBatDauNop" label="Bắt đầu nhận bài">
                <DatePicker style={{ width: '100%' }} format="DD/MM/YYYY" />
              </Form.Item>
            </Col>
            <Col xs={12} md={8}>
              <Form.Item name="hanNop" label="Hạn nộp" rules={[{ required: true, message: 'Chọn hạn nộp.' }]}>
                <DatePicker showTime style={{ width: '100%' }} format="DD/MM/YYYY HH:mm" />
              </Form.Item>
            </Col>
            <Col xs={24} md={8}>
              <Form.Item name="batBuoc" label="Bắt buộc nộp" valuePropName="checked">
                <Switch />
              </Form.Item>
            </Col>
          </Row>
          <Form.Item name="moTa" label="Mô tả">
            <Input.TextArea rows={2} maxLength={500} showCount />
          </Form.Item>
          <Form.Item
            name="maBieuMau"
            label="Biểu mẫu"
            extra="Ưu tiên biểu mẫu riêng của đợt đã nhân bản; đổi loại lịch/đợt sẽ tự gợi ý biểu mẫu tương ứng (tải file tại mục Biểu mẫu nếu chưa có)."
          >
            <Select
              allowClear
              showSearch
              optionFilterProp="label"
              placeholder="Chọn biểu mẫu của đợt (nếu có)"
              options={optionsBieuMau.map((b) => ({
                value: b.maBieuMau,
                label: `${b.tenBieuMau}${b.tenMuc ? ` (${b.tenMuc})` : ''}`,
              }))}
            />
          </Form.Item>
          <Form.Item name="fileMauUrl" label="File mẫu (đường dẫn)">
            <Input placeholder="https://…" maxLength={255} />
          </Form.Item>
        </Form>
      </Modal>
    </div>
  )
}
