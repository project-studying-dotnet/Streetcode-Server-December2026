using AutoMapper;
using FluentResults;
using MediatR;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Entities.Streetcode.Types;
using Streetcode.DAL.Enums;
using Streetcode.DAL.Repositories.Interfaces.Base;

namespace Streetcode.BLL.MediatR.Streetcode.Streetcode.Create;

public class CreateStreetcodeHandler
    : IRequestHandler<CreateStreetcodeCommand, Result<int>>
{
    private readonly IRepositoryWrapper _repositories;
    private readonly IMapper _mapper;

    public CreateStreetcodeHandler(
        IRepositoryWrapper repositories,
        IMapper mapper)
    {
        _repositories = repositories;
        _mapper = mapper;
    }

    public async Task<Result<int>> Handle(
        CreateStreetcodeCommand request,
        CancellationToken cancellationToken)
    {
        if (request.Form.StreetcodeType is not StreetcodeType type)
        {
            return Result.Fail<int>("Streetcode type is required.");
        }

        Result validation = await StreetcodeFormWriter.CheckUniquenessAsync(
            _repositories.StreetcodeRepository,
            request.Form,
            cancellationToken);

        if (validation.IsFailed)
        {
            return Result.Fail<int>(validation.Errors);
        }

        StreetcodeContent streetcode = type == StreetcodeType.Person
            ? _mapper.Map<PersonStreetcode>(request.Form)
            : _mapper.Map<EventStreetcode>(request.Form);

        streetcode.Status = StreetcodeStatus.Draft;
        streetcode.CreatedAt = DateTime.UtcNow;
        streetcode.UpdatedAt = streetcode.CreatedAt;

        await _repositories.StreetcodeRepository.CreateAsync(streetcode);

        Result result = await StreetcodeFormWriter.SaveAsync(_repositories);

        if (result.IsFailed)
        {
            return Result.Fail<int>(result.Errors);
        }

        return Result.Ok(streetcode.Id);
    }
}