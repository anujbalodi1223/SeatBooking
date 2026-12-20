namespace SeatBooking.Application.Payments;

public record GatewayOrder(string OrderId);

public record GatewayOrderDetails(string OrderId, string? Receipt, long AmountInPaise);

public interface IPaymentGateway
{
    bool IsEnabled { get; }
    string? KeyId { get; }

    Task<GatewayOrder> CreateOrderAsync(long amountInPaise, string receipt, CancellationToken ct = default);

    Task<GatewayOrderDetails?> GetOrderAsync(string orderId, CancellationToken ct = default);

    // id of a successful (authorized or captured) payment for the order, if there is one
    Task<string?> FindSuccessfulPaymentAsync(string orderId, CancellationToken ct = default);

    bool IsValidSignature(string orderId, string paymentId, string signature);

    Task<string?> RefundAsync(string paymentId, long amountInPaise, CancellationToken ct = default);
}
