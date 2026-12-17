using Microsoft.EntityFrameworkCore;
using ShopEase.Data;
using ShopEase.Models;

namespace ShopEase.Services;

/// <summary>Place Order and Checkout, Cancel Order, Track Order, Request Return.</summary>
public class OrderService
{
    private readonly ShopEaseDbContext _db;
    private readonly CartService _carts;
    private readonly PaymentGateway _gateway;
    private readonly EmailService _email;
    private readonly ILogger<OrderService> _log;

    public OrderService(ShopEaseDbContext db, CartService carts, PaymentGateway gateway,
                        EmailService email, ILogger<OrderService> log)
    {
        _db = db; _carts = carts; _gateway = gateway; _email = email; _log = log;
    }

    /// <summary>Customer.placeOrder(address) — follows the Place Order sequence diagram step by step.</summary>
    public async Task<PlaceOrderResult> PlaceOrderAsync(int customerId, string address, string paymentMethod,
                                                        string? cardHolder, string? cardNumber, string? promoCode)
    {
        var cart = await _carts.GetOrCreateCartAsync(customerId);
        if (cart.Items.Count == 0)
            return new PlaceOrderResult(PlaceOrderStatus.EmptyCart, "Your cart is empty.");

        // enterPromoCode → validatePromoCode → applyDiscountToTotal | invalidPromoMessage
        PromoCode? promo = null;
        if (!string.IsNullOrWhiteSpace(promoCode))
        {
            promo = await _carts.FindPromoAsync(promoCode);
            if (promo is null || !promo.IsValid())
                return new PlaceOrderResult(PlaceOrderStatus.InvalidPromo, "This promo code is invalid or has expired.");
        }

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            // lockAndReverifyStock(cartItems)
            var stockProblems = new List<string>();
            foreach (var item in cart.Items.ToList())
            {
                await _db.Entry(item.Product).ReloadAsync();
                if (item.Product.CheckStock(item.Quantity)) continue;

                var available = item.Product.CheckStock();
                if (available <= 0)
                {
                    stockProblems.Add($"“{item.Product.Name}” is now out of stock and was removed from your cart.");
                    cart.Items.Remove(item);
                    _db.CartItems.Remove(item);
                }
                else
                {
                    stockProblems.Add($"Only {available} of “{item.Product.Name}” left — your cart was updated.");
                    item.SaveQuantity(available);
                }
            }
            if (stockProblems.Count > 0)
            {
                // stockError (abort checkout, updated cart)
                cart.CalculateTotal();
                await _db.SaveChangesAsync();
                await tx.CommitAsync();
                return new PlaceOrderResult(PlaceOrderStatus.StockUnavailable, string.Join(" ", stockProblems));
            }

            // build the order
            var order = new Order
            {
                CustomerID = customerId,
                Address = address.Trim(),
                Status = OrderStatus.Pending,
                OrderDate = DateTime.UtcNow,
                AppliedPromoCode = promo?.Code
            };
            foreach (var item in cart.Items)
                order.Items.Add(new OrderItem { ProductID = item.ProductID, Product = item.Product, Quantity = item.Quantity, UnitPrice = item.Product.Price });
            order.DiscountAmount = promo?.CalculateDiscount(order.ItemsSubtotal) ?? 0;
            order.CalculateTotal(_carts.ShippingFee);

            // authorizeCardPayment (online card only)
            var payment = new Payment { Amount = order.TotalAmount, Method = paymentMethod };
            if (paymentMethod == PaymentMethod.Card)
            {
                var result = _gateway.AuthorizeCardPayment(order.TotalAmount, cardHolder ?? "", cardNumber ?? "");
                var digits = new string((cardNumber ?? "").Where(char.IsDigit).ToArray());
                payment.CardHolder = cardHolder?.Trim();
                payment.CardLast4 = digits.Length >= 4 ? digits[^4..] : null;
                if (!payment.Process(result.Approved))
                {
                    await tx.RollbackAsync();                       // rollbackTransaction
                    return new PlaceOrderResult(PlaceOrderStatus.PaymentDeclined, result.Message);
                }
            }
            else payment.Process(true);                             // cash on delivery
            order.Payment = payment;

            // deductStock(cartItems)
            foreach (var item in cart.Items)
                if (!item.Product.Reserve(item.Quantity))
                    throw new DbUpdateConcurrencyException("Stock changed during checkout.");

            // createOrder(orderDetails, status = Pending)
            _db.Orders.Add(order);
            _db.CartItems.RemoveRange(cart.Items.ToList());
            cart.Items.Clear();
            cart.CalculateTotal();

            var customer = await _db.Customers.FirstAsync(c => c.UserID == customerId);
            customer.ShippingAddress = order.Address;

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            _carts.ClearCoupon();

            // sendConfirmationEmail(orderID)
            try { await _email.SendConfirmationEmail(order.OrderID); }
            catch (Exception ex) { _log.LogWarning(ex, "Order confirmation email failed for order {Id}", order.OrderID); }

            return new PlaceOrderResult(PlaceOrderStatus.Success, "Your order was placed.", order.OrderID);
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync();
            _db.ChangeTracker.Clear();
            return new PlaceOrderResult(PlaceOrderStatus.StockUnavailable,
                "Someone else just bought the last units. Please review your cart and try again.");
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            _log.LogError(ex, "Placing the order failed");
            return new PlaceOrderResult(PlaceOrderStatus.Failed, "Something went wrong while placing your order. You were not charged.");
        }
    }

    public Task<List<Order>> GetCustomerOrdersAsync(int customerId) =>
        _db.Orders.AsNoTracking().Include(o => o.Items).ThenInclude(i => i.Product)
            .Where(o => o.CustomerID == customerId).OrderByDescending(o => o.OrderDate).ToListAsync();

    /// <summary>Track Order — an order owned by the customer, with items, payment and promo.</summary>
    public Task<Order?> GetOrderAsync(int customerId, int orderId) =>
        _db.Orders.Include(o => o.Items).ThenInclude(i => i.Product)
            .Include(o => o.Payment)
            .FirstOrDefaultAsync(o => o.OrderID == orderId && o.CustomerID == customerId);

    /// <summary>Customer.cancelOrder(orderID) — pending orders only, stock is restored.</summary>
    public async Task<ServiceResult> CancelOrderAsync(int customerId, int orderId)
    {
        var order = await GetOrderAsync(customerId, orderId);
        if (order is null) return new ServiceResult(false, "Order not found.");
        if (order.GetStatus() != OrderStatus.Pending)
            return new ServiceResult(false, "Only pending orders can be cancelled.");

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            order.Cancel();                                   // status = Cancelled + restore product stock
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return new ServiceResult(true, $"Order #{order.OrderID} was cancelled.");
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();                         // rollbackTransaction
            _db.ChangeTracker.Clear();
            _log.LogError(ex, "Cancelling order {Id} failed", orderId);
            return new ServiceResult(false, "We could not cancel the order. Nothing was changed, please try again.");
        }
    }

    /// <summary>Request Return («extend» of Cancel Order) — delivered orders only.</summary>
    public async Task<ServiceResult> RequestReturnAsync(int customerId, int orderId)
    {
        var order = await GetOrderAsync(customerId, orderId);
        if (order is null) return new ServiceResult(false, "Order not found.");
        if (!order.RequestReturn())
            return new ServiceResult(false, "A return can only be requested for delivered orders.");
        await _db.SaveChangesAsync();
        return new ServiceResult(true, $"Return requested for order #{order.OrderID}.");
    }
}
