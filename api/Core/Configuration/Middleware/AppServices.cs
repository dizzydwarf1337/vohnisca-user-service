using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using api.Realtime;
using Application.Interfaces.Realtime;
using EdjCase.JsonRpc.Router;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Persistence.Database;

namespace api.Core.Configuration.Middleware;

public static class AppServices
{
    public static IServiceCollection AddAppServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllers();
        services.AddEndpointsApiExplorer();
        services.AddHttpContextAccessor();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters()
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(configuration["Jwt:Secret"]!)),
                    ValidateIssuer = false,
                    ValidateAudience = false,
                };
                // Browsers can't set headers on a WebSocket, so the hub takes the token from the query.
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var token = context.Request.Query["access_token"];
                        if (!string.IsNullOrEmpty(token) && context.HttpContext.Request.Path.StartsWithSegments(UserHub.Path))
                            context.Token = token;
                        return Task.CompletedTask;
                    },
                };
            });
        services.AddAuthorization();
        services.AddSignalR()
            .AddJsonProtocol(o => o.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));
        services.AddSingleton<UserPresence>();
        services.AddHostedService(sp => sp.GetRequiredService<UserPresence>());
        services.AddSingleton<IUserNotifier, UserNotifier>();
        services.AddHealthChecks().AddDbContextCheck<VohniscaDbContext>();
        services.AddJsonRpc(new RpcServerConfiguration()
        {
            ShowServerExceptions = false,
            JsonSerializerSettings = new JsonSerializerOptions
            {
                WriteIndented = true,
                MaxDepth = 32,
                PropertyNameCaseInsensitive = true,
                Converters =
                {
                    new JsonStringEnumConverter(JsonNamingPolicy.CamelCase),
                },
            },
                
        });
        return services;
    }
}