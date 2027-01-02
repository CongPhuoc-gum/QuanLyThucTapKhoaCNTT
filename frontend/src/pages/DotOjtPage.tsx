import {
  DeleteOutlined,
  EditOutlined,
  FileExcelOutlined,
  PlusOutlined,
  ReloadOutlined,
  SwapOutlined,
  TeamOutlined,
  UploadOutlined,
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
  Descriptions,
  Select,
  Space,
  Steps,
  Table,
  Tag,
  Tooltip,
  Upload,
  theme,
} from 'antd'
import type { TableColumnsType, UploadProps } from 'antd'
import dayjs from 'dayjs'
import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { DataTable } from '../components/DataTable'
import { PageHeader } from '../components/PageHeader'
import { ImportDangKyDotModal } from '../components/ImportDangKyDotModal'
import { StatusTag } from '../components/StatusTag'
import { LOAI_HOC_PHAN, LOAI_NGUOI_CHAM_OPTIONS, TRANG_THAI_DOT, meta, optionsOf } from '../constants/labels'
import { docFileDanhMucQldt, type DongQldtDoc, type KetQuaDocQldt } from '../lib/excelImportQldt'
import { docFileMauRubric, taiFileMauRubricTrang, type KetQuaDocMauRubric } from '../lib/excelImportRubric'
import { formatDate, toDateOnly, toIso } from '../lib/format'
import { useAsync, usePagedList } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { useHocPhanOptions } from '../lib/lookups'
import { R_VAN_HANH, R_TRUONG_BO_MON_ADMIN } from '../layout/navigation'
import type { PagedResult } from '../types/api'
import type {
  BoRubric,
  DongBoQldtPreview,
  DongXemTruocQldt,
  DotOjt,
  HocPhan,
  ImportQldtKetQua,
  ThanhPhanDiem,
} from '../types/models'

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
  ngayCongBoDiem?: dayjs.Dayjs | null
  hanNopDiem?: dayjs.Dayjs | null
  ghiChu?: string
  /** Học phần liên kết: lấy học kỳ/năm học/ngày hiệu lực QLDT + tự sinh tên đợt (chỉ khi tạo mới). */
  maHocPhanLienKet?: string
  /** Nhân bản bộ biểu mẫu chuẩn thành bản riêng của đợt khi tạo mới. */
  kemBieuMauChuan?: boolean
}

/** Quản lý đợt thực tập (P2.1): mọi vai trò xem, Trưởng bộ môn/admin tạo – sửa – đổi trạng thái; giáo vụ/admin nạp đăng ký học phần. */
export function DotOjtPage() {
  const { token } = theme.useToken()
  const { hasRole } = useAuth()
  const { message } = AntdApp.useApp()
  const navigate = useNavigate()
  const canManage = hasRole(...R_TRUONG_BO_MON_ADMIN)
  const canDangKyHocPhan = hasRole(...R_VAN_HANH)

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
  const [buoc, setBuoc] = useState(0)
  const [tomTat, setTomTat] = useState<DotFormValues | null>(null)
  const [tomTatHocPhan, setTomTatHocPhan] = useState<HocPhan | null>(null)
  const [statusTarget, setStatusTarget] = useState<DotOjt | null>(null)
  const [statusValue, setStatusValue] = useState<string | undefined>(undefined)
  /** Đợt vừa tạo xong → tự mở hộp import Excel đăng ký học phần ngay. */
  const [dotDangImport, setDotDangImport] = useState<DotOjt | null>(null)
  /** Mẫu chấm điểm (rubric) import từ Excel khi tạo đợt — áp cho đợt mới sau khi lưu. */
  const [mauRubric, setMauRubric] = useState<KetQuaDocMauRubric | null>(null)
  /** Bộ rubric mẫu chuẩn (TBM tạo sẵn ở trang Bộ rubric) chọn gắn vào đợt lúc tạo — nhân bản sang đợt sau khi lưu. */
  const [mauRubricDnId, setMauRubricDnId] = useState<string | undefined>(undefined)
  const [mauRubricGvId, setMauRubricGvId] = useState<string | undefined>(undefined)
  const mauRubricChuan = useAsync(
    async () => {
      if (!openForm || editing) return [] as BoRubric[]
      const r = await http.get<PagedResult<BoRubric>>('/rubrics', {
        mauChuan: true,
        trangThai: 'DangHoatDong',
        page: 1,
        pageSize: 100,
      })
      return r.items
    },
    [openForm, editing],
  )
  const mauRubricOption = (b: BoRubric) => ({
    value: b.maBoRubric,
    label: `${b.tenBo} (${b.soTieuChi} tiêu chí · ${b.tongTrongSo}%)`,
  })
  const mauDnOptions = (mauRubricChuan.data ?? []).filter((b) => b.loai === 'DN').map(mauRubricOption)
  const mauGvOptions = (mauRubricChuan.data ?? []).filter((b) => b.loai === 'GV').map(mauRubricOption)
  const [form] = Form.useForm<DotFormValues>()

  const hocPhans = useHocPhanOptions()
  const maHocPhanWatch = Form.useWatch('maHocPhanLienKet', form)
  const thoiGianWatch = Form.useWatch('thoiGian', form)
  const hocPhanDaChon = (hocPhans.data ?? []).find((hp) => hp.maHocPhan === maHocPhanWatch) ?? null
  /** Chỉ học phần đã có mã QLDT mới được chọn để tạo đợt. */
  const qldtHocPhans = (hocPhans.data ?? []).filter((hp) => (hp.maQldt ?? '').trim())
  const tenDotTuSinh = hocPhanDaChon
    ? [hocPhanDaChon.tenHocPhan, hocPhanDaChon.khoaApDung, hocPhanDaChon.hocKy ?? form.getFieldValue('hocKy'), hocPhanDaChon.namHoc ?? form.getFieldValue('namHoc')]
        .filter((p) => p && String(p).trim())
        .join(' ')
        .slice(0, 100)
    : ''

  // Import danh mục lớp học phần từ QLDT (ngày hiệu lực theo mã QLDT).
  const [openQldt, setOpenQldt] = useState(false)
  const [tepQldt, setTepQldt] = useState<{ ten: string; ketQua: KetQuaDocQldt } | null>(null)
  const [qldtDangDoc, setQldtDangDoc] = useState(false)
  const [ketQuaQldt, setKetQuaQldt] = useState<ImportQldtKetQua | null>(null)
  const [previewQldt, setPreviewQldt] = useState<DongBoQldtPreview | null>(null)
  const [dangDongBoQldt, setDangDongBoQldt] = useState(false)
  const [loaiMonTaoMoi, setLoaiMonTaoMoi] = useState<string>('HocKyDoanhNghiep')

  const openCreate = () => {
    setEditing(null)
    setBuoc(0)
    setTomTat(null)
    setTomTatHocPhan(null)
    setMauRubric(null)
    setMauRubricDnId(undefined)
    setMauRubricGvId(undefined)
    setThanhPhan(THANH_PHAN_MAC_DINH)
    form.resetFields()
    form.setFieldsValue({
      thoiGian: [dayjs(), dayjs().add(5, 'month')],
      hanUngTuyen: dayjs().add(1, 'month'),
      ngayChotDanhSach: dayjs().add(1, 'month'),
      // Hạn nộp điểm tự tính: kết thúc (+5 tháng) + 1 tháng = bắt đầu + 6 tháng, cuối ngày.
      hanNopDiem: dayjs().add(6, 'month').endOf('day'),
      kemBieuMauChuan: true,
    })
    setOpenForm(true)
  }

  const openEdit = (record: DotOjt) => {
    setEditing(record)
    setBuoc(0)
    setTomTat(null)
    setTomTatHocPhan(null)
    form.setFieldsValue({
      tenDot: record.tenDot,
      hocKy: record.hocKy,
      namHoc: record.namHoc,
      thoiGian: [dayjs(record.ngayBatDau), dayjs(record.ngayKetThuc)],
      hanUngTuyen: record.hanUngTuyen ? dayjs(record.hanUngTuyen) : null,
      ngayChotDanhSach: record.ngayChotDanhSach ? dayjs(record.ngayChotDanhSach) : null,
      ngayCongBoDiem: record.ngayCongBoDiem ? dayjs(record.ngayCongBoDiem) : null,
      hanNopDiem: record.hanNopDiem ? dayjs(record.hanNopDiem) : null,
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
    // Chọn học phần liên kết: tự điền học kỳ/năm học + ngày bắt đầu theo ngày hiệu lực QLDT.
    if (changed.maHocPhanLienKet) {
      const hp = (hocPhans.data ?? []).find((h) => h.maHocPhan === changed.maHocPhanLienKet)
      if (hp) {
        // Ghi đè cả khi QLDT không có HK/NH (xoá giá trị cũ của học phần trước) — ô sẽ mở cho nhập tay.
        form.setFieldValue('hocKy', hp.hocKy ?? undefined)
        form.setFieldValue('namHoc', hp.namHoc ?? undefined)
        const batDau = hp.ngayHieuLuc ? dayjs(hp.ngayHieuLuc) : dayjs()
        form.setFieldsValue({
          thoiGian: [batDau, batDau.add(5, 'month')],
          hanUngTuyen: batDau.add(1, 'month'),
          ngayChotDanhSach: batDau.add(1, 'month'),
          hanNopDiem: batDau.add(6, 'month').endOf('day'),
        })
        return
      }
    }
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

    // Hạn nộp điểm luôn tự tính theo ngày kết thúc mới: kết thúc + 1 tháng (= bắt đầu + 6 tháng).
    form.setFieldValue('hanNopDiem', ketThuc.add(1, 'month').endOf('day'))
  }

  const submit = async (giaTriMount: DotFormValues) => {
    // onFinish chỉ trả field đang mount ở bước cuối; field các bước trước (đã unmount) bị thiếu
    // dù Form preserve → lấy toàn bộ từ store rồi phủ field đang mount (bỏ qua giá trị undefined).
    const values: DotFormValues = { ...(form.getFieldsValue(true) as DotFormValues) }
    for (const [k, val] of Object.entries(giaTriMount ?? {})) {
      if (val !== undefined) (values as unknown as Record<string, unknown>)[k] = val
    }
    if (!values.thoiGian?.[0] || !values.thoiGian?.[1]) {
      message.error('Thiếu thời gian đợt — quay lại bước 2 để chọn lại.')
      setBuoc(1)
      return
    }

    if (tongTrongSo !== 100) {
      message.error(`Tổng trọng số các thành phần điểm phải bằng 100 (hiện tại ${tongTrongSo}).`)
      return
    }
    if (thanhPhan.some((t) => !(t.tenThanhPhan ?? '').trim())) {
      message.error('Tên thành phần điểm không được để trống.')
      return
    }

    const danhSachThanhPhan = thanhPhan.map((t) => ({
      tenThanhPhan: (t.tenThanhPhan ?? '').trim(),
      loaiNguoiCham: t.loaiNguoiCham,
      trongSo: Number(t.trongSo) || 0,
    }))

    const payload = {
      tenDot: (values.tenDot ?? '').trim(),
      maHocPhan: editing ? null : values.maHocPhanLienKet || null,
      hocKy: (values.hocKy ?? '').trim(),
      namHoc: (values.namHoc ?? '').trim(),
      ngayBatDau: toDateOnly(values.thoiGian[0]),
      ngayKetThuc: toDateOnly(values.thoiGian[1]),
      hanUngTuyen: toDateOnly(values.hanUngTuyen ?? null),
      ngayChotDanhSach: toDateOnly(values.ngayChotDanhSach ?? null),
      ngayCongBoDiem: toDateOnly(values.ngayCongBoDiem ?? null),
      // Hạn nộp điểm cuối cùng: ngày kết thúc đợt + 1 tháng (cuối ngày) — không nhập tay.
      hanNopDiem: toIso(values.thoiGian[1].add(1, 'month').endOf('day')),
      // Trọng số snapshot DN/GV suy từ khối thành phần động như cũ (DN = tổng các thành phần DoanhNghiep).
      trongSoDiemDoanhNghiep: danhSachThanhPhan
        .filter((t) => t.loaiNguoiCham === 'DoanhNghiep')
        .reduce((s, t) => s + t.trongSo, 0),
      trongSoGiangVien: 100 - danhSachThanhPhan.filter((t) => t.loaiNguoiCham === 'DoanhNghiep').reduce((s, t) => s + t.trongSo, 0),
      ghiChu: values.ghiChu?.trim() || null,
      thanhPhanDiem: editing ? undefined : danhSachThanhPhan,
      kemBieuMauChuan: editing ? undefined : values.kemBieuMauChuan ?? true,
    }

    setSaving(true)
    try {
      if (editing) {
        await http.put(`/dot-ojt/${editing.maDot}`, payload)
        try {
          await http.put(`/dot/${editing.maDot}/thanh-phan-diem`, { thanhPhanDiem: danhSachThanhPhan })
        } catch {
          message.warning('Đã cập nhật đợt thực tập nhưng chưa sửa được trọng số (đợt đã có điểm).')
        }
        message.success('Đã cập nhật đợt thực tập')
      } else {
        const dotMoi = await http.post<DotOjt>('/dot-ojt', payload)
        message.success('Đã tạo đợt thực tập')
        // Gắn mẫu chấm điểm (rubric từ Excel) vào đợt vừa tạo để DN/GV chấm theo tiêu chí trên hệ thống.
        if (mauRubric && !mauRubric.loi.length && mauRubric.cacBo.length) {
          try {
            for (const bo of mauRubric.cacBo) {
              await http.post('/rubrics', {
                maDot: dotMoi.maDot,
                loai: bo.loai,
                tenBo: bo.tenBo,
                moTa: `Import từ file mẫu chấm điểm ${mauRubric.tenFile} (tổng ${bo.tongDiem} điểm)`,
                tieuChis: bo.tieuChis,
              })
            }
            message.success(`Đã áp ${mauRubric.cacBo.length} bộ rubric từ mẫu chấm điểm.`)
          } catch {
            message.warning('Đã tạo đợt nhưng chưa áp được mẫu chấm điểm — vào mục Bộ rubric để tạo lại.')
          }
          setMauRubric(null)
        } else {
          // Chọn bộ rubric mẫu chuẩn TBM tạo sẵn: nhân bản sang đợt mới để dùng chấm ngay.
          const cacMauChon = [mauRubricDnId, mauRubricGvId].filter(Boolean) as string[]
          if (cacMauChon.length) {
            try {
              for (const maMau of cacMauChon) {
                await http.post('/rubrics/nhan-ban', { maBoRubricNguon: maMau, maDotDich: dotMoi.maDot })
              }
              message.success(`Đã gắn ${cacMauChon.length} bộ rubric mẫu vào đợt.`)
            } catch {
              message.warning('Đã tạo đợt nhưng chưa gắn được bộ rubric mẫu — vào mục Bộ rubric để gắn lại.')
            }
          }
        }
        setMauRubricDnId(undefined)
        setMauRubricGvId(undefined)
        // Tạo xong đợt là import Excel đăng ký học phần luôn cho đợt mới.
        setDotDangImport(dotMoi)
      }
      setOpenForm(false)
      setBuoc(0)
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  /** Đọc file Excel mẫu chấm điểm (rubric) để xem trước rồi áp cho đợt mới sau khi lưu. */
  const chonFileMau: UploadProps['beforeUpload'] = async (file) => {
    if (!/\.(xlsx|xlsm)$/i.test(file.name)) {
      message.error('Chỉ hỗ trợ file Excel .xlsx (Excel 2007 trở lên).')
      return Upload.LIST_IGNORE
    }
    try {
      const ketQua = await docFileMauRubric(file)
      setMauRubric(ketQua)
      if (ketQua.loi.length) {
        message.error('File mẫu chấm điểm có lỗi — xem chi tiết bên dưới.')
      } else {
        message.success(`Đọc mẫu chấm điểm: ${ketQua.cacBo.length} bộ rubric.`)
      }
    } catch {
      setMauRubric(null)
      message.error('Không đọc được file Excel mẫu chấm điểm.')
    }
    return Upload.LIST_IGNORE
  }

  /** Đọc file Excel danh mục QLDT để xem trước trước khi import. */
  const chonFileQldt: UploadProps['beforeUpload'] = async (file) => {
    if (!/\.(xlsx|xlsm)$/i.test(file.name)) {
      message.error('Chỉ hỗ trợ file Excel .xlsx (Excel 2007 trở lên).')
      return Upload.LIST_IGNORE
    }
    setQldtDangDoc(true)
    try {
      const ketQua = await docFileDanhMucQldt(file)
      setTepQldt({ ten: file.name, ketQua })
      setKetQuaQldt(null)
    } catch {
      setTepQldt(null)
      message.error('Không đọc được file Excel. Kiểm tra lại định dạng file (.xlsx).')
    } finally {
      setQldtDangDoc(false)
    }
    return Upload.LIST_IGNORE
  }

  const importQldt = async () => {
    if (!tepQldt) return
    if (tepQldt.ketQua.loiFile.length) {
      message.error('File QLDT đang có lỗi — xử lý xong mới import.')
      return
    }
    const dongGui = tepQldt.ketQua.dong.filter((d) => !d.loi.length && d.maQldt)
    if (!dongGui.length) {
      message.error('File không có dòng hợp lệ nào để import.')
      return
    }
    setSaving(true)
    try {
      const data = await http.post<ImportQldtKetQua>('/hoc-phan/import-qltd', {
        danhSach: dongGui.map((d) => ({
          dong: d.dong,
          maQldt: d.maQldt,
          tenHocPhan: d.tenHocPhan || null,
          soTinChi: d.soTinChi,
          ngayHieuLuc: d.ngayHieuLuc,
        })),
      })
      setKetQuaQldt(data)
      message.success(`Đã cập nhật ${data.daCapNhat} học phần, tạo mới ${data.daTaoMoi}.`)
      hocPhans.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const xemTruocDongBoQldt = async () => {
    setDangDongBoQldt(true)
    try {
      const data = await http.post<DongBoQldtPreview>('/hoc-phan/dong-bo-qltd/xem-truoc')
      setPreviewQldt(data)
      setKetQuaQldt(null)
      message.info(
        `QLDT có ${data.tongDongQLDT} dòng; khớp danh mục ${data.soDongKhopDanhMuc} dòng, trong đó ${data.danhSach.filter((d) => d.seThayDoi).length} dòng sẽ thay đổi.`,
      )
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setDangDongBoQldt(false)
    }
  }

  const apDungDongBoQldt = async () => {
    if (!previewQldt) return
    const cacDongGui = previewQldt.danhSach
      .filter((d) => d.seThayDoi || d.taoMoi)
      .map((d, i) => ({
        dong: i + 1,
        maQldt: d.taoMoi ? d.maQldtQLDT : d.maQldt,
        tenHocPhan: d.tenHocPhanQLDT,
        soTinChi: d.soTinChiQLDT,
        ngayHieuLuc: d.ngayHieuLucQLDT,
        loaiMon: d.taoMoi ? loaiMonTaoMoi : undefined,
      }))
    if (cacDongGui.length === 0) {
      message.info('Không có dòng nào thay đổi so với danh mục hiện tại.')
      return
    }
    setDangDongBoQldt(true)
    try {
      const data = await http.post<ImportQldtKetQua>('/hoc-phan/dong-bo-qltd/ap-dung', { danhSach: cacDongGui })
      setKetQuaQldt(data)
      message.success(`Đã đồng bộ QLDT: cập nhật ${data.daCapNhat} học phần.`)
      hocPhans.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setDangDongBoQldt(false)
    }
  }

  const cotXemTruocQldt: TableColumnsType<DongXemTruocQldt> = [
    { title: 'Mã QLDT', dataIndex: 'maQldt', width: 110 },
    {
      title: 'Tên học phần (QLDT)',
      dataIndex: 'tenHocPhanQLDT',
      width: 230,
      render: (v: string | null) => v ?? '—',
    },
    {
      title: 'Ngày hiệu lực QLDT',
      dataIndex: 'ngayHieuLucQLDT',
      width: 150,
      render: (v: string | null) => (v ? formatDate(v) : '—'),
    },
    {
      title: 'Đang có trong hệ thống',
      key: 'hienTai',
      width: 230,
      render: (_, r) => (
        <span>
          {r.tenHocPhanHienTai ?? '—'}
          {r.ngayHieuLucHienTai ? ` · ${formatDate(r.ngayHieuLucHienTai)}` : ''}
        </span>
      ),
    },
    {
      title: 'Thay đổi',
      key: 'thayDoi',
      width: 250,
      render: (_, r) =>
        r.taoMoi ? (
          <Tag color="orange">Tạo mới</Tag>
        ) : r.cacThayDoi.length > 0 ? (
          <div>
            {r.cacThayDoi.map((m) => (
              <div key={m}>{m}</div>
            ))}
          </div>
        ) : (
          <Tag>Không đổi</Tag>
        ),
    },
  ]

  const columnsQldt: TableColumnsType<DongQldtDoc> = [
    { title: 'Dòng', dataIndex: 'dong', width: 60 },
    { title: 'Mã HP (QLDT)', dataIndex: 'maQldt', width: 120 },
    { title: 'Tên học phần', dataIndex: 'tenHocPhan', width: 240 },
    {
      title: 'Số TC',
      dataIndex: 'soTinChi',
      width: 80,
      render: (v: number | null) => v ?? '—',
    },
    {
      title: 'Ngày hiệu lực',
      dataIndex: 'ngayHieuLuc',
      width: 120,
      render: (v: string | null) => (v ? formatDate(v) : '—'),
    },
    {
      title: 'Trạng thái',
      key: 'trangThai',
      width: 210,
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
      title: 'Học phần QLDT',
      key: 'hocPhanQldt',
      width: 210,
      render: (_, record) =>
        record.tenHocPhan ? (
          <div>
            <div style={{ fontWeight: 600 }}>{record.tenHocPhan}</div>
            <div className="ojt-muted">
              {record.maQldt ? `Mã QLDT ${record.maQldt}` : 'Chưa có mã QLDT'}
              {record.loaiMon ? ` · ${meta(LOAI_HOC_PHAN, record.loaiMon).label}` : ''}
            </div>
          </div>
        ) : (
          <Tag>Chưa gắn học phần</Tag>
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
          <div className="ojt-muted">
            Hạn nộp điểm:{' '}
            {record.hanNopDiem
              ? dayjs(record.hanNopDiem).format('DD/MM/YYYY')
              : dayjs(record.ngayKetThuc).add(1, 'month').format('DD/MM/YYYY')}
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
                    <Button size="small" icon={<TeamOutlined />} onClick={() => navigate(`/dot-ojt/${record.maDot}/dang-ky-mon`)} />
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
                    {record.trangThai === 'ChuanBi' && (record.soBaiTuyenDung ?? 0) === 0 ? (
                      <Popconfirm
                        title="Xóa đợt thực tập?"
                        description="Chỉ xóa được khi đợt đang Chuẩn bị và chưa có bài tuyển dụng."
                        okText="Xóa"
                        cancelText="Hủy"
                        onConfirm={() => void remove(record)}
                      >
                        <Button size="small" danger title="Xóa" icon={<DeleteOutlined />} />
                      </Popconfirm>
                    ) : null}
                  </>
                ) : null}
              </Space>
            ),
          },
        ]
      : []),
  ]

  const quaBuocTiep = async () => {
    const cacTruongTheoBuoc: Record<number, (keyof DotFormValues)[]> = {
      0: ['tenDot', 'hocKy', 'namHoc', 'maHocPhanLienKet'],
      1: ['thoiGian', 'hanUngTuyen', 'ngayChotDanhSach'],
    }
    try {
      await form.validateFields(cacTruongTheoBuoc[buoc] ?? [])
      if (buoc === 0) setTomTatHocPhan(hocPhanDaChon)
      if (buoc === 1) setTomTat(form.getFieldsValue(true) as DotFormValues)
      setBuoc(buoc + 1)
    } catch {
      // Lỗi validate hiển thị ngay tại ô nhập.
    }
  }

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
            {canManage || canDangKyHocPhan ? (
              <Button
                icon={<FileExcelOutlined />}
                onClick={() => {
                  setOpenQldt(true)
                  setTepQldt(null)
                  setKetQuaQldt(null)
                  setPreviewQldt(null)
                }}
              >
                Import danh mục QLDT
              </Button>
            ) : null}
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

        <DataTable
          list={list}
          columns={columns}
          rowKey="maDot"
          scrollX={975}
          emptyText="Chưa có đợt thực tập nào"
          renderMobileCard={(r) => (
            <div>
              <div style={{ fontWeight: 600 }}>{r.tenDot}</div>
              <div className="ojt-muted">
                {r.hocKy} · {r.namHoc} · {r.soBaiTuyenDung} bài tuyển dụng
              </div>
              <div>
                {dayjs(r.ngayBatDau).format('DD/MM/YYYY')} → {dayjs(r.ngayKetThuc).format('DD/MM/YYYY')} · DN{' '}
                {r.trongSoDiemDoanhNghiep}% / GV {r.trongSoGiangVien}%
              </div>
              <div>Hạn ứng tuyển: {r.hanUngTuyen ? dayjs(r.hanUngTuyen).format('DD/MM/YYYY') : '—'}</div>
              <div style={{ marginTop: 6 }}>
                <Space wrap>
                  <Tag color="blue">HKDN {r.soDangKyHocKyDoanhNghiep}</Tag>
                  <Tag color="purple">TTTN {r.soDangKyThucTapTotNghiep}</Tag>
                  <StatusTag map={TRANG_THAI_DOT} value={r.trangThai} />
                </Space>
              </div>
              {canManage || canDangKyHocPhan ? (
                <Space wrap style={{ marginTop: 8 }}>
                  {canDangKyHocPhan ? (
                    <Button size="small" icon={<TeamOutlined />} onClick={() => navigate(`/dot-ojt/${r.maDot}/dang-ky-mon`)}>
                      Đăng ký học phần
                    </Button>
                  ) : null}
                  {canManage ? (
                    <>
                      <Button size="small" icon={<EditOutlined />} onClick={() => openEdit(r)}>
                        Sửa
                      </Button>
                      <Button
                        size="small"
                        icon={<SwapOutlined />}
                        onClick={() => {
                          setStatusTarget(r)
                          setStatusValue(undefined)
                        }}
                      >
                        Đổi trạng thái
                      </Button>
                    </>
                  ) : null}
                </Space>
              ) : null}
            </div>
          )}
        />
      </Card>

      <Modal
        open={openForm}
        title={editing ? 'Cập nhật đợt thực tập' : 'Tạo đợt thực tập'}
        width="min(900px, calc(100vw - 32px))"
        confirmLoading={saving}
        onCancel={() => {
          setOpenForm(false)
          setBuoc(0)
        }}
        forceRender
        footer={
          <Space>
            <Button
              onClick={() => {
                setOpenForm(false)
                setBuoc(0)
              }}
            >
              Hủy
            </Button>
            {buoc > 0 ? <Button onClick={() => setBuoc(buoc - 1)}>Quay lại</Button> : null}
            {buoc < 2 ? (
              <Button type="primary" onClick={() => void quaBuocTiep()}>
                Tiếp tục
              </Button>
            ) : (
              <Button type="primary" loading={saving} onClick={() => form.submit()}>
                {editing ? 'Cập nhật đợt' : 'Tạo đợt'}
              </Button>
            )}
          </Space>
        }
      >
        <Steps
          current={buoc}
          style={{ marginBottom: 16 }}
          items={[
            { title: 'Học phần & tên đợt' },
            { title: 'Mốc thời gian' },
            { title: 'Trọng số & xác nhận' },
          ]}
        />
        <Form<DotFormValues>
          form={form}
          layout="vertical"
          preserve
          onFinish={submit}
          onValuesChange={khiDoiGiaTri}
          onFinishFailed={({ errorFields }) => {
            // Lỗi validate ở bước trước không hiện tại bước cuối → nhảy về bước chứa lỗi và báo rõ, tránh cảm giác "bấm không chạy".
            const cacTen = errorFields.flatMap((e) => e.name.map(String))
            if (cacTen.some((n) => ['tenDot', 'hocKy', 'namHoc', 'maHocPhanLienKet'].includes(n))) setBuoc(0)
            else if (cacTen.some((n) => ['thoiGian', 'hanUngTuyen', 'ngayChotDanhSach', 'hanNopDiem', 'ngayCongBoDiem'].includes(n))) setBuoc(1)
            message.error('Chưa lưu được đợt — kiểm tra lại các trường được đánh dấu.')
          }}
        >
          {buoc === 0 ? (
          <>
          {!editing ? (
            <Row gutter={12}>
              <Col xs={24}>
                <Form.Item
                  name="maHocPhanLienKet"
                  label="Học phần (Danh mục QLDT kỳ này)"
                  extra="Chỉ lấy các học phần đã có trong Danh mục học phần QLDT kỳ này (có Mã QLDT). File Excel import đăng ký sau này bắt buộc có đúng mã này."
                  rules={[{ required: true, message: 'Chọn học phần từ QLDT.' }]}
                >
                  <Select
                    allowClear
                    showSearch
                    optionFilterProp="label"
                    placeholder="Chọn học phần từ danh mục QLDT"
                    loading={hocPhans.loading}
                    options={qldtHocPhans.map((hp) => ({
                      value: hp.maHocPhan,
                      label: `${hp.tenHocPhan} · Mã QLDT ${hp.maQldt} (${meta(LOAI_HOC_PHAN, hp.loaiMon).label})`,
                    }))}
                  />
                </Form.Item>
              </Col>
            </Row>
          ) : null}

          <Row gutter={12}>
            <Col xs={24} md={16}>
              <Form.Item name="tenDot" label="Tên đợt">
                <Input placeholder={tenDotTuSinh || 'Thực tập tốt nghiệp HK1 2025-2026'} maxLength={100} />
              </Form.Item>
            </Col>
            <Col xs={12} md={4}>
              <Form.Item name="hocKy" label="Học kỳ" rules={[{ required: true, message: 'Nhập học kỳ.' }]}>
                <Input placeholder="HK1" disabled={!editing && Boolean(hocPhanDaChon?.hocKy)} />
              </Form.Item>
            </Col>
            <Col xs={12} md={4}>
              <Form.Item name="namHoc" label="Năm học" rules={[{ required: true, message: 'Nhập năm học.' }]}>
                <Input placeholder="2025-2026" disabled={!editing && Boolean(hocPhanDaChon?.namHoc)} />
              </Form.Item>
            </Col>
          </Row>

          {!editing && hocPhanDaChon ? (
            <Descriptions
              bordered
              size="small"
              column={{ xs: 1, sm: 2 }}
              style={{ marginBottom: 12 }}
              items={[
                { key: 'tenDot', label: 'Tên đợt', children: tenDotTuSinh || '—' },
                { key: 'maQldt', label: 'Mã QLDT', children: hocPhanDaChon.maQldt ?? '—' },
                { key: 'maCtdt', label: 'Mã CTĐT', children: hocPhanDaChon.maCtdt ?? '—' },
                { key: 'loai', label: 'Loại học phần', children: meta(LOAI_HOC_PHAN, hocPhanDaChon.loaiMon).label },
                { key: 'tinChi', label: 'Số tín chỉ', children: hocPhanDaChon.soTinChi ?? '—' },
                { key: 'hocKy', label: 'Học kỳ', children: hocPhanDaChon.hocKy ?? '—' },
                { key: 'namHoc', label: 'Năm học', children: hocPhanDaChon.namHoc ?? '—' },
                {
                  key: 'hieuLuc',
                  label: 'Ngày hiệu lực (QLDT)',
                  children: hocPhanDaChon.ngayHieuLuc ? formatDate(hocPhanDaChon.ngayHieuLuc) : '—',
                },
                { key: 'khoa', label: 'Khoa áp dụng', children: hocPhanDaChon.khoaApDung ?? '—' },
              ]}
            />
          ) : null}
          </>
          ) : null}

          {buoc === 1 ? (
          <>
          <Row gutter={12}>
            <Col xs={24} md={12}>
              <Form.Item
                name="thoiGian"
                label="Thời gian đợt (học phần)"
                rules={[{ required: true, message: 'Chọn thời gian đợt.' }]}
              >
                <DatePicker.RangePicker style={{ width: '100%' }} format="DD/MM/YYYY" />
              </Form.Item>
            </Col>
          </Row>

          <Row gutter={12}>
            <Col xs={24} md={8}>
              <Form.Item
                name="hanUngTuyen"
                label="Hạn ứng tuyển"
                dependencies={['thoiGian']}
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
              <Form.Item label="Hạn nộp điểm (tự tính)">
                <div
                  style={{
                    border: `1px solid ${token.colorBorder}`,
                    borderRadius: token.borderRadius,
                    padding: '4px 11px',
                    background: token.colorFillTertiary,
                    minHeight: 32,
                    display: 'flex',
                    alignItems: 'center',
                  }}
                >
                  {thoiGianWatch?.[1]
                    ? `${thoiGianWatch[1].add(1, 'month').format('DD/MM/YYYY')} (cuối ngày)`
                    : '—'}
                </div>
              </Form.Item>
              {/* Giá trị tự tính, đồng bộ qua khiDoiGiaTri/openCreate/openEdit; submit tính trực tiếp từ thoiGian. */}
              <Form.Item name="hanNopDiem" hidden>
                <DatePicker showTime format="DD/MM/YYYY HH:mm" />
              </Form.Item>
            </Col>
            {/* Đợt 0: ẩn ô nhập ngày công bố điểm (giữ field/API + giá trị cũ khi sửa đợt). */}
            <Form.Item name="ngayCongBoDiem" hidden>
              <DatePicker format="DD/MM/YYYY" />
            </Form.Item>
          </Row>

          </>
          ) : null}

          {buoc === 2 ? (
          <>
          <Form.Item name="ghiChu" label="Ghi chú">
            <Input placeholder="Ghi chú (tùy chọn)" maxLength={500} />
          </Form.Item>
          {!editing ? (
            <Form.Item name="kemBieuMauChuan" valuePropName="checked">
              <Checkbox>
                Nhân bản bộ biểu mẫu chuẩn của mục học phần (PL.04–PL.07, BM.05…) thành biểu mẫu riêng của đợt này
              </Checkbox>
            </Form.Item>
          ) : null}
          {tomTat ? (
            <Descriptions
              bordered
              size="small"
              column={{ xs: 1, sm: 2 }}
              style={{ marginBottom: 12 }}
              title="Rà soát trước khi lưu"
              items={[
                {
                  key: 'hocPhan',
                  label: 'Học phần liên kết',
                  children: hocPhanDaChon ?? tomTatHocPhan
                    ? `${(hocPhanDaChon ?? tomTatHocPhan)!.tenHocPhan} (${meta(LOAI_HOC_PHAN, (hocPhanDaChon ?? tomTatHocPhan)!.loaiMon).label})`
                    : 'Không chọn',
                },
                {
                  key: 'tenDot',
                  label: 'Tên đợt',
                  children:
                    (tomTat.tenDot ?? '').trim() ||
                    tenDotTuSinh ||
                    (tomTatHocPhan
                      ? [tomTatHocPhan.tenHocPhan, tomTatHocPhan.khoaApDung, tomTat.hocKy, tomTat.namHoc]
                          .filter((p) => p && String(p).trim())
                          .join(' ')
                          .slice(0, 100)
                      : '') ||
                    `Đợt ${tomTat.hocKy ?? ''} ${tomTat.namHoc ?? ''}`.trim(),
                },
                { key: 'hocKy', label: 'Học kỳ / Năm học', children: `${tomTat.hocKy ?? '—'} · ${tomTat.namHoc ?? '—'}` },
                {
                  key: 'thoiGian',
                  label: 'Thời gian đợt',
                  children: tomTat.thoiGian?.[0]
                    ? `${dayjs(tomTat.thoiGian[0]).format('DD/MM/YYYY')} → ${dayjs(tomTat.thoiGian[1]).format('DD/MM/YYYY')}`
                    : '—',
                },
                {
                  key: 'hanUngTuyen',
                  label: 'Hạn ứng tuyển',
                  children: tomTat.hanUngTuyen ? dayjs(tomTat.hanUngTuyen).format('DD/MM/YYYY') : '—',
                },
                {
                  key: 'chotDanhSach',
                  label: 'Ngày chốt danh sách',
                  children: tomTat.ngayChotDanhSach ? dayjs(tomTat.ngayChotDanhSach).format('DD/MM/YYYY') : '—',
                },
                {
                  key: 'hanNopDiem',
                  label: 'Hạn nộp điểm (tự tính)',
                  children: tomTat.thoiGian?.[1]
                    ? `${dayjs(tomTat.thoiGian[1]).add(1, 'month').format('DD/MM/YYYY')} (cuối ngày)`
                    : tomTat.hanNopDiem
                      ? dayjs(tomTat.hanNopDiem).format('DD/MM/YYYY')
                      : '—',
                },
                { key: 'trongSo', label: 'Tổng trọng số thành phần', children: `${tongTrongSo}%` },
              ]}
            />
          ) : null}

          {!editing ? (
            <Card size="small" title="Mẫu chấm điểm (Rubric)" style={{ marginBottom: 12, boxShadow: 'none' }}>
              <Space wrap>
                <Upload accept=".xlsx,.xlsm" showUploadList={false} beforeUpload={chonFileMau}>
                  <Button icon={<UploadOutlined />}>Import mẫu chấm điểm</Button>
                </Upload>
                <Button onClick={() => void taiFileMauRubricTrang()}>Tải file mẫu trống</Button>
                {mauRubric ? (
                  <>
                    <Tag color="blue">{mauRubric.tenFile}</Tag>
                    {mauRubric.cacBo.map((bo) => (
                      <Tag key={`${bo.loai}|${bo.tenBo}`} color="green">
                        {bo.tenBo}: {bo.tieuChis.length} tiêu chí · {bo.tongDiem} điểm
                      </Tag>
                    ))}
                    <Button size="small" danger title="Xóa" icon={<DeleteOutlined />} onClick={() => setMauRubric(null)} />
                  </>
                ) : null}
              </Space>
              <Row gutter={8} style={{ marginTop: 10 }}>
                <Col xs={24} md={12}>
                  <Select
                    allowClear
                    showSearch
                    optionFilterProp="label"
                    style={{ width: '100%' }}
                    placeholder="Chọn mẫu rubric DN (Mentor chấm) — TBM tạo sẵn ở Bộ rubric"
                    value={mauRubricDnId}
                    onChange={setMauRubricDnId}
                    loading={mauRubricChuan.loading}
                    options={mauDnOptions}
                  />
                </Col>
                <Col xs={24} md={12}>
                  <Select
                    allowClear
                    showSearch
                    optionFilterProp="label"
                    style={{ width: '100%' }}
                    placeholder="Chọn mẫu rubric GV (Giảng viên chấm) — TBM tạo sẵn ở Bộ rubric"
                    value={mauRubricGvId}
                    onChange={setMauRubricGvId}
                    loading={mauRubricChuan.loading}
                    options={mauGvOptions}
                  />
                </Col>
              </Row>
              <div className="ojt-muted" style={{ marginTop: 6 }}>
                Chọn mẫu có sẵn thì hệ thống nhân bản bộ đó vào đợt này để dùng chấm ngay. Đã import file Excel ở trên thì dùng file, bỏ qua lựa chọn này.
              </div>
              {mauRubric?.loi.length ? (
                <Alert
                  type="error"
                  showIcon
                  style={{ marginTop: 8 }}
                  message="File mẫu chấm điểm có lỗi — chưa áp được"
                  description={
                    <ul style={{ margin: 0, paddingLeft: 18 }}>
                      {mauRubric.loi.map((l, i) => (
                        <li key={i}>{l}</li>
                      ))}
                    </ul>
                  }
                />
              ) : null}
            </Card>
          ) : null}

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
                    title="Xóa" icon={<DeleteOutlined />}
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

          </>
          ) : null}

        </Form>
      </Modal>

      <Modal
        open={openQldt}
        title="Import danh mục lớp học phần từ QLDT"
        width="min(860px, calc(100vw - 32px))"
        onCancel={() => setOpenQldt(false)}
        footer={
          <Space>
            <Button onClick={() => setOpenQldt(false)}>Đóng</Button>
            <Button
              type="primary"
              loading={saving}
              disabled={!tepQldt || Boolean(tepQldt?.ketQua.loiFile.length) || Boolean(ketQuaQldt)}
              onClick={() => void importQldt()}
            >
              Import vào danh mục
            </Button>
          </Space>
        }
      >
        <Alert
          type="info"
          showIcon
          style={{ marginBottom: 12 }}
          message="File Excel xuất từ trang Danh mục lớp học phần của QLDT (cột Mã HP, Tên Học Phần, Số TC, Ngày hiệu lực). Hệ thống cập nhật ngày hiệu lực theo mã QLDT; học phần chưa có trong danh mục sẽ bị bỏ qua (trừ khi file có cột loại môn HKDN/TTTN ở bước phát triển sau)."
        />
        <Alert
          type="success"
          showIcon
          style={{ marginBottom: 12 }}
          message="Hoặc đồng bộ trực tiếp: hệ thống tải trang danh mục QLDT, đối chiếu theo mã QLDT và chỉ ghi khi bạn bấm Áp dụng sau khi xem trước."
          action={
            <Button size="small" loading={dangDongBoQldt} onClick={() => void xemTruocDongBoQldt()}>
              Xem trước đồng bộ
            </Button>
          }
        />
        {previewQldt ? (
          <>
            <Table<DongXemTruocQldt>
              size="small"
              rowKey="maQldt"
              columns={cotXemTruocQldt}
              dataSource={previewQldt.danhSach}
              pagination={false} scroll={{ y: 240 }}
              locale={{ emptyText: 'Không có dòng QLDT nào khớp với danh mục hiện tại' }}
            />
            <div style={{ marginTop: 10, display: 'flex', justifyContent: 'flex-end', alignItems: 'center', gap: 8, flexWrap: 'wrap' }}>
              {previewQldt.soDongTaoMoi > 0 ? (
                <Select
                  size="small"
                  value={loaiMonTaoMoi}
                  onChange={setLoaiMonTaoMoi}
                  options={[
                    { value: 'HocKyDoanhNghiep', label: 'Học phần tạo mới thuộc: Học kỳ doanh nghiệp' },
                    { value: 'ThucTapTotNghiep', label: 'Học phần tạo mới thuộc: Thực tập tốt nghiệp' },
                  ]}
                  style={{ width: 320 }}
                />
              ) : null}
              <Button
                type="primary"
                size="small"
                loading={dangDongBoQldt}
                disabled={!previewQldt.danhSach.some((d) => d.seThayDoi || d.taoMoi)}
                onClick={() => void apDungDongBoQldt()}
              >
                Áp dụng {previewQldt.danhSach.filter((d) => d.seThayDoi || d.taoMoi).length} dòng thay đổi
              </Button>
            </div>
          </>
        ) : null}
        <Upload
          accept=".xlsx,.xlsm"
          maxCount={1}
          showUploadList={false}
          beforeUpload={chonFileQldt}
          disabled={qldtDangDoc || saving}
        >
          <Button icon={<FileExcelOutlined />} loading={qldtDangDoc}>
            Chọn file Excel danh mục QLDT
          </Button>
        </Upload>
        {tepQldt ? <Tag color="blue" style={{ marginLeft: 8 }}>{tepQldt.ten}</Tag> : null}
        {tepQldt ? (
          <Tag color="green" style={{ marginLeft: 8 }}>
            {tepQldt.ketQua.dong.filter((d) => !d.loi.length).length} dòng hợp lệ
          </Tag>
        ) : null}
        {tepQldt && tepQldt.ketQua.dong.some((d) => d.loi.length) ? (
          <Tag color="red" style={{ marginLeft: 8 }}>
            {tepQldt.ketQua.dong.filter((d) => d.loi.length).length} dòng lỗi (không gửi)
          </Tag>
        ) : null}
        {tepQldt?.ketQua.loiFile.length ? (
          <Alert
            type="error"
            showIcon
            style={{ marginTop: 12 }}
            message="File có lỗi"
            description={
              <ul style={{ margin: 0, paddingLeft: 18 }}>
                {tepQldt.ketQua.loiFile.map((loi) => (
                  <li key={loi}>{loi}</li>
                ))}
              </ul>
            }
          />
        ) : null}
        {tepQldt && !tepQldt.ketQua.loiFile.length ? (
          <Table<DongQldtDoc>
            size="small"
            style={{ marginTop: 12 }}
            rowKey={(d) => `${d.dong}-${d.maQldt}`}
            columns={columnsQldt}
            dataSource={tepQldt.ketQua.dong}
            pagination={false} scroll={{ y: 260 }}
          />
        ) : null}
        {ketQuaQldt ? (
          <Alert
            type={ketQuaQldt.thatBai > 0 ? 'warning' : 'success'}
            showIcon
            style={{ marginTop: 12 }}
            message={`Import xong: cập nhật ${ketQuaQldt.daCapNhat}, tạo mới ${ketQuaQldt.daTaoMoi}, bỏ qua ${ketQuaQldt.boQua}, lỗi ${ketQuaQldt.thatBai}`}
            description={
              <>
                {ketQuaQldt.loi.length ? (
                  <ul style={{ maxHeight: 160, overflow: 'auto', margin: '8px 0 0', paddingLeft: 18 }}>
                    {ketQuaQldt.loi.map((loi) => (
                      <li key={loi}>{loi}</li>
                    ))}
                  </ul>
                ) : null}
                {ketQuaQldt.daBoQua.length ? (
                  <ul style={{ maxHeight: 120, overflow: 'auto', margin: '8px 0 0', paddingLeft: 18 }}>
                    {ketQuaQldt.daBoQua.map((loi) => (
                      <li key={loi}>{loi}</li>
                    ))}
                  </ul>
                ) : null}
              </>
            }
          />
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

      <ImportDangKyDotModal
        open={dotDangImport !== null}
        dot={dotDangImport}
        onClose={() => setDotDangImport(null)}
        onDone={list.reload}
      />
    </div>
  )
}
