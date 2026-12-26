using AutoMapper;
using FluentResults;
using MediatR;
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

    public UpdateStreetcodeHandler(
        IRepositoryWrapper repositories,
        IMapper mapper)
    {
        _repositories = repositories;
        _mapper = mapper;
    }

    public async Task<Result<Unit>> Handle(
        UpdateStreetcodeCommand request,
        CancellationToken cancellationToken)
    {
        if (request.Form.StreetcodeType is not StreetcodeType type)
        {
            return Result.Fail<Unit>("Streetcode type is required.");
        }

        IStreetcodeRepository repository = _repositories.StreetcodeRepository;

        StreetcodeContent? streetcode = await repository
            .GetFirstOrDefaultAsync(
                sc => sc.Id == request.Id &&
                      sc.Status != StreetcodeStatus.Deleted);

        if (streetcode is null)
        {
            return Result.Fail<Unit>("Streetcode not found.");
        }

        Result validation = await StreetcodeFormWriter.CheckUniquenessAsync(
            repository,
            request.Form,
            cancellationToken,
            request.Id);

        if (validation.IsFailed)
        {
            return Result.Fail<Unit>(validation.Errors);
        }

        StreetcodeContent tracked = AttachForEdit(
            repository, streetcode, type);

        _mapper.Map(request.Form, tracked);
        tracked.UpdatedAt = DateTime.UtcNow;

        Result result = await StreetcodeFormWriter.SaveAsync(_repositories);

        if (result.IsFailed)
        {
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