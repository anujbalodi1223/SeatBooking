using SeatBooking.Domain.Entities;

namespace SeatBooking.Application.Auth;

public interface ITokenService
{
    (string Token, DateTime ExpiresAt) CreateToken(User user);
}
