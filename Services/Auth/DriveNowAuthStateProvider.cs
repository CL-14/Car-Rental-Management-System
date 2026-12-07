using System.Security.Claims;
using DriveNow.Models;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

namespace DriveNow.Services.Auth;

// Tells Blazor who the current user is. The user is kept in encrypted
// browser session storage, so a page refresh keeps them signed in while
// closing the tab signs them out.
public class DriveNowAuthStateProvider(ProtectedSessionStorage sessionStorage, ILogger<DriveNowAuthStateProvider> logger)
    : AuthenticationStateProvider
{
    public const string StorageKey = "drivenow-user";

    private static readonly AuthenticationState Anonymous = new(new ClaimsPrincipal(new ClaimsIdentity()));

    private AuthenticationState? _current;

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        // Session storage is only read once per circuit; after that the cached state is used.
        if (_current is not null) return _current;

        try
        {
            var stored = await sessionStorage.GetAsync<UserSession>(StorageKey);
            _current = stored.Success && stored.Value is not null ? BuildState(stored.Value) : Anonymous;
        }
        catch (Exception ex)
        {
            // Tampered or unreadable data (e.g. encryption keys changed): treat as signed out.
            logger.LogWarning(ex, "Could not restore user session");
            await sessionStorage.DeleteAsync(StorageKey);
            _current = Anonymous;
        }

        return _current;
    }

    public async Task SignInAsync(UserSession user)
    {
        await sessionStorage.SetAsync(StorageKey, user);
        _current = BuildState(user);
        NotifyAuthenticationStateChanged(Task.FromResult(_current));
    }

    public async Task SignOutAsync()
    {
        await sessionStorage.DeleteAsync(StorageKey);
        _current = Anonymous;
        NotifyAuthenticationStateChanged(Task.FromResult(_current));
    }

    private static AuthenticationState BuildState(UserSession user)
    {
        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.GivenName, user.DisplayName),
            new Claim(ClaimTypes.Role, user.Role)
        ], authenticationType: "DriveNow");

        return new AuthenticationState(new ClaimsPrincipal(identity));
    }
}
