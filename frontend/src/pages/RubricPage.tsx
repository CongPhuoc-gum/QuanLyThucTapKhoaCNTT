import { CopyOutlined, DeleteOutlined, EditOutlined, PlusOutlined, ReloadOutlined, SwapOutlined } from '@ant-design/icons'
import { Alert, App as AntdApp, Button, Card, Col, Descriptions, Form, Input, InputNumber, Modal, Popconfirm, Row, Select, Space, Table, Tag } from 'antd'
import type { TableColumnsType } from 'antd'
import { useState } from 'react'
import { useAuth } from '../auth/AuthContext'
import { DataTable } from '../components/DataTable'
import { PageHeader } from '../components/PageHeader'
import { StatusTag } from '../components/StatusTag'
import { LOAI_RUBRIC, TRANG_THAI_RUBRIC, optionsOf } from '../constants/labels'
import { useAsync, usePagedList } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { R, R_VAN_HANH } from '../layout/navigation'
import type { PagedResult } from '../types/api'
import type { BoRubric, DotOjt } from '../types/models'

interface TieuChiValues {
  tenTieuChi: string
  moTa?: string
  trongSo: number
}

interface RubricValues {
  maDot: string
  loai: string
  tenBo: string
  moTa?: string
  tieuChis: TieuChiValues[]
}

/** Giá trị ô chọn "Mẫu chuẩn" trong bộ lọc / form (maDot rỗng trên API = chưa gắn đợt). */
const MAU_CHUAN_VALUE = '__MAU_CHUAN__'

/** Bộ rubric chấm điểm theo đợt (P4.1) — TBM tạo sẵn mẫu chuẩn hoặc gắn theo đợt; GV/DN xem để chấm. */
export function RubricPage() {
  const { hasRole } = useAuth()
  const { message } = AntdApp.useApp()
  const canManage = hasRole(R.GiaoVu, ...R_VAN_HANH)

  const [maDot, setMaDot] = useState<string | undefined>(undefined)
  const [loai, setLoai] = useState<string | undefined>(undefined)
  const [trangThai, setTrangThai] = useState<string | undefined>(undefined)

  const [detail, setDetail] = useState<BoRubric | null>(null)
  const [formOpen, setFormOpen] = useState(false)
  const [editing, setEditing] = useState<BoRubric | null>(null)
  const [saving, setSaving] = useState(false)
  const [form] = Form.useForm<RubricValues>()

  const dots = useAsync(() => http.get<PagedResult<DotOjt>>('/dot-ojt', { page: 1, pageSize: 100 }).then((r) => r.items), [])
  const list = usePagedList<BoRubric>(
    (page, pageSize) =>
      http.get<PagedResult<BoRubric>>('/rubrics', {
        page,
        pageSize,
        maDot: maDot && maDot !== MAU_CHUAN_VALUE ? maDot : undefined,
        mauChuan: maDot === MAU_CHUAN_VALUE ? true : undefined,
        loai,
        trangThai,
      }),
    [maDot, loai, trangThai],
  )

  const loadDetail = async (record: BoRubric) => {
    try {
      const data = await http.get<BoRubric>(`/rubrics/${record.maBoRubric}`)
      setDetail(data)
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const [cloneOpen, setCloneOpen] = useState(false)
  const [cloneTarget, setCloneTarget] = useState<BoRubric | null>(null)
  const [cloneDotDich, setCloneDotDich] = useState<string | undefined>(undefined)
  const [cloneSaving, setCloneSaving] = useState(false)

  const moNhanBan = (record: BoRubric) => {
    setCloneTarget(record)
    setCloneDotDich(dots.data?.[0]?.maDot)
    setCloneOpen(true)
  }

  const nhanBan = async () => {
    if (!cloneTarget) return
    setCloneSaving(true)
    try {
      await http.post('/rubrics/nhan-ban', {
        maBoRubricNguon: cloneTarget.maBoRubric,
        maDotDich: cloneDotDich || undefined,
      })
      message.success(
        cloneTarget.maDot === null
          ? 'Đã gắn bộ rubric mẫu vào đợt đích (đang hoạt động).'
          : 'Đã nhân bản bộ rubric (bản nháp). Mở chi tiết để sửa trọng số rồi kích hoạt.',
      )
      setCloneOpen(false)
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setCloneSaving(false)
    }
  }

  const openCreate = () => {
    setEditing(null)
    form.resetFields()
    form.setFieldsValue({
      maDot: dots.data?.[0]?.maDot,
      loai: 'DN',
      tieuChis: [
        { tenTieuChi: 'Thái độ, kỷ luật', trongSo: 30 },
        { tenTieuChi: 'Kiến thức chuyên môn', trongSo: 40 },
        { tenTieuChi: 'Kỹ năng làm việc nhóm', trongSo: 30 },
      ],
    })
    setFormOpen(true)
  }

  const openEdit = async (record: BoRubric) => {
    try {
      const data = await http.get<BoRubric>(`/rubrics/${record.maBoRubric}`)
      setEditing(data)
      form.setFieldsValue({
        maDot: data.maDot ?? MAU_CHUAN_VALUE,
        loai: data.loai,
        tenBo: data.tenBo,
        moTa: data.moTa ?? undefined,
        tieuChis: data.tieuChis
          .slice()
          .sort((a, b) => a.thuTu - b.thuTu)
          .map((item) => ({ tenTieuChi: item.tenTieuChi, moTa: item.moTa ?? undefined, trongSo: item.trongSo })),
      })
      setDetail(null)
      setFormOpen(true)
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const submit = async (values: RubricValues) => {
    const tieuChis = (values.tieuChis ?? []).map((item, index) => ({
      tenTieuChi: item.tenTieuChi.trim(),
      moTa: item.moTa?.trim() || null,
      trongSo: item.trongSo,
      thuTu: index + 1,
    }))
    if (!tieuChis.length) {
      message.error('Bộ rubric cần ít nhất 1 tiêu chí.')
      return
    }
    if (tieuChis.reduce((sum, item) => sum + item.trongSo, 0) !== 100) {
      message.error('Tổng trọng số các tiêu chí phải bằng 100.')
      return
    }

    setSaving(true)
    try {
      if (editing) {
        await http.put(`/rubrics/${editing.maBoRubric}`, {
          tenBo: values.tenBo.trim(),
          moTa: values.moTa?.trim() || null,
          tieuChis,
        })
        message.success('Đã cập nhật bộ rubric')
      } else {
        await http.post('/rubrics', {
          maDot: values.maDot === MAU_CHUAN_VALUE ? null : values.maDot,
          loai: values.loai,
          tenBo: values.tenBo.trim(),
          moTa: values.moTa?.trim() || null,
          tieuChis,
        })
        message.success('Đã tạo bộ rubric')
      }
      setFormOpen(false)
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const toggleStatus = async (record: BoRubric) => {
    const next = record.trangThai === 'DangHoatDong' ? 'NgungHoatDong' : 'DangHoatDong'
    try {
      await http.patch(`/rubrics/${record.maBoRubric}/trang-thai`, { trangThai: next })
      message.success(next === 'DangHoatDong' ? 'Đã bật bộ rubric' : 'Đã tạm ngưng bộ rubric')
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const remove = async (record: BoRubric) => {
    try {
      await http.del(`/rubrics/${record.maBoRubric}`)
      message.success('Đã xóa bộ rubric')
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const columns: TableColumnsType<BoRubric> = [
    {
      title: 'Bộ rubric',
      dataIndex: 'tenBo',
      render: (_, record) => (
        <div>
          <div style={{ fontWeight: 600 }}>{record.tenBo}</div>
          <div className="ojt-muted">{record.tenDot ?? 'Mẫu chuẩn (chưa gắn đợt)'}</div>
        </div>
      ),
    },
    {
      title: 'Loại',
      dataIndex: 'loai',
      width: 210,
      render: (value: string) => <StatusTag map={LOAI_RUBRIC} value={value} />,
    },
    {
      title: 'Tiêu chí',
      key: 'tieuChi',
      width: 140,
      render: (_, record) => (
        <span>
          {record.soTieuChi} tiêu chí
          <div className="ojt-muted">Tổng {record.tongTrongSo}%</div>
        </span>
      ),
    },
    {
      title: 'Trạng thái',
      dataIndex: 'trangThai',
      width: 150,
      render: (value: string) => <StatusTag map={TRANG_THAI_RUBRIC} value={value} />,
    },
    {
      title: 'Đã dùng',
      dataIndex: 'daSuDung',
      width: 110,
      render: (value: boolean) => <Tag color={value ? 'purple' : 'default'}>{value ? 'Đã chấm' : 'Chưa dùng'}</Tag>,
    },
    {
      title: '',
      key: 'actions',
      width: 220,
      render: (_, record) => (
        <Space wrap>
          <Button size="small" onClick={() => void loadDetail(record)}>
            Chi tiết
          </Button>
          {canManage ? (
            <>
              <Button
                size="small"
                icon={<CopyOutlined />}
                title="Nhân bản sang đợt khác (bản nháp)"
                onClick={() => moNhanBan(record)}
              />
              <Button
                size="small"
                title="Sửa" icon={<EditOutlined />}
                disabled={record.daSuDung}
                onClick={() => void openEdit(record)}
              />
              <Button size="small" title="Đổi trạng thái" icon={<SwapOutlined />} onClick={() => void toggleStatus(record)} />
              <Popconfirm
                title="Xóa bộ rubric?"
                description="Chỉ xóa được khi chưa có phiếu chấm nào dùng bộ này."
                okText="Xóa"
                cancelText="Hủy"
                onConfirm={() => void remove(record)}
              >
                <Button size="small" danger title="Xóa" icon={<DeleteOutlined />} disabled={record.daSuDung} />
              </Popconfirm>
            </>
          ) : null}
        </Space>
      ),
    },
  ]

  return (
    <div>
      <PageHeader
        title="Bộ rubric chấm điểm"
        description="Mỗi đợt có bộ tiêu chí cho doanh nghiệp (chấm quá trình) và giảng viên (chấm sản phẩm), tổng trọng số 100%."
        actions={
          <Space wrap>
            <Button icon={<ReloadOutlined />} onClick={list.reload}>
              Làm mới
            </Button>
            {canManage ? (
              <Button type="primary" icon={<PlusOutlined />} onClick={openCreate}>
                Tạo bộ rubric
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
              options={[
                { value: MAU_CHUAN_VALUE, label: 'Mẫu chuẩn (chưa gắn đợt)' },
                ...(dots.data ?? []).map((item) => ({ value: item.maDot, label: item.tenDot })),
              ]}
            />
          </Col>
          <Col xs={12} sm={8} md={5}>
            <Select
              allowClear
              placeholder="Loại rubric"
              style={{ width: '100%' }}
              value={loai}
              onChange={setLoai}
              options={optionsOf(LOAI_RUBRIC)}
            />
          </Col>
          <Col xs={12} sm={8} md={5}>
            <Select
              allowClear
              placeholder="Trạng thái"
              style={{ width: '100%' }}
              value={trangThai}
              onChange={setTrangThai}
              options={optionsOf(TRANG_THAI_RUBRIC)}
            />
          </Col>
        </Row>

        <DataTable
          list={list}
          columns={columns}
          rowKey="maBoRubric"
          scrollX={1000}
          emptyText="Chưa có bộ rubric nào"
          renderMobileCard={(r) => (
            <div>
              <div style={{ fontWeight: 600 }}>{r.tenBo}</div>
              <div className="ojt-muted">{r.tenDot ?? 'Mẫu chuẩn (chưa gắn đợt)'}</div>
              <div>
                {r.soTieuChi} tiêu chí · Tổng {r.tongTrongSo}%
              </div>
              <Space wrap style={{ marginTop: 6 }}>
                <StatusTag map={LOAI_RUBRIC} value={r.loai} />
                <StatusTag map={TRANG_THAI_RUBRIC} value={r.trangThai} />
                <Tag color={r.daSuDung ? 'purple' : 'default'}>{r.daSuDung ? 'Đã chấm' : 'Chưa dùng'}</Tag>
              </Space>
              <Space wrap style={{ marginTop: 8 }}>
                <Button size="small" onClick={() => void loadDetail(r)}>
                  Chi tiết
                </Button>
                {canManage ? (
                  <Button size="small" icon={<CopyOutlined />} onClick={() => moNhanBan(r)}>
                    Nhân bản
                  </Button>
                ) : null}
                {canManage ? (
                  <>
                    <Button size="small" icon={<EditOutlined />} disabled={r.daSuDung} onClick={() => void openEdit(r)}>
                      Sửa
                    </Button>
                    <Button size="small" icon={<SwapOutlined />} onClick={() => void toggleStatus(r)}>
                      {r.trangThai === 'DangHoatDong' ? 'Ngưng dùng' : 'Kích hoạt'}
                    </Button>
                    <Popconfirm
                      title="Xóa bộ rubric?"
                      description="Chỉ xóa được khi chưa có phiếu chấm nào dùng bộ này."
                      okText="Xóa"
                      cancelText="Hủy"
                      onConfirm={() => void remove(r)}
                    >
                      <Button size="small" danger icon={<DeleteOutlined />} disabled={r.daSuDung}>
                        Xóa
                      </Button>
                    </Popconfirm>
                  </>
                ) : null}
              </Space>
            </div>
          )}
        />
      </Card>

      <Modal open={Boolean(detail)} title={detail?.tenBo} width="min(960px, 94vw)"
      centered
      styles={{ body: { maxHeight: "72vh", overflowY: "auto", padding: 24 } }} onCancel={() => setDetail(null)}
      footer={null}>
        {detail ? (
          <>
            <Descriptions column={{ xs: 1, sm: 1, md: 2 }} size="small" bordered style={{ marginBottom: 16 }}>
              <Descriptions.Item label="Đợt">{detail.tenDot ?? 'Mẫu chuẩn (chưa gắn đợt)'}</Descriptions.Item>
              <Descriptions.Item label="Loại">
                <StatusTag map={LOAI_RUBRIC} value={detail.loai} />
              </Descriptions.Item>
              <Descriptions.Item label="Trạng thái">
                <StatusTag map={TRANG_THAI_RUBRIC} value={detail.trangThai} />
              </Descriptions.Item>
              <Descriptions.Item label="Tổng trọng số">{detail.tongTrongSo}%</Descriptions.Item>
              <Descriptions.Item label="Người tạo">{detail.nguoiTao ?? '—'}</Descriptions.Item>
              <Descriptions.Item label="Đã dùng để chấm">{detail.daSuDung ? 'Có' : 'Chưa'}</Descriptions.Item>
            </Descriptions>

            {detail.moTa ? <Alert type="info" showIcon message={detail.moTa} style={{ marginBottom: 16 }} /> : null}

            <Table
              rowKey="maTieuChi"
              size="small"
              pagination={false}
              dataSource={detail.tieuChis.slice().sort((a, b) => a.thuTu - b.thuTu)}
              columns={[
                { title: 'Thứ tự', dataIndex: 'thuTu', width: 80 },
                { title: 'Tiêu chí', dataIndex: 'tenTieuChi' },
                { title: 'Mô tả', dataIndex: 'moTa', render: (value: string | null) => value ?? '—' },
                {
                  title: 'Trọng số',
                  dataIndex: 'trongSo',
                  width: 100,
                  align: 'center',
                  render: (value: number) => `${value}%`,
                },
              ]}
            />

            {canManage && !detail.daSuDung ? (
              <Button type="primary" icon={<EditOutlined />} style={{ marginTop: 16 }} onClick={() => void openEdit(detail)}>
                Sửa bộ rubric
              </Button>
            ) : null}
          </>
        ) : null}
      </Modal>

      <Modal
        open={formOpen}
        title={editing ? 'Cập nhật bộ rubric' : 'Tạo bộ rubric'}
        okText="Lưu"
        cancelText="Hủy"
        width={"min(820px, calc(100vw - 32px))"}
        confirmLoading={saving}
        onCancel={() => setFormOpen(false)}
        onOk={() => form.submit()}
        forceRender
      >
        <Form<RubricValues> form={form} layout="vertical" onFinish={submit}>
          <Row gutter={12}>
            <Col xs={24} md={9}>
              <Form.Item
                name="maDot"
                label="Đợt thực tập / Mẫu chuẩn"
                extra="Chọn Mẫu chuẩn để tạo sẵn bộ rubric cho TBM chọn gắn vào đợt lúc Tạo đợt."
                rules={[{ required: true, message: 'Chọn đợt hoặc Mẫu chuẩn.' }]}
              >
                <Select
                  disabled={Boolean(editing)}
                  options={[
                    { value: MAU_CHUAN_VALUE, label: 'Mẫu chuẩn — tạo sẵn để chọn lúc Tạo đợt' },
                    ...(dots.data ?? []).map((item) => ({ value: item.maDot, label: item.tenDot })),
                  ]}
                />
              </Form.Item>
            </Col>
            <Col xs={24} md={7}>
              <Form.Item name="loai" label="Loại rubric" rules={[{ required: true, message: 'Chọn loại.' }]}>
                <Select disabled={Boolean(editing)} options={optionsOf(LOAI_RUBRIC)} />
              </Form.Item>
            </Col>
            <Col xs={24} md={8}>
              <Form.Item name="tenBo" label="Tên bộ" rules={[{ required: true, message: 'Nhập tên bộ.' }, { max: 150 }]}>
                <Input maxLength={150} />
              </Form.Item>
            </Col>
          </Row>
          <Form.Item name="moTa" label="Mô tả" rules={[{ max: 500 }]}>
            <Input.TextArea rows={2} maxLength={500} showCount />
          </Form.Item>

          <Form.List
            name="tieuChis"
            rules={[
              {
                validator: async (_, value: TieuChiValues[]) => {
                  if (!value?.length) throw new Error('Cần ít nhất 1 tiêu chí.')
                  const total = value.reduce((sum, item) => sum + Number(item?.trongSo ?? 0), 0)
                  if (total !== 100) throw new Error(`Tổng trọng số hiện tại là ${total}%, phải bằng 100%.`)
                },
              },
            ]}
          >
            {(fields, { add, remove }, { errors }) => (
              <Space direction="vertical" style={{ width: '100%' }}>
                <Row gutter={8} style={{ fontWeight: 600 }}>
                  <Col xs={24} md={8}>
                    Tên tiêu chí
                  </Col>
                  <Col xs={24} md={10}>
                    Mô tả
                  </Col>
                  <Col xs={8} md={3}>
                    Trọng số (%)
                  </Col>
                  <Col xs={4} md={3} />
                </Row>
                {fields.map((field) => (
                  <Row gutter={8} key={field.key} align="top">
                    <Col xs={24} md={8}>
                      <Form.Item
                        name={[field.name, 'tenTieuChi']}
                        rules={[{ required: true, message: 'Nhập tên.' }, { max: 150 }]}
                        style={{ marginBottom: 8 }}
                      >
                        <Input maxLength={150} placeholder="Tên tiêu chí" />
                      </Form.Item>
                    </Col>
                    <Col xs={24} md={10}>
                      <Form.Item name={[field.name, 'moTa']} style={{ marginBottom: 8 }}>
                        <Input maxLength={500} placeholder="Mô tả (tùy chọn)" />
                      </Form.Item>
                    </Col>
                    <Col xs={8} md={3}>
                      <Form.Item
                        name={[field.name, 'trongSo']}
                        rules={[{ required: true, message: 'Nhập %.' }]}
                        style={{ marginBottom: 8 }}
                      >
                        <InputNumber min={1} max={100} style={{ width: '100%' }} />
                      </Form.Item>
                    </Col>
                    <Col xs={4} md={3}>
                      <Button danger type="text" title="Xóa" icon={<DeleteOutlined />} onClick={() => remove(field.name)} />
                    </Col>
                  </Row>
                ))}
                <Button type="dashed" icon={<PlusOutlined />} onClick={() => add({ trongSo: 10 })} block>
                  Thêm tiêu chí
                </Button>
                <Form.ErrorList errors={errors} />
              </Space>
            )}
          </Form.List>
        </Form>
      </Modal>

      <Modal
        title={`Nhân bản bộ rubric — ${cloneTarget?.tenBo ?? ''}`}
        open={cloneOpen}
        okText="Nhân bản (bản nháp)"
        cancelText="Hủy"
        confirmLoading={cloneSaving}
        onCancel={() => setCloneOpen(false)}
        onOk={() => void nhanBan()}
        destroyOnHidden
      >
        <div style={{ marginBottom: 12 }}>
          Chọn đợt đích. Bản nhân bản ở trạng thái **tạm ngưng** — sửa trọng số/tên rồi kích hoạt khi dùng để chấm.
        </div>
        <Select
          showSearch
          optionFilterProp="label"
          placeholder="Chọn đợt đích"
          style={{ width: '100%' }}
          value={cloneDotDich}
          onChange={setCloneDotDich}
          loading={dots.loading}
          options={(dots.data ?? []).map((d) => ({ value: d.maDot, label: d.tenDot }))}
        />
      </Modal>
    </div>
  )
}
