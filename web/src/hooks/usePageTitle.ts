import { useEffect } from 'react'

/** Sets the browser tab title: "Wireless Mouse | ShopFlow". */
export function usePageTitle(title: string | undefined) {
  useEffect(() => {
    document.title = title ? `${title} | ShopFlow` : 'ShopFlow — Online shopping'
  }, [title])
}
