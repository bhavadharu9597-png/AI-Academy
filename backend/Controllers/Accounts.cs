using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

[ApiController, Route("api")]
public class Accounts(AcademyDb db, IConfiguration cfg) : ControllerBase
{
    [HttpPost("register"), HttpPost("login"), EnableRateLimiting("login")]
    public async Task<IActionResult> Access(Credentials c)
    {
        var email = c.Email.Trim().ToLowerInvariant();
        if (email.Length > 254 || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email) || c.Password.Length is < 10 or > 128) return BadRequest(new { error = "Use a valid email and 10–128 character password." });
        var h = new PasswordHasher<Learner>();
        var u = await db.Set<Learner>().SingleOrDefaultAsync(x => x.Email == email);
        if (Request.Path.Value!.EndsWith("register", StringComparison.OrdinalIgnoreCase))
        {
            if (u != null) return Conflict(new { error = "Email already registered." });
            if (string.IsNullOrWhiteSpace(c.Name) || c.Name.Length > 50) return BadRequest(new { error = "Enter a name up to 50 characters." });
            using var transaction = await db.Database.BeginTransactionAsync();
            u = new Learner { Name = c.Name.Trim(), Email = email }; u.Hash = h.HashPassword(u, c.Password);
            db.Add(u); await db.SaveChangesAsync(); db.Unlock(u.Id, 1); await db.SaveChangesAsync(); await transaction.CommitAsync();
        }
        else if (u == null || h.VerifyHashedPassword(u, u.Hash, c.Password) == PasswordVerificationResult.Failed) return Unauthorized(new { error = "Incorrect email or password." });
        var key = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(cfg["JWT_KEY"]!));
        var jwt = new JwtSecurityToken("academy", "learner", [new Claim("sub", u.Id.ToString()), new Claim("session", u.Session.ToString())], expires: DateTime.UtcNow.AddHours(12), signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return Ok(new { token = new JwtSecurityTokenHandler().WriteToken(jwt) });
    }
    [Authorize, HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var u = await db.FindAsync<Learner>(int.Parse(User.FindFirst("sub")!.Value)); u!.Session++; await db.SaveChangesAsync(); return Ok(new { });
    }
}
