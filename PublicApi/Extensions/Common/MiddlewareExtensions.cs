using PublicApi.Middlewares;

namespace PublicApi.Extensions.Common;

public static class MiddlewareExtensions
{
    public static IApplicationBuilder UseMetaSMiddlewares(this IApplicationBuilder app, IWebHostEnvironment env)
    {
        if (env.IsDevelopment())
        {
            app.UseCustomSwagger();
        }
        
        app.UseGlobalExceptionMiddleware();

        app.UseHttpsRedirection();

        app.UseRouting();

        app.UseCors();

        app.UseAuthentication();
        app.UseAuthorization();
        // app.UseStaticFiles();

        return app;
    }
    
    public static IApplicationBuilder UseGlobalExceptionMiddleware(this IApplicationBuilder app)
    {
        app.UseMiddleware<GlobalExceptionMiddleware>();

        return app;
    }
}