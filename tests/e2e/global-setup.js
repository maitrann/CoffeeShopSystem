const path = require('node:path')
const fs = require('node:fs')
const { chromium } = require('@playwright/test')
const { sql, sqlFile, qaAccountId, signIn, QA } = require('./helpers')

/**
 * Prepares a known state: QA vouchers valid this month, a QA buyer account, and that account's cart
 * holding exactly DailyGrind ($75, supplier 1) and Morning Fuel ($45, supplier 2). Writes the ids to .state.json.
 */
module.exports = async (config) => {
  const baseURL = config.projects[0].use.baseURL
  sqlFile(path.join(__dirname, 'seed-qa.sql'))

  const browser = await chromium.launch({ channel: config.projects[0].use.channel })
  const page = await browser.newPage({ baseURL })
  page.on('dialog', (d) => d.accept())

  if (!qaAccountId()) {
    await page.goto('/Signin')
    await page.click('#signUp').catch(() => {})
    await page.fill('#userFullName', QA.name)
    await page.fill('#userName', QA.username)
    await page.fill('#userEmail', QA.email)
    await page.fill('#userPassword', QA.password)
    await page.fill('#confirmPassword', QA.password)
    await page.fill('#userPhone', '0900000099')
    await page.fill('#userAddress', '1 Test Street')
    await Promise.all([page.waitForResponse((r) => /SignUpAccount/i.test(r.url())), page.click('#signUpButton')])
    await page.waitForTimeout(1500)
  }
  const accountId = qaAccountId()
  if (!accountId) throw new Error('Could not create the QA account ' + QA.email)

  sql(`DELETE FROM Cart WHERE idAccount=${accountId} AND Status=1; DELETE FROM Address WHERE idAccount=${accountId};`)
  await signIn(page)
  for (const product of [7, 12]) {
    await page.goto('/Products/Details?idProd=' + product)
    await Promise.all([page.waitForResponse((r) => /AddToCart/i.test(r.url())), page.click('#btnAddToCart')])
  }
  await browser.close()

  const carts = sql(`SELECT CAST(id AS varchar) + ':' + CAST(idProduct AS varchar) FROM Cart WHERE idAccount=${accountId} AND Status=1`)
    .split(/\s+/).filter(Boolean).map((row) => row.split(':').map(Number))
  const cartOf = (product) => (carts.find(([, p]) => p === product) || [])[0]
  const foreignCart = Number(sql(`SELECT TOP 1 id FROM Cart WHERE idAccount<>${accountId} AND Status=1 ORDER BY id`))
  const foreignInvoice = Number(sql(`SELECT TOP 1 id FROM Invoice WHERE idAccount<>${accountId} ORDER BY id`))
  const state = { accountId, dailyGrindCart: cartOf(7), morningFuelCart: cartOf(12), foreignCart, foreignInvoice }
  if (!state.dailyGrindCart || !state.morningFuelCart) throw new Error('Cart setup failed: ' + JSON.stringify(carts))
  fs.writeFileSync(path.join(__dirname, '.state.json'), JSON.stringify(state, null, 2))
}
