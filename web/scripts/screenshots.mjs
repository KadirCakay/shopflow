// Takes the README screenshots and the demo GIF from a running stack (docker compose up).
//
//   npm run screenshots
//
// Uses an installed Chrome or Edge through playwright-core (no browser download).
// BROWSER_CHANNEL=chrome|msedge (default msedge), BASE_URL (default http://localhost:3000).
// The GIF needs ffmpeg on PATH; without it only the PNGs are written.
// Note: it places a real (fake-paid) order as the demo customer.
import { execFileSync } from 'node:child_process'
import { mkdirSync, rmSync } from 'node:fs'
import { join, resolve } from 'node:path'
import { chromium } from 'playwright-core'

const BASE = process.env.BASE_URL ?? 'http://localhost:3000'
const CHANNEL = process.env.BROWSER_CHANNEL ?? 'msedge'
const OUT = resolve(import.meta.dirname, '../../docs/images')
const FRAMES = join(OUT, '.frames')
const CUSTOMER = { email: 'customer@shopflow.local', password: process.env.SEED_CUSTOMER_PASSWORD ?? 'Customer123!' }
const ADMIN = { email: 'admin@shopflow.local', password: process.env.SEED_ADMIN_PASSWORD ?? 'Admin12345!' }
const PRODUCT_SLUG = 'ultrabook-pro-14'

rmSync(FRAMES, { recursive: true, force: true })
mkdirSync(FRAMES, { recursive: true })

const browser = await chromium.launch({ channel: CHANNEL })
const page = await browser.newPage({ viewport: { width: 1280, height: 800 } })
let frameNumber = 0

/** Saves a README screenshot (optional) and a frame of the demo GIF. */
async function capture(name) {
  await page.waitForLoadState('networkidle')
  await page.waitForTimeout(400) // let images and charts settle
  if (name) await page.screenshot({ path: join(OUT, `${name}.png`) })
  await page.screenshot({ path: join(FRAMES, `${String(++frameNumber).padStart(2, '0')}.png`) })
}

async function signIn({ email, password }) {
  for (let attempt = 1; ; attempt++) {
    await page.goto(`${BASE}/login`)
    await page.getByLabel('Email').fill(email)
    await page.getByLabel('Password').fill(password)
    await page.getByRole('button', { name: 'Sign in', exact: true }).click()
    try {
      await page.waitForURL((url) => !url.pathname.startsWith('/login'), { timeout: 5000 })
      return
    } catch (error) {
      if (attempt === 4) throw error
      console.log('Login was rate limited, waiting 20 s…')
      await page.waitForTimeout(20_000)
    }
  }
}

// --- Customer: browse, buy, see the order ---
await signIn(CUSTOMER)
await page.goto(`${BASE}/cart`)
const emptyCart = page.getByRole('button', { name: 'Empty cart' })
if (await emptyCart.isVisible()) {
  await emptyCart.click()
  await page.getByText('Your cart is empty').waitFor()
}

await page.goto(BASE)
await capture('home')

await page.goto(`${BASE}/products?onSale=true&sort=discount`)
await capture('products')

await page.goto(`${BASE}/products/${PRODUCT_SLUG}`)
await capture('product-detail')
await page.getByRole('heading', { name: 'Customer reviews' }).scrollIntoViewIfNeeded()
await capture('reviews')
await page.evaluate(() => window.scrollTo(0, 0))
await page.getByRole('button', { name: 'Add to cart' }).first().click()
await page.getByText('Added to cart').waitFor()
await capture()

await page.goto(`${BASE}/cart`)
await capture('cart')

await page.getByRole('link', { name: 'Proceed to checkout' }).click()
if (await page.getByText('Add a delivery address to continue.').isVisible()) {
  await page.getByRole('button', { name: '+ Add new address' }).click()
  await page.getByLabel('Recipient').fill('Demo Customer')
  await page.getByLabel('Phone').fill('+90 555 123 4567')
  await page.getByLabel('City').fill('Istanbul')
  await page.getByLabel('District').fill('Kadikoy')
  await page.getByLabel('Postal code').fill('34710')
  await page.getByLabel('Address').fill('Moda Cd. 1')
  await page.getByRole('button', { name: 'Save address' }).click()
}
await page.getByLabel('Card number').fill('4111 1111 1111 1111')
await page.getByLabel('Name on card').fill('DEMO CUSTOMER')
await page.getByLabel('Expiry month').fill('12')
await page.getByLabel('Expiry year').fill('2030')
await page.getByLabel('CVV').fill('123')
await capture('checkout')

await page.getByRole('button', { name: /^Pay / }).click()
await page.waitForURL(/\/orders\/[0-9a-f-]+$/)
await capture('order')

// Mobile view of the catalog
await page.setViewportSize({ width: 390, height: 844 })
await page.goto(`${BASE}/products`)
await page.waitForLoadState('networkidle')
await page.screenshot({ path: join(OUT, 'mobile-products.png') })
await page.setViewportSize({ width: 1280, height: 800 })

// --- Admin: dashboard and order management ---
await signIn(ADMIN)
await page.goto(`${BASE}/admin`)
await capture('admin-dashboard')
await page.goto(`${BASE}/admin/orders`)
await capture('admin-orders')
await page.goto(`${BASE}/admin/products`)
await capture('admin-products')

await browser.close()

// --- Demo GIF: one frame per step, 1.5 s each, scaled to 960 px with an optimised palette ---
try {
  execFileSync(
    'ffmpeg',
    [
      '-y', '-loglevel', 'error',
      '-framerate', '1/1.5', '-i', join(FRAMES, '%02d.png'),
      '-vf', 'fps=4,scale=960:-1:flags=lanczos,split[a][b];[a]palettegen=stats_mode=diff[p];[b][p]paletteuse=dither=bayer:bayer_scale=4',
      '-loop', '0', join(OUT, 'demo.gif'),
    ],
    { stdio: 'inherit' },
  )
  console.log('Wrote docs/images/demo.gif')
} catch {
  console.warn('ffmpeg not found or failed: skipped demo.gif (PNG screenshots were written).')
}
rmSync(FRAMES, { recursive: true, force: true })
console.log(`Screenshots in ${OUT}`)
