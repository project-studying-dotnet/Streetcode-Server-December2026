using AutoMapper;
using FluentResults;
using MediatR;
using Streetcode.BLL.DTO.Streetcode;
using Streetcode.BLL.Interfaces.Logging;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Entities.Streetcode.Types;
using Streetcode.DAL.Enums;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Streetcode;

namespace Streetcode.BLL.MediatR.Streetcode.Streetcode.Update;

public class UpdateStreetcodeHandler
    : IRequestHandler<UpdateStreetcodeCommand, Result<Unit>>
{
    private readonly IRepositoryWrapper _repositories;
    private readonly IMapper _mapper;
    private readonly ILoggerService _logger;

    public UpdateStreetcodeHandler(
        IRepositoryWrapper repositories,
        IMapper mapper,
        ILoggerService logger)
    {
        _repositories = repositories;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<Result<Unit>> Handle(
        UpdateStreetcodeCommand request,
        CancellationToken cancellationToken)
    {
        if (request.Form.StreetcodeType is not StreetcodeType type)
        {
            const string message = "Streetcode type is required.";
            _logger.LogError(request, message);
            return Result.Fail<Unit>(message);
        }

        IStreetcodeRepository repository = _repositories.StreetcodeRepository;

        StreetcodeContent? streetcode = await repository
            .GetFirstOrDefaultAsync(
                sc => sc.Id == request.Id &&
                      sc.Status != StreetcodeStatus.Deleted);

        if (streetcode is null)
        {
            const string message = "Streetcode not found.";
            _logger.LogError(request, message);
            return Result.Fail<Unit>(message);
        }

        DateTime? endDate = request.Form.EndDateSpecified
            ? request.Form.EventEndOrPersonDeathDate
            : streetcode.EventEndOrPersonDeathDate;
        StreetcodeDatePrecision? endPrecision = request.Form.EndDateSpecified
            ? request.Form.EndDatePrecision
            : streetcode.EndDatePrecision;

        if (request.Form.IsEndDateBeforeStart(
            endDate, request.Form.StartDatePrecision ?? streetcode.StartDatePrecision, endPrecision))
        {
            const string message = StreetcodeAdminFormDTO.InvalidDateRangeMessage;
            _logger.LogError(request, message);
            return Result.Fail<Unit>(message);
        }

        Result validation = await StreetcodeFormWriter.CheckUniquenessAsync(
            repository,
            request.Form,
            cancellationToken,
            request.Id);

        if (validation.IsFailed)
        {
            _logger.LogError(request, string.Join(" ", validation.Errors.Select(error => error.Message)));
            return Result.Fail<Unit>(validation.Errors);
        }

        StreetcodeContent tracked = AttachForEdit(
            repository, streetcode, type);

        _mapper.Map(request.Form, tracked);
        if (request.Form.Publish)
        {
            tracked.Status = StreetcodeStatus.Published;
        }

        tracked.UpdatedAt = DateTime.UtcNow;

        Result result = await StreetcodeFormWriter.SaveAsync(_repositories);

        if (result.IsFailed)
        {
            _logger.LogError(request, string.Join(" ", result.Errors.Select(error => error.Message)));
            return Result.Fail<Unit>(result.Errors);
        }

        return Result.Ok(Unit.Value);
    }

    private static StreetcodeContent AttachForEdit(
        IStreetcodeRepository repository,
        StreetcodeContent streetcode,
        StreetcodeType type)
    {
        // Only a person has name columns.
        // Keep the existing row and its relationships.
        bool becomingPerson = type == StreetcodeType.Person &&
            streetcode is not PersonStreetcode;

        if (becomingPerson)
        {
            PersonStreetcode person = new PersonStreetcode();

            repository.Entry(person).CurrentValues.SetValues(streetcode);

            streetcode = person;
        }

        repository.Attach(streetcode);

        if (becomingPerson ||
            (type == StreetcodeType.Event && streetcode is not EventStreetcode))
        {
            PropertyEntry<StreetcodeContent, string> discriminator =
                repository.Entry(streetcode)
                    .Property<string>(StreetcodeTypeDiscriminators.DiscriminatorName);

            discriminator.CurrentValue =
                StreetcodeTypeDiscriminators.GetStreetcodeType(type);

            discriminator.IsModified = true;
        }

        return streetcode;
    }
}
