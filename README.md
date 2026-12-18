# ShopEase

E-commerce web application (ASP.NET Core MVC, .NET 8, EF Core, SQL Server) built from the ShopEase system design
(use case, class, sequence and activity diagrams). Rule of the project: nothing exists in the code that is not in the
design, and nothing in the design is missing from the code. See `docs/DESIGN_TRACEABILITY.md`.

## 1. Run on your own machine (Visual Studio)

Needs: Visual Studio 2022 or newer with the "ASP.NET and web development" and "Data storage and processing"
workloads (LocalDB is included) and the .NET 8 SDK.

1. Open `ShopEase.sln`.
2. Open **Tools > NuGet Package Manager > Package Manager Console**, set **Default project = ShopEase**, and run the first migration:
   ```
   Add-Migration InitialCreate
   Update-Database
   ```
   (`Update-Database` is optional: the app also applies pending migrations when it starts.)
3. Press **F5**. The database `ShopEaseDb` is created on `(localdb)\MSSQLLocalDB`, the demo catalog is added and the admin account is created.

Command line instead of Visual Studio (from the folder that contains `ShopEase.sln`):
```
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate --project ShopEase
dotnet run --project ShopEase
```

The admin account comes from `ShopEase/appsettings.Development.json` (`Seed:AdminEmail`, `Seed:AdminPassword`).
That file is in `.gitignore` so the password never reaches GitHub. Registering on the site always creates a Customer;
logging in with an admin account opens the admin area (`/Admin`), a customer goes to the store.

Demo customer: `demo@shopease.com` / `Demo@1234`. Demo coupons: `WELCOME10` (10%), `SAVE50` (EGP 50).
Test cards: `4242 4242 4242 4242` is approved, `4000 0000 0000 0002` is declined.

**Commit the `ShopEase/Migrations` folder to GitHub.** Teammates and Docker do not create migrations, they apply yours.

## 2. Run with Docker (for teammates)

Needs Docker Desktop. No .NET or SQL Server installation is needed.

1. `git clone` the repository.
2. Put the `.env` file you received from the project owner next to `docker-compose.yml`
   (or copy `.env.example` to `.env` and fill in the values).
3. Run:
   ```
   docker compose up --build
   ```
4. Open http://localhost:8080 (the port is `WEB_PORT` in `.env`). The database is created and migrated automatically on first start.

Useful commands: `docker compose down` (stop), `docker compose down -v` (stop and delete the database), `docker compose logs -f web`.
SQL Server is also exposed on `localhost,14330` (user `sa`, password from `.env`) if you want to look inside with SSMS.

Environment variables (all in `.env`): `MSSQL_SA_PASSWORD`, `DB_NAME`, `WEB_PORT`, `DB_PORT`, `SEED_ADMIN_NAME`,
`SEED_ADMIN_EMAIL`, `SEED_ADMIN_PASSWORD`, `EMAIL_CONFIRMATION_KEY`, `SHIPPING_FEE`.

## 3. Things that are simulated

- **Payment Gateway**: built-in simulator (`Services/PaymentGateway.cs`). Only the last 4 digits of a card are stored.
- **Email Service**: with no SMTP host configured, emails are written to `ShopEase/App_Data/outbox/*.html`. To send real emails set `Email:Smtp:*`.
- **Shipping Partner**: a flat shipping fee (`Store:ShippingFee`, default EGP 50).

## 4. Look and feel (eStore Bootstrap theme)

The customer pages and the Admin area use the **eStore** Bootstrap 5 theme by BootstrapMade (free license: the
"Designed by BootstrapMade" credit in the footer must stay). Only the parts that exist in the system design were kept;
everything else in the theme (wishlist, compare, reviews, ratings, blog, FAQ, about, contact, newsletter, social links, currency/language
switchers, price/brand/color filters, discount badges, mini-cart, etc.) was removed, and nothing was added to match the theme.
- Hover a product to see it worn: if `/img/products/<name>-variant.webp` exists next to a product image, it is shown on hover
  and as the second picture of the gallery. There is no extra database column for it.
- No pictures of women are included in the project (theme files named `product-f-*`, other pictures that show women, and the unused theme pages were not copied).
- Fonts load from Google Fonts, so the first run needs internet access for the typography (the site still works without it).

## 5. Project layout

```
ShopEase/
  Models/        entities = the class diagram (User, Customer, Admin, Category, Product, Cart, CartItem, Order, OrderItem, Payment, PromoCode)
  Services/      LoginService, RegistrationService, EmailService, PaymentGateway + Catalog/Cart/Order/Admin services
  Controllers/   customer pages (Home, Account, Categories, Products, Cart, Orders)
  Areas/Admin/   admin pages (Dashboard, Products, Categories, Orders)
  Data/          DbContext, seeder, design-time factory
  Views/ wwwroot/  UI
```
