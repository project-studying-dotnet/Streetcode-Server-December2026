using FluentResults;
using MediatR;
using Streetcode.BLL.DTO.Streetcode;

namespace Streetcode.BLL.MediatR.Streetcode.Streetcode.GetForEdit;

public record GetStreetcodeForEditQuery(int Id)
    : IRequest<Result<StreetcodeAdminFormDTO>>;