using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using SeatBooking.Application.Payments;

namespace SeatBooking.Infrastructure.Payments;

// Talks to the Razorpay REST API directly, docs: https://razorpay.com/docs/api/
public class RazorpayGateway : IPaymentGateway
{
    private readonly HttpClient _http;
    private readonly RazorpayOptions _options;

    public RazorpayGateway(HttpClient http, IOptions<RazorpayOptions> options)
    {
        _http = http;
        _options = options.Value;

        _http.BaseAddress = new Uri("https://api.razorpay.com/v1/");
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_options.KeyId}:{_options.KeySecret}"));
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", credentials);
    }

    public bool IsEnabled => !string.IsNullOrWhiteSpace(_options.KeyId) && !string.IsNullOrWhiteSpace(_options.KeySecret);

    public string? KeyId => IsEnabled ? _options.KeyId : null;

    public async Task<GatewayOrder> CreateOrderAsync(long amountInPaise, string receipt, CancellationToken ct = default)
    {
        var response = await _http.PostAsJsonAsync("orders", new { amount = amountInPaise, currency = "INR", receipt }, ct);
        response.EnsureSuccessStatusCode();

        var order = await response.Content.ReadFromJsonAsync<RazorpayEntity>(cancellationToken: ct);
        return new GatewayOrder(order!.Id);
    }

    public async Task<GatewayOrderDetails?> GetOrderAsync(string orderId, CancellationToken ct = default)
    {
        var response = await _http.GetAsync($"orders/{Uri.EscapeDataString(orderId)}", ct);
        if (!response.IsSuccessStatusCode)
            return null;

        var order = await response.Content.ReadFromJsonAsync<RazorpayOrder>(cancellationToken: ct);
        return order is null ? null : new GatewayOrderDetails(order.Id, order.Receipt, order.Amount);
    }

    public async Task<string?> FindSuccessfulPaymentAsync(string orderId, CancellationToken ct = default)
    {
        var response = await _http.GetAsync($"orders/{Uri.EscapeDataString(orderId)}/payments", ct);
        if (!response.IsSuccessStatusCode)
            return null;

        var list = await response.Content.ReadFromJsonAsync<RazorpayPaymentList>(cancellationToken: ct);

        return list?.Items
            .FirstOrDefault(p => p.Status is "captured" or "authorized")
            ?.Id;
    }

    // Razorpay signs "order_id|payment_id" with our key secret (HMAC SHA256, hex)
    public bool IsValidSignature(string orderId, string paymentId, string signature)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_options.KeySecret));
        var expected = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes($"{orderId}|{paymentId}"))).ToLowerInvariant();

        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(signature));
    }

    public async Task<string?> RefundAsync(string paymentId, long amountInPaise, CancellationToken ct = default)
    {
        var response = await _http.PostAsJsonAsync($"payments/{paymentId}/refund", new { amount = amountInPaise }, ct);
        response.EnsureSuccessStatusCode();

        var refund = await response.Content.ReadFromJsonAsync<RazorpayEntity>(cancellationToken: ct);
        return refund?.Id;
    }

    private record RazorpayEntity([property: JsonPropertyName("id")] string Id);

    private record RazorpayPaymentList([property: JsonPropertyName("items")] List<RazorpayPayment> Items);

    private record RazorpayPayment(
        [property: JsonPropertyName("id")] string Id,
        [property: JsonPropertyName("status")] string Status);

    private record RazorpayOrder(
        [property: JsonPropertyName("id")] string Id,
        [property: JsonPropertyName("receipt")] string? Receipt,
        [property: JsonPropertyName("amount")] long Amount);
}
