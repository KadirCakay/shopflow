import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { cartApi } from '../../api/endpoints'
import { queryKeys } from '../../lib/queryKeys'
import type { Cart } from '../../types/api'
import { useAuth } from '../auth/AuthContext'

export function useCart() {
  const { user } = useAuth()
  return useQuery({ queryKey: queryKeys.cart, queryFn: cartApi.get, enabled: user !== null })
}

/** Cart mutations. Endpoints that return the cart write it straight into the cache (no refetch). */
export function useCartMutations() {
  const queryClient = useQueryClient()
  const setCart = (cart: Cart) => queryClient.setQueryData(queryKeys.cart, cart)
  const refetch = () => queryClient.invalidateQueries({ queryKey: queryKeys.cart })

  return {
    add: useMutation({ mutationFn: ({ productId, quantity }: { productId: string; quantity: number }) => cartApi.add(productId, quantity), onSuccess: setCart }),
    update: useMutation({
      mutationFn: ({ productId, quantity }: { productId: string; quantity: number }) => cartApi.update(productId, quantity),
      onSuccess: setCart,
    }),
    remove: useMutation({ mutationFn: cartApi.remove, onSuccess: refetch }),
    clear: useMutation({ mutationFn: cartApi.clear, onSuccess: refetch }),
  }
}
