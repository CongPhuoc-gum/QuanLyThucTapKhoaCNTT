import { Alert, Card, Grid, Pagination, Space, Table, type PaginationProps, type TableColumnsType } from 'antd'
import type { ReactNode } from 'react'
import { PAGE_SIZE_OPTIONS } from '../config'
import type { PagedListState } from '../lib/hooks'
import { EmptyState } from './EmptyState'

interface DataTableProps<T> {
  list: PagedListState<T>
  columns: TableColumnsType<T>
  rowKey: keyof T | ((row: T) => string)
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
  scrollX,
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

  if (isMobile && renderMobileCard) {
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
            {list.items.map((row) => (
              <Card key={keyOf(row)} size="small">
                {renderMobileCard(row)}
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
      scroll={scrollX ? { x: scrollX } : { x: 'max-content' }}
      locale={{
        emptyText: <EmptyState title={emptyText} action={emptyAction} />,
      }}
    />
  )
}
