using Ardalis.Specification;
using FluentResults;
using MediatR;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Repositories.Interfaces.Base;

namespace Streetcode.BLL.MediatR.Streetcode.Streetcode.GetCount
{
    public class GetStreetcodesCountHander : IRequestHandler<GetStreetcodesCountQuery,
        Result<int>>
    {
        private readonly IRepositoryWrapper _repositoryWrapper;

        public GetStreetcodesCountHander(IRepositoryWrapper repositoryWrapper)
        {
            _repositoryWrapper = repositoryWrapper;
        }

        public async Task<Result<int>> Handle(GetStreetcodesCountQuery request, CancellationToken cancellationToken)
        {
            // An empty specification has no condition, so it counts all streetcodes.
            var count = await _repositoryWrapper.StreetcodeRepository
                .CountBySpecAsync(new Specification<StreetcodeContent>());

            return Result.Ok(count);
        }
    }
}
