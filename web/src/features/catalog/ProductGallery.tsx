import { useState } from 'react'
import { ProductImage } from '../../components/ProductImage'

/** Product photo that zooms in where the mouse pointer is; a plain image on touch screens. */
export function ProductGallery({ src, alt }: { src: string | null; alt: string }) {
  const [origin, setOrigin] = useState<string | null>(null)
  const [failed, setFailed] = useState(false)

  if (!src || failed) return <ProductImage src={null} alt={alt} className="card aspect-square w-full" />

  return (
    <div
      className="card relative aspect-square cursor-zoom-in overflow-hidden bg-white"
      onPointerMove={(e) => {
        if (e.pointerType !== 'mouse') return
        const rect = e.currentTarget.getBoundingClientRect()
        setOrigin(`${((e.clientX - rect.left) / rect.width) * 100}% ${((e.clientY - rect.top) / rect.height) * 100}%`)
      }}
      onPointerLeave={() => setOrigin(null)}
    >
      <img
        src={src}
        alt={alt}
        onError={() => setFailed(true)}
        style={{ transformOrigin: origin ?? 'center' }}
        className={`h-full w-full object-cover transition-transform duration-200 ${origin ? 'scale-[2]' : ''}`}
      />
      {!origin && <span className="absolute right-3 bottom-3 hidden rounded-full bg-white/90 px-3 py-1 text-xs text-slate-600 shadow md:block">Hover to zoom</span>}
    </div>
  )
}
