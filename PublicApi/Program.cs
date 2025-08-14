using PublicApi.Extensions.Common;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureApiServices(builder.Configuration);

var app = builder.Build();

app.UseMetaSMiddlewares(app.Environment);

app.MapControllers();

app.Run();