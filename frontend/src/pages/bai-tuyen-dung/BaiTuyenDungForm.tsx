import { DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { App as AntdApp, Button, Checkbox, Col, DatePicker, Form, Input, InputNumber, Modal, Row, Select, Space, Switch } from 'antd'
import dayjs from 'dayjs'
import { useEffect, useState } from 'react'
import { useAsync } from '../../lib/hooks'
import { http, toApiError } from '../../lib/http'
import { toDateOnly } from '../../lib/format'
import { nganhOptions, useNganhs } from '../../lib/nganh'
import type { BaiTuyenDung, DanhMucKyNang, DotOjt } from '../../types/models'

interface BaiFormValues {
  maDot: string
  maNganh?: string
  tenViTri: string
  soLuong: number
  khongPhongVan?: boolean
  hanNopUngTuyen?: dayjs.Dayjs | null
  diaDiem?: string
  loaiHinhLamViec?: string
  mucHoTro?: string
  soNamKinhNghiemToiThieu?: number | null
  moTaKinhNghiem?: string
  moTaCongViec?: string
  yeuCauChung?: string
  yeuCauKyNangs: { maDanhMucKyNang: string; mucDoToiThieu?: number | null; batBuoc: boolean }[]
  yeuCauNgoaiNgus: { ngonNgu: string; diemToiThieu?: number | null; capDoToiThieu?: string; batBuoc: boolean }[]
}

interface Props {
  open: boolean
  record: BaiTuyenDung | null
  dots: DotOjt[]
  onClose: () => void
  onSaved: () => void
}

/** Form đăng / sửa bài tuyển dụng thực tập (doanh nghiệp). */
export function BaiTuyenDungForm({ open, record, dots, onClose, onSaved }: Props) {
  const { message } = AntdApp.useApp()
  const [form] = Form.useForm<BaiFormValues>()
  const [saving, setSaving] = useState(false)

  const skills = useAsync(async () => {
    if (!open) return []
    return http.get<DanhMucKyNang[]>('/bai-tuyen-dung/ky-nang')
  }, [open])
  const nganhs = useNganhs(open)

  useEffect(() => {
    if (!open) return
    if (record) {
      form.setFieldsValue({
        maDot: record.maDot,
        maNganh: record.maNganh ?? undefined,
        tenViTri: record.tenViTri,
        soLuong: record.soLuong,
        khongPhongVan: !record.canPhongVan,
        hanNopUngTuyen: record.hanNopUngTuyen ? dayjs(record.hanNopUngTuyen) : null,
        diaDiem: record.diaDiem ?? undefined,
        loaiHinhLamViec: record.loaiHinhLamViec ?? undefined,
        mucHoTro: record.mucHoTro ?? undefined,
        soNamKinhNghiemToiThieu: record.soNamKinhNghiemToiThieu ?? null,
        moTaKinhNghiem: record.moTaKinhNghiem ?? undefined,
        moTaCongViec: record.moTaCongViec ?? undefined,
        yeuCauChung: record.yeuCauChung ?? undefined,
        yeuCauKyNangs: record.yeuCauKyNangs.map((item) => ({
          maDanhMucKyNang: item.maDanhMucKyNang,
          mucDoToiThieu: item.mucDoToiThieu ?? null,
          batBuoc: item.batBuoc,
        })),
        yeuCauNgoaiNgus: record.yeuCauNgoaiNgus.map((item) => ({
          ngonNgu: item.ngonNgu,
          diemToiThieu: item.diemToiThieu ?? null,
          capDoToiThieu: item.capDoToiThieu ?? undefined,
          batBuoc: item.batBuoc,
        })),
      })
    } else {
      form.resetFields()
      form.setFieldsValue({
        soLuong: 1,
        khongPhongVan: false,
        yeuCauKyNangs: [],
        yeuCauNgoaiNgus: [],
        maDot: dots[0]?.maDot,
      })
    }
  }, [open, record, dots, form])

  const submit = async (values: BaiFormValues) => {
    const payload = {
      maDot: values.maDot,
      maNganh: values.maNganh || null,
      tenViTri: values.tenViTri.trim(),
      moTaCongViec: values.moTaCongViec?.trim() || null,
      yeuCauChung: values.yeuCauChung?.trim() || null,
      soLuong: values.soLuong,
      canPhongVan: !values.khongPhongVan,
      hanNopUngTuyen: toDateOnly(values.hanNopUngTuyen ?? null),
      diaDiem: values.diaDiem?.trim() || null,
      loaiHinhLamViec: values.loaiHinhLamViec?.trim() || null,
      mucHoTro: values.mucHoTro?.trim() || null,
      soNamKinhNghiemToiThieu: values.soNamKinhNghiemToiThieu ?? null,
      moTaKinhNghiem: values.moTaKinhNghiem?.trim() || null,
      yeuCauKyNangs: (values.yeuCauKyNangs ?? []).map((item) => ({
        maDanhMucKyNang: item.maDanhMucKyNang,
        mucDoToiThieu: item.mucDoToiThieu ?? null,
        batBuoc: Boolean(item.batBuoc),
      })),
      yeuCauNgoaiNgus: (values.yeuCauNgoaiNgus ?? []).map((item) => ({
        ngonNgu: item.ngonNgu?.trim(),
        diemToiThieu: item.diemToiThieu ?? null,
        capDoToiThieu: item.capDoToiThieu?.trim() || null,
        batBuoc: Boolean(item.batBuoc),
      })),
    }

    setSaving(true)
    try {
      if (record) {
        await http.put(`/bai-tuyen-dung/${record.maBai}`, payload)
        message.success('Đã cập nhật bài tuyển dụng (chờ duyệt lại)')
      } else {
        await http.post('/bai-tuyen-dung', payload)
        message.success('Đã gửi bài tuyển dụng, chờ Trưởng bộ môn duyệt')
      }
      onSaved()
      onClose()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  return (
    <Modal
      open={open}
      title={record ? 'Cập nhật bài tuyển dụng' : 'Đăng bài tuyển dụng'}
      okText="Lưu"
      cancelText="Hủy"
      width="min(860px, calc(100vw - 32px))"
      confirmLoading={saving}
      onCancel={onClose}
      onOk={() => form.submit()}
      forceRender
    >
      <Form<BaiFormValues> form={form} layout="vertical" onFinish={submit}>
        <Row gutter={12}>
          <Col xs={24} md={10}>
            <Form.Item name="maDot" label="Đợt thực tập" rules={[{ required: true, message: 'Chọn đợt.' }]}>
              <Select
                placeholder="Chọn đợt"
                options={dots.map((item) => ({ value: item.maDot, label: `${item.tenDot} (${item.hocKy} ${item.namHoc})` }))}
              />
            </Form.Item>
          </Col>
          <Col xs={24} md={8}>
            <Form.Item name="tenViTri" label="Vị trí thực tập" rules={[{ required: true, message: 'Nhập vị trí.' }]}>
              <Input placeholder="Thực tập sinh Backend" maxLength={150} />
            </Form.Item>
          </Col>
          <Col xs={12} md={3}>
            <Form.Item name="soLuong" label="Số lượng" rules={[{ required: true, message: 'Nhập số lượng.' }]}>
              <InputNumber min={1} max={999} style={{ width: '100%' }} />
            </Form.Item>
          </Col>
          <Col xs={12} md={3}>
            <Form.Item name="hanNopUngTuyen" label="Hạn nộp">
              <DatePicker style={{ width: '100%' }} format="DD/MM/YYYY" />
            </Form.Item>
          </Col>
        </Row>

        <Row gutter={12}>
          <Col xs={24} md={12}>
            <Form.Item
              name="maNganh"
              label="Ngành tuyển dụng"
              extra="Để trống = tuyển sinh viên mọi ngành của trường."
            >
              <Select
                allowClear
                showSearch
                optionFilterProp="label"
                placeholder="Mọi ngành (để trống)"
                loading={nganhs.loading}
                options={nganhOptions(nganhs.data)}
              />
            </Form.Item>
          </Col>
        </Row>

        <Row gutter={12}>
          <Col xs={24}>
            <Form.Item name="khongPhongVan" valuePropName="checked">
              <Checkbox>Không phỏng vấn — tuyển thẳng theo chỉ tiêu</Checkbox>
            </Form.Item>
          </Col>
        </Row>

        <Row gutter={12}>
          <Col xs={24} md={8}>
            <Form.Item name="diaDiem" label="Địa điểm">
              <Input placeholder="Đà Nẵng" maxLength={150} />
            </Form.Item>
          </Col>
          <Col xs={12} md={4}>
            <Form.Item name="loaiHinhLamViec" label="Loại hình">
              <Input placeholder="Full-time" maxLength={20} />
            </Form.Item>
          </Col>
          <Col xs={12} md={4}>
            <Form.Item name="mucHoTro" label="Hỗ trợ">
              <Input placeholder="3.000.000đ" maxLength={100} />
            </Form.Item>
          </Col>
          <Col xs={12} md={4}>
            <Form.Item name="soNamKinhNghiemToiThieu" label="KN tối thiểu (năm)">
              <InputNumber min={0} max={50} style={{ width: '100%' }} />
            </Form.Item>
          </Col>
          <Col xs={24} md={4}>
            <Form.Item name="moTaKinhNghiem" label="Mô tả kinh nghiệm">
              <Input placeholder="Không yêu cầu" maxLength={500} />
            </Form.Item>
          </Col>
        </Row>

        <Form.Item name="moTaCongViec" label="Mô tả công việc">
          <Input.TextArea rows={3} maxLength={1000} showCount placeholder="Mô tả công việc thực tập" />
        </Form.Item>

        <Form.Item name="yeuCauChung" label="Yêu cầu chung">
          <Input.TextArea rows={2} maxLength={1000} showCount placeholder="Yêu cầu về thái độ, kỹ năng mềm…" />
        </Form.Item>

        <Form.Item label="Yêu cầu kỹ năng">
          <Form.List name="yeuCauKyNangs">
            {(fields, { add, remove }) => (
              <Space direction="vertical" style={{ width: '100%' }}>
                {fields.map((field) => (
                  <Row gutter={8} key={field.key} align="middle">
                    <Col xs={24} md={10}>
                      <Form.Item name={[field.name, 'maDanhMucKyNang']} rules={[{ required: true, message: 'Chọn kỹ năng.' }]} style={{ marginBottom: 0 }}>
                        <Select
                          showSearch
                          placeholder="Kỹ năng"
                          optionFilterProp="label"
                          loading={skills.loading}
                          options={(skills.data ?? []).map((item) => ({ value: item.maDanhMucKyNang, label: item.tenKyNang }))}
                        />
                      </Form.Item>
                    </Col>
                    <Col xs={8} md={4}>
                      <Form.Item name={[field.name, 'mucDoToiThieu']} style={{ marginBottom: 0 }}>
                        <InputNumber min={1} max={5} placeholder="Mức 1–5" style={{ width: '100%' }} />
                      </Form.Item>
                    </Col>
                    <Col xs={10} md={6}>
                      <Form.Item name={[field.name, 'batBuoc']} valuePropName="checked" style={{ marginBottom: 0 }}>
                        <Switch checkedChildren="Bắt buộc" unCheckedChildren="Ưu tiên" />
                      </Form.Item>
                    </Col>
                    <Col xs={6} md={2}>
                      <Button danger type="text" title="Xóa" icon={<DeleteOutlined />} onClick={() => remove(field.name)} />
                    </Col>
                  </Row>
                ))}
                <Button type="dashed" icon={<PlusOutlined />} onClick={() => add({ batBuoc: true })} block>
                  Thêm kỹ năng
                </Button>
              </Space>
            )}
          </Form.List>
        </Form.Item>

        <Form.Item label="Yêu cầu ngoại ngữ">
          <Form.List name="yeuCauNgoaiNgus">
            {(fields, { add, remove }) => (
              <Space direction="vertical" style={{ width: '100%' }}>
                {fields.map((field) => (
                  <Row gutter={8} key={field.key} align="middle">
                    <Col xs={24} md={7}>
                      <Form.Item name={[field.name, 'ngonNgu']} rules={[{ required: true, message: 'Nhập ngôn ngữ.' }]} style={{ marginBottom: 0 }}>
                        <Input placeholder="Tiếng Anh" maxLength={20} />
                      </Form.Item>
                    </Col>
                    <Col xs={8} md={4}>
                      <Form.Item name={[field.name, 'diemToiThieu']} style={{ marginBottom: 0 }}>
                        <InputNumber min={0} max={100} placeholder="Điểm" style={{ width: '100%' }} />
                      </Form.Item>
                    </Col>
                    <Col xs={12} md={4}>
                      <Form.Item name={[field.name, 'capDoToiThieu']} style={{ marginBottom: 0 }}>
                        <Input placeholder="B1, TOEIC 600…" maxLength={20} />
                      </Form.Item>
                    </Col>
                    <Col xs={10} md={6}>
                      <Form.Item name={[field.name, 'batBuoc']} valuePropName="checked" style={{ marginBottom: 0 }}>
                        <Switch checkedChildren="Bắt buộc" unCheckedChildren="Ưu tiên" />
                      </Form.Item>
                    </Col>
                    <Col xs={6} md={2}>
                      <Button danger type="text" title="Xóa" icon={<DeleteOutlined />} onClick={() => remove(field.name)} />
                    </Col>
                  </Row>
                ))}
                <Button type="dashed" icon={<PlusOutlined />} onClick={() => add({ batBuoc: false })} block>
                  Thêm ngoại ngữ
                </Button>
              </Space>
            )}
          </Form.List>
        </Form.Item>
      </Form>
    </Modal>
  )
}
