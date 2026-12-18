# Design to code traceability

## Use cases

| Use case (diagram) | Where it lives |
|---|---|
| Register | `AccountController.Register`, `RegistrationService`, view `Account/Register` |
| Login (customer, admin) | `AccountController.Login`, `LoginService`; admin goes to `/Admin`, customer to the store |
| Search and View Product | `ProductsController.Index/Details`, `CatalogService` |
| Add Product to Cart («include» Login) | `CartController.Add`; a guest is sent to login and the product is added afterwards (`PendingCart`) |
| Update Cart {abstract}: Change Quantity, Remove Item | `CartController.Update`, `CartController.Remove`, `CartService` |
| Place an Order («extend» Apply Coupon) | `OrdersController.BuyNow/Checkout/ApplyPromo`, `OrderService.PlaceOrderAsync`, `CartController.ApplyCoupon` |
| Cancel Order («include» Track Order) | `OrdersController.Details` (Track Order timeline) and `Cancel`, `OrderService.CancelOrderAsync` |
| Request Return («extend» Cancel Order) | `OrdersController.RequestReturn` (delivered orders only) |
| Admin: Login | same login form |
| Manage Products and Inventory {abstract}: Add, Edit, Delete, Update Stock Quantity | `Areas/Admin/ProductsController`, `AdminService` |
| Update Order Status («extend» Show Invalid Status Change Error) | `Areas/Admin/OrdersController.UpdateStatus`, `Order.UpdateStatus`, `OrderStatus.CanTransition` |
| Manage Categories {abstract}: Add, Edit, Delete | `Areas/Admin/CategoriesController`, `AdminService` |
| External actors: Payment Gateway, SMS & Email Service, Shipping Partner | `PaymentGateway`, `EmailService`, flat shipping fee |

## Class diagrams

Every class and every attribute/method in the class diagrams is in `Models/` or `Services/` with the same name
(`Product.CheckStock/Reserve/Release/UpdateStock`, `Cart.AddProduct/UpdateItem/CalculateTotal`, `Order.CalculateTotal/UpdateStatus/Cancel/GetStatus`,
`PromoCode.IsValid/CalculateDiscount`, `Payment.Process`, `LoginService.*`, `RegistrationService.*`, `EmailService.*`, ...).
Admin and Customer actor operations (`addProduct`, `updateProductStock`, `deleteProduct`, `updateOrderStatus`, `addToCart`, `placeOrder`, `cancelOrder`, ...)
are the controller actions and service methods listed above.

## Sequence and activity diagrams

- Place Order: validate promo, `BeginTransaction`, lock and re-verify stock (stock is a concurrency token), authorize card payment,
  deduct stock, create order (Pending), clear cart, send confirmation email; any failure rolls the transaction back.
- Login: validate input, find user by email, verify password (BCrypt), distinct messages for unknown account / wrong password,
  retry loop limited by `LoginService.MaxAttempts` (3). After the last attempt the form is locked for 5 minutes (`Login:LockMinutes`).
- Admin Add Product: validate, save product and stock in one transaction, rollback and error message on failure, new row highlighted in the inventory.
- Cancel Order: only Pending, status set to Cancelled and product stock restored in one transaction, rollback on failure.

## Decisions where the design is silent or inconsistent (please review with your team)

1. **Request Return and Track Order** have no class or sequence diagram. Track Order is the order details page with a progress timeline;
   Request Return sets the status "Return Requested" for Delivered orders.
2. **Order statuses** are not listed in the design: Pending, Processing, Shipped, Delivered, Cancelled, Return Requested.
   Admin can move an order one step forward only (Pending to Processing to Shipped to Delivered); anything else shows the invalid status change error.
3. **PromoCode**: the Place Order class diagram has only `discountPercent`, but the cart sequence/activity say "percent or fixed amount".
   The code has both `DiscountPercent` and `DiscountAmount`. Add `discountAmount` to the class diagram, or tell us to remove it.
4. **Customer.confirmEmail()** exists but Customer has no "email confirmed" attribute, so the confirmation link is verified
   (signed, expires in 2 days) but nothing is stored.
5. **Admin manages Product / Admin updates Order** are implemented as admin-only operations without a foreign key (no such attribute in the class diagrams).
6. **SMS**: only `EmailService` exists in the class diagrams, so no SMS is sent. **Shipping Partner** is a flat fee.
7. Shipping fee is not an Order attribute, so it is not stored; it is derived as `total - (items - discount)`.
8. Money uses `decimal(18,2)` instead of `float`. `OrderItem` has a surrogate key `OrderItemID` (the database needs one).
9. Payment form has only card holder and card number because those are the only attributes in the class diagram.
10. A product that appears in existing orders cannot be deleted, and a category that still has products cannot be deleted.
11. Role assignment is not in the design: nobody can become admin from the website. The admin account comes from configuration (`Seed:*`).

## UI (eStore theme) — what was kept and what was removed

Kept (each one maps to the design): header search bar, cart badge, account menu (login / register / my orders / log out), home page
(hero, featured categories, products, promo codes), category filter sidebar, product details (gallery, specifications, price, stock, quantity, add to cart, place order),
cart (change quantity, remove, coupon, totals), checkout (address, payment method, promo code, confirm), order confirmation, my orders + track order timeline,
cancel order, request return, login / register, and the Admin screens.

Removed because they are not in the design: top bar and announcement slider, language/currency switchers, wishlist, compare, mini-cart dropdown,
mega menu pages (blog, FAQ, about, contact, ...), newsletter and social links, product ratings and reviews, color/size options, old price and discount badges,
price / brand / color / rating filters, sorting and pagination, shipping options, tax line, terms checkbox, customer-info step and saved addresses in checkout,
payment-icons, "free shipping / money-back" info cards, testimonials.
