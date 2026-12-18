import {
  DeleteOutlined,
  DownloadOutlined,
  EditOutlined,
  InboxOutlined,
  PlusOutlined,
  ReloadOutlined,
  SwapOutlined,
  TeamOutlined,
} from '@ant-design/icons'
import {
  Alert,
  App as AntdApp,
  Button,
  Card,
  Checkbox,
  Col,
  DatePicker,
  Form,
  Input,
  InputNumber,
  Modal,
  Popconfirm,
  Row,
  Select,
  Space,
  Table,
  Tag,
  Tooltip,
  Upload,
  theme,
} from 'antd'
import type { TableColumnsType, UploadProps } from 'antd'
import dayjs from 'dayjs'
import { useState } from 'react'
import { useAuth } from '../auth/AuthContext'
import { DataTable } from '../components/DataTable'
import { PageHeader } from '../components/PageHeader'
import { QuanLyDangKyMonDrawer } from '../components/QuanLyDangKyMonDrawer'
import { StatusTag } from '../components/StatusTag'
import { LOAI_HOC_PHAN, LOAI_NGUOI_CHAM_OPTIONS, TRANG_THAI_DOT, meta, optionsOf } from '../constants/labels'
import {
  docFileDangKyMon,
  xuatKetQuaImportDangKyMon,
  type DongDangKyMonImport,
  type ImportDangKyMonKetQua,
  type KetQuaDocDangKyMonExcel,
} from '../lib/excelImportDangKyDot'
import { toDateOnly, toIso } from '../lib/format'
import { usePagedList } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { useHocPhanOptions } from '../lib/lookups'
import { R_QUAN_LY, R_TRUONG_BO_MON_ADMIN } from '../layout/navigation'
import type { PagedResult } from '../types/api'
import type { DotOjt, ThanhPhanDiem } from '../types/models'

interface ThanhPhanRow {
  tenThanhPhan: string
  loaiNguoiCham: string
  trongSo: number
}

const THANH_PHAN_MAC_DINH: ThanhPhanRow[] = [
  { tenThanhPhan: 'Doanh nghiệp chấm', loaiNguoiCham: 'DoanhNghiep', trongSo: 30 },
  { tenThanhPhan: 'Giảng viên hướng dẫn', loaiNguoiCham: 'GiangVienHD', trongSo: 70 },
]

interface DotFormValues {
  tenDot?: string
  hocKy: string
  namHoc: string
  thoiGian: [dayjs.Dayjs, dayjs.Dayjs]
  hanUngTuyen?: dayjs.Dayjs | null
  ngayChotDanhSach?: dayjs.Dayjs | null
  thoiGianThucTap?: [dayjs.Dayjs, dayjs.Dayjs] | null
  ngayCongBoDiem?: dayjs.Dayjs | null
  hanNopDiem?: dayjs.Dayjs | null
  trongSoDiemDoanhNghiep: number
  trongSoGiangVien: number
  ghiChu?: string
  /** Học phần của file đăng ký import kèm lúc tạo đợt (chỉ khi tạo mới). */
  maHocPhanDangKy?: string
  /** Học phần liên kết để tự sinh tên đợt khi TenDot trống (chỉ khi tạo mới). */
  maHocPhanLienKet?: string
  taoTaiKhoanDangKy: boolean
}

/** Quản lý đợt thực tập (P2.1): mọi vai trò xem, Trưởng bộ môn/admin tạo – sửa – đổi trạng thái; giáo vụ/admin nạp đăng ký học phần. */
export function DotOjtPage() {
  const { token } = theme.useToken()
  const { hasRole } = useAuth()
  const { message } = AntdApp.useApp()
  const canManage = hasRole(...R_TRUONG_BO_MON_ADMIN)
  const canDangKyHocPhan = hasRole(...R_QUAN_LY)

  const [trangThai, setTrangThai] = useState<string | undefined>(undefined)
  const [namHoc, setNamHoc] = useState('')
  const [tuKhoa, setTuKhoa] = useState('')
  const [thanhPhan, setThanhPhan] = useState<ThanhPhanRow[]>(THANH_PHAN_MAC_DINH)
  const tongTrongSo = thanhPhan.reduce((s, t) => s + (Number(t.trongSo) || 0), 0)

  const list = usePagedList<DotOjt>(
    (page, pageSize) =>
      http.get<PagedResult<DotOjt>>('/dot-ojt', {
        page,
        pageSize,
        trangThai,
        namHoc: namHoc || undefined,
        tuKhoa: tuKhoa || undefined,
      }),
    [trangThai, namHoc, tuKhoa],
  )

  const [editing, setEditing] = useState<DotOjt | null>(null)
  const [openForm, setOpenForm] = useState(false)
  const [saving, setSaving] = useState(false)
  const [statusTarget, setStatusTarget] = useState<DotOjt | null>(null)
  const [statusValue, setStatusValue] = useState<string | undefined>(undefined)
  const [dangKyTarget, setDangKyTarget] = useState<DotOjt | null>(null)
  const [form] = Form.useForm<DotFormValues>()

  // File Excel đăng ký học phần tải kèm khi tạo đợt (tùy chọn).
  const hocPhans = useHocPhanOptions(openForm)
  const [tepDangKy, setTepDangKy] = useState<{ ten: string; ketQua: KetQuaDocDangKyMonExcel } | null>(null)
  const [tepDangDoc, setTepDangDoc] = useState(false)
  const [dangKyDaGui, setDangKyDaGui] = useState<DongDangKyMonImport[]>([])
  const [ketQuaDangKy, setKetQuaDangKy] = useState<ImportDangKyMonKetQua | null>(null)
  const [dotVuaTao, setDotVuaTao] = useState<DotOjt | null>(null)

  const dongDangKyLoi = tepDangKy?.ketQua.dong.filter((dong) => dong.loi.length).length ?? 0
  const dongDangKyHopLe = (tepDangKy?.ketQua.dong.length ?? 0) - dongDangKyLoi

  // Lấy lại bản ghi mới nhất từ danh sách để số lượng đăng ký cập nhật sau khi import.
  const dangKyDot = dangKyTarget
    ? (list.items.find((dot) => dot.maDot === dangKyTarget.maDot) ?? dangKyTarget)
    : null

  const resetDangKyFile = () => {
    setTepDangKy(null)
    setDangKyDaGui([])
    setKetQuaDangKy(null)
    setDotVuaTao(null)
  }

  const openCreate = () => {
    setEditing(null)
    resetDangKyFile()
    setThanhPhan(THANH_PHAN_MAC_DINH)
    form.resetFields()
    form.setFieldsValue({
      trongSoDiemDoanhNghiep: 30,
      trongSoGiangVien: 70,
      thoiGian: [dayjs(), dayjs().add(5, 'month')],
      hanUngTuyen: dayjs().add(1, 'month'),
      ngayChotDanhSach: dayjs().add(1, 'month'),
      taoTaiKhoanDangKy: true,
    })
    setOpenForm(true)
  }

  const openEdit = (record: DotOjt) => {
    setEditing(record)
    resetDangKyFile()
    form.setFieldsValue({
      tenDot: record.tenDot,
      hocKy: record.hocKy,
      namHoc: record.namHoc,
      thoiGian: [dayjs(record.ngayBatDau), dayjs(record.ngayKetThuc)],
      hanUngTuyen: record.hanUngTuyen ? dayjs(record.hanUngTuyen) : null,
      ngayChotDanhSach: record.ngayChotDanhSach ? dayjs(record.ngayChotDanhSach) : null,
      thoiGianThucTap:
        record.ngayBatDauThucTap && record.ngayKetThucThucTap
          ? [dayjs(record.ngayBatDauThucTap), dayjs(record.ngayKetThucThucTap)]
          : undefined,
      ngayCongBoDiem: record.ngayCongBoDiem ? dayjs(record.ngayCongBoDiem) : null,
      hanNopDiem: record.hanNopDiem ? dayjs(record.hanNopDiem) : null,
      trongSoDiemDoanhNghiep: record.trongSoDiemDoanhNghiep,
      trongSoGiangVien: record.trongSoGiangVien,
      ghiChu: record.ghiChu ?? undefined,
    })
    setThanhPhan(THANH_PHAN_MAC_DINH)
    setOpenForm(true)
    // Tải cấu hình trọng số hiện tại của đợt để sửa (backend sẽ khóa 409 nếu đợt đã có điểm).
    void http
      .get<ThanhPhanDiem[]>(`/dot/${record.maDot}/thanh-phan-diem`)
      .then((items) => {
        if (items.length > 0) {
          setThanhPhan(
            items.map((item) => ({
              tenThanhPhan: item.tenThanhPhan,
              loaiNguoiCham: item.loaiNguoiCham,
              trongSo: item.trongSo,
            })),
          )
        }
      })
      .catch(() => undefined)
  }

  /**
   * Hạn ứng tuyển mặc định = ngày bắt đầu đợt + 1 tháng (đúng quy định).
   * Chỉ tự điền khi người dùng chưa chọn hoặc hạn cũ nằm ngoài khoảng hợp lệ.
   */
  const khiDoiGiaTri = (changed: Partial<DotFormValues>) => {
    if (!changed.thoiGian) return
    const [batDau, ketThuc] = changed.thoiGian
    if (!batDau || !ketThuc) return
    const hanMacDinh = batDau.add(1, 'month')
    const hanHienTai = form.getFieldValue('hanUngTuyen') as dayjs.Dayjs | null | undefined
    if (!hanHienTai || hanHienTai.isBefore(batDau, 'day') || hanHienTai.isAfter(hanMacDinh, 'day')) {
      form.setFieldValue('hanUngTuyen', hanMacDinh)
    }

    // Ngày chốt danh sách mặc định trùng hạn ứng tuyển; không ghi đè nếu người dùng đã chọn ngày hợp lệ.
    const ngayChot = form.getFieldValue('ngayChotDanhSach') as dayjs.Dayjs | null | undefined
    if (!ngayChot || ngayChot.isBefore(batDau, 'day')) {
      form.setFieldValue('ngayChotDanhSach', hanMacDinh)
    }
  }

  const submit = async (values: DotFormValues) => {
    if (tongTrongSo !== 100) {
      message.error(`Tổng trọng số các thành phần điểm phải bằng 100 (hiện tại ${tongTrongSo}).`)
      return
    }
    if (thanhPhan.some((t) => !t.tenThanhPhan.trim())) {
      message.error('Tên thành phần điểm không được để trống.')
      return
    }

    const danhSachThanhPhan = thanhPhan.map((t) => ({
      tenThanhPhan: t.tenThanhPhan.trim(),
      loaiNguoiCham: t.loaiNguoiCham,
      trongSo: Number(t.trongSo) || 0,
    }))

    const payload = {
      tenDot: (values.tenDot ?? '').trim(),
      maHocPhan: editing ? null : values.maHocPhanLienKet || null,
      hocKy: values.hocKy.trim(),
      namHoc: values.namHoc.trim(),
      ngayBatDau: toDateOnly(values.thoiGian[0]),
      ngayKetThuc: toDateOnly(values.thoiGian[1]),
      hanUngTuyen: toDateOnly(values.hanUngTuyen ?? null),
      ngayChotDanhSach: toDateOnly(values.ngayChotDanhSach ?? null),
      ngayBatDauThucTap: toDateOnly(values.thoiGianThucTap?.[0] ?? null),
      ngayKetThucThucTap: toDateOnly(values.thoiGianThucTap?.[1] ?? null),
      ngayCongBoDiem: toDateOnly(values.ngayCongBoDiem ?? null),
      hanNopDiem: values.hanNopDiem ? toIso(values.hanNopDiem) : null,
      trongSoDiemDoanhNghiep: values.trongSoDiemDoanhNghiep,
      trongSoGiangVien: values.trongSoGiangVien,
      ghiChu: values.ghiChu?.trim() || null,
      thanhPhanDiem: editing ? undefined : danhSachThanhPhan,
    }

    // Kiểm tra file đăng ký trước khi tạo đợt để không tạo đợt xong mới phát hiện lỗi.
    const coFileDangKy = !editing && tepDangKy !== null
    if (coFileDangKy) {
      if (tepDangKy!.ketQua.loiFile.length) {
        message.error('File đăng ký học phần đang có lỗi — xử lý xong mới lưu đợt.')
        return
      }
      if (!values.maHocPhanDangKy) {
        message.error('Chọn học phần cho file đăng ký sinh viên (HKDN hoặc TTTN).')
        return
      }
      if (!dongDangKyHopLe) {
        message.error('File đăng ký không có dòng hợp lệ nào để import.')
        return
      }
    }

    setSaving(true)
    try {
      let dotMoi: DotOjt | null = null
      if (editing) {
        await http.put(`/dot-ojt/${editing.maDot}`, payload)
        try {
          await http.put(`/dot/${editing.maDot}/thanh-phan-diem`, { thanhPhanDiem: danhSachThanhPhan })
        } catch {
          message.warning('Đã cập nhật đợt thực tập nhưng chưa sửa được trọng số (đợt đã có điểm).')
        }
        message.success('Đã cập nhật đợt thực tập')
      } else {
        dotMoi = await http.post<DotOjt>('/dot-ojt', payload)
        message.success('Đã tạo đợt thực tập')
      }
      setOpenForm(false)
      list.reload()

      // Import danh sách đăng ký ngay sau khi tạo đợt (nếu giáo vụ có tải file).
      if (coFileDangKy && dotMoi) {
        const dongGui = tepDangKy!.ketQua.dong.filter((dong) => !dong.loi.length)
        setDangKyDaGui(dongGui)
        setDotVuaTao(dotMoi)
        try {
          const data = await http.post<ImportDangKyMonKetQua>(
            `/dot-ojt/${dotMoi.maDot}/dang-ky/import`,
            {
              maHocPhan: values.maHocPhanDangKy,
              taoTaiKhoanThieu: values.taoTaiKhoanDangKy,
              tenFile: tepDangKy!.ten,
              danhSach: dongGui.map((dong) => ({
                dong: dong.dong,
                sheet: dong.sheet,
                maSoSinhVien: dong.maSoSinhVien,
                hoTen: dong.hoTen,
                lop: dong.lop || null,
                khoa: dong.khoa || null,
                nganhHoc: dong.nganhHoc || null,
                heDaoTao: dong.heDaoTao || null,
              })),
            },
            { timeout: 180_000 },
          )
          setKetQuaDangKy(data)
          message.success(
            `Đã import ${data.thanhCong} đăng ký học phần (${data.taiKhoanMoi} tài khoản mới).`,
          )
        } catch (err) {
          message.error(
            `Đợt đã tạo nhưng import đăng ký lỗi: ${toApiError(err).message}. Mở "Đăng ký học phần" để import lại.`,
          )
        }
        list.reload()
      }
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const chonFileDangKy: UploadProps['beforeUpload'] = async (file) => {
    if (!/\.(xlsx|xlsm)$/i.test(file.name)) {
      message.error('Chỉ hỗ trợ file Excel .xlsx (Excel 2007 trở lên).')
      return Upload.LIST_IGNORE
    }

    setTepDangDoc(true)
    try {
      const ketQua = await docFileDangKyMon(file)
      setTepDangKy({ ten: file.name, ketQua })
      setDangKyDaGui([])
      setKetQuaDangKy(null)
    } catch {
      setTepDangKy(null)
      message.error('Không đọc được file Excel. Kiểm tra lại định dạng file (.xlsx).')
    } finally {
      setTepDangDoc(false)
    }
    return Upload.LIST_IGNORE
  }

  const taiKetQuaDangKy = async () => {
    if (!tepDangKy || !ketQuaDangKy) return
    try {
      await xuatKetQuaImportDangKyMon(tepDangKy.ten, tepDangKy.ketQua.dong, dangKyDaGui, ketQuaDangKy)
    } catch {
      message.error('Không xuất được file kết quả.')
    }
  }

  const columnsDangKy: TableColumnsType<DongDangKyMonImport> = [
    { title: 'Dòng', dataIndex: 'dong', width: 60 },
    { title: 'MSSV', dataIndex: 'maSoSinhVien', width: 110 },
    { title: 'Họ tên', dataIndex: 'hoTen', width: 190 },
    { title: 'Lớp', dataIndex: 'lop', width: 100 },
    {
      title: 'Trạng thái',
      key: 'trangThai',
      width: 200,
      render: (_, dong) =>
        dong.loi.length ? (
          <Tooltip title={dong.loi.join(' ')}>
            <Tag color="red" style={{ whiteSpace: 'normal' }}>
              {dong.loi[0]}
            </Tag>
          </Tooltip>
        ) : (
          <Tag color="green">Hợp lệ</Tag>
        ),
    },
  ]

  const changeStatus = async () => {
    if (!statusTarget || !statusValue) return
    try {
      await http.patch(`/dot-ojt/${statusTarget.maDot}/trang-thai`, { trangThai: statusValue })
      message.success('Đã đổi trạng thái đợt thực tập')
      setStatusTarget(null)
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const remove = async (record: DotOjt) => {
    try {
      await http.del(`/dot-ojt/${record.maDot}`)
      message.success('Đã xóa đợt thực tập')
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const columns: TableColumnsType<DotOjt> = [
    {
      title: 'Tên đợt',
      dataIndex: 'tenDot',
      width: 240,
      render: (_, record) => (
        <div>
          <div style={{ fontWeight: 600 }}>{record.tenDot}</div>
          <div className="ojt-muted">
            {record.hocKy} · {record.namHoc} · {record.soBaiTuyenDung} bài tuyển dụng
          </div>
        </div>
      ),
    },
    {
      title: 'Thời gian đợt',
      key: 'thoiGian',
      width: 195,
      render: (_, record) => (
        <div>
          <div>
            {dayjs(record.ngayBatDau).format('DD/MM/YYYY')} → {dayjs(record.ngayKetThuc).format('DD/MM/YYYY')}
          </div>
          <div className="ojt-muted">
            Hạn ứng tuyển: {record.hanUngTuyen ? dayjs(record.hanUngTuyen).format('DD/MM/YYYY') : '—'}
          </div>
        </div>
      ),
    },
    {
      title: 'Trọng số DN/GV',
      key: 'trongSo',
      width: 105,
      render: (_, record) => `${record.trongSoDiemDoanhNghiep}% / ${record.trongSoGiangVien}%`,
    },
    {
      title: 'Đăng ký học phần',
      key: 'dangKy',
      width: 145,
      render: (_, record) => (
        <Space size={4} wrap>
          <Tooltip title="Học kỳ doanh nghiệp">
            <Tag color="blue">HKDN {record.soDangKyHocKyDoanhNghiep}</Tag>
          </Tooltip>
          <Tooltip title="Thực tập tốt nghiệp">
            <Tag color="purple">TTTN {record.soDangKyThucTapTotNghiep}</Tag>
          </Tooltip>
        </Space>
      ),
    },
    {
      title: 'Trạng thái',
      dataIndex: 'trangThai',
      width: 125,
      render: (value: string) => <StatusTag map={TRANG_THAI_DOT} value={value} />,
    },
    ...(canManage || canDangKyHocPhan
      ? [
          {
            title: '',
            key: 'actions',
            width: 165,
            fixed: 'right' as const,
            render: (_: unknown, record: DotOjt) => (
              <Space>
                {canDangKyHocPhan ? (
                  <Tooltip title="Đăng ký học phần">
                    <Button size="small" icon={<TeamOutlined />} onClick={() => setDangKyTarget(record)} />
                  </Tooltip>
                ) : null}
                {canManage ? (
                  <>
                    <Tooltip title="Sửa">
                      <Button size="small" icon={<EditOutlined />} onClick={() => openEdit(record)} />
                    </Tooltip>
                    <Tooltip title="Đổi trạng thái">
                      <Button
                        size="small"
                        icon={<SwapOutlined />}
                        onClick={() => {
                          setStatusTarget(record)
                          setStatusValue(undefined)
                        }}
                      />
                    </Tooltip>
                    <Popconfirm
                      title="Xóa đợt thực tập?"
                      description="Chỉ xóa được khi đợt đang Chuẩn bị và chưa có bài tuyển dụng."
                      okText="Xóa"
                      cancelText="Hủy"
                      onConfirm={() => void remove(record)}
                    >
                      <Button size="small" danger icon={<DeleteOutlined />} />
                    </Popconfirm>
                  </>
                ) : null}
              </Space>
            ),
          },
        ]
      : []),
  ]

  return (
    <div>
      <PageHeader
        title="Đợt thực tập"
        description="Quản lý các đợt thực tập tốt nghiệp, thời gian đăng ký và trọng số điểm."
        actions={
          <Space wrap>
            <Button icon={<ReloadOutlined />} onClick={list.reload}>
              Làm mới
            </Button>
            {canManage ? (
              <Button type="primary" icon={<PlusOutlined />} onClick={openCreate}>
                Tạo đợt
              </Button>
            ) : null}
          </Space>
        }
      />

      <Card>
        <Row gutter={[12, 12]} style={{ marginBottom: 16 }}>
          <Col xs={24} sm={8} md={6}>
            <Input.Search placeholder="Tên đợt, ghi chú…" allowClear onSearch={setTuKhoa} />
          </Col>
          <Col xs={12} sm={8} md={4}>
            <Input placeholder="Năm học (2025-2026)" allowClear onChange={(e) => setNamHoc(e.target.value)} />
          </Col>
          <Col xs={12} sm={8} md={4}>
            <Select
              allowClear
              placeholder="Trạng thái"
              style={{ width: '100%' }}
              value={trangThai}
              onChange={setTrangThai}
              options={optionsOf(TRANG_THAI_DOT)}
            />
          </Col>
        </Row>

        <DataTable list={list} columns={columns} rowKey="maDot" scrollX={975} emptyText="Chưa có đợt thực tập nào" />
      </Card>

      <Modal
        open={openForm}
        title={editing ? 'Cập nhật đợt thực tập' : 'Tạo đợt thực tập'}
        okText="Lưu"
        cancelText="Hủy"
        width="min(900px, calc(100vw - 32px))"
        confirmLoading={saving}
        onCancel={() => {
          setOpenForm(false)
          resetDangKyFile()
        }}
        onOk={() => form.submit()}
        forceRender
      >
        <Form<DotFormValues> form={form} layout="vertical" onFinish={submit} onValuesChange={khiDoiGiaTri}>
          <Row gutter={12}>
            <Col xs={24} md={16}>
              <Form.Item
                name="tenDot"
                label="Tên đợt"
                extra={editing ? undefined : 'Để trống sẽ tự sinh từ học phần liên kết + học kỳ + năm học.'}
              >
                <Input placeholder="Thực tập tốt nghiệp HK1 2025-2026" maxLength={100} />
              </Form.Item>
            </Col>
            <Col xs={12} md={4}>
              <Form.Item name="hocKy" label="Học kỳ" rules={[{ required: true, message: 'Nhập học kỳ.' }]}>
                <Input placeholder="HK1" />
              </Form.Item>
            </Col>
            <Col xs={12} md={4}>
              <Form.Item name="namHoc" label="Năm học" rules={[{ required: true, message: 'Nhập năm học.' }]}>
                <Input placeholder="2025-2026" />
              </Form.Item>
            </Col>
          </Row>

          {!editing ? (
            <Row gutter={12}>
              <Col xs={24} md={12}>
                <Form.Item
                  name="maHocPhanLienKet"
                  label="Học phần liên kết"
                  extra="Dùng để tự sinh tên đợt khi để trống tên đợt."
                >
                  <Select
                    allowClear
                    showSearch
                    optionFilterProp="label"
                    placeholder="Chọn học phần (HKDN/TTTN)"
                    options={(hocPhans.data ?? []).map((hp) => ({
                      value: hp.maHocPhan,
                      label: `${hp.tenHocPhan}${hp.khoaApDung ? ` ${hp.khoaApDung}` : ''} (${meta(LOAI_HOC_PHAN, hp.loaiMon).label})`,
                    }))}
                  />
                </Form.Item>
              </Col>
            </Row>
          ) : null}

          <Row gutter={12}>
            <Col xs={24}>
              <Form.Item name="thoiGian" label="Thời gian đợt" rules={[{ required: true, message: 'Chọn thời gian đợt.' }]}>
                <DatePicker.RangePicker style={{ width: '100%' }} format="DD/MM/YYYY" />
              </Form.Item>
            </Col>
            {/* Đợt 0: ẩn ô nhập thời gian thực tập tại DN (giữ field/API + giá trị cũ khi sửa đợt). */}
            <Form.Item name="thoiGianThucTap" hidden>
              <DatePicker.RangePicker format="DD/MM/YYYY" />
            </Form.Item>
          </Row>

          <Row gutter={12}>
            <Col xs={24} md={8}>
              <Form.Item
                name="hanUngTuyen"
                label="Hạn ứng tuyển"
                dependencies={['thoiGian']}
                extra="Mặc định bằng ngày bắt đầu đợt + 1 tháng."
                rules={[
                  ({ getFieldValue }) => ({
                    validator(_, value: dayjs.Dayjs | null | undefined) {
                      const thoiGian = getFieldValue('thoiGian') as [dayjs.Dayjs, dayjs.Dayjs] | undefined
                      if (!value || !thoiGian?.[0]) return Promise.resolve()
                      const batDau = thoiGian[0]
                      if (value.isBefore(batDau, 'day') || value.isAfter(batDau.add(1, 'month'), 'day')) {
                        return Promise.reject(new Error('Hạn ứng tuyển phải trong vòng 1 tháng kể từ ngày bắt đầu đợt.'))
                      }
                      return Promise.resolve()
                    },
                  }),
                ]}
              >
                <DatePicker style={{ width: '100%' }} format="DD/MM/YYYY" />
              </Form.Item>
            </Col>
            <Col xs={24} md={8}>
              <Form.Item
                name="ngayChotDanhSach"
                label="Ngày chốt danh sách"
                dependencies={['hanUngTuyen']}
                extra="Mặc định trùng hạn ứng tuyển."
                rules={[
                  ({ getFieldValue }) => ({
                    validator(_, value: dayjs.Dayjs | null | undefined) {
                      const han = getFieldValue('hanUngTuyen') as dayjs.Dayjs | null | undefined
                      if (!value || !han) return Promise.resolve()
                      if (value.isBefore(han, 'day')) {
                        return Promise.reject(new Error('Ngày chốt danh sách phải sau hoặc bằng hạn ứng tuyển.'))
                      }
                      return Promise.resolve()
                    },
                  }),
                ]}
              >
                <DatePicker style={{ width: '100%' }} format="DD/MM/YYYY" />
              </Form.Item>
            </Col>
            <Col xs={24} md={8}>
              <Form.Item
                name="hanNopDiem"
                label="Hạn nộp điểm"
                extra="Quá hạn này sẽ chặn nhập/chấm điểm (không chặn khóa công bố)."
              >
                <DatePicker showTime style={{ width: '100%' }} format="DD/MM/YYYY HH:mm" />
              </Form.Item>
            </Col>
            {/* Đợt 0: ẩn ô nhập ngày công bố điểm (giữ field/API + giá trị cũ khi sửa đợt). */}
            <Form.Item name="ngayCongBoDiem" hidden>
              <DatePicker format="DD/MM/YYYY" />
            </Form.Item>
          </Row>

          <Row gutter={12}>
            <Col xs={12} md={6}>
              <Form.Item
                name="trongSoDiemDoanhNghiep"
                label="Trọng số DN (%)"
                rules={[{ required: true, message: 'Nhập trọng số.' }]}
              >
                <InputNumber min={0} max={100} style={{ width: '100%' }} />
              </Form.Item>
            </Col>
            <Col xs={12} md={6}>
              <Form.Item
                name="trongSoGiangVien"
                label="Trọng số GV (%)"
                dependencies={['trongSoDiemDoanhNghiep']}
                rules={[
                  { required: true, message: 'Nhập trọng số.' },
                  ({ getFieldValue }) => ({
                    validator(_, value) {
                      const dn = Number(getFieldValue('trongSoDiemDoanhNghiep') ?? 0)
                      if (Number(value) + dn === 100) return Promise.resolve()
                      return Promise.reject(new Error('Tổng trọng số DN + GV phải bằng 100.'))
                    },
                  }),
                ]}
              >
                <InputNumber min={0} max={100} style={{ width: '100%' }} />
              </Form.Item>
            </Col>
            <Col xs={24} md={12}>
              <Form.Item name="ghiChu" label="Ghi chú">
                <Input placeholder="Ghi chú (tùy chọn)" maxLength={500} />
              </Form.Item>
            </Col>
          </Row>

          <Card
            size="small"
            title="Thành phần điểm của đợt"
            extra={
              <span style={{ color: tongTrongSo === 100 ? undefined : token.colorError, fontWeight: 600 }}>
                Tổng trọng số: {tongTrongSo}%
              </span>
            }
            style={{ marginBottom: 12, boxShadow: 'none' }}
          >
            {thanhPhan.map((row, index) => (
              <Row key={index} gutter={8} align="middle" style={{ marginBottom: 8 }}>
                <Col xs={24} md={11}>
                  <Input
                    value={row.tenThanhPhan}
                    placeholder="Tên thành phần (vd. Hội đồng)"
                    maxLength={150}
                    onChange={(e) =>
                      setThanhPhan((prev) => prev.map((r, i) => (i === index ? { ...r, tenThanhPhan: e.target.value } : r)))
                    }
                  />
                </Col>
                <Col xs={12} md={6}>
                  <Select
                    style={{ width: '100%' }}
                    value={row.loaiNguoiCham}
                    options={LOAI_NGUOI_CHAM_OPTIONS}
                    onChange={(value) =>
                      setThanhPhan((prev) => prev.map((r, i) => (i === index ? { ...r, loaiNguoiCham: value } : r)))
                    }
                  />
                </Col>
                <Col xs={8} md={4}>
                  <InputNumber
                    min={1}
                    max={100}
                    style={{ width: '100%' }}
                    value={row.trongSo}
                    addonAfter="%"
                    onChange={(value) =>
                      setThanhPhan((prev) =>
                        prev.map((r, i) => (i === index ? { ...r, trongSo: Number(value) || 0 } : r)),
                      )
                    }
                  />
                </Col>
                <Col xs={4} md={3}>
                  <Button
                    danger
                    size="small"
                    icon={<DeleteOutlined />}
                    disabled={thanhPhan.length <= 1}
                    onClick={() => setThanhPhan((prev) => prev.filter((_, i) => i !== index))}
                  />
                </Col>
              </Row>
            ))}
            <Button
              size="small"
              icon={<PlusOutlined />}
              onClick={() =>
                setThanhPhan((prev) => [...prev, { tenThanhPhan: '', loaiNguoiCham: 'HoiDong', trongSo: 0 }])
              }
            >
              Thêm thành phần
            </Button>
            {tongTrongSo !== 100 ? (
              <div style={{ color: token.colorError, marginTop: 8 }}>
                Tổng trọng số phải bằng 100% mới lưu được đợt.
              </div>
            ) : null}
          </Card>

          {!editing ? (
            <Card
              size="small"
              title="Danh sách sinh viên đăng ký học phần"
              extra={<span className="ojt-muted">Tùy chọn — import ngay khi tạo đợt</span>}
              style={{ marginTop: 4, boxShadow: 'none' }}
            >
              <Row gutter={12}>
                <Col xs={24} md={12}>
                  <Form.Item
                    name="maHocPhanDangKy"
                    label="Học phần của file đăng ký"
                    extra="Mỗi file chỉ chứa một học phần (HKDN hoặc TTTN)."
                  >
                    <Select
                      allowClear
                      showSearch
                      optionFilterProp="label"
                      placeholder="Chọn học phần"
                      loading={hocPhans.loading}
                      options={(hocPhans.data ?? []).map((hocPhan) => ({
                        value: hocPhan.maHocPhan,
                        label: `${hocPhan.tenHocPhan} (${meta(LOAI_HOC_PHAN, hocPhan.loaiMon).label})`,
                      }))}
                    />
                  </Form.Item>
                </Col>
                <Col xs={24} md={12}>
                  <Form.Item name="taoTaiKhoanDangKy" valuePropName="checked">
                    <Checkbox>Tự tạo tài khoản sinh viên chưa có (MSSV@sv.ute.udn.vn)</Checkbox>
                  </Form.Item>
                </Col>
              </Row>

              <Space wrap style={{ marginBottom: 8 }}>
                <Upload
                  accept=".xlsx,.xlsm"
                  maxCount={1}
                  showUploadList={false}
                  beforeUpload={chonFileDangKy}
                  disabled={tepDangDoc || saving}
                >
                  <Button icon={<InboxOutlined />} loading={tepDangDoc}>
                    Chọn file Excel đăng ký
                  </Button>
                </Upload>
                {tepDangKy ? <Tag color="blue">{tepDangKy.ten}</Tag> : null}
                {tepDangKy ? <Tag color="green">{dongDangKyHopLe} dòng hợp lệ</Tag> : null}
                {dongDangKyLoi > 0 ? <Tag color="red">{dongDangKyLoi} dòng lỗi (không gửi)</Tag> : null}
              </Space>

              {tepDangKy?.ketQua.loiFile.length ? (
                <Alert
                  type="error"
                  showIcon
                  message="File có lỗi"
                  description={
                    <ul style={{ margin: 0, paddingLeft: 18 }}>
                      {tepDangKy.ketQua.loiFile.map((loi) => (
                        <li key={loi}>{loi}</li>
                      ))}
                    </ul>
                  }
                />
              ) : null}

              {tepDangKy && !tepDangKy.ketQua.loiFile.length ? (
                <Table<DongDangKyMonImport>
                  size="small"
                  rowKey={(dong) => `${dong.sheet}-${dong.dong}`}
                  columns={columnsDangKy}
                  dataSource={tepDangKy.ketQua.dong}
                  pagination={false}
                  scroll={{ x: 640, y: 200 }}
                />
              ) : null}
            </Card>
          ) : null}
        </Form>
      </Modal>

      <Modal
        open={Boolean(ketQuaDangKy)}
        title={`Kết quả import đăng ký học phần${dotVuaTao ? ` — ${dotVuaTao.tenDot}` : ''}`}
        width={640}
        onCancel={() => {
          setKetQuaDangKy(null)
          resetDangKyFile()
        }}
        footer={
          <Space>
            <Button
              onClick={() => {
                setKetQuaDangKy(null)
                resetDangKyFile()
              }}
            >
              Đóng
            </Button>
            <Button icon={<DownloadOutlined />} onClick={() => void taiKetQuaDangKy()}>
              Tải kết quả
            </Button>
            <Button
              type="primary"
              onClick={() => {
                const dot = dotVuaTao
                setKetQuaDangKy(null)
                resetDangKyFile()
                if (dot) setDangKyTarget(dot)
              }}
            >
              Xem danh sách đăng ký
            </Button>
          </Space>
        }
      >
        {ketQuaDangKy ? (
          <>
            <Alert
              type={ketQuaDangKy.thatBai > 0 ? 'warning' : 'success'}
              showIcon
              message={`Import xong: ${ketQuaDangKy.thanhCong}/${ketQuaDangKy.tongSoDong} dòng thành công`}
              description={
                <Space wrap>
                  <Tag color="blue">{ketQuaDangKy.tenHocPhan}</Tag>
                  <Tag color="green">{ketQuaDangKy.thanhCong} thành công</Tag>
                  <Tag color="orange">{ketQuaDangKy.boQua} bỏ qua</Tag>
                  <Tag color="red">{ketQuaDangKy.thatBai} lỗi</Tag>
                  <Tag color="cyan">{ketQuaDangKy.taiKhoanMoi} tài khoản mới</Tag>
                </Space>
              }
            />

            {ketQuaDangKy.loi.length ? (
              <div style={{ marginTop: 16 }}>
                <strong>Chi tiết lỗi</strong>
                <ul style={{ maxHeight: 220, overflow: 'auto', margin: '8px 0 0', paddingLeft: 18 }}>
                  {ketQuaDangKy.loi.map((loi) => (
                    <li key={loi} style={{ color: token.colorError }}>
                      {loi}
                    </li>
                  ))}
                </ul>
              </div>
            ) : null}

            {ketQuaDangKy.daBoQua.length ? (
              <div style={{ marginTop: 16 }}>
                <strong>Dòng bỏ qua</strong>
                <ul style={{ maxHeight: 180, overflow: 'auto', margin: '8px 0 0', paddingLeft: 18 }}>
                  {ketQuaDangKy.daBoQua.map((loi) => (
                    <li key={loi} style={{ color: token.colorWarning }}>
                      {loi}
                    </li>
                  ))}
                </ul>
              </div>
            ) : null}
          </>
        ) : null}
      </Modal>

      <Modal
        open={Boolean(statusTarget)}
        title={`Đổi trạng thái: ${statusTarget?.tenDot ?? ''}`}
        okText="Cập nhật"
        cancelText="Hủy"
        onCancel={() => setStatusTarget(null)}
        onOk={() => void changeStatus()}
        okButtonProps={{ disabled: !statusValue }}
      >
        <Alert
          type="info"
          showIcon
          style={{ marginBottom: 16 }}
          message="Luồng trạng thái: Chuẩn bị → Đang diễn ra → Đã kết thúc → Đã khóa."
        />
        <Select
          style={{ width: '100%' }}
          placeholder="Chọn trạng thái mới"
          value={statusValue}
          onChange={setStatusValue}
          options={optionsOf(TRANG_THAI_DOT).filter((option) => option.value !== statusTarget?.trangThai)}
        />
      </Modal>

      <QuanLyDangKyMonDrawer
        open={Boolean(dangKyTarget)}
        dot={dangKyDot}
        onClose={() => setDangKyTarget(null)}
        onChanged={list.reload}
      />
    </div>
  )
}
