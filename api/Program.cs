using api.Controllers;
using api.Core.Configuration.Infrastructure;
using api.Core.Configuration.Middleware;
using api.Core.Extensions;
using api.Realtime;
using Microsoft.EntityFrameworkCore;
using Persistence.Database;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration
    .AddJsonFile(".env", optional: true, reloadOnChange: true)
    .AddEnvironmentVariables();

builder.Services
    .AddDatabase(builder.Configuration, builder.Environment)
    .AddApplicationServices(builder.Configuration)
    .AddHttpRpcClients(builder.Configuration)
    .AddInfrastructure(builder.Configuration)
    .AddAppServices(builder.Configuration)
    .AddCorsPolicy();

builder.Host
    .UseSerilogConsoleAndFile();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<VohniscaDbContext>();
    db.Database.Migrate();
}

app.UseRouting();
app.UseCors("CorsPolicy");
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthChecks("/health");
app.MapHub<UserHub>(UserHub.Path);
// JSON-RPC answers every POST it sees, so it stays off the hub's paths (negotiate is a POST).
app.UseWhen(context => !context.Request.Path.StartsWithSegments(UserHub.Path),
    rpc => rpc.UseJsonRpcWithBaseController<BaseController>());

app.Run();
