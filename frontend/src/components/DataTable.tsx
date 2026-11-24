import { Alert, Table, type PaginationProps, type TableColumnsType } from 'antd'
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
 */
export function DataTable<T extends object>({
  list,
  columns,
  rowKey,
  scrollX,
  size = 'middle',
  emptyText = 'Chưa có dữ liệu',
}: DataTableProps<T>) {
  if (list.error) {
    return <Alert type="error" showIcon message="Không tải được danh sách" description={list.error} />
  }

  const pagination: PaginationProps = {
    current: list.page,
    pageSize: list.pageSize,
    total: list.total,
    showSizeChanger: true,
    pageSizeOptions: PAGE_SIZE_OPTIONS,
    showTotal: (total, range) => `${range[0]}–${range[1]} trên ${total} bản ghi`,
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
      size={size}
      scroll={scrollX ? { x: scrollX } : undefined}
      locale={{ emptyText }}
    />
  )
}
