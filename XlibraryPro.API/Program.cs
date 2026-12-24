using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Serilog;
using Serilog.Events;
using XlibraryPro.API.Controllers;
using XlibraryPro.API.Middleware;
using XlibraryPro.API.Security;
using XlibraryPro.Application;
using XlibraryPro.Application.Common.Interfaces;
using XlibraryPro.Infrastructure;
using XlibraryPro.Infrastructure.Security;

// "hash-password" reads one line from standard input and prints its BCrypt hash, for the seed
// script. The password is never an argument, so that it cannot be seen in the process list.
if (args is ["hash-password"])
{
    var password = Console.In.ReadLine();
    if (password is not { Length: >= 12 and <= 72 })
    {
        Console.Error.WriteLine("The password must have 12 to 72 characters.");
        Environment.Exit(1);
    }
    Console.Out.WriteLine(new BcryptPasswordHasher().Hash(password));
    return;
}

var builder = WebApplication.CreateBuilder(args);

// Serilog
// The request diagnostics log the query string, which carries member search terms (personal data).
builder.Host.UseSerilog((ctx, config) =>
    config.ReadFrom.Configuration(ctx.Configuration)
        .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning));

// Services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddApplication();
builder.Services.AddInfrastructure();
builder.Services.AddLibrarianAuthentication();


// CORS: only the web app's own origins.
builder.Services.AddCors();
builder.Services.AddOptions<Microsoft.AspNetCore.Cors.Infrastructure.CorsOptions>()
    .Configure<IConfiguration>((options, configuration) => options.AddPolicy("LMSPolicy", policy =>
        policy.WithOrigins(
                configuration.GetSection("AllowedOrigins").Get<string[]>() ?? ["http://localhost:3130"])
            .AllowAnyHeader()
            .AllowAnyMethod()
            // The number of rows behind a paged list.
            .WithExposedHeaders(LoansController.TotalHeader)));

// Sign-in attempts per client address. The web server makes the sign-in call, so every
// librarian can share one address: the limit is generous and can be configured. The account
// lockout is what stops password guessing.
builder.Services.AddRateLimiter(options => options.RejectionStatusCode = StatusCodes.Status429TooManyRequests);
builder.Services.AddOptions<RateLimiterOptions>()
    .Configure<IConfiguration>((options, configuration) =>
    {
        var permits = configuration.GetValue("LoginRateLimit:PermitsPerMinute", 100);
        options.AddPolicy(AuthController.LoginRateLimit, context => RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = Math.Max(permits, 1),
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
            }));
    });

var app = builder.Build();

// Fail at start, not at the first sign-in, when the signing key is missing.
app.Services.GetRequiredService<ITokenService>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// No response is to be guessed at by the browser, uploaded images least of all.
app.Use((context, next) =>
{
    context.Response.Headers.XContentTypeOptions = "nosniff";
    return next(context);
});

// Images under wwwroot are public.
app.UseStaticFiles();
app.UseMiddleware<ExceptionMiddleware>();
app.UseCors("LMSPolicy");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/api/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();
app.Run();
