using Serilog;
using Serilog.Events;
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
            .AllowAnyMethod()));

var app = builder.Build();

// Fail at start, not at the first sign-in, when the signing key is missing.
app.Services.GetRequiredService<ITokenService>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Images under wwwroot are public.
app.UseStaticFiles();
app.UseMiddleware<ExceptionMiddleware>();
app.UseCors("LMSPolicy");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/api/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();
app.Run();
