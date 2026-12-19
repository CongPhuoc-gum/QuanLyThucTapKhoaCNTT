import { DownloadOutlined, PlusOutlined, ReloadOutlined, UploadOutlined } from '@ant-design/icons'
import {
  Alert,
  App as AntdApp,
  Button,
  Card,
  Col,
  Form,
  Input,
  InputNumber,
  Modal,
  Row,
  Select,
  Space,
  Tag,
  Upload,
} from 'antd'
import type { UploadProps } from 'antd'
import type { TableColumnsType } from 'antd'
import { useState } from 'react'
import { useAuth } from '../auth/AuthContext'
import { DataTable } from '../components/DataTable'
import { PageHeader } from '../components/PageHeader'
import { StatusTag } from '../components/StatusTag'
import { TRANG_THAI_NOP, LOAI_LICH_BAO_CAO, optionsOf } from '../constants/labels'
import { taiFileApi } from '../lib/download'
import { formatDateTime } from '../lib/format'
import { useAsync, usePagedList } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { R } from '../layout/navigation'
import type { PagedResult } from '../types/api'
import type { BaiNop, BieuMau, LichBaoCao, PhienOjt } from '../types/models'

interface NopFormValues {
  maPhien: string
  maLich: string
  tenGocFile: string
  urlFile?: string
}

/** Bài nộp theo lịch (P3.5): mỗi lần nộp là một phiên bản, GV/mentor xem và chấm điểm. */
export function BaiNopPage() {
  const { hasRole, user } = useAuth()
  const { message } = AntdApp.useApp()

  const [maPhien, setMaPhien] = useState<string | undefined>(undefined)
  const [maLich, setMaLich] = useState<string | undefined>(undefined)
  const [trangThaiNop, setTrangThaiNop] = useState<string | undefined>(undefined)

  const [formOpen, setFormOpen] = useState(false)
  const [saving, setSaving] = useState(false)
  const [form] = Form.useForm<NopFormValues>()

  const [chamTarget, setChamTarget] = useState<BaiNop | null>(null)
  const [chamForm] = Form.useForm<{ diem: number; nhanXet?: string }>()

  const phiens = useAsync(() => http.get<PagedResult<PhienOjt>>('/phien-ojt', { page: 1, pageSize: 200 }).then((r) => r.items), [])
  const lichs = useAsync(() => http.get<PagedResult<LichBaoCao>>('/lich-bao-cao', { page: 1, pageSize: 200 }).then((r) => r.items), [])

  const list = usePagedList<BaiNop>(
    (page, pageSize) =>
      http.get<PagedResult<BaiNop>>('/bai-nop', { page, pageSize, maPhien, maLich, trangThaiNop }),
    [maPhien, maLich, trangThaiNop],
  )

  const laSinhVien = hasRole(R.SinhVien)
  const phienCuaToi = laSinhVien
    ? ((phiens.data ?? []).find((p) => p.laPhienChinh) ?? (phiens.data ?? [])[0] ?? null)
    : null
  const ownBaiNops = useAsync(async () => {
    if (!laSinhVien || !phienCuaToi) return [] as BaiNop[]
    const trang = await http.get<PagedResult<BaiNop>>('/bai-nop', {
      page: 1,
      pageSize: 200,
      maPhien: phienCuaToi.maPhien,
      laPhienBanHienTai: true,
    })
    return trang.items
  }, [laSinhVien, phienCuaToi?.maPhien])
  const bieuMausCuaDot = useAsync(async () => {
    if (!laSinhVien || !phienCuaToi?.maDot) return [] as BieuMau[]
    return http.get<BieuMau[]>('/bieu-mau', { maDot: phienCuaToi.maDot })
  }, [laSinhVien, phienCuaToi?.maDot])
  const lichCuaToi = phienCuaToi
    ? (lichs.data ?? [])
        .filter((l) => l.maDot === phienCuaToi.maDot)
        .sort((a, b) => a.hanNop.localeCompare(b.hanNop))
    : []

  const taiFileBaiNop = async (record: BaiNop) => {
    try {
      await taiFileApi(`/bai-nop/${record.maBaiNop}/file`, undefined, record.tenGocFile ?? 'bai-nop')
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const taiBieuMau = async (bm: BieuMau) => {
    try {
      await taiFileApi(`/bieu-mau/${bm.maBieuMau}/file`, undefined, bm.tenFile ?? 'bieu-mau')
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const moNopChoLich = (lich: LichBaoCao) => {
    if (!phienCuaToi) return
    form.resetFields()
    setFileDangChon(null)
    form.setFieldsValue({ maPhien: phienCuaToi.maPhien, maLich: lich.maLich })
    setFormOpen(true)
  }

  const [fileDangChon, setFileDangChon] = useState<File | null>(null)

  const chonFileNop: UploadProps['beforeUpload'] = (file) => {
    if (!/\.(pdf|doc|docx|png|jpe?g|zip)$/i.test(file.name)) {
      message.error('Chỉ chấp nhận file .pdf/.doc/.docx/.png/.jpg/.jpeg/.zip.')
      return Upload.LIST_IGNORE
    }
    if (file.size > 5 * 1024 * 1024) {
      message.error('File bài nộp tối đa 5 MB.')
      return Upload.LIST_IGNORE
    }
    setFileDangChon(file)
    form.setFieldValue('tenGocFile', file.name)
    return Upload.LIST_IGNORE
  }

  const submit = async (values: NopFormValues) => {
    setSaving(true)
    try {
      const daTao = await http.post<BaiNop>('/bai-nop', {
        maPhien: values.maPhien,
        maLich: values.maLich,
        tenGocFile: values.tenGocFile.trim(),
        urlFile: values.urlFile?.trim() || null,
      })
      if (fileDangChon) {
        try {
          const fd = new FormData()
          fd.append('file', fileDangChon)
          await http.post(`/bai-nop/${daTao.maBaiNop}/file`, fd)
        } catch (err) {
          message.warning(
            `Bài nộp đã ghi nhận nhưng tải file lên lỗi: ${toApiError(err).message}. Hãy nộp lại và chọn file đính kèm.`,
          )
          setFormOpen(false)
          setFileDangChon(null)
          list.reload()
          ownBaiNops.reload()
          return
        }
      }
      message.success('Đã nộp bài. Hệ thống tự ghi nhận đúng hạn / muộn.')
      setFormOpen(false)
      setFileDangChon(null)
      list.reload()
      ownBaiNops.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const submitCham = async (values: { diem: number; nhanXet?: string }) => {
    if (!chamTarget) return
    setSaving(true)
    try {
      await http.patch(`/bai-nop/${chamTarget.maBaiNop}/cham`, {
        diem: values.diem,
        nhanXet: values.nhanXet?.trim() || null,
      })
      message.success('Đã lưu điểm bài nộp')
      setChamTarget(null)
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const coTheCham =
    hasRole(R.GiangVien) ||
    (hasRole(R.NhanVienDN) &&
      (!user?.vaiTroNoiBo || user.vaiTroNoiBo === 'Mentor' || user.vaiTroNoiBo === 'CaHai'))

  const columns: TableColumnsType<BaiNop> = [
    {
      title: 'Bài nộp',
      dataIndex: 'tenGocFile',
      render: (_, record) => (
        <div>
          {record.coFile ? (
            <Button
              type="link"
              size="small"
              icon={<DownloadOutlined />}
              style={{ paddingLeft: 0, height: 'auto' }}
              onClick={() => void taiFileBaiNop(record)}
            >
              {record.tenGocFile}
            </Button>
          ) : record.urlFile ? (
            <a href={record.urlFile} target="_blank" rel="noreferrer">
              {record.tenGocFile}
            </a>
          ) : (
            record.tenGocFile
          )}
          <div className="ojt-muted">
            {record.tenLich ?? record.maLich}
            {record.loaiLich ? ` · ${LOAI_LICH_BAO_CAO[record.loaiLich]?.label ?? record.loaiLich}` : ''}
          </div>
        </div>
      ),
    },
    ...(hasRole(R.SinhVien)
      ? []
      : [
          {
            title: 'Sinh viên',
            key: 'sv',
            width: 150,
            render: (_: unknown, record: BaiNop) => (
              <div>
                <div>{record.hoTenSinhVien ?? '—'}</div>
                <div className="ojt-muted">{record.maSoSinhVien ?? ''}</div>
              </div>
            ),
          },
        ]),
    {
      title: 'Phiên bản',
      dataIndex: 'phienBan',
      width: 90,
      render: (value: number, record) => (
        <Space direction="vertical" size={0}>
          <Tag color={record.laPhienBanHienTai ? 'blue' : 'default'}>v{value}</Tag>
          {record.laPhienBanHienTai ? <span className="ojt-muted">hiện tại</span> : null}
        </Space>
      ),
    },
    { title: 'Ngày nộp', dataIndex: 'ngayNop', width: 140, render: (value: string) => formatDateTime(value) },
    {
      title: 'Nộp',
      dataIndex: 'trangThaiNop',
      width: 100,
      render: (value: string) => <StatusTag map={TRANG_THAI_NOP} value={value} />,
    },
    {
      title: 'Điểm',
      dataIndex: 'diem',
      width: 80,
      render: (value: number | null) => (value === null || value === undefined ? '—' : <Tag color="green">{value}/10</Tag>),
    },
    {
      title: 'Nhận xét',
      dataIndex: 'nhanXet',
      width: 180,
      render: (value: string | null) =>
        value ? (
          <span
            title={value}
            style={{ display: 'inline-block', maxWidth: 160, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}
          >
            {value}
          </span>
        ) : (
          '—'
        ),
    },
    ...(coTheCham
      ? [
          {
            title: '',
            key: 'actions',
            width: 100,
            fixed: 'right' as const,
            render: (_: unknown, record: BaiNop) => (
              <Button
                size="small"
                onClick={() => {
                  chamForm.setFieldsValue({ diem: record.diem ?? 8, nhanXet: record.nhanXet ?? undefined })
                  setChamTarget(record)
                }}
              >
                {record.diem === null || record.diem === undefined ? 'Chấm điểm' : 'Sửa điểm'}
              </Button>
            ),
          },
        ]
      : []),
  ]

  return (
    <div>
      <PageHeader
        title="Bài nộp"
        description="Sinh viên nộp báo cáo theo lịch; mỗi lần nộp tạo một phiên bản mới. Giảng viên/mentor xem và chấm điểm từng bài."
        actions={
          <Space wrap>
            <Button icon={<ReloadOutlined />} onClick={list.reload}>
              Làm mới
            </Button>
            {hasRole(R.SinhVien) ? (
              <Button
                type="primary"
                icon={<PlusOutlined />}
                disabled={!phiens.data?.length || !lichs.data?.length}
                onClick={() => {
                  form.resetFields()
                  setFileDangChon(null)
                  form.setFieldsValue({ maPhien: phiens.data?.[0]?.maPhien, maLich: lichs.data?.[0]?.maLich })
                  setFormOpen(true)
                }}
              >
                Nộp bài
              </Button>
            ) : null}
          </Space>
        }
      />

      {laSinhVien ? (
        <Card title="Việc nộp bài của tôi theo lịch" style={{ marginBottom: 16 }}>
          {!phienCuaToi ? (
            <Alert type="info" showIcon message="Bạn chưa được phân phiên thực tập — khi có phiên, các mốc nộp của đợt sẽ hiện tại đây." />
          ) : lichCuaToi.length === 0 ? (
            <div className="ojt-muted">Đợt hiện tại chưa có lịch nộp nào.</div>
          ) : (
            <Space direction="vertical" size={8} style={{ width: '100%' }}>
              {lichCuaToi.map((lich) => {
                const daNop = (ownBaiNops.data ?? []).find((b) => b.maLich === lich.maLich)
                const bm = lich.maBieuMau
                  ? (bieuMausCuaDot.data ?? []).find((b) => b.maBieuMau === lich.maBieuMau)
                  : undefined
                const quaHan = lich.hanNop < new Date().toISOString()
                return (
                  <div
                    key={lich.maLich}
                    style={{
                      display: 'flex',
                      flexWrap: 'wrap',
                      gap: 8,
                      alignItems: 'center',
                      justifyContent: 'space-between',
                      border: '1px solid #e6ebf3',
                      borderRadius: 8,
                      padding: '8px 12px',
                    }}
                  >
                    <div>
                      <div>
                        <b>{lich.tieuDe}</b>{' '}
                        <Tag>{LOAI_LICH_BAO_CAO[lich.loai]?.label ?? lich.loai}</Tag>
                        {lich.daKhoa ? <Tag color="red">Đã khóa</Tag> : null}
                        {daNop ? <Tag color="green">Đã nộp v{daNop.phienBan}</Tag> : null}
                      </div>
                      <div className="ojt-muted">
                        Hạn: {formatDateTime(lich.hanNop)}
                        {daNop
                          ? ` · Nộp ${formatDateTime(daNop.ngayNop)}${daNop.diem !== null && daNop.diem !== undefined ? ` · Điểm ${daNop.diem}/10` : ''}`
                          : quaHan
                            ? ' · Đã quá hạn, chưa nộp'
                            : ' · Chưa nộp'}
                      </div>
                    </div>
                    <Space wrap>
                      {bm?.coFile ? (
                        <Button size="small" icon={<DownloadOutlined />} onClick={() => void taiBieuMau(bm)}>
                          Tải biểu mẫu
                        </Button>
                      ) : lich.fileMauUrl ? (
                        <a href={lich.fileMauUrl} target="_blank" rel="noreferrer">
                          File mẫu
                        </a>
                      ) : null}
                      <Button
                        size="small"
                        type="primary"
                        disabled={lich.daKhoa}
                        onClick={() => moNopChoLich(lich)}
                      >
                        {daNop ? 'Nộp lại' : 'Nộp bài'}
                      </Button>
                    </Space>
                  </div>
                )
              })}
            </Space>
          )}
        </Card>
      ) : null}

      <Card>
        <Row gutter={[12, 12]} style={{ marginBottom: 16 }}>
          <Col xs={24} sm={12} md={7}>
            <Select
              allowClear
              showSearch
              optionFilterProp="label"
              placeholder="Phiên thực tập"
              style={{ width: '100%' }}
              value={maPhien}
              onChange={setMaPhien}
              loading={phiens.loading}
              options={(phiens.data ?? []).map((item) => ({
                value: item.maPhien,
                label: `${item.hoTenSinhVien ?? item.maSinhVien} — ${item.tenDoanhNghiep ?? ''}`,
              }))}
            />
          </Col>
          <Col xs={24} sm={12} md={7}>
            <Select
              allowClear
              showSearch
              optionFilterProp="label"
              placeholder="Lịch nộp"
              style={{ width: '100%' }}
              value={maLich}
              onChange={setMaLich}
              loading={lichs.loading}
              options={(lichs.data ?? []).map((item) => ({ value: item.maLich, label: item.tieuDe }))}
            />
          </Col>
          <Col xs={24} sm={12} md={5}>
            <Select
              allowClear
              placeholder="Trạng thái nộp"
              style={{ width: '100%' }}
              value={trangThaiNop}
              onChange={setTrangThaiNop}
              options={optionsOf(TRANG_THAI_NOP)}
            />
          </Col>
        </Row>

        <DataTable
          list={list}
          columns={columns}
          rowKey="maBaiNop"
          scrollX={1000}
          emptyText="Chưa có bài nộp nào"
          renderMobileCard={(r) => (
            <div>
              <div style={{ fontWeight: 600 }}>{r.tenGocFile ?? '—'}</div>
              <div className="ojt-muted">
                {r.tenLich ?? r.maLich} · v{r.phienBan}
                {r.laPhienBanHienTai ? ' · bản hiện tại' : ''}
              </div>
              <div>
                Nộp {formatDateTime(r.ngayNop)} · Điểm: {r.diem ?? '—'}
                {r.hoTenSinhVien ? ` · ${r.hoTenSinhVien}` : ''}
              </div>
              <Space wrap style={{ marginTop: 6 }}>
                <StatusTag map={TRANG_THAI_NOP} value={r.trangThaiNop} />
                {r.coFile ? (
                  <Button size="small" icon={<DownloadOutlined />} onClick={() => void taiFileBaiNop(r)}>
                    Tải file
                  </Button>
                ) : null}
                {coTheCham ? (
                  <Button
                    size="small"
                    type="primary"
                    onClick={() => {
                      chamForm.setFieldsValue({ diem: r.diem ?? 8, nhanXet: r.nhanXet ?? undefined })
                      setChamTarget(r)
                    }}
                  >
                    {r.diem === null || r.diem === undefined ? 'Chấm điểm' : 'Sửa điểm'}
                  </Button>
                ) : null}
              </Space>
            </div>
          )}
        />
      </Card>

      <Modal
        open={formOpen}
        title="Nộp bài theo lịch"
        okText="Nộp bài"
        cancelText="Hủy"
        confirmLoading={saving}
        onCancel={() => {
          setFormOpen(false)
          setFileDangChon(null)
        }}
        onOk={() => form.submit()}
        forceRender
      >
        <Form<NopFormValues> form={form} layout="vertical" onFinish={submit}>
          <Form.Item name="maPhien" label="Phiên thực tập" rules={[{ required: true, message: 'Chọn phiên.' }]}>
            <Select
              showSearch
              optionFilterProp="label"
              options={(phiens.data ?? []).map((item) => ({
                value: item.maPhien,
                label: `${item.hoTenSinhVien ?? item.maSinhVien} — ${item.tenDoanhNghiep ?? ''}`,
              }))}
            />
          </Form.Item>
          <Form.Item name="maLich" label="Lịch nộp" rules={[{ required: true, message: 'Chọn lịch nộp.' }]}>
            <Select
              showSearch
              optionFilterProp="label"
              options={(lichs.data ?? []).map((item) => ({
                value: item.maLich,
                label: `${item.tieuDe} (hạn ${formatDateTime(item.hanNop)})`,
              }))}
            />
          </Form.Item>
          <Form.Item
            label="File bài nộp"
            extra="Chọn file để tải thẳng lên hệ thống (tối đa 5 MB) — tên file sẽ tự điền bên dưới."
          >
            <Space wrap>
              <Upload accept=".pdf,.doc,.docx,.png,.jpg,.jpeg,.zip" maxCount={1} showUploadList={false} beforeUpload={chonFileNop}>
                <Button icon={<UploadOutlined />}>Chọn file đính kèm</Button>
              </Upload>
              {fileDangChon ? <Tag color="blue">{fileDangChon.name}</Tag> : null}
              {fileDangChon ? (
                <Button
                  size="small"
                  onClick={() => {
                    setFileDangChon(null)
                    form.setFieldValue('tenGocFile', undefined)
                  }}
                >
                  Bỏ chọn
                </Button>
              ) : null}
            </Space>
          </Form.Item>
          <Form.Item name="tenGocFile" label="Tên file" rules={[{ required: true, message: 'Nhập tên file hoặc chọn file đính kèm.' }, { max: 150 }]}>
            <Input placeholder="BaoCaoThucTap_NguyenVanA.pdf" maxLength={150} />
          </Form.Item>
          <Form.Item
            name="urlFile"
            label="Đường dẫn file ngoài (nếu không tải file lên)"
            extra="Chỉ điền khi bài nộp nằm ở kho ngoài (Google Drive…); để trống nếu đã chọn file đính kèm ở trên."
            rules={[{ max: 255 }]}
          >
            <Input placeholder="https://…" maxLength={255} />
          </Form.Item>
        </Form>
      </Modal>

      <Modal
        open={Boolean(chamTarget)}
        title={`Chấm điểm bài nộp: ${chamTarget?.tenGocFile ?? ''}`}
        okText="Lưu điểm"
        cancelText="Hủy"
        confirmLoading={saving}
        onCancel={() => setChamTarget(null)}
        onOk={() => chamForm.submit()}
        forceRender
      >
        <Form form={chamForm} layout="vertical" onFinish={submitCham} initialValues={{ diem: 8 }}>
          <Form.Item
            name="diem"
            label="Điểm (0–10)"
            rules={[{ required: true, message: 'Nhập điểm.' }]}
          >
            <InputNumber min={0} max={10} step={0.5} precision={2} style={{ width: '100%' }} />
          </Form.Item>
          <Form.Item name="nhanXet" label="Nhận xét">
            <Input.TextArea rows={3} maxLength={1000} showCount />
          </Form.Item>
        </Form>
      </Modal>
    </div>
  )
}
