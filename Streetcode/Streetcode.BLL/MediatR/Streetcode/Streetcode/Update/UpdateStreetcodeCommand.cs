using FluentResults;
using MediatR;
using Streetcode.BLL.DTO.Streetcode;

namespace Streetcode.BLL.MediatR.Streetcode.Streetcode.Update;

public record UpdateStreetcodeCommand(
    int Id,
    StreetcodeAdminFormDTO Form)
    : IRequest<Result<Unit>>;