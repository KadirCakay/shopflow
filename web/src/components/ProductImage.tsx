import { useState } from 'react'
import { PackageIcon } from './Icons'

/** Product photo with a neutral placeholder when the URL is missing or fails to load. */
export function ProductImage({ src, alt, className = '' }: { src: string | null; alt: string; className?: string }) {
  const [failed, setFailed] = useState(false)
  if (!src || failed) {
    return (
      <div className={`flex items-center justify-center bg-gradient-to-br from-brand-50 to-slate-100 text-brand-300 ${className}`} role="img" aria-label={alt}>
        <PackageIcon size={40} />
      </div>
    )
  }
  return <img src={src} alt={alt} loading="lazy" decoding="async" onError={() => setFailed(true)} className={`object-cover ${className}`} />
}
