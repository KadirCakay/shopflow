import { useQuery } from '@tanstack/react-query'
import { catalogApi } from '../../api/endpoints'
import { queryKeys } from '../../lib/queryKeys'
import type { Category } from '../../types/api'

export function useCategories() {
  return useQuery({ queryKey: queryKeys.categories, queryFn: catalogApi.categories, staleTime: 10 * 60_000 })
}

/** Flattens the tree into "Parent", "— Child" options for a <select>. */
export function flattenCategories(categories: Category[], depth = 0): { id: string; label: string }[] {
  return categories.flatMap((c) => [{ id: c.id, label: `${'— '.repeat(depth)}${c.name}` }, ...flattenCategories(c.children, depth + 1)])
}
