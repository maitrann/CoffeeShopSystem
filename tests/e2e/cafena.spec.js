// @ts-check
const fs = require('node:fs')
const path = require('node:path')
const { test, expect } = require('@playwright/test')
const { sql, apiKey, signIn } = require('./helpers')

const state = () => JSON.parse(fs.readFileSync(path.join(__dirname, '.state.json'), 'utf8'))
const apiURL = process.env.CAFENA_API_URL || 'http://localhost:49845'

// DailyGrind $75 (supplier 1) + Morning Fuel $45 (supplier 2) = $120.
// QA vouchers: QA-S1 / QA-S2 = $2 off per shop, QA-C10 = $10 off over $100. Fee = 2% of each shop's amount after its voucher.
const checkoutUrl = (s, extra = '') =>
  `/CheckOut?lsCartCheckout=${s.dailyGrindCart},${s.morningFuelCart}&lsIdVoucherSupp=QA-S1,QA-S2&idVoucherCafe=QA-C10${extra}`

test.beforeEach(async ({ page }) => {
  page.on('dialog', (d) => d.accept())
})

test.describe('cart and vouchers', () => {
  test('every supplier group shows on load and the best valid vouchers apply', async ({ page }) => {
    await signIn(page)
    await page.goto('/Cart')
    await expect(page.locator('[id^="cartTable-"]')).toHaveCount(2)
    for (const table of await page.locator('[id^="cartTable-"]').all()) await expect(table).toBeVisible()
    await page.click('text=SELECT ALL')
    await expect(page.locator('#amountSelect')).toHaveText('106.00') // 120 - 2 - 2 - 10
  })

  test('the voucher list offers no expired voucher', async ({ page }) => {
    await signIn(page)
    await page.goto('/Cart')
    await page.click('text=SELECT ALL')
    await expect(page.locator('#amountSelect')).toHaveText('106.00')
    await page.click('#btnSelectV_Cafena')
    await page.locator('input[id^="checkbox-"]').first().waitFor({ state: 'attached' }) // the list loads after the click
    const ids = await page.locator('input[id^="checkbox-"]').evaluateAll((els) => els.map((e) => e.id.slice(9)))
    expect(ids.length).toBeGreaterThan(0)
    expect(ids.every((id) => id.startsWith('QA-'))).toBeTruthy()
  })
})

test.describe('checkout is priced on the server', () => {
  test('total = 120 - 4 - 10 + 2.32 fee', async ({ page }) => {
    await signIn(page)
    await page.goto(checkoutUrl(state()))
    await expect(page.locator('#totalPayment')).toHaveText('108.32')
  })

  test('a price written in the URL is ignored', async ({ page }) => {
    await signIn(page)
    await page.goto(checkoutUrl(state(), '&priceTotal=1.00'))
    await expect(page.locator('#totalPayment')).toHaveText('108.32')
  })

  test('expired voucher ids are ignored', async ({ page }) => {
    const s = state()
    await signIn(page)
    await page.goto(`/CheckOut?lsCartCheckout=${s.dailyGrindCart},${s.morningFuelCart}&lsIdVoucherSupp=SV004&idVoucherCafe=ADMIN002`)
    await expect(page.locator('#totalPayment')).toHaveText('122.40') // 120 + 2% fee, no discount
  })

  test("another account's cart is refused", async ({ page }) => {
    const s = state()
    await signIn(page)
    await page.goto(`/CheckOut?lsCartCheckout=${s.dailyGrindCart},${s.foreignCart}`)
    await expect(page).toHaveURL(/\/Cart$/i)
    await page.goto(`/CheckOut/PaymentWithPaypal?priceTotal=1&address=x&lsIdCart=${s.foreignCart}`)
    await expect(page).toHaveURL(/\/Cart$/i)
  })
})

test.describe('delivery address', () => {
  test('no hard-coded owner address; a typed address is saved and offered next time', async ({ page }) => {
    const s = state()
    sql(`DELETE FROM Address WHERE idAccount=${s.accountId}`)
    await signIn(page)
    await page.goto(checkoutUrl(s))
    await expect(page.locator('.i1xLmh')).not.toContainText('866153730')
    await expect(page.locator('#addressNew')).toBeVisible()

    await page.goto(`/CheckOut/PaymentWithPaypal?address=%20&lsIdCart=${s.dailyGrindCart}`)
    await expect(page.locator('#addressError')).toBeVisible()

    await page.goto(checkoutUrl(s))
    await page.fill('#addressNew', '1 Test Street, Thu Duc')
    await page.click('#btnPaymentPaypal') // PayPal is not configured locally: the address is saved before that step
    await expect.poll(() => sql(`SELECT address FROM Address WHERE idAccount=${s.accountId}`)).toBe('1 Test Street, Thu Duc')

    await page.goto(checkoutUrl(s))
    await expect(page.locator('#addressSelect option').first()).toHaveText('1 Test Street, Thu Duc (default)')
  })

  test("another account's order is not shown", async ({ page }) => {
    await signIn(page)
    await page.goto('/Orders/Details/' + state().foreignInvoice)
    await expect(page).toHaveURL(/\/Orders$/i)
  })
})

test.describe('sign-in and API', () => {
  test('the API refuses calls without the shared key', async ({ request }) => {
    const url = `${apiURL}/api/CartAPI/GetCart?idAccount=${state().accountId}`
    expect((await request.get(url)).status()).toBe(401)
    expect((await request.get(url, { headers: { 'X-Cafena-Api-Key': 'wrong' } })).status()).toBe(401)
    expect((await request.get(url, { headers: { 'X-Cafena-Api-Key': apiKey() } })).status()).toBe(200)
  })

  test('a forged plain cookie does not sign anyone in', async ({ page, context, baseURL }) => {
    const domain = new URL(baseURL).hostname
    await context.addCookies([{ name: 'userInfo', value: 'userId=7&userName=x', domain, path: '/' }])
    await page.goto('/Cart')
    await expect(page).toHaveURL(/Signin/i)
    await context.addCookies([{ name: 'supplierInfo', value: 'supplierId=1&supplierEmail=x', domain, path: '/' }])
    await page.goto('/Supplier/OrdersManagement')
    await expect(page).toHaveURL(/Supplier\/Login/i)
  })

  test('a forged cookie next to a real sign-in is ignored; a tampered sign-in cookie signs out', async ({ page, context, baseURL }) => {
    const s = state()
    const domain = new URL(baseURL).hostname
    await signIn(page)
    const names = (await context.cookies()).map((c) => c.name)
    expect(names).toContain('cafena_auth')
    expect(names).not.toContain('userInfo')
    await context.addCookies([{ name: 'userInfo', value: 'userId=7&userName=x', domain, path: '/' }])
    await page.goto(`/CheckOut?lsCartCheckout=${s.foreignCart}`)
    await expect(page).toHaveURL(/\/Cart$/i)

    const auth = (await context.cookies()).find((c) => c.name === 'cafena_auth')
    await context.clearCookies()
    await context.addCookies([{ name: 'cafena_auth', value: auth.value.slice(0, -6) + 'AAAAA1', domain, path: '/' }])
    await page.goto('/Cart')
    await expect(page).toHaveURL(/Signin/i)
  })

  test('logout ends the session', async ({ page }) => {
    await signIn(page)
    await page.goto('/Logout')
    await page.goto('/Cart')
    await expect(page).toHaveURL(/Signin/i)
  })
})

test.describe('pages that used to fail', () => {
  test('/Voucher goes to the cart and Revenues needs a supplier sign-in', async ({ page }) => {
    await page.goto('/Voucher')
    await expect(page).toHaveURL(/Signin|\/Cart$/i)
    await page.goto('/Supplier/Revenues')
    await expect(page).toHaveURL(/Supplier\/Login/i)
  })

  test('no missing local assets on the main pages', async ({ page, baseURL }) => {
    const missing = []
    page.on('response', (r) => { if (r.status() === 404 && r.url().startsWith(baseURL)) missing.push(r.url()) })
    await signIn(page)
    for (const p of ['/Products', '/Products/Details?idProd=12', '/Blogs', '/Favorites', '/Orders', '/BecomeSeller', '/Cart']) {
      await page.goto(p)
    }
    expect([...new Set(missing)].filter((u) => !/favicon/i.test(u))).toEqual([])
  })
})
