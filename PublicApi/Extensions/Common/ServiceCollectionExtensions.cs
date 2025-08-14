using System.Text.Json;
using System.Text.Json.Serialization;
using Application;
using Infrastructure;
using Infrastructure.SqlServer;

namespace PublicApi.Extensions.Common;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection ConfigureApiServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddConfiguration(configuration);

        services.AddControllers().AddJsonOptions(options =>
        {
            options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
            options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
            options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        });

        services.AddRouting(options => options.LowercaseUrls = true);

        services.AddApiConfiguration();
        services.AddCustomSwaggerGen();
        
        services.AddRedisCache(configuration);

        services
            .AddApplication()
            .AddInfraStructure()
            .AddSqlServerInfrastructure(configuration);

        services.AddJwtAuthentication(configuration);

        return services;
    }
}