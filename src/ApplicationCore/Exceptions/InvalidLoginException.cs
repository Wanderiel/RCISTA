namespace ApplicationCore.Exceptions;

public class InvalidLoginException : Exception
{
    public InvalidLoginException()
        : base("Неверный логин или пароль.")
    { }
}
