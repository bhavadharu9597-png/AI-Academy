using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

if (args.Contains("--health")) { using var http = new HttpClient(); Environment.ExitCode = (await http.GetAsync("http://127.0.0.1:8080/")).IsSuccessStatusCode ? 0 : 1; return; }
var builder = WebApplication.CreateBuilder(args);
var cfg = builder.Configuration;
var key = cfg["JWT_KEY"] ?? throw new Exception("Set JWT_KEY");
if (key.Length < 40) throw new Exception("Use a random JWT_KEY of at least 40 characters");
builder.Services.AddDbContext<AcademyDb>(o => o.UseNpgsql(cfg["DB"]));
builder.Services.AddSingleton<CourseRepository>();
builder.Services.AddHttpClient("services", c => c.Timeout = TimeSpan.FromSeconds(90));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;
    o.TokenValidationParameters = new() { ValidIssuer = "academy", ValidAudience = "learner", IssuerSigningKey = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(key)), ValidateIssuerSigningKey = true, ClockSkew = TimeSpan.Zero };
    o.Events = new()
    {
        OnTokenValidated = async c =>
        {
            int id = int.Parse(c.Principal!.FindFirst("sub")!.Value), session = int.Parse(c.Principal.FindFirst("session")!.Value);
            if (!await c.HttpContext.RequestServices.GetRequiredService<AcademyDb>().Set<Learner>().AnyAsync(x => x.Id == id && x.Session == session)) c.Fail("Session expired");
        }
    };
});
builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.AddFixedWindowLimiter("login", l => { l.PermitLimit = 15; l.Window = TimeSpan.FromMinutes(1); });
    o.AddFixedWindowLimiter("work", l => { l.PermitLimit = 40; l.Window = TimeSpan.FromMinutes(1); });
});
builder.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = 65536);
builder.Services.AddControllers();
var app = builder.Build();
if (!args.Contains("--design"))
{
    using var scope = app.Services.CreateScope();
    await app.Services.GetRequiredService<CourseRepository>().Seed(scope.ServiceProvider.GetRequiredService<AcademyDb>());
}
app.UseExceptionHandler(a => a.Run(async c => { c.Response.StatusCode = 500; await c.Response.WriteAsJsonAsync(new { error = "Request failed. Reload and try again." }); }));
app.UseDefaultFiles(); app.UseStaticFiles(); app.UseRouting(); app.UseRateLimiter(); app.UseAuthentication(); app.UseAuthorization(); app.MapControllers();
app.MapFallbackToFile("index.html");
app.Run();
