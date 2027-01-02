import { Alert, Card, Grid, Pagination, Space, Table, type PaginationProps, type TableColumnsType } from 'antd'
import type { ReactNode } from 'react'
import { PAGE_SIZE_OPTIONS } from '../config'
import type { PagedListState } from '../lib/hooks'
import { EmptyState } from './EmptyState'

interface DataTableProps<T> {
  list: PagedListState<T>
  columns: TableColumnsType<T>
  rowKey: keyof T | ((row: T) => string)
  /** Giữ lại để tương thích chữ ký cũ; bảng hiện tự co giãn, không còn cuộn ngang. */
  scrollX?: number
  expandable?: ReactNode
  size?: 'small' | 'middle' | 'large'
  emptyText?: string
  /** Nút hành động trong trạng thái trống (vd. "Tạo mới"). */
  emptyAction?: ReactNode
  /** Hiển thị dạng thẻ xếp chồng trên màn hình hẹp thay cho bảng cuộn ngang. */
  renderMobileCard?: (row: T) => ReactNode
}

/**
 * Bảng danh sách chuẩn (U1): phân trang server-side mặc định 20 dòng/trang (xem DEFAULT_PAGE_SIZE),
 * luôn hiển thị tổng số bản ghi, trạng thái tải/lỗi/trống thống nhất.
 * Mọi trang danh sách đều dùng component này để đồng nhất cách hiển thị.
 *
 * Màn hình hẹp: bảng luôn cuộn ngang (không bóp cột), phân trang rút gọn.
 */
export function DataTable<T extends object>({
  list,
  columns,
  rowKey,
  size = 'middle',
  emptyText = 'Chưa có dữ liệu',
  emptyAction,
  renderMobileCard,
}: DataTableProps<T>) {
  const screens = Grid.useBreakpoint()
  const isMobile = screens.md === false

  if (list.error) {
    return <Alert type="error" showIcon message="Không tải được danh sách" description={list.error} />
  }

  const pagination: PaginationProps = {
    current: list.page,
    pageSize: list.pageSize,
    total: list.total,
    simple: isMobile,
    showSizeChanger: !isMobile,
    pageSizeOptions: PAGE_SIZE_OPTIONS,
    size: isMobile ? 'small' : undefined,
    responsive: true,
    showTotal: (total, range) =>
      isMobile ? `Tổng ${total}` : `${range[0]}–${range[1]} trên ${total} bản ghi`,
    onChange: (page, pageSize) => {
      if (pageSize !== list.pageSize) {
        list.setPageSize(pageSize)
        list.setPage(1)
        return
      }
      list.setPage(page)
    },
  }

  // Mobile card: ưu tiên card riêng từng trang; chưa có thì tự sinh từ columns để không phải cuộn ngang.
  const renderTheTuSinh = (row: T, rowIndex: number) => (
    <Space direction="vertical" size={4} style={{ width: '100%' }}>
      {columns.flatMap((col) =>
        Array.isArray((col as { children?: unknown }).children)
          ? ((col as { children: TableColumnsType<T> }).children ?? [])
          : [col],
      ).map((col, index) => {
        const c = col as {
          title?: unknown
          dataIndex?: keyof T | (keyof T)[]
          render?: (value: unknown, record: T, ri: number) => ReactNode
        }
        const raw =
          c.dataIndex !== undefined
            ? Array.isArray(c.dataIndex)
              ? c.dataIndex.map((k) => (row as Record<string, unknown>)[k as string]).join(' · ')
              : (row as Record<string, unknown>)[c.dataIndex as string]
            : undefined
        const value = c.render ? c.render(raw, row, rowIndex) : raw
        if (value === null || value === undefined || value === '') return null
        const tieuDe = typeof c.title === 'string' ? c.title : ''
        return (
          <div key={index} style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
            {tieuDe ? <span style={{ color: '#64748b', minWidth: 110 }}>{tieuDe}:</span> : null}
            <span style={{ flex: 1, minWidth: 0, wordBreak: 'break-word' }}>{value as ReactNode}</span>
          </div>
        )
      })}
    </Space>
  )

  if (isMobile) {
    const keyOf = (row: T) =>
      typeof rowKey === 'function' ? (rowKey as (r: T) => string)(row) : String(row[rowKey as keyof T])
    return (
      <>
        {list.loading ? (
          <EmptyState title="Đang tải dữ liệu…" />
        ) : list.items.length === 0 ? (
          <EmptyState title={emptyText} action={emptyAction} />
        ) : (
          <Space direction="vertical" size={10} style={{ width: '100%' }}>
            {list.items.map((row, index) => (
              <Card key={keyOf(row)} size="small">
                {renderMobileCard ? renderMobileCard(row) : renderTheTuSinh(row, index)}
              </Card>
            ))}
          </Space>
        )}
        <div style={{ marginTop: 12, display: 'flex', justifyContent: 'flex-end' }}>
          <Pagination {...pagination} />
        </div>
      </>
    )
  }

  return (
    <Table<T>
      rowKey={rowKey as never}
      columns={columns}
      dataSource={list.items}
      loading={list.loading}
      pagination={pagination}
      size={isMobile ? 'small' : size}
      // Không ép chiều rộng cố định / cuộn ngang: bảng tự co giãn theo khung, ô dài xuống dòng.
      tableLayout="auto"
      locale={{
        emptyText: <EmptyState title={emptyText} action={emptyAction} />,
      }}
    />
  )
}
