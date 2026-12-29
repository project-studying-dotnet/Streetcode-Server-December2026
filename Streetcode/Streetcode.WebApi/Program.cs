using Hangfire;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Streetcode.BLL.Services.BlobStorageService;
using Streetcode.WebApi.Extensions;
using Streetcode.WebApi.Middleware;
using Streetcode.WebApi.Utils;

namespace Streetcode.WebApi;

public partial class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Host.ConfigureApplication();

        builder.Services.AddApplicationServices(builder.Configuration);
        builder.Services.AddSwaggerServices();
        builder.Services.AddCustomServices();
        builder.Services.ConfigureBlob(builder);
        builder.Services.ConfigurePayment(builder);
        builder.Services.ConfigureInstagram(builder);
        builder.Services.ConfigureSerilog(builder);

        var app = builder.Build();

        app.UseMiddleware<ExceptionHandlingMiddleware>();

        if (app.Environment.EnvironmentName == "Local")
        {
            app.UseSwagger();
            app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "WebAPIv5 v1"));
        }
        else
        {
            app.UseHsts();
        }

        await app.ApplyMigrations();

        // await app.SeedDataAsync(); // uncomment for seeding data in local
        app.UseCors();
        app.UseHttpsRedirection();
        app.UseRouting();

        app.UseAuthentication();
        app.UseAuthorization();

        app.UseHangfireDashboard("/dash");

        if (app.Environment.EnvironmentName != "Local")
        {
            const string parseZipFileJobId = "parse-zip-file-from-web";
            const string cleanBlobStorageJobId = "clean-blob-storage";

            BackgroundJob.Schedule<WebParsingUtils>(
                wp => wp.ParseZipFileFromWebAsync(), TimeSpan.FromMinutes(1));
            RecurringJob.AddOrUpdate<WebParsingUtils>(
                parseZipFileJobId,
                wp => wp.ParseZipFileFromWebAsync(),
                Cron.Monthly);
            RecurringJob.AddOrUpdate<BlobService>(
                cleanBlobStorageJobId,
                b => b.CleanBlobStorage(),
                Cron.Monthly);
        }

        app.MapControllers();

        // For the load balancer: no checks run, so a database failure does not take the servers out of traffic
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false })
            .AllowAnonymous();

        app.Run();
    }
}