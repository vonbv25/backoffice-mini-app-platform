namespace Platform.Auth;

public interface IAppTokenIssuer
{
    IssuedAppToken IssueToken(AppTokenIssueRequest request);
}
