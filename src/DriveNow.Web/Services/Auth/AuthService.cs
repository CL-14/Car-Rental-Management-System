using DriveNow.Models;

namespace DriveNow.Services.Auth;

// Signs users in through the API and keeps the result in the auth state provider.
public class AuthService(HttpClient http, DriveNowAuthStateProvider auth, ILogger<AuthService> logger)
    : ApiServiceBase(http, auth, logger)
{
    // Only decides which buttons are shown; the API checks the role itself.
    public const string AdminRole = "Admin";

    private readonly DriveNowAuthStateProvider provider = auth;

    public async Task<ApiResult> LoginAsync(LoginModel login)
    {
        var result = await SendAsync<UserSession>(c => c.PostAsJsonAsync("auth/login", login, JsonOptions));
        if (result.Success) await provider.SignInAsync(result.Data!);
        return result;
    }

    public Task LogoutAsync() => provider.SignOutAsync();
}
