const { execFileSync } = require('node:child_process')
const fs = require('node:fs')
const path = require('node:path')

const SQL_SERVER = process.env.CAFENA_SQL_SERVER || '.'
const SQL_DB = process.env.CAFENA_SQL_DB || 'coffee_shop_system'
const QA = { email: 'qa.cafena.e2e@example.com', password: 'QaTest#2026', name: 'QA Cafena', username: 'qacafenae2e' }

/** Runs a query with Windows authentication and returns the trimmed text output. */
function sql(query) {
  return execFileSync('sqlcmd', ['-S', SQL_SERVER, '-E', '-d', SQL_DB, '-h', '-1', '-W', '-b', '-Q', 'SET NOCOUNT ON; ' + query])
    .toString().trim()
}

function sqlFile(file) {
  execFileSync('sqlcmd', ['-S', SQL_SERVER, '-E', '-d', SQL_DB, '-b', '-i', file])
}

/** The shared API key from the git-ignored AppSettings.local.config of the Web API. */
function apiKey() {
  const file = path.join(__dirname, '..', '..', 'WebAPI_CoffeeShop', 'AppSettings.local.config')
  const match = fs.readFileSync(file, 'utf8').match(/key="CafenaApiKey"\s+value="([^"]+)"/)
  if (!match) throw new Error('CafenaApiKey not found in ' + file)
  return match[1]
}

function qaAccountId() {
  const id = sql(`SELECT id FROM Account WHERE email='${QA.email}'`)
  return id ? Number(id) : null
}

async function signIn(page, email = QA.email, password = QA.password) {
  await page.goto('/Signin')
  await page.click('#signIn', { timeout: 3000 }).catch(() => {}) // slides the sign-in panel in, when present
  await page.fill('#loginUserName', email)
  await page.fill('#loginPassword', password)
  await page.click('#btnSignIn')
  // Signed in once the protected sign-in cookie is set.
  for (let i = 0; i < 40; i++) {
    if ((await page.context().cookies()).some((c) => c.name === 'cafena_auth')) return
    await page.waitForTimeout(250)
  }
  throw new Error('Sign-in did not complete for ' + email)
}

module.exports = { sql, sqlFile, apiKey, qaAccountId, signIn, QA }
