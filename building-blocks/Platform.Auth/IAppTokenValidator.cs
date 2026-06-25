namespace Platform.Auth;

public interface IAppTokenValidator
{
    AppTokenValidationResult ValidateToken(string token);
}
