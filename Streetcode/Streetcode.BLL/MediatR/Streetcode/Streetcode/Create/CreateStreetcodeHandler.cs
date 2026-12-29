using AutoMapper;
using FluentResults;
using MediatR;
using Streetcode.BLL.Interfaces.Facts;
using Streetcode.BLL.Interfaces.Logging;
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
    private readonly ILoggerService _logger;
    private readonly IFactsService _factsService;

    public CreateStreetcodeHandler(
        IRepositoryWrapper repositories,
        IMapper mapper,
        ILoggerService logger,
        IFactsService factsService)
    {
        _repositories = repositories;
        _mapper = mapper;
        _logger = logger;
        _factsService = factsService;
    }

    public async Task<Result<int>> Handle(
        CreateStreetcodeCommand request,
        CancellationToken cancellationToken)
    {
        if (request.Form.StreetcodeType is not StreetcodeType type)
        {
            const string message = "Streetcode type is required.";
            _logger.LogError(request, message);
            return Result.Fail<int>(message);
        }

        Result validation = await StreetcodeFormWriter.CheckUniquenessAsync(
            _repositories.StreetcodeRepository,
            request.Form,
            cancellationToken);

        if (validation.IsFailed)
        {
            _logger.LogError(request, string.Join(" ", validation.Errors.Select(error => error.Message)));
            return Result.Fail<int>(validation.Errors);
        }

        StreetcodeContent streetcode = type == StreetcodeType.Person
            ? _mapper.Map<PersonStreetcode>(request.Form)
            : _mapper.Map<EventStreetcode>(request.Form);

        streetcode.Status = StreetcodeStatus.Draft;
        streetcode.CreatedAt = DateTime.UtcNow;
        streetcode.UpdatedAt = streetcode.CreatedAt;

        Result factsResult = await _factsService.ApplyChangesAsync(streetcode, request.Form.Facts);

        if (factsResult.IsFailed)
        {
            return Result.Fail<int>(factsResult.Errors);
        }

        await _repositories.StreetcodeRepository.CreateAsync(streetcode);

        Result result = await StreetcodeFormWriter.SaveAsync(_repositories);

        if (result.IsFailed)
        {
            _logger.LogError(request, string.Join(" ", result.Errors.Select(error => error.Message)));
            return Result.Fail<int>(result.Errors);
        }

        return Result.Ok(streetcode.Id);
    }
}