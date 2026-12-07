using DriveNow.Models;
using Microsoft.AspNetCore.Components.Authorization;

namespace DriveNow.Services.Auth;

// Checks credentials against the hardcoded staff accounts and signs users in/out.
public class AuthService(AuthenticationStateProvider authStateProvider)
{
    public const string AdminRole = "Admin";
    public const string StaffRole = "Staff";

    // Demo accounts. Admins can delete records; staff can view, add and edit.
    private static readonly (string Username, string Password, string DisplayName, string Role)[] Users =
    [
        ("admin", "Admin123!", "Administrator", AdminRole),
        ("staff", "Staff123!", "Staff Member", StaffRole)
    ];

    private DriveNowAuthStateProvider Provider => (DriveNowAuthStateProvider)authStateProvider;

    // Returns false when the username or password is wrong.
    public async Task<bool> LoginAsync(LoginModel login)
    {
        var match = Users.FirstOrDefault(u =>
            string.Equals(u.Username, login.Username.Trim(), StringComparison.OrdinalIgnoreCase) &&
            u.Password == login.Password);

        if (match.Username is null) return false;

        await Provider.SignInAsync(new UserSession(match.Username, match.DisplayName, match.Role));
        return true;
    }

    public Task LogoutAsync() => Provider.SignOutAsync();
}
