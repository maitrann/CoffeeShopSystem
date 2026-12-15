// S1 – shop registration waits for approval; shops reset their own password with a one-time link.
const fs = require('node:fs')
const path = require('node:path')
const { test, expect } = require('@playwright/test')
const { sql } = require('./helpers')

const PENDING = { email: 'qa.shop.pending@example.com', phone: '0999000001', title: 'QA Pending Shop' }
const ACTIVE = { email: 'qa.shop.active@example.com', phone: '0999000002', title: 'QA Active Shop' }
const OUTBOX = path.join(__dirname, '..', '..', 'WebMVC_CoffeeShopSystem', 'App_Data', 'outbox', 'mail.log')

function removeQaShops() {
  const emails = `'${PENDING.email}','${ACTIVE.email}'`
  sql(`DELETE t FROM SupplierPasswordToken t JOIN Supplier s ON s.id = t.idSupplier WHERE s.email IN (${emails});
       DELETE FROM Supplier WHERE email IN (${emails})`)
}

/** The newest reset link the outbox holds for this e-mail (written after `since`). */
function lastLink(email, since) {
  if (!fs.existsSync(OUTBOX)) return null
  const blocks = fs.readFileSync(OUTBOX, 'utf8').split('----- ').slice(1)
  for (const block of blocks.reverse()) {
    const when = new Date(block.split(/\r?\n/)[0])
    if (when < since) break
    if (block.includes('To: ' + email)) return block.match(/https?:\/\/\S+\/Supplier\/Login\/Reset\?token=[\w-]+/)[0]
  }
  return null
}

async function supplierLogin(request, email, password) {
  const res = await request.get('/Login/GetSupplierLogin', { params: { email, password } })
  return (await res.text()).trim()
}

test.describe.configure({ mode: 'serial' })

test.beforeAll(() => {
  removeQaShops()
  sql(`INSERT INTO Supplier (avatar, image, title, phone, email, address, username, password, requestDate, createDate, isActive, saltKey)
       VALUES ('BLANK', 'No Image', '${ACTIVE.title}', '${ACTIVE.phone}', '${ACTIVE.email}', 'QA street', 'BLANK', 'not-a-usable-password-hash-x', GETDATE(), GETDATE(), 1, 'BLANK')`)
})
test.afterAll(() => removeQaShops())

test.describe('shop registration', () => {
  test('a new shop is pending: hidden, cannot sign in, gets no reset link', async ({ request }) => {
    const since = new Date(Date.now() - 1000)
    const res = await request.get('/BecomeSeller/RegiterSupplier', {
      params: { title: PENDING.title, email: PENDING.email, phone: PENDING.phone, address: 'QA road 1' },
    })
    expect((await res.text()).trim()).toBe('True')
    expect(sql(`SELECT isActive FROM Supplier WHERE email='${PENDING.email}'`)).toBe('0')

    // The response never carries a password; the random one stored is a PBKDF2 hash.
    expect(sql(`SELECT LEFT(password, 6) FROM Supplier WHERE email='${PENDING.email}'`)).toBe('PBKDF2')
    expect(await supplierLogin(request, PENDING.email, 'anything-at-all')).toBe('False')

    const page = await request.get('/Supplier/Login/Forgot')
    expect(page.ok()).toBeTruthy()
    expect(sql(`SELECT COUNT(*) FROM SupplierPasswordToken t JOIN Supplier s ON s.id=t.idSupplier WHERE s.email='${PENDING.email}'`)).toBe('0')
    expect(lastLink(PENDING.email, since)).toBeNull()
  })
})

test.describe('forgot password', () => {
  test('the link sets a new password once; the shop can sign in with it', async ({ page, request }) => {
    const since = new Date(Date.now() - 1000)
    await page.goto('/Supplier/Login')
    await page.click('text=Forgot Password')
    await page.fill('#email', ACTIVE.email)
    await page.click('#btnForgot')
    await expect(page.locator('#forgotSent')).toBeVisible()

    const link = lastLink(ACTIVE.email, since)
    expect(link).toBeTruthy()
    // Only the SHA-256 of the token is stored.
    const token = new URL(link).searchParams.get('token')
    expect(sql(`SELECT COUNT(*) FROM SupplierPasswordToken WHERE tokenHash LIKE '%${token.slice(0, 8)}%'`)).toBe('0')

    await page.goto(link)
    await page.fill('#password', 'NewShop#2026')
    await page.fill('#confirmPassword', 'Different#2026')
    await page.click('#btnReset')
    await expect(page.locator('#resetError')).toContainText('do not match')

    await page.fill('#password', 'NewShop#2026')
    await page.fill('#confirmPassword', 'NewShop#2026')
    await page.click('#btnReset')
    await expect(page.locator('#resetDone')).toBeVisible()

    expect(await supplierLogin(request, ACTIVE.email, 'NewShop#2026')).toBe('True')

    // The same link cannot be used again.
    await page.goto(link)
    await expect(page.locator('#resetInvalid')).toBeVisible()
  })

  test('an unknown e-mail gets the same answer and no link; a made-up token is refused', async ({ page }) => {
    const since = new Date(Date.now() - 1000)
    await page.goto('/Supplier/Login/Forgot')
    await page.fill('#email', 'nobody.here@example.com')
    await page.click('#btnForgot')
    await expect(page.locator('#forgotSent')).toBeVisible()
    expect(lastLink('nobody.here@example.com', since)).toBeNull()

    await page.goto('/Supplier/Login/Reset?token=made-up-token-123')
    await expect(page.locator('#resetInvalid')).toBeVisible()
  })

  test('a newer link voids the older one, and an expired link is refused', async ({ page }) => {
    const ask = async () => {
      const since = new Date(Date.now() - 1000)
      await page.goto('/Supplier/Login/Forgot')
      await page.fill('#email', ACTIVE.email)
      await page.click('#btnForgot')
      await expect(page.locator('#forgotSent')).toBeVisible()
      return lastLink(ACTIVE.email, since)
    }
    const first = await ask()
    await page.waitForTimeout(1100)
    const second = await ask()
    expect(second).not.toBe(first)

    await page.goto(first)
    await expect(page.locator('#resetInvalid')).toBeVisible()

    sql(`UPDATE t SET expiresAt = DATEADD(MINUTE, -1, SYSUTCDATETIME()) FROM SupplierPasswordToken t JOIN Supplier s ON s.id=t.idSupplier
         WHERE s.email='${ACTIVE.email}' AND t.usedAt IS NULL`)
    await page.goto(second)
    await expect(page.locator('#resetInvalid')).toBeVisible()
  })
})
