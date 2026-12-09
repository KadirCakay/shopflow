import { useLocation, useNavigate } from 'react-router'
import { useToast } from '../../components/Toast'
import { errorMessage } from '../../lib/errors'
import { useAuth } from '../auth/AuthContext'
import { useCartMutations } from './useCart'

interface AddableProduct {
  id: string
  name: string
  imageUrl: string | null
}

/** "Add to cart" with the shared behaviour: guests go to sign-in, success and failure show a toast. */
export function useAddToCart() {
  const { user } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const { add } = useCartMutations()
  const toast = useToast()

  const addToCart = (product: AddableProduct, quantity = 1, onAdded?: () => void) => {
    if (!user) {
      navigate('/login', { state: { from: location.pathname + location.search } })
      return
    }
    add.mutate(
      { productId: product.id, quantity },
      {
        onSuccess: () => {
          toast({ title: 'Added to cart', description: `${quantity} × ${product.name}`, image: product.imageUrl, action: { label: 'View cart', to: '/cart' } })
          onAdded?.()
        },
        onError: (error) => toast({ title: 'Could not add to cart', description: errorMessage(error), tone: 'error' }),
      },
    )
  }

  return { addToCart, pendingProductId: add.isPending ? add.variables.productId : null }
}
