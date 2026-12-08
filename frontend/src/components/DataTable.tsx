import { Alert, Empty, Grid, Table, type PaginationProps, type TableColumnsType } from 'antd'
import type { ReactNode } from 'react'
import { PAGE_SIZE_OPTIONS } from '../config'
import type { PagedListState } from '../lib/hooks'

interface DataTableProps<T> {
  list: PagedListState<T>
  columns: TableColumnsType<T>
  rowKey: keyof T | ((row: T) => string)
  scrollX?: number
  expandable?: ReactNode
  size?: 'small' | 'middle' | 'large'
  emptyText?: string
}

/**
 * Bảng danh sách chuẩn: phân trang server-side, trạng thái tải, thông báo lỗi.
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
    showTotal: isMobile ? undefined : (total, range) => `${range[0]}–${range[1]} trên ${total} bản ghi`,
    onChange: (page, pageSize) => {
      if (pageSize !== list.pageSize) {
        list.setPageSize(pageSize)
        list.setPage(1)
        return
      }
      list.setPage(page)
    },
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
        emptyText: (
          <Empty
            image={Empty.PRESENTED_IMAGE_SIMPLE}
            description={<span style={{ color: '#64748b' }}>{emptyText}</span>}
            style={{ margin: '12px 0' }}
          />
        ),
      }}
    />
  )
}
