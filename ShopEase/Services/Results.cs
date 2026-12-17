namespace ShopEase.Services;

public record ServiceResult(bool Success, string Message, int? Id = null);

public record CartTotals(decimal Subtotal, decimal Discount, decimal Shipping, decimal Total, string? PromoCode)
{
    public static CartTotals Empty => new(0, 0, 0, 0, null);
}

public record CartResult(bool Success, string Message, int CartCount);

public enum PlaceOrderStatus { Success, EmptyCart, InvalidPromo, StockUnavailable, PaymentDeclined, Failed }

public record PlaceOrderResult(PlaceOrderStatus Status, string Message, int? OrderId = null)
{
    public bool Success => Status == PlaceOrderStatus.Success;
}
