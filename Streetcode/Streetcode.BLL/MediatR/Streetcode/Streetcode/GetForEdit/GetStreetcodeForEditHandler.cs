using AutoMapper;
using FluentResults;
using MediatR;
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

    public GetStreetcodeForEditHandler(
        IRepositoryWrapper repositories,
        IMapper mapper)
    {
        _repositories = repositories;
        _mapper = mapper;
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
            return Result.Fail<StreetcodeAdminFormDTO>(
                "Streetcode not found.");
        }

        return Result.Ok(_mapper.Map<StreetcodeAdminFormDTO>(streetcode));
    }
}