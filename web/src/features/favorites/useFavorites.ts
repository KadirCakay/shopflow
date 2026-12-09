import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useLocation, useNavigate } from 'react-router'
import { favoriteApi } from '../../api/endpoints'
import { useToast } from '../../components/Toast'
import { errorMessage } from '../../lib/errors'
import { queryKeys } from '../../lib/queryKeys'
import { useAuth } from '../auth/AuthContext'

/** Ids of the signed-in user's favorites, used to fill in the heart on every product card. */
export function useFavoriteIds() {
  const { user } = useAuth()
  return useQuery({ queryKey: queryKeys.favoriteIds, queryFn: favoriteApi.ids, enabled: user !== null, staleTime: 5 * 60_000 })
}

export function useFavorites() {
  const { user } = useAuth()
  return useQuery({ queryKey: queryKeys.favorites, queryFn: favoriteApi.list, enabled: user !== null })
}

/**
 * Adds or removes a favorite. The heart changes immediately (optimistic update) and is rolled back if the
 * request fails. Guests are sent to the sign-in page first.
 */
export function useToggleFavorite() {
  const { user } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const queryClient = useQueryClient()
  const toast = useToast()

  const mutation = useMutation({
    mutationFn: ({ productId, favorite }: { productId: string; favorite: boolean }) =>
      favorite ? favoriteApi.add(productId) : favoriteApi.remove(productId),
    onMutate: async ({ productId, favorite }) => {
      await queryClient.cancelQueries({ queryKey: queryKeys.favoriteIds })
      const previous = queryClient.getQueryData<string[]>(queryKeys.favoriteIds)
      queryClient.setQueryData<string[]>(queryKeys.favoriteIds, (ids = []) =>
        favorite ? [productId, ...ids.filter((id) => id !== productId)] : ids.filter((id) => id !== productId),
      )
      return { previous }
    },
    onError: (error, _variables, context) => {
      queryClient.setQueryData(queryKeys.favoriteIds, context?.previous)
      toast({ title: 'Could not update favorites', description: errorMessage(error), tone: 'error' })
    },
    onSettled: () => queryClient.invalidateQueries({ queryKey: ['favorites'] }),
  })

  return (productId: string, favorite: boolean) => {
    if (!user) {
      navigate('/login', { state: { from: location.pathname + location.search } })
      return
    }
    mutation.mutate({ productId, favorite })
  }
}
