using System.Linq.Expressions;
using AutoMapper;
using FluentResults;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Streetcode.BLL.DTO.Streetcode;
using Streetcode.BLL.DTO.Streetcode.TextContent.Fact;
using Streetcode.BLL.Interfaces.Facts;
using Streetcode.BLL.Mapping.Streetcode;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Enums;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Streetcode;

namespace Streetcode.XUnitTest.MediatR.Streetcode.Streetcode;

internal static class StreetcodeTestData
{
    public static IMapper Mapper { get; } = new MapperConfiguration(
        config => config.AddProfile<StreetcodeProfile>()).CreateMapper();

    public static StreetcodeAdminFormDTO Form() => new()
    {
        Index = 824,
        StreetcodeType = StreetcodeType.Person,
        Title = "Леся Українка",
        FirstName = "Леся",
        LastName = "Українка",
        TransliterationUrl = "lesia-ukrainka",
        EventStartOrPersonBirthDate = new DateTime(1871, 2, 25),
        DateString = "1871",
    };

    public static Mock<IFactsService> Facts()
    {
        Mock<IFactsService> facts = new();
        facts.Setup(f => f.ApplyChangesAsync(
                It.IsAny<StreetcodeContent>(), It.IsAny<IReadOnlyCollection<FactUpdateCreateDto>>()))
            .ReturnsAsync(Result.Ok());
        return facts;
    }

    public static Mock<IRepositoryWrapper> Repositories(params StreetcodeContent[] rows)
    {
        Mock<IStreetcodeRepository> repository = new();
        repository.Setup(r => r.FindAll(It.IsAny<Expression<Func<StreetcodeContent, bool>>>()))
            .Returns((Expression<Func<StreetcodeContent, bool>> predicate) =>
                new AsyncRows<StreetcodeContent>(rows.Where(predicate.Compile())));
        repository.Setup(r => r.GetFirstOrDefaultAsync(
                It.IsAny<Expression<Func<StreetcodeContent, bool>>>(), null))
            .ReturnsAsync(
                (
                    Expression<Func<StreetcodeContent, bool>> predicate,
                    Func<IQueryable<StreetcodeContent>, IIncludableQueryable<StreetcodeContent, object>>? include) =>
                    rows.FirstOrDefault(predicate.Compile()));

        Mock<IRepositoryWrapper> wrapper = new();
        wrapper.SetupGet(w => w.StreetcodeRepository).Returns(repository.Object);
        wrapper.Setup(w => w.SaveChangesAsync()).ReturnsAsync(1);
        return wrapper;
    }

    private sealed class AsyncRows<T> : EnumerableQuery<T>, IAsyncEnumerable<T>, IQueryProvider
    {
        public AsyncRows(IEnumerable<T> rows)
            : base(rows)
        {
        }

        private AsyncRows(Expression expression)
            : base(expression)
        {
        }

        IQueryable<TResult> IQueryProvider.CreateQuery<TResult>(Expression expression)
            => new AsyncRows<TResult>(expression);

        public async IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default)
        {
            await Task.CompletedTask;
            foreach (T row in this.AsEnumerable())
            {
                cancellationToken.ThrowIfCancellationRequested();
                yield return row;
            }
        }
    }
}
