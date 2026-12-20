using SeatBooking.Application.Payments;

namespace SeatBooking.Tests.Fakes;

public class FakePaymentGateway : IPaymentGateway
{
    public bool IsEnabled { get; set; }
    public string? KeyId => IsEnabled ? "rzp_test_fake" : null;

    public bool SignatureIsValid { get; set; } = true;

    // what Razorpay would report as paid for an order
    public Dictionary<string, string> PaidOrders { get; } = new();

    public List<string> Refunds { get; } = new();

    private int _orderCount;

    public Task<GatewayOrder> CreateOrderAsync(long amountInPaise, string receipt, CancellationToken ct = default)
    {
        _orderCount++;
        return Task.FromResult(new GatewayOrder($"order_{_orderCount}"));
    }

    public Task<GatewayOrderDetails?> GetOrderAsync(string orderId, CancellationToken ct = default) =>
        Task.FromResult<GatewayOrderDetails?>(null);

    public Task<string?> FindSuccessfulPaymentAsync(string orderId, CancellationToken ct = default) =>
        Task.FromResult(PaidOrders.TryGetValue(orderId, out var paymentId) ? paymentId : null);

    public bool IsValidSignature(string orderId, string paymentId, string signature) => SignatureIsValid;

    public Task<string?> RefundAsync(string paymentId, long amountInPaise, CancellationToken ct = default)
    {
        Refunds.Add(paymentId);
        return Task.FromResult<string?>("rfnd_" + paymentId);
    }
}
