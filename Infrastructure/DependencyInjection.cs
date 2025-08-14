using Application.Interfaces;
using Infrastructure.Configurations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using UserApplication;

namespace Infrastructure;

public static class DependencyInjections
{
    public static IServiceCollection AddInfraStructure(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IJwtService, JwtService>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();

        return services;
    }
    
    public static void AddRedisCache(this IServiceCollection services,
        IConfiguration configuration)
    {
        var redisConfig = new RedisConfiguration();
        configuration.GetSection(RedisConfiguration.ConfigName).Bind(redisConfig);

        if (!redisConfig.Enabled)
        {
            return;
        }

        if (redisConfig.Enabled && redisConfig.ConnectionString == null)
        {
            throw new ArgumentNullException(nameof(redisConfig.ConnectionString));
        }

        // DI
        services.AddSingleton<IConnectionMultiplexer>(ConnectionMultiplexer.Connect(redisConfig.ConnectionString!));

        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redisConfig.ConnectionString;
        });

        services.AddSingleton<IResponseCacheService, ResponseCacheService>();
    }
}