using Domain.Models.Users;

namespace ApplicationCore.Interfaces;

public interface IIJwtTokenGenerator
{
    string Generate(User user);
}
