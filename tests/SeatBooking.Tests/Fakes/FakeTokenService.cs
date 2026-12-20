using SeatBooking.Application.Auth;
using SeatBooking.Domain.Entities;

namespace SeatBooking.Tests.Fakes;

public class FakeTokenService : ITokenService
{
    public (string Token, DateTime ExpiresAt) CreateToken(User user) =>
        ($"token-for-{user.Id}", DateTime.UtcNow.AddHours(1));
}
