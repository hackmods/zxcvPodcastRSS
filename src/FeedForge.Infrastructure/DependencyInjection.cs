using FeedForge.Application.Abstractions;
using FeedForge.Application.Auth;
using FeedForge.Application.Chapters;
using FeedForge.Application.Feeds;
using FeedForge.Application.Ingest;
using FeedForge.Application.Uploads;
using FeedForge.Application.Webhooks;
using FeedForge.Infrastructure.Media;
using FeedForge.Infrastructure.Persistence;
using FeedForge.Infrastructure.Sources;
using FeedForge.Infrastructure.Storage;
using Hangfire;
using Hangfire.MemoryStorage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FeedForge.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddFeedForgeInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? configuration["DATABASE_URL"]
            ?? "Data Source=feedforge.db";

        services.AddDbContext<FeedForgeDbContext>(options =>
        {
            if (IsPostgres(connectionString))
            {
                options.UseNpgsql(NormalizePostgres(connectionString));
            }
            else
            {
                options.UseSqlite(connectionString);
            }
        });

        services.AddScoped<IFeedForgeDbContext>(sp => sp.GetRequiredService<FeedForgeDbContext>());

        services.Configure<LocalBlobStorageOptions>(configuration.GetSection("BlobStorage"));
        services.AddSingleton<LocalBlobStorage>();
        services.AddSingleton<IBlobStorage>(sp => sp.GetRequiredService<LocalBlobStorage>());
        services.AddSingleton<ITusFileStore>(sp => sp.GetRequiredService<LocalBlobStorage>());

        services.AddHttpClient("webhooks");
        services.AddSingleton<IMediaProbe, FfprobeMediaProbe>();
        services.AddSingleton<YouTubeSourceProvider>();
        services.AddSingleton<ISourceProvider>(sp => sp.GetRequiredService<YouTubeSourceProvider>());
        services.AddSingleton<ISourceProvider, UploadSourceProvider>();
        services.AddSingleton<ISourceProvider, HttpUrlSourceProvider>();
        services.AddSingleton<ISourceProvider, VimeoSourceProvider>();
        services.AddSingleton<ISourceProvider, RssImportSourceProvider>();

        services.AddScoped<FeedRssService>();
        services.AddScoped<FeedCommands>();
        services.AddScoped<EpisodeCommands>();
        services.AddScoped<ChapterService>();
        services.AddScoped<TusUploadService>();
        services.AddScoped<ApiKeyService>();
        services.AddScoped<WebhookDispatcher>();
        services.AddScoped<IngestProcessor>();

        services.AddHangfire(config => config
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UseMemoryStorage());

        services.AddHangfireServer();

        return services;
    }

    private static bool IsPostgres(string connectionString)
    {
        var cs = connectionString.Trim();
        return cs.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
               || cs.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase)
               || cs.Contains("Host=", StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizePostgres(string connectionString)
    {
        if (!(connectionString.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
              || connectionString.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase)))
        {
            return connectionString;
        }

        var uri = new Uri(connectionString);
        var userInfo = uri.UserInfo.Split(':', 2);
        var user = Uri.UnescapeDataString(userInfo[0]);
        var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty;
        var database = uri.AbsolutePath.Trim('/');
        return $"Host={uri.Host};Port={(uri.Port > 0 ? uri.Port : 5432)};Database={database};Username={user};Password={password}";
    }
}
