import { useEffect } from 'react'
import { useLocation } from 'react-router-dom'

/**
 * Gắn nhãn tên cột vào từng ô (<td data-title="...">) để CSS có thể biến bảng
 * thành danh sách thẻ dọc trên màn hình <1200px — triệt tiêu cuộn ngang ở mọi trang/modal.
 */
function ganNhanCot() {
  document.querySelectorAll<HTMLTableElement>('.ant-table table').forEach((table) => {
    const headers = Array.from(table.querySelectorAll<HTMLTableCellElement>('.ant-table-thead th')).map(
      (th) => th.textContent?.trim() ?? '',
    )
    if (headers.length === 0) return
    table.querySelectorAll<HTMLTableRowElement>('.ant-table-tbody tr').forEach((tr) => {
      Array.from(tr.children).forEach((td, index) => {
        const label = headers[index]
        if (label) td.setAttribute('data-title', label)
      })
    })
  })
}

export function ResponsiveTableLabels() {
  const location = useLocation()
  useEffect(() => {
    ganNhanCot()
    const observer = new MutationObserver(() => ganNhanCot())
    observer.observe(document.body, { childList: true, subtree: true })
    return () => observer.disconnect()
  }, [location.pathname])
  return null
}
