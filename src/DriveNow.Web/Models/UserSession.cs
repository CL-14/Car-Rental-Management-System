namespace DriveNow.Models;

// What the API returns after sign-in, and what is kept in encrypted session storage
// (never the password). The token is sent with every API request.
public record UserSession(string Username, string DisplayName, string Role, string Token);
