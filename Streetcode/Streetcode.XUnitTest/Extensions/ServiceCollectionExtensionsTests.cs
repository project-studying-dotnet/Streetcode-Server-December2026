using AutoMapper;
using FluentAssertions;
using FluentResults;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Streetcode.BLL.DTO.Streetcode.TextContent.Fact;
using Streetcode.BLL.MediatR.Streetcode.Fact.GetAll;
using Streetcode.DAL.Entities.Streetcode.TextContent;
using Streetcode.WebApi.Extensions;
using Xunit;

namespace Streetcode.XUnitTest.Extensions;

public class ServiceCollectionExtensionsTests
{
    private readonly ServiceCollection _services = new();

    public ServiceCollectionExtensionsTests()
    {
        _services.AddLogging();
        _services.AddCustomServices();
    }

    [Fact]
    public void AddCustomServices_RegistersMapperWithProfiles()
    {
        // Arrange
        using var provider = _services.BuildServiceProvider();
        var mapper = provider.GetRequiredService<IMapper>();

        // Act
        var factDto = mapper.Map<FactDto>(new Fact { Id = 5, Title = "Title" });

        // Assert
        factDto.Id.Should().Be(5);
        factDto.Title.Should().Be("Title");
    }

    [Fact]
    public void AddCustomServices_RegistersMediatorAndHandlers()
    {
        _services.Should().Contain(service => service.ServiceType == typeof(IMediator));
        _services.Should().ContainSingle(service =>
            service.ServiceType == typeof(IRequestHandler<GetAllFactsQuery, Result<IEnumerable<FactDto>>>));
    }
}
