using AutoMapper;
using FluentResults;
using MediatR;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.DTO.Streetcode;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Enums;
using Streetcode.DAL.Repositories.Interfaces.Base;

namespace Streetcode.BLL.MediatR.Streetcode.Streetcode.GetForEdit;

public class GetStreetcodeForEditHandler
    : IRequestHandler<GetStreetcodeForEditQuery, Result<StreetcodeAdminFormDTO>>
{
    private readonly IRepositoryWrapper _repositories;
    private readonly IMapper _mapper;
    private readonly ILoggerService _logger;

    public GetStreetcodeForEditHandler(
        IRepositoryWrapper repositories,
        IMapper mapper,
        ILoggerService logger)
    {
        _repositories = repositories;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<Result<StreetcodeAdminFormDTO>> Handle(
        GetStreetcodeForEditQuery request,
        CancellationToken cancellationToken)
    {
        StreetcodeContent? streetcode = await _repositories
            .StreetcodeRepository
            .GetFirstOrDefaultAsync(
                sc => sc.Id == request.Id &&
                      sc.Status != StreetcodeStatus.Deleted);

        if (streetcode is null)
        {
            const string message = "Streetcode not found.";
            _logger.LogError(request, message);
            return Result.Fail<StreetcodeAdminFormDTO>(message);
        }

        return Result.Ok(_mapper.Map<StreetcodeAdminFormDTO>(streetcode));
    }
}