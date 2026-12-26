using FluentResults;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Streetcode.BLL.DTO.Streetcode;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Streetcode;

namespace Streetcode.BLL.MediatR.Streetcode.Streetcode;

internal static class StreetcodeFormWriter
{
    private const int DuplicateUniqueIndex = 2601;
    private const string NumberTaken =
        "This streetcode number is already in use.";
    private const string UrlTaken =
        "This streetcode URL is already in use.";

    public static async Task<Result> CheckUniquenessAsync(
        IStreetcodeRepository repository,
        StreetcodeAdminFormDTO form,
        CancellationToken cancellationToken,
        int? currentId = null)
    {
        List<(bool Number, bool Url)> matches = await repository
            .FindAll(sc => sc.Id != currentId)
            .Where(sc => sc.Index == form.Index ||
                sc.TransliterationUrl == form.TransliterationUrl)
            .Select(sc => ValueTuple.Create(
                sc.Index == form.Index,
                sc.TransliterationUrl == form.TransliterationUrl))
            .ToListAsync(cancellationToken);

        List<string> conflicts = new List<string>();

        if (matches.Any(match => match.Number))
        {
            conflicts.Add(NumberTaken);
        }

        if (matches.Any(match => match.Url))
        {
            conflicts.Add(UrlTaken);
        }

        if (conflicts.Count > 0)
        {
            return Result.Fail(conflicts);
        }

        return Result.Ok();
    }

    public static async Task<Result> SaveAsync(
        IRepositoryWrapper repositories)
    {
        try
        {
            if (await repositories.SaveChangesAsync() == 0)
            {
                return Result.Fail("Failed to save the streetcode.");
            }
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is SqlException sql &&
            sql.Number == DuplicateUniqueIndex)
        {
            return Result.Fail(
                "A record with these unique values already exists.");
        }

        return Result.Ok();
    }
}