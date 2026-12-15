using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using prjMeteoStyle.Data;
using prjMeteoStyle.Models;
using prjMeteoStyle.Services.Members;

namespace prjMeteoStyle.Controllers;

[ApiController]
[Route("api/backend/employee-session")]
[Authorize(AuthenticationSchemes = "AdminCookie")]
public sealed class EmployeeSessionController(
    MeteoStyleContext context, IWebHostEnvironment environment) : ControllerBase
{
    public sealed record LoginRequest(string Account, string Password);

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        string account = request.Account.Trim();
        var admin = await context.Admins.AsNoTracking().SingleOrDefaultAsync(
            admin => admin.Account == account && admin.IsActive, cancellationToken);

        if (admin is null || !PasswordMatches(admin, request.Password))
            return Unauthorized();

        var identity = new ClaimsIdentity("AdminCookie");
        identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, admin.AdminId.ToString()));
        await HttpContext.SignInAsync("AdminCookie", new ClaimsPrincipal(identity));
        return NoContent();
    }

    [HttpGet("me")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Me() => NoContent();

    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync("AdminCookie");
        return NoContent();
    }

    [HttpGet("/api/backend/members/{memberId:long}/avatar")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> GetMemberAvatar(
        long memberId, CancellationToken cancellationToken)
    {
        string? avatarUrl = await context.Users.AsNoTracking()
            .Where(member => member.UserId == memberId)
            .Select(member => member.AvatarUrl)
            .SingleOrDefaultAsync(cancellationToken);

        if (avatarUrl is null || !avatarUrl.StartsWith(MemberAvatarFile.UrlPrefix, StringComparison.Ordinal))
            return NotFound();

        return MemberAvatarFile.Read(
            environment.ContentRootPath, avatarUrl[MemberAvatarFile.UrlPrefix.Length..]);
    }

    private static bool PasswordMatches(Admin admin, string password)
    {
        const string identityPrefix = "ASP.NET Core Identity password hash (version 3):";
        string hash = admin.PasswordHash;
        if (hash.StartsWith(identityPrefix, StringComparison.Ordinal))
            hash = hash[identityPrefix.Length..];

        try
        {
            var passwordHasher = new PasswordHasher<Admin>();
            return passwordHasher.VerifyHashedPassword(admin, hash, password)
                != PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
