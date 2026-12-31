using Ardalis.Specification;
using Moq;

namespace Streetcode.XUnitTest.Specifications;

internal static class SpecificationMockExtensions
{
    // The mocked repository applies the specification to the rows in memory, as the real one does in the database.
    public static void SetupRows<TRepository, T>(this Mock<TRepository> repositoryMock, IEnumerable<T>? rows)
        where TRepository : class, DAL.Repositories.Interfaces.Base.IRepositoryBase<T>
        where T : class
    {
        repositoryMock
            .Setup(repository => repository.GetAllBySpecAsync(It.IsAny<ISpecification<T>>()))
            .ReturnsAsync((ISpecification<T> specification) => rows is null ? null! : specification.Evaluate(rows));
        repositoryMock
            .Setup(repository => repository.CountBySpecAsync(It.IsAny<ISpecification<T>>()))
            .ReturnsAsync((ISpecification<T> specification) => specification.Evaluate(rows!).Count());
    }
}
