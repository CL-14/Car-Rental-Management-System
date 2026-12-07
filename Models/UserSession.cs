namespace DriveNow.Models;

// What is kept in session storage for the signed-in user (never the password).
public record UserSession(string Username, string DisplayName, string Role);
