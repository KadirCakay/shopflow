import { useEffect, useState } from 'react'
import { Link } from 'react-router'
import { ChevronLeftIcon, ChevronRightIcon } from '../../components/Icons'

export interface HeroSlide {
  eyebrow: string
  title: string
  text: string
  cta: string
  to: string
  image: string
  background: string
}

const AUTO_ADVANCE_MS = 6000

/** Rotating banner. Pauses while hovered or focused, and never auto-rotates for users who prefer reduced motion. */
export function HeroCarousel({ slides }: { slides: HeroSlide[] }) {
  const [index, setIndex] = useState(0)
  const [paused, setPaused] = useState(false)
  const count = slides.length

  useEffect(() => {
    const reducedMotion = window.matchMedia?.('(prefers-reduced-motion: reduce)').matches
    if (paused || reducedMotion || count < 2) return
    const timer = setInterval(() => setIndex((i) => (i + 1) % count), AUTO_ADVANCE_MS)
    return () => clearInterval(timer)
  }, [paused, count])

  const go = (next: number) => setIndex((next + count) % count)

  return (
    <section
      aria-roledescription="carousel"
      aria-label="Featured offers"
      className="relative overflow-hidden rounded-2xl shadow-sm"
      onMouseEnter={() => setPaused(true)}
      onMouseLeave={() => setPaused(false)}
      onFocus={() => setPaused(true)}
      onBlur={() => setPaused(false)}
    >
      <div className="flex transition-transform duration-700 ease-out" style={{ transform: `translateX(-${index * 100}%)` }}>
        {slides.map((slide, i) => (
          <div
            key={slide.title}
            role="group"
            aria-roledescription="slide"
            aria-label={`${i + 1} of ${count}`}
            aria-hidden={i !== index}
            className={`grid w-full shrink-0 items-center gap-6 px-6 py-8 sm:px-16 md:grid-cols-[1fr_auto] md:py-10 ${slide.background}`}
          >
            <div className="max-w-xl text-white">
              <p className="text-sm font-semibold tracking-wider text-white/80 uppercase">{slide.eyebrow}</p>
              <h2 className="mt-2 text-3xl leading-tight font-extrabold sm:text-4xl lg:text-5xl">{slide.title}</h2>
              <p className="mt-3 text-base text-white/85 sm:text-lg">{slide.text}</p>
              <Link to={slide.to} tabIndex={i === index ? 0 : -1} className="btn mt-6 bg-white px-6 py-3 text-base font-semibold text-slate-900 shadow hover:bg-slate-100">
                {slide.cta}
              </Link>
            </div>
            <img
              src={slide.image}
              alt=""
              className="hidden h-56 w-56 rounded-2xl object-cover shadow-2xl ring-4 ring-white/30 md:block lg:h-72 lg:w-72"
              loading={i === 0 ? 'eager' : 'lazy'}
            />
          </div>
        ))}
      </div>

      {count > 1 && (
        <>
          <button type="button" onClick={() => go(index - 1)} aria-label="Previous slide" className="absolute top-1/2 left-3 hidden h-10 w-10 -translate-y-1/2 items-center justify-center rounded-full bg-white/80 text-slate-800 shadow hover:bg-white sm:flex">
            <ChevronLeftIcon />
          </button>
          <button type="button" onClick={() => go(index + 1)} aria-label="Next slide" className="absolute top-1/2 right-3 hidden h-10 w-10 -translate-y-1/2 items-center justify-center rounded-full bg-white/80 text-slate-800 shadow hover:bg-white sm:flex">
            <ChevronRightIcon />
          </button>
          <div className="absolute bottom-3 left-1/2 flex -translate-x-1/2 gap-2">
            {slides.map((slide, i) => (
              <button
                key={slide.title}
                type="button"
                onClick={() => go(i)}
                aria-label={`Go to slide ${i + 1}`}
                aria-current={i === index}
                className={`h-2 rounded-full transition-all ${i === index ? 'w-6 bg-white' : 'w-2 bg-white/50 hover:bg-white/80'}`}
              />
            ))}
          </div>
        </>
      )}
    </section>
  )
}
