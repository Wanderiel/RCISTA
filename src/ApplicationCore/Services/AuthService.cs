using ApplicationCore.Dtos.Users;
using ApplicationCore.Exceptions;
using ApplicationCore.Interfaces;
using Domain.Models.Users;

namespace ApplicationCore.Services;

public class AuthService
{
    private readonly IUserRepository _repository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IIJwtTokenGenerator _jwtTokenGenerator;
    private readonly IUnitOfWork _unitOfWork;

    public AuthService(
        IUserRepository repository,
        IPasswordHasher passwordHasher,
        IIJwtTokenGenerator jwtTokenGenerator,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
        _unitOfWork = unitOfWork;
    }

    public async Task Register(RegisteredUserDto userDto, CancellationToken cancellationToken = default)
    {
        FullName fullName = FullName.Create(userDto.FirstName, userDto.LastName, userDto.Patronymic);
        string passwordHash = _passwordHasher.CreateHash(userDto.Password1);
        User user = new User(userDto.Login.ToLower(), fullName, passwordHash);
        _repository.Insert(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<string> Login(LoginUserDto loginUser, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(loginUser.Login))
            throw new InvalidLoginException();

        User user = await _repository.GetByLogin(loginUser.Login.ToLower(), cancellationToken)
            ?? throw new MissingUserException(loginUser.Login.ToLower());

        if (_passwordHasher.Compare(loginUser.Password, user.PasswordHash) == false)
            throw new InvalidLoginException();

        string token = _jwtTokenGenerator.Generate(user);

        return token;
    }
}
