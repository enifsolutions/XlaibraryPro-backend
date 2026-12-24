using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using XlibraryPro.Application.Common.Interfaces;
using XlibraryPro.Domain.Interfaces;
using XlibraryPro.Domain.Interfaces.IMasterData;
using XlibraryPro.Infrastructure.Configuration;
using XlibraryPro.Infrastructure.Persistence.Repositories;
using XlibraryPro.Infrastructure.Persistence.Repositories.MasterData;
using XlibraryPro.Infrastructure.Security;
using XlibraryPro.Infrastructure.Services;
using XlibraryPro.Infrastructure.Services.AI;

namespace XlibraryPro.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        DapperConfiguration.Apply();

        // Connection factory
        services.AddSingleton<IConnectionFactory, DbConnectionFactory>();

        // Sign-in
        services.AddScoped<IAuthRepository, AuthRepository>();
        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();

        // Book repositories
        services.AddScoped<IBookRepository, BookRepository>();
        services.AddScoped<IBookCopyRepository, BookCopyRepository>();

        // Member repository
        services.AddScoped<IMemberRepository, MemberRepository>();

        // Loan repository
        services.AddScoped<ILoanRepository, LoanRepository>();

        // Fine repository
        services.AddScoped<IFineRepository, FineRepository>();

        // Reports and dashboard
        services.AddScoped<IReportRepository, ReportRepository>();

        // Insights: the Claude API only when a key is configured (user secrets), else built-in rules.
        services.AddSingleton<IInsightProvider>(CreateInsightProvider);

        // Settings repositories
        services.AddScoped<ILoanSettingRepository, LoanSettingRepository>();
        services.AddScoped<IClosedDayRepository, ClosedDayRepository>();

        // Bulk upload services
        services.AddScoped<IBookFileParser, BookFileParser>();
        services.AddScoped<IBulkBookLookupService, BulkBookLookupService>();

        // Master Data repositories
        services.AddScoped<ILanguageRepository, LanguageRepository>();
        services.AddScoped<IBookTypeRepository, BookTypeRepository>();
        services.AddScoped<IBookStatusRepository, BookStatusRepository>();
        services.AddScoped<IShelfTypeRepository, ShelfTypeRepository>();
        services.AddScoped<IDeweyClassRepository, DeweyClassRepository>();
        services.AddScoped<IPublisherRepository, PublisherRepository>();
        services.AddScoped<IAuthorRepository, AuthorRepository>();
        services.AddScoped<IGenreRepository, GenreRepository>();
        services.AddScoped<ILoanStatusRepository, LoanStatusRepository>();
        services.AddScoped<IMemberStatusRepository, MemberStatusRepository>();
        services.AddScoped<IStudentBatchRepository, StudentBatchRepository>();
        services.AddScoped<IColourCodeRepository, ColourCodeRepository>();

        return services;
    }

    private static IInsightProvider CreateInsightProvider(IServiceProvider provider)
    {
        var configuration = provider.GetService<IConfiguration>();
        var key = configuration?["Claude:ApiKey"];
        if (string.IsNullOrWhiteSpace(key))
            return new RuleBasedInsightProvider();

        var model = configuration!["Claude:Model"];
        return new ClaudeInsightProvider(
            new HttpClient(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(5) }),
            new ClaudeOptions
            {
                ApiKey = key.Trim(),
                Model = string.IsNullOrWhiteSpace(model) ? ClaudeOptions.DefaultModel : model.Trim(),
            },
            provider.GetRequiredService<TimeProvider>(),
            provider.GetRequiredService<ILogger<ClaudeInsightProvider>>());
    }
}