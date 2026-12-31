using AutoMapper;
using FluentResults;
using MediatR;
using Streetcode.BLL.DTO.Streetcode;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Entities.Streetcode.TextContent;
using Streetcode.DAL.Entities.Timeline;
using Streetcode.DAL.Enums;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Specifications.Media;
using Streetcode.DAL.Specifications.Streetcode;
using Streetcode.DAL.Specifications.Timeline;

namespace Streetcode.BLL.MediatR.Streetcode.Streetcode.GetByFilter
{
    public class GetStreetcodeByFilterHandler : IRequestHandler<GetStreetcodeByFilterQuery, Result<List<StreetcodeFilterResultDTO>>>
    {
        private readonly IRepositoryWrapper _repositoryWrapper;
        private readonly ILoggerService _logger;

        public GetStreetcodeByFilterHandler(IRepositoryWrapper repositoryWrapper, ILoggerService logger)
        {
            _repositoryWrapper = repositoryWrapper;
            _logger = logger;
        }

        public async Task<Result<List<StreetcodeFilterResultDTO>>> Handle(GetStreetcodeByFilterQuery request, CancellationToken cancellationToken)
        {
            string searchQuery = request.Filter.SearchQuery;

            var results = new List<StreetcodeFilterResultDTO>();

            var streetcodes = await _repositoryWrapper.StreetcodeRepository
                .GetAllBySpecAsync(new StreetcodesBySearchQuerySpec(searchQuery));

            foreach (var streetcode in streetcodes)
            {
                if (streetcode.Title.Contains(searchQuery, StringComparison.OrdinalIgnoreCase))
                {
                    results.Add(CreateFilterResult(streetcode, streetcode.Title));
                    continue;
                }

                if (!string.IsNullOrEmpty(streetcode.Alias) && streetcode.Alias.Contains(searchQuery, StringComparison.OrdinalIgnoreCase))
                {
                    results.Add(CreateFilterResult(streetcode, streetcode.Alias));
                    continue;
                }

                if (streetcode.Teaser.Contains(searchQuery, StringComparison.OrdinalIgnoreCase))
                {
                    results.Add(CreateFilterResult(streetcode, streetcode.Teaser));
                    continue;
                }

                if (streetcode.TransliterationUrl.Contains(searchQuery, StringComparison.OrdinalIgnoreCase))
                {
                    results.Add(CreateFilterResult(streetcode, streetcode.TransliterationUrl));
                }
            }

            var texts = await _repositoryWrapper.TextRepository
                .GetAllBySpecAsync(new TextsOfPublishedStreetcodesSpec());

            foreach (var text in texts)
            {
                if (text.Title.Contains(searchQuery, StringComparison.OrdinalIgnoreCase))
                {
                    results.Add(CreateFilterResult(text.Streetcode, text.Title, "Текст", "text"));
                    continue;
                }

                if (!string.IsNullOrEmpty(text.TextContent) && text.TextContent.Contains(searchQuery, StringComparison.OrdinalIgnoreCase))
                {
                    results.Add(CreateFilterResult(text.Streetcode, text.TextContent, "Текст", "text"));
                }
            }

            var facts = await _repositoryWrapper.FactRepository
                .GetAllBySpecAsync(new FactsOfPublishedStreetcodesSpec());

            foreach (var fact in facts)
            {
                if (fact.Title.Contains(searchQuery, StringComparison.OrdinalIgnoreCase) || fact.FactContent.Contains(searchQuery, StringComparison.OrdinalIgnoreCase))
                {
                    results.Add(CreateFilterResult(fact.Streetcode, fact.Title, "Wow-факти", "wow-facts"));
                }
            }

            var timelineItems = await _repositoryWrapper.TimelineRepository
                .GetAllBySpecAsync(new TimelineItemsOfPublishedStreetcodesSpec());

            foreach (var timelineItem in timelineItems)
            {
                if (timelineItem.Title.Contains(searchQuery, StringComparison.OrdinalIgnoreCase)
                    || (!string.IsNullOrEmpty(timelineItem.Description) && timelineItem.Description.Contains(searchQuery, StringComparison.OrdinalIgnoreCase)))
                {
                    results.Add(CreateFilterResult(timelineItem.Streetcode, timelineItem.Title, "Хронологія", "timeline"));
                }
            }

            var arts = await _repositoryWrapper.ArtRepository
                .GetAllBySpecAsync(new ArtsOfPublishedStreetcodesSpec());

            foreach (var streetcodeArt in arts)
            {
                if (!string.IsNullOrEmpty(streetcodeArt.Description) && streetcodeArt.Description.Contains(searchQuery, StringComparison.OrdinalIgnoreCase))
                {
                    streetcodeArt.StreetcodeArts.ForEach(art =>
                    {
                        // One art can belong to several streetcodes, and some of them may not be published.
                        if (art.Streetcode?.Status != StreetcodeStatus.Published)
                        {
                            return;
                        }

                        results.Add(CreateFilterResult(art.Streetcode, streetcodeArt.Description, "Арт-галерея", "art-gallery"));
                    });
                    continue;
                }
            }

            return results;
        }

        private StreetcodeFilterResultDTO CreateFilterResult(StreetcodeContent streetcode, string content, string? sourceName = null, string? blockName = null)
        {
            return new StreetcodeFilterResultDTO
            {
                StreetcodeId = streetcode.Id,
                StreetcodeTransliterationUrl = streetcode.TransliterationUrl,
                StreetcodeIndex = streetcode.Index,
                BlockName = blockName,
                Content = content,
                SourceName = sourceName,
            };
        }
    }
}
