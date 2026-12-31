// <copyright file="StreetcodeDatesTests.cs" company="Streetcode contributors">
// Copyright (c) Streetcode contributors. Licensed under the MIT license.
// </copyright>

namespace Streetcode.XIntegrationTest;

using System.Net;
using System.Net.Http.Json;
using AutoMapper;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Streetcode.BLL.DTO.Streetcode;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.Mapping.Streetcode;
using Streetcode.BLL.Services.Logging;
using Streetcode.DAL.Enums;
using Streetcode.DAL.Persistence;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Realizations.Base;
using Streetcode.WebApi.Controllers.Streetcode;
using Xunit;

[Trait("Feature", "Streetcode100")]
public class StreetcodeDatesTests
{
    private const string Route = "/api/Streetcode";

    [Theory]
    [InlineData(null)]
    [InlineData("1900-02-29")]
    [InlineData("invalid")]
    public async Task CreateAndUpdate_InvalidStartDate_ReturnBadRequest(string? start)
    {
        using TestServer server = CreateServer();
        using HttpClient client = server.CreateClient();
        var form = new
        {
            Index = 1,
            StreetcodeType = StreetcodeType.Event,
            Title = "Подія",
            TransliterationUrl = "event",
            EventStartOrPersonBirthDate = start,
            DateString = "1900",
        };

        using var create = await client.PostAsJsonAsync($"{Route}/Create", form);
        using var update = await client.PutAsJsonAsync($"{Route}/Update/1", form);

        foreach (var response in new[] { create, update })
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            string body = await response.Content.ReadAsStringAsync();
            Assert.Contains(nameof(form.EventStartOrPersonBirthDate), body, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Theory]
    [InlineData(StreetcodeType.Person)]
    [InlineData(StreetcodeType.Event)]
    public async Task CreateAndUpdate_EndDateBeforeStart_ReturnBadRequest(StreetcodeType type)
    {
        using TestServer server = CreateServer();
        using HttpClient client = server.CreateClient();
        var form = new StreetcodeAdminFormDTO
        {
            Index = 1,
            StreetcodeType = type,
            Title = "Test",
            TransliterationUrl = "test",
            EventStartOrPersonBirthDate = new DateTime(1814, 1, 1),
            EventEndOrPersonDeathDate = new DateTime(1700, 1, 1),
            DateString = "1814–1700",
        };

        using var create = await client.PostAsJsonAsync($"{Route}/Create", form);
        using var update = await client.PutAsJsonAsync($"{Route}/Update/1", form);

        foreach (var response in new[] { create, update })
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Contains(nameof(form.EventEndOrPersonDeathDate), await response.Content.ReadAsStringAsync());
        }
    }

    [Theory]
    [InlineData(3, 0, "StartDatePrecision")]
    [InlineData(1, 99, "EndDatePrecision")]
    public async Task CreateAndUpdate_InvalidPrecision_ReturnBadRequest(int start, int end, string field)
    {
        using TestServer server = CreateServer();
        using HttpClient client = server.CreateClient();
        var form = new
        {
            Index = 1,
            StreetcodeType = StreetcodeType.Person,
            Title = "Назва",
            TransliterationUrl = "test",
            EventStartOrPersonBirthDate = "0099-01-01",
            EventEndOrPersonDeathDate = "0101-01-01",
            StartDatePrecision = start,
            EndDatePrecision = end,
            DateString = "99–101",
        };

        using var create = await client.PostAsJsonAsync($"{Route}/Create", form);
        using var update = await client.PutAsJsonAsync($"{Route}/Update/1", form);
        foreach (var response in new[] { create, update })
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Contains(field, await response.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
        }
    }

    [Theory]
    [InlineData("Production", "http://localhost:3007")]
    [InlineData("Local", "https://example.org")]
    [InlineData("Local", "")]
    public async Task Publish_OutsideLocalPreview_IsForbidden(string environment, string origin)
    {
        using TestServer server = CreateServer(environment: environment, origin: origin);
        using HttpClient client = server.CreateClient();
        var form = new
        {
            Index = 1,
            StreetcodeType = StreetcodeType.Event,
            Title = "Подія",
            TransliterationUrl = "event",
            EventStartOrPersonBirthDate = "2020-01-01",
            DateString = "2020",
            Publish = true,
        };

        using var create = await client.PostAsJsonAsync($"{Route}/Create", form);
        using var update = await client.PutAsJsonAsync($"{Route}/Update/1", form);
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);
    }

    [LocalDbTheory]
    [InlineData(StreetcodeType.Person, true)]
    [InlineData(StreetcodeType.Person, false)]
    [InlineData(StreetcodeType.Event, true)]
    [InlineData(StreetcodeType.Event, false)]
    public async Task SaveAndReload_PreservesDatesAndCustomText(StreetcodeType type, bool startsWithRange)
    {
        string connection = $@"Server=(localdb)\MSSQLLocalDB;Database=StreetcodeDates_{Guid.NewGuid():N};"
            + "Integrated Security=true;TrustServerCertificate=true";
        var options = new DbContextOptionsBuilder<StreetcodeDbContext>().UseSqlServer(connection).Options;
        await using var context = new StreetcodeDbContext(options);
        try
        {
            await context.Database.EnsureCreatedAsync();
            using TestServer server = CreateServer(options);
            using HttpClient client = server.CreateClient();
            var end = new DateTime(1913, 8, 1);
            var form = new StreetcodeAdminFormDTO
            {
                Index = 1,
                StreetcodeType = type,
                Title = "Назва",
                Publish = type == StreetcodeType.Event,
                TransliterationUrl = "test",
                EventStartOrPersonBirthDate = new DateTime(1871, 2, 25),
                EventEndOrPersonDeathDate = startsWithRange ? end : null,
                StartDatePrecision = startsWithRange ? StreetcodeDatePrecision.Year : StreetcodeDatePrecision.Day,
                EndDatePrecision = startsWithRange ? StreetcodeDatePrecision.Month : null,
                DateString = startsWithRange ? "1871–1913" : "13 (25) лютого 1871",
            };

            using var create = await client.PostAsJsonAsync($"{Route}/Create", form);
            create.EnsureSuccessStatusCode();
            int id = await create.Content.ReadFromJsonAsync<int>();
            await AssertDatesAsync(client, id, form);

            form.Title = "Оновлена назва";
            await UpdateWithoutEndDateAsync(client, id, form);
            await AssertDatesAsync(client, id, form);

            form.EventStartOrPersonBirthDate = new DateTime(1872, 2, 29);
            form.EventEndOrPersonDeathDate = startsWithRange ? null : end;
            form.StartDatePrecision = StreetcodeDatePrecision.Day;
            form.EndDatePrecision = startsWithRange ? null : StreetcodeDatePrecision.Year;
            form.DateString = startsWithRange ? "17 (29) лютого 1872" : "1872 – літо 1913";
            form.Publish = true;
            using var update = await client.PutAsJsonAsync($"{Route}/Update/{id}", form);
            update.EnsureSuccessStatusCode();
            await AssertDatesAsync(client, id, form);

            form.EventStartOrPersonBirthDate = new DateTime(4, 2, 29);
            form.StartDatePrecision = StreetcodeDatePrecision.Month;
            form.DateString = "близько 4 року";
            using var historical = await client.PutAsJsonAsync($"{Route}/Update/{id}", form);
            historical.EnsureSuccessStatusCode();
            await AssertDatesAsync(client, id, form);
        }
        finally
        {
            await context.Database.EnsureDeletedAsync();
        }
    }

    private static async Task UpdateWithoutEndDateAsync(HttpClient client, int id, StreetcodeAdminFormDTO form)
    {
        // The original #99 request omitted the end date entirely.
        var legacyForm = new
        {
            form.Index,
            form.StreetcodeType,
            form.Title,
            form.FirstName,
            form.LastName,
            form.Alias,
            form.TransliterationUrl,
            form.EventStartOrPersonBirthDate,
            form.DateString,
        };

        using var response = await client.PutAsJsonAsync($"{Route}/Update/{id}", legacyForm);
        response.EnsureSuccessStatusCode();
    }

    private static async Task AssertDatesAsync(HttpClient client, int id, StreetcodeAdminFormDTO expected)
    {
        var actual = await client.GetFromJsonAsync<StreetcodeAdminFormDTO>($"{Route}/GetForEdit/{id}");
        Assert.NotNull(actual);
        Assert.Equal(expected.Publish, actual!.IsPublished);
        Assert.False(actual.Publish);
        Assert.Equal(expected.StreetcodeType, actual!.StreetcodeType);
        Assert.Equal(expected.EventStartOrPersonBirthDate, actual.EventStartOrPersonBirthDate);
        Assert.Equal(expected.EventEndOrPersonDeathDate, actual.EventEndOrPersonDeathDate);
        Assert.Equal(expected.StartDatePrecision, actual.StartDatePrecision);
        Assert.Equal(expected.EndDatePrecision, actual.EndDatePrecision);
        Assert.Equal(expected.DateString, actual.DateString);
        Assert.Equal(expected.Title, actual.Title);
    }

    private static TestServer CreateServer(
        DbContextOptions<StreetcodeDbContext>? options = null,
        string environment = "Local",
        string? origin = null)
    {
        return new TestServer(new WebHostBuilder()
            .UseEnvironment(environment)
            .ConfigureServices(services =>
            {
                services.AddControllers().AddApplicationPart(typeof(StreetcodeController).Assembly);
                if (options is null)
                {
                    return;
                }

                services.AddScoped(_ => new StreetcodeDbContext(options));
                services.AddScoped<IRepositoryWrapper, RepositoryWrapper>();
                services.AddSingleton<ILoggerService>(new LoggerService(Serilog.Log.Logger));
                services.AddMediatR(typeof(StreetcodeProfile).Assembly);
                services.AddSingleton(new MapperConfiguration(cfg => cfg.AddProfile<StreetcodeProfile>())
                    .CreateMapper());
            })
            .Configure(app =>
            {
                app.Use(async (context, next) =>
                {
                    context.Connection.RemoteIpAddress = IPAddress.Loopback;
                    if (origin is not null)
                    {
                        context.Request.Headers["Origin"] = origin;
                    }

                    await next();
                });
                app.UseRouting();
                app.UseEndpoints(routes => routes.MapControllers());
            }));
    }

    private sealed class LocalDbTheoryAttribute : TheoryAttribute
    {
        public LocalDbTheoryAttribute()
        {
            if (!OperatingSystem.IsWindows())
            {
                this.Skip = "SQL Server LocalDB requires Windows.";
            }
        }
    }
}
