import { App as AntdApp, DatePicker, Form, Input, InputNumber, Modal, Select } from 'antd'
import type { Dayjs } from 'dayjs'
import dayjs from 'dayjs'
import { useEffect, useState } from 'react'
import { toDateOnly } from '../lib/format'
import { http, toApiError } from '../lib/http'
import type { ChungChi, DanhMucKyNang, KinhNghiem, KyNangSinhVien } from '../types/models'

export type LoaiMucCv = 'ky-nang' | 'kinh-nghiem' | 'chung-chi'
export type MucCv = KyNangSinhVien | KinhNghiem | ChungChi

interface Props {
  open: boolean
  loai: LoaiMucCv
  editing: MucCv | null
  danhMucKyNangs: DanhMucKyNang[]
  onCancel: () => void
  onSaved: (loai: LoaiMucCv, maMuc: string) => void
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
  thoiGian?: [Dayjs, Dayjs] | null
  moTaCongViec?: string
}

interface ChungChiValues {
  tenChungChi: string
  ngonNgu?: string
  soDiem?: number | null
  capDo?: string
  ngayCap?: Dayjs | null
  ngayHetHan?: Dayjs | null
  noiCap?: string
}

type FormValues = KyNangValues & KinhNghiemValues & ChungChiValues

const TIEU_DE: Record<LoaiMucCv, string> = {
  'ky-nang': 'kỹ năng',
  'kinh-nghiem': 'kinh nghiệm',
  'chung-chi': 'chứng chỉ',
}

/**
 * Thêm/sửa nhanh một mục của hồ sơ sinh viên (kỹ năng, kinh nghiệm, chứng chỉ)
 * ngay trong màn hình CV — không phải rời sang trang Hồ sơ sinh viên.
 */
export function CvMucModal({ open, loai, editing, danhMucKyNangs, onCancel, onSaved }: Props) {
  const { message } = AntdApp.useApp()
  const [form] = Form.useForm<FormValues>()
  const [saving, setSaving] = useState(false)

  useEffect(() => {
    if (!open) return
    form.resetFields()

    if (loai === 'ky-nang') {
      const item = editing as KyNangSinhVien | null
      form.setFieldsValue({
        maDanhMucKyNang: item?.maDanhMucKyNang,
        mucDo: item?.mucDo ?? 5,
        soNamKinhNghiem: item?.soNamKinhNghiem ?? null,
        moTa: item?.moTa ?? undefined,
      })
    } else if (loai === 'kinh-nghiem') {
      const item = editing as KinhNghiem | null
      form.setFieldsValue({
        tenCongTy: item?.tenCongTy ?? undefined,
        viTriLamViec: item?.viTriLamViec ?? undefined,
        linhVuc: item?.linhVuc ?? undefined,
        thoiGian:
          item?.tuNgay && item.denNgay
            ? [dayjs(item.tuNgay), dayjs(item.denNgay)]
            : item?.tuNgay
              ? [dayjs(item.tuNgay), dayjs()]
              : undefined,
        moTaCongViec: item?.moTaCongViec ?? undefined,
      })
    } else {
      const item = editing as ChungChi | null
      form.setFieldsValue({
        tenChungChi: item?.tenChungChi ?? '',
        ngonNgu: item?.ngonNgu ?? undefined,
        soDiem: item?.soDiem ?? null,
        capDo: item?.capDo ?? undefined,
        ngayCap: item?.ngayCap ? dayjs(item.ngayCap) : null,
        ngayHetHan: item?.ngayHetHan ? dayjs(item.ngayHetHan) : null,
        noiCap: item?.noiCap ?? undefined,
      })
    }
  }, [open, loai, editing, form])

  const luu = async (values: FormValues) => {
    setSaving(true)
    try {
      let maMuc = ''
      let thongDiep = ''

      if (loai === 'ky-nang') {
        const payload = {
          mucDo: values.mucDo ?? null,
          soNamKinhNghiem: values.soNamKinhNghiem ?? null,
          moTa: values.moTa?.trim() || null,
        }
        if (editing) {
          await http.put(`/ho-so-sinh-vien/ky-nang/${(editing as KyNangSinhVien).maKyNang}`, payload)
          maMuc = (editing as KyNangSinhVien).maKyNang
          thongDiep = 'Đã cập nhật kỹ năng'
        } else {
          const created = await http.post<KyNangSinhVien>('/ho-so-sinh-vien/ky-nang', {
            maDanhMucKyNang: values.maDanhMucKyNang,
            ...payload,
          })
          maMuc = created.maKyNang
          thongDiep = 'Đã thêm kỹ năng'
        }
      } else if (loai === 'kinh-nghiem') {
        const payload = {
          tenCongTy: values.tenCongTy?.trim() || null,
          viTriLamViec: values.viTriLamViec?.trim() || null,
          linhVuc: values.linhVuc?.trim() || null,
          tuNgay: toDateOnly(values.thoiGian?.[0] ?? null),
          denNgay: toDateOnly(values.thoiGian?.[1] ?? null),
          moTaCongViec: values.moTaCongViec?.trim() || null,
        }
        if (editing) {
          await http.put(`/ho-so-sinh-vien/kinh-nghiem/${(editing as KinhNghiem).maKinhNghiem}`, payload)
          maMuc = (editing as KinhNghiem).maKinhNghiem
          thongDiep = 'Đã cập nhật kinh nghiệm'
        } else {
          const created = await http.post<KinhNghiem>('/ho-so-sinh-vien/kinh-nghiem', payload)
          maMuc = created.maKinhNghiem
          thongDiep = 'Đã thêm kinh nghiệm'
        }
      } else {
        const payload = {
          tenChungChi: values.tenChungChi.trim(),
          ngonNgu: values.ngonNgu?.trim() || null,
          soDiem: values.soDiem ?? null,
          capDo: values.capDo?.trim() || null,
          ngayCap: toDateOnly(values.ngayCap ?? null),
          ngayHetHan: toDateOnly(values.ngayHetHan ?? null),
          noiCap: values.noiCap?.trim() || null,
        }
        if (editing) {
          await http.put(`/ho-so-sinh-vien/chung-chi/${(editing as ChungChi).maChungChi}`, payload)
          maMuc = (editing as ChungChi).maChungChi
          thongDiep = 'Đã cập nhật chứng chỉ, chờ xác minh lại'
        } else {
          const created = await http.post<ChungChi>('/ho-so-sinh-vien/chung-chi', payload)
          maMuc = created.maChungChi
          thongDiep = 'Đã thêm chứng chỉ, chờ giáo vụ xác minh'
        }
      }

      message.success(thongDiep)
      onSaved(loai, maMuc)
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const tieuDe = editing ? `Sửa ${TIEU_DE[loai]}` : `Thêm ${TIEU_DE[loai]}`

  return (
    <Modal
      open={open}
      title={tieuDe}
      okText={editing ? 'Lưu thay đổi' : 'Thêm'}
      cancelText="Hủy"
      confirmLoading={saving}
      onCancel={onCancel}
      onOk={() => form.submit()}
      width={560}
      forceRender
    >
      <Form<FormValues> form={form} layout="vertical" onFinish={luu}>
        {loai === 'ky-nang' ? (
          <>
            <Form.Item
              name="maDanhMucKyNang"
              label="Kỹ năng"
              rules={[{ required: true, message: 'Chọn kỹ năng.' }]}
            >
              <Select
                showSearch
                optionFilterProp="label"
                disabled={Boolean(editing)}
                placeholder="Chọn kỹ năng trong danh mục"
                options={danhMucKyNangs.map((item) => ({
                  value: item.maDanhMucKyNang,
                  label: item.nhomKyNang ? `${item.tenKyNang} · ${item.nhomKyNang}` : item.tenKyNang,
                }))}
              />
            </Form.Item>
            <Form.Item name="mucDo" label="Mức độ thành thạo (1–10)">
              <InputNumber min={1} max={10} precision={0} style={{ width: '100%' }} placeholder="5" />
            </Form.Item>
            <Form.Item name="soNamKinhNghiem" label="Số năm kinh nghiệm">
              <InputNumber min={0} max={99.9} step={0.5} style={{ width: '100%' }} placeholder="0" />
            </Form.Item>
            <Form.Item name="moTa" label="Mô tả" rules={[{ max: 500, message: 'Tối đa 500 ký tự.' }]}>
              <Input.TextArea rows={3} maxLength={500} showCount placeholder="Ví dụ: xây dựng REST API bằng .NET…" />
            </Form.Item>
          </>
        ) : null}

        {loai === 'kinh-nghiem' ? (
          <>
            <Form.Item name="tenCongTy" label="Công ty / tổ chức" rules={[{ max: 150, message: 'Tối đa 150 ký tự.' }]}>
              <Input maxLength={150} placeholder="Ví dụ: FPT Software" />
            </Form.Item>
            <Form.Item name="viTriLamViec" label="Vị trí" rules={[{ max: 100, message: 'Tối đa 100 ký tự.' }]}>
              <Input maxLength={100} placeholder="Ví dụ: Thực tập sinh Backend" />
            </Form.Item>
            <Form.Item name="linhVuc" label="Lĩnh vực" rules={[{ max: 100, message: 'Tối đa 100 ký tự.' }]}>
              <Input maxLength={100} placeholder="Ví dụ: Công nghệ thông tin" />
            </Form.Item>
            <Form.Item name="thoiGian" label="Thời gian làm việc">
              <DatePicker.RangePicker style={{ width: '100%' }} format="DD/MM/YYYY" />
            </Form.Item>
            <Form.Item name="moTaCongViec" label="Mô tả công việc" rules={[{ max: 1000, message: 'Tối đa 1.000 ký tự.' }]}>
              <Input.TextArea rows={3} maxLength={1000} showCount placeholder="Nhiệm vụ chính, công nghệ sử dụng, kết quả đạt được…" />
            </Form.Item>
          </>
        ) : null}

        {loai === 'chung-chi' ? (
          <>
            <Form.Item
              name="tenChungChi"
              label="Tên chứng chỉ"
              rules={[{ required: true, message: 'Nhập tên chứng chỉ.' }, { max: 60, message: 'Tối đa 60 ký tự.' }]}
            >
              <Input maxLength={60} placeholder="Ví dụ: TOEIC, JLPT N2…" />
            </Form.Item>
            <Form.Item name="ngonNgu" label="Ngôn ngữ" rules={[{ max: 20, message: 'Tối đa 20 ký tự.' }]}>
              <Input maxLength={20} placeholder="Tiếng Anh, tiếng Nhật…" />
            </Form.Item>
            <Form.Item name="soDiem" label="Điểm">
              <InputNumber min={0} max={99.99} step={0.5} style={{ width: '100%' }} />
            </Form.Item>
            <Form.Item name="capDo" label="Cấp độ" rules={[{ max: 20, message: 'Tối đa 20 ký tự.' }]}>
              <Input maxLength={20} placeholder="Ví dụ: B2, N2…" />
            </Form.Item>
            <Form.Item name="ngayCap" label="Ngày cấp">
              <DatePicker style={{ width: '100%' }} format="DD/MM/YYYY" />
            </Form.Item>
            <Form.Item name="ngayHetHan" label="Ngày hết hạn">
              <DatePicker style={{ width: '100%' }} format="DD/MM/YYYY" />
            </Form.Item>
            <Form.Item name="noiCap" label="Nơi cấp" rules={[{ max: 100, message: 'Tối đa 100 ký tự.' }]}>
              <Input maxLength={100} placeholder="Ví dụ: IIG Việt Nam" />
            </Form.Item>
          </>
        ) : null}
      </Form>
    </Modal>
  )
}
