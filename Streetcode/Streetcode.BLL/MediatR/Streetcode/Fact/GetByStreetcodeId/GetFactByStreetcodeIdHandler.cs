using AutoMapper;
using FluentResults;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Streetcode.BLL.DTO.Streetcode.TextContent.Fact;
using Streetcode.BLL.Interfaces.BlobStorage;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.DAL.Repositories.Interfaces.Base;

namespace Streetcode.BLL.MediatR.Streetcode.Fact.GetByStreetcodeId;

public class GetFactByStreetcodeIdHandler : IRequestHandler<GetFactByStreetcodeIdQuery, Result<IEnumerable<FactDto>>>
{
    private readonly IMapper _mapper;
    private readonly IRepositoryWrapper _repositoryWrapper;
    private readonly IBlobService _blobService;
    private readonly ILoggerService _logger;

    public GetFactByStreetcodeIdHandler(IRepositoryWrapper repositoryWrapper, IMapper mapper, IBlobService blobService, ILoggerService logger)
    {
        _repositoryWrapper = repositoryWrapper;
        _mapper = mapper;
        _blobService = blobService;
        _logger = logger;
    }

    public async Task<Result<IEnumerable<FactDto>>> Handle(GetFactByStreetcodeIdQuery request, CancellationToken cancellationToken)
    {
        var facts = await _repositoryWrapper.FactRepository
            .GetAllAsync(
                f => f.StreetcodeId == request.StreetcodeId,
                include: q => q.Include(f => f.Image).ThenInclude(img => img!.ImageDetails));

        if (facts is null)
        {
            string errorMsg = $"Cannot find any fact by the streetcode id: {request.StreetcodeId}";
            _logger.LogError(request, errorMsg);
            return Result.Fail(new Error(errorMsg));
        }

        var factDtos = _mapper.Map<IEnumerable<FactDto>>(facts.OrderBy(f => f.Index));

        foreach (var factDto in factDtos)
        {
            if (factDto.Image?.BlobName is not null)
            {
                factDto.Image.Base64 = _blobService.FindFileInStorageAsBase64(factDto.Image.BlobName);
            }
        }

        return Result.Ok(factDtos);
    }
}