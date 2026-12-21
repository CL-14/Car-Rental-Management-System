using DriveNow.Api.Auth;
using DriveNow.Api.Data;
using DriveNow.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DriveNow.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(DriveNowDbContext db, IPasswordHasher<User> hasher, TokenService tokens) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request)
    {
        var username = request.Username.Trim().ToLowerInvariant();
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Username == username);

        // The same answer for an unknown user and a wrong password.
        if (user is null ||
            hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
            return Problem("Invalid username or password.", statusCode: StatusCodes.Status401Unauthorized);

        return new LoginResponse(tokens.CreateToken(user), user.Username, user.DisplayName, user.Role);
    }
}
