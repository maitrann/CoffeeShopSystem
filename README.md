# Cafena – Coffee Shop System

A coffee marketplace: customers browse products from several suppliers, fill a cart, apply shop and Cafena vouchers and pay with PayPal (sandbox); suppliers have their own area.

Two ASP.NET projects on .NET Framework 4.8:

| Project | What it is |
|---|---|
| `WebAPI_CoffeeShop` | ASP.NET Web API 2 + Entity Framework 6 (database-first, `Utilities/CoffeeShopSystemModel.edmx`), Repository pattern. Owns the database. |
| `WebMVC_CoffeeShopSystem` | ASP.NET MVC 5 site (customers, plus the `Supplier` area). Calls the API server-to-server through `CallRESTful/*`. |

Database: SQL Server, database `coffee_shop_system` (24 tables: Account, Address, Product, Category, Supplier, Cart, Voucher, Invoice, InvoiceDetails, InvoiceSupplier, InvoiceAdmin, Blog, CommentBlog, Review, WatchList, …; stored procedures for nested blog comments).

## Status

Built in 2024 as a personal project, picked up again in 2026. What works and what does not:

- Works: product list/search/details, favorites, blog with nested comments, cart grouped by supplier, shop and Cafena vouchers, checkout, order history, sign-up/sign-in (Google sign-in when configured), become-a-seller form (email when SMTP is configured).
- Not finished: the supplier area (dashboard and order pages are static templates; revenue report not built), PayPal needs your own sandbox app.
- There is no database creation script yet: the schema lives in the `.edmx` and in a local database.

## Security notes (December 2026)

- Orders are priced on the server (`WebMVC_CoffeeShopSystem/Utilities/CheckoutPricing.cs`): the browser only chooses carts and vouchers; amounts in a URL are ignored, and the PayPal amount is checked before the invoice is saved.
- Vouchers count only when active, within their dates, of the right shop and above their minimum.
- Sign-in cookies are encrypted and signed (`Utilities/AuthCookie.cs`); a plain `userInfo` / `supplierInfo` cookie sent by a browser is ignored.
- The Web API requires the shared header `X-Cafena-Api-Key` (`App_Start/ApiKeyHandler.cs`).
- Credentials that were committed in the early history were rotated or revoked, and the history was rewritten.

## Run locally

Needs: Visual Studio (or Build Tools) with ASP.NET, IIS Express, SQL Server, and a copy of the `coffee_shop_system` database.

1. **Connection string** – copy `WebAPI_CoffeeShop/ConnectionStrings.local.example.config` to `ConnectionStrings.local.config` and point it at your database. For a local SQL Server with Windows sign-in the inner connection string is
   `data source=.;initial catalog=coffee_shop_system;integrated security=True;MultipleActiveResultSets=True;App=EntityFramework`.
2. **API key** – copy `AppSettings.local.example.config` to `AppSettings.local.config` in **both** projects and put the **same** long random value in both.
3. **Optional services** – Google sign-in (`GoogleClientId/Secret/RedirectUrl` in the API `Web.config`), PayPal sandbox (`paypal` section of the MVC `Web.config`), SMTP (`Smtp*` keys of the MVC `Web.config`). Put real values only in your local copy; never commit them.
4. Build the solution, start `WebAPI_CoffeeShop` first, then `WebMVC_CoffeeShopSystem`. `ApiBaseUrl` in the MVC `Web.config` must point at the API (default `http://localhost:63566/`).

All `*.local.config` files are git-ignored.

## End-to-end tests

`tests/e2e` holds a Playwright suite (cart groups, voucher totals, server-side pricing, expired vouchers, another account's cart or order, delivery address, forged and tampered cookies, API key, pages that used to fail).

```powershell
cd tests/e2e
npm install
$env:CAFENA_URL = 'http://localhost:49844'      # MVC site
$env:CAFENA_API_URL = 'http://localhost:49845'  # Web API
npx playwright test
```

The site must be running. The setup uses `sqlcmd` with Windows sign-in (`CAFENA_SQL_SERVER`, default `.`, and `CAFENA_SQL_DB`, default `coffee_shop_system`): it adds QA vouchers valid this month (ids `QA-*`), creates the buyer `qa.cafena.e2e@example.com` if missing and resets that buyer's cart and addresses. Run it against a local copy of the database only.
