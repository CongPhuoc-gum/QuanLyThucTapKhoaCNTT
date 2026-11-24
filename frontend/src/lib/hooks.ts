import { useCallback, useEffect, useRef, useState } from 'react'
import { DEFAULT_PAGE_SIZE } from '../config'
import { toApiError } from './http'
import type { PagedResult } from '../types/api'

export interface PagedListState<T> {
  items: T[]
  total: number
  page: number
  pageSize: number
  loading: boolean
  error: string | null
  setPage: (page: number) => void
  setPageSize: (pageSize: number) => void
  reload: () => void
}

/**
 * Hook quản lý danh sách có phân trang.
 * `deps` là các giá trị lọc — đổi giá trị sẽ tự quay về trang 1 và tải lại.
 */
export function usePagedList<T>(
  load: (page: number, pageSize: number) => Promise<PagedResult<T>>,
  deps: unknown[] = [],
  initialPageSize = DEFAULT_PAGE_SIZE,
): PagedListState<T> {
  const loadRef = useRef(load)

  // Cập nhật sau mỗi lần render để effect tải dữ liệu luôn dùng callback mới nhất
  useEffect(() => {
    loadRef.current = load
  })

  const [items, setItems] = useState<T[]>([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(initialPageSize)
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [tick, setTick] = useState(0)

  const depsKey = JSON.stringify(deps)
  const previousKey = useRef(depsKey)

  useEffect(() => {
    if (previousKey.current !== depsKey) {
      previousKey.current = depsKey
      setPage(1)
    }
  }, [depsKey])

  useEffect(() => {
    let active = true
    // Trạng thái tải dữ liệu từ API — setState trong effect là chủ đích
    // oxlint-disable-next-line react/set-state-in-effect
    setLoading(true)
    setError(null)

    loadRef
      .current(page, pageSize)
      .then((result) => {
        if (!active) return
        setItems(result.items)
        setTotal(result.totalItems)
      })
      .catch((err: unknown) => {
        if (!active) return
        setItems([])
        setTotal(0)
        setError(toApiError(err).message)
      })
      .finally(() => {
        if (active) setLoading(false)
      })

    return () => {
      active = false
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [page, pageSize, tick, depsKey])

  const reload = useCallback(() => setTick((value) => value + 1), [])

  return { items, total, page, pageSize, loading, error, setPage, setPageSize, reload }
}

export interface AsyncState<T> {
  data: T | null
  loading: boolean
  error: string | null
  reload: () => void
}

/** Hook tải một đối tượng (chi tiết, danh mục, thống kê…). */
export function useAsync<T>(load: () => Promise<T>, deps: unknown[] = []): AsyncState<T> {
  const loadRef = useRef(load)

  useEffect(() => {
    loadRef.current = load
  })

  const [data, setData] = useState<T | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [tick, setTick] = useState(0)

  const depsKey = JSON.stringify(deps)

  useEffect(() => {
    let active = true
    // Trạng thái tải dữ liệu từ API — setState trong effect là chủ đích
    // oxlint-disable-next-line react/set-state-in-effect
    setLoading(true)
    setError(null)

    loadRef
      .current()
      .then((result) => {
        if (active) setData(result)
      })
      .catch((err: unknown) => {
        if (active) setError(toApiError(err).message)
      })
      .finally(() => {
        if (active) setLoading(false)
      })

    return () => {
      active = false
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [depsKey, tick])

  const reload = useCallback(() => setTick((value) => value + 1), [])

  return { data, loading, error, reload }
}

/** Debounce một giá trị (dùng cho ô tìm kiếm). */
export function useDebounced<T>(value: T, delay = 400): T {
  const [debounced, setDebounced] = useState(value)

  useEffect(() => {
    const timer = window.setTimeout(() => setDebounced(value), delay)
    return () => window.clearTimeout(timer)
  }, [value, delay])

  return debounced
}
