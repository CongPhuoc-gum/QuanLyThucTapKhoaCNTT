import { DeleteOutlined, EditOutlined, PlusOutlined, ReloadOutlined } from '@ant-design/icons'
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
  Popconfirm,
  Row,
  Select,
  Space,
  Table,
  Tag,
} from 'antd'
import type { TableColumnsType } from 'antd'
import { useState } from 'react'
import { useAuth } from '../auth/AuthContext'
import { PageHeader } from '../components/PageHeader'
import { useAsync } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { R, R_TRUONG_BO_MON_ADMIN } from '../layout/navigation'
import type { PagedResult } from '../types/api'
import type { DotOjt, GiangVienChonItem, HoiDong, HoiDongSinhVien, PhanCongSinhVienItem } from '../types/models'

interface HoiDongFormValues {
  tenHoiDong: string
  phong?: string
  ghiChu?: string
  maCacGiangVien: string[]
}

/** Hội đồng chấm điểm (Đợt 3B): TBM/Admin quản trị; GV thành viên nhập điểm blind 0–10. */
export function HoiDongPage() {
  const { hasRole } = useAuth()
  const { message } = AntdApp.useApp()
  const canQuanLy = hasRole(...R_TRUONG_BO_MON_ADMIN)
  const laGiangVien = hasRole(R.GiangVien)

  const [maDot, setMaDot] = useState<string | undefined>(undefined)
  const [saving, setSaving] = useState(false)
  const [daChon, setDaChon] = useState<HoiDong | null>(null)

  const [formOpen, setFormOpen] = useState(false)
  const [editing, setEditing] = useState<HoiDong | null>(null)
  const [form] = Form.useForm<HoiDongFormValues>()

  const [ganOpen, setGanOpen] = useState(false)
  const [cacSinhVienDaChon, setCacSinhVienDaChon] = useState<string[]>([])

  const [nhapTarget, setNhapTarget] = useState<HoiDongSinhVien | null>(null)
  const [nhapForm] = Form.useForm<{ diem: number; ghiChu?: string }>()

  const dots = useAsync(
    () => http.get<PagedResult<DotOjt>>('/dot-ojt', { page: 1, pageSize: 100 }).then((r) => r.items),
    [],
  )
  // Ô chọn GV dùng endpoint riêng của hội đồng (TBM/Admin) — /nguoi-dung chỉ mở cho Admin/Giáo vụ.
  const giangViens = useAsync(async () => {
    if (!canQuanLy) return [] as GiangVienChonItem[]
    return http.get<GiangVienChonItem[]>('/hoi-dong/giang-vien')
  }, [canQuanLy])

  const list = useAsync(async () => {
    if (!maDot) return [] as HoiDong[]
    return http.get<HoiDong[]>('/hoi-dong', { maDot })
  }, [maDot])

  const svCuaDot = useAsync(async () => {
    if (!maDot || !ganOpen) return [] as PhanCongSinhVienItem[]
    const kq = await http.get<{ daCoViec: PhanCongSinhVienItem[]; dangXuLy: PhanCongSinhVienItem[]; chuaCoViec: PhanCongSinhVienItem[] }>(
      `/dot/${maDot}/phan-cong/sinh-vien`,
    )
    return [...kq.daCoViec, ...kq.dangXuLy, ...kq.chuaCoViec]
  }, [maDot, ganOpen])

  const reloadVaChonLai = async () => {
    await list.reload()
    // list.data chưa kịp cập nhật đồng bộ — tải lại danh sách để đồng bộ bản đã chọn.
    if (maDot) {
      const moi = await http.get<HoiDong[]>('/hoi-dong', { maDot })
      if (daChon) {
        setDaChon(moi.find((h) => h.maHoiDong === daChon.maHoiDong) ?? null)
      }
    }
  }

  const openCreate = () => {
    setEditing(null)
    form.resetFields()
    setFormOpen(true)
  }

  const openEdit = (record: HoiDong) => {
    setEditing(record)
    form.setFieldsValue({
      tenHoiDong: record.tenHoiDong,
      phong: record.phong ?? undefined,
      ghiChu: record.ghiChu ?? undefined,
      maCacGiangVien: record.danhSachThanhVien.map((t) => t.maGiangVien),
    })
    setFormOpen(true)
  }

  const submitHoiDong = async (values: HoiDongFormValues) => {
    if (!maDot && !editing) return
    setSaving(true)
    try {
      const payload = {
        tenHoiDong: values.tenHoiDong.trim(),
        phong: values.phong?.trim() || null,
        ghiChu: values.ghiChu?.trim() || null,
        maCacGiangVien: values.maCacGiangVien ?? [],
      }
      if (editing) {
        await http.put(`/hoi-dong/${editing.maHoiDong}`, payload)
        message.success('Đã cập nhật hội đồng')
      } else {
        await http.post('/hoi-dong', { maDot, ...payload })
        message.success('Đã tạo hội đồng chấm điểm')
      }
      setFormOpen(false)
      form.resetFields()
      await reloadVaChonLai()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const xoaHoiDong = async (record: HoiDong) => {
    setSaving(true)
    try {
      await http.del(`/hoi-dong/${record.maHoiDong}`)
      message.success('Đã xoá hội đồng')
      if (daChon?.maHoiDong === record.maHoiDong) setDaChon(null)
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const ganSinhVien = async () => {
    if (!daChon || cacSinhVienDaChon.length === 0) return
    setSaving(true)
    try {
      await http.post(`/hoi-dong/${daChon.maHoiDong}/sinh-vien`, { maCacSinhVien: cacSinhVienDaChon })
      message.success('Đã gán sinh viên vào hội đồng')
      setGanOpen(false)
      setCacSinhVienDaChon([])
      await reloadVaChonLai()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const goSinhVien = async (record: HoiDongSinhVien) => {
    if (!daChon) return
    setSaving(true)
    try {
      await http.del(`/hoi-dong/${daChon.maHoiDong}/sinh-vien/${record.maSinhVien}`)
      message.success('Đã gỡ sinh viên khỏi hội đồng')
      await reloadVaChonLai()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const submitNhapDiem = async (values: { diem: number; ghiChu?: string }) => {
    if (!nhapTarget?.maDiem) return
    setSaving(true)
    try {
      await http.put(`/diem-tong-ket/${nhapTarget.maDiem}/diem-hoi-dong`, {
        diem: values.diem,
        ghiChu: values.ghiChu?.trim() || null,
      })
      message.success('Đã lưu điểm hội đồng')
      setNhapTarget(null)
      nhapForm.resetFields()
      await reloadVaChonLai()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const cotSinhVien: TableColumnsType<HoiDongSinhVien> = [
    {
      title: 'Sinh viên',
      key: 'sv',
      render: (_, record) => (
        <div>
          <div style={{ fontWeight: 600 }}>{record.hoTen ?? record.maSinhVien}</div>
          <div className="ojt-muted">{record.maSoSinhVien ?? '—'}</div>
        </div>
      ),
    },
    {
      title: 'Trạng thái nhập (của tôi)',
      dataIndex: 'daNhapCuaToi',
      width: 180,
      render: (value: boolean | null, record) =>
        record.diemTrungBinh100 !== null && record.diemTrungBinh100 !== undefined ? (
          <Tag color="green">TB hội đồng: {record.diemTrungBinh100}</Tag>
        ) : value ? (
          <Tag color="blue">Đã nhập</Tag>
        ) : (
          <Tag>Chưa nhập</Tag>
        ),
    },
    {
      title: '',
      key: 'actions',
      width: 220,
      render: (_, record) => (
        <Space wrap>
          {laGiangVien && record.maDiem ? (
            <Button
              size="small"
              onClick={() => {
                nhapForm.setFieldsValue({ diem: undefined, ghiChu: undefined })
                setNhapTarget(record)
              }}
            >
              Nhập điểm
            </Button>
          ) : null}
          {canQuanLy ? (
            <Popconfirm
              title="Gỡ sinh viên khỏi hội đồng?"
              okText="Gỡ"
              cancelText="Hủy"
              onConfirm={() => void goSinhVien(record)}
            >
              <Button size="small" danger>
                Gỡ
              </Button>
            </Popconfirm>
          ) : null}
        </Space>
      ),
    },
  ]

  return (
    <div>
      <PageHeader
        title="Hội đồng chấm điểm"
        description="Trưởng bộ môn/Admin lập hội đồng và gán sinh viên; giảng viên thành viên nhập điểm blind thang 0–10, đủ người mới tính trung bình."
        actions={
          <Space wrap>
            <Button icon={<ReloadOutlined />} onClick={() => void reloadVaChonLai()}>
              Làm mới
            </Button>
            {canQuanLy ? (
              <Button type="primary" icon={<PlusOutlined />} onClick={openCreate} disabled={!maDot}>
                Tạo hội đồng
              </Button>
            ) : null}
          </Space>
        }
      />

      <Card>
        <Row gutter={12} style={{ marginBottom: 16 }}>
          <Col xs={24} sm={10} md={8}>
            <Select
              placeholder="Chọn đợt thực tập"
              style={{ width: '100%' }}
              value={maDot}
              onChange={(v) => {
                setMaDot(v)
                setDaChon(null)
              }}
              loading={dots.loading}
              options={(dots.data ?? []).map((item) => ({ value: item.maDot, label: item.tenDot }))}
            />
          </Col>
        </Row>

        {list.error ? (
          <Alert type="error" showIcon message="Không tải được danh sách hội đồng" description={list.error} />
        ) : (
          <Space direction="vertical" size={12} style={{ width: '100%' }}>
            {(list.data ?? []).map((hd) => (
              <Card
                key={hd.maHoiDong}
                size="small"
                title={hd.tenHoiDong}
                extra={
                  <Space wrap>
                    <Tag>{hd.tongThanhVien} GV</Tag>
                    <Tag>{hd.tongSinhVien} SV</Tag>
                    <Button size="small" onClick={() => setDaChon(hd)}>
                      Xem
                    </Button>
                    {canQuanLy ? (
                      <>
                        <Button size="small" icon={<EditOutlined />} onClick={() => openEdit(hd)}>
                          Sửa
                        </Button>
                        <Popconfirm
                          title="Xoá hội đồng này?"
                          okText="Xoá"
                          cancelText="Hủy"
                          onConfirm={() => void xoaHoiDong(hd)}
                        >
                          <Button size="small" danger icon={<DeleteOutlined />}>
                            Xoá
                          </Button>
                        </Popconfirm>
                      </>
                    ) : null}
                  </Space>
                }
              >
                <div className="ojt-muted">
                  {hd.phong ? `Phòng: ${hd.phong} · ` : ''}
                  Thành viên: {hd.danhSachThanhVien.map((t) => t.hoTen ?? t.maGiangVien).join(', ') || '—'}
                </div>
              </Card>
            ))}
            {maDot && (list.data ?? []).length === 0 && !list.loading ? (
              <Alert type="info" showIcon message="Chưa có hội đồng nào trong đợt này." />
            ) : null}
          </Space>
        )}
      </Card>

      {daChon ? (
        <Card
          title={`Chi tiết — ${daChon.tenHoiDong}`}
          style={{ marginTop: 16 }}
          extra={
            canQuanLy ? (
              <Button
                size="small"
                icon={<PlusOutlined />}
                onClick={() => {
                  setCacSinhVienDaChon([])
                  setGanOpen(true)
                }}
              >
                Gán sinh viên
              </Button>
            ) : undefined
          }
        >
          <Table<HoiDongSinhVien>
            rowKey="maSinhVien"
            columns={cotSinhVien}
            dataSource={daChon.danhSachSinhVien}
            pagination={false}
            scroll={{ x: 'max-content' }}
            locale={{ emptyText: 'Hội đồng chưa có sinh viên nào' }}
          />
        </Card>
      ) : null}

      <Modal
        title={editing ? 'Cập nhật hội đồng' : 'Tạo hội đồng'}
        open={formOpen}
        okText="Lưu"
        cancelText="Hủy"
        width={"min(720px, calc(100vw - 32px))"}
        confirmLoading={saving}
        onCancel={() => setFormOpen(false)}
        onOk={() => form.submit()}
        destroyOnHidden
      >
        <Form<HoiDongFormValues> form={form} layout="vertical" onFinish={submitHoiDong}>
          <Form.Item name="tenHoiDong" label="Tên hội đồng" rules={[{ required: true, message: 'Nhập tên hội đồng.' }]}>
            <Input maxLength={150} />
          </Form.Item>
          <Row gutter={12}>
            <Col xs={24} md={12}>
              <Form.Item name="phong" label="Phòng (nếu có)">
                <Input maxLength={100} />
              </Form.Item>
            </Col>
            <Col xs={24} md={12}>
              <Form.Item name="ghiChu" label="Ghi chú">
                <Input maxLength={500} />
              </Form.Item>
            </Col>
          </Row>
          <Form.Item
            name="maCacGiangVien"
            label="Giảng viên thành viên"
            rules={[{ required: true, message: 'Chọn ít nhất 1 giảng viên.' }]}
          >
            <Select
              mode="multiple"
              showSearch
              optionFilterProp="label"
              placeholder="Chọn giảng viên thành viên"
              loading={giangViens.loading}
              options={(giangViens.data ?? []).map((g) => ({
                value: g.maGiangVien,
                label: `${g.hoTen} (${g.email})`,
              }))}
            />
          </Form.Item>
        </Form>
      </Modal>

      <Modal
        title={`Gán sinh viên — ${daChon?.tenHoiDong ?? ''}`}
        open={ganOpen}
        okText="Gán sinh viên"
        cancelText="Hủy"
        confirmLoading={saving}
        onCancel={() => setGanOpen(false)}
        onOk={() => void ganSinhVien()}
        destroyOnHidden
      >
        <Select
          mode="multiple"
          showSearch
          optionFilterProp="label"
          style={{ width: '100%' }}
          placeholder="Chọn sinh viên đã đăng ký đợt này"
          loading={svCuaDot.loading}
          value={cacSinhVienDaChon}
          onChange={setCacSinhVienDaChon}
          options={(svCuaDot.data ?? []).map((s) => ({
            value: s.maSinhVien,
            label: `${s.hoTen} (${s.maSoSinhVien})`,
          }))}
        />
      </Modal>

      <Modal
        title={`Nhập điểm hội đồng — ${nhapTarget?.hoTen ?? ''}`}
        open={Boolean(nhapTarget)}
        okText="Lưu điểm"
        cancelText="Hủy"
        confirmLoading={saving}
        onCancel={() => setNhapTarget(null)}
        onOk={() => nhapForm.submit()}
        destroyOnHidden
      >
        <Alert
          type="info"
          showIcon
          style={{ marginBottom: 16 }}
          message="Điểm nhập thang 0–10, chỉ bạn thấy điểm của mình cho tới khi đủ mọi thành viên nhập."
        />
        <Form form={nhapForm} layout="vertical" onFinish={submitNhapDiem}>
          <Form.Item
            name="diem"
            label="Điểm hội đồng của tôi (0–10)"
            rules={[
              { required: true, message: 'Nhập điểm hội đồng.' },
              { type: 'number', min: 0, max: 10, message: 'Điểm phải từ 0 đến 10.' },
            ]}
          >
            <InputNumber min={0} max={10} step={0.25} style={{ width: '100%' }} />
          </Form.Item>
          <Form.Item name="ghiChu" label="Ghi chú" rules={[{ max: 500 }]}>
            <Input.TextArea rows={2} maxLength={500} showCount />
          </Form.Item>
        </Form>
      </Modal>
    </div>
  )
}
