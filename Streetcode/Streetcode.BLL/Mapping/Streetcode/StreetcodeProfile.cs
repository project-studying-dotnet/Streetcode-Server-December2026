using AutoMapper;
using Streetcode.BLL.DTO.Streetcode;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Entities.Streetcode.Types;
using Streetcode.DAL.Enums;

namespace Streetcode.BLL.Mapping.Streetcode;

public class StreetcodeProfile : Profile
{
    public StreetcodeProfile()
    {
        CreateMap<StreetcodeContent, StreetcodeDTO>()
            .ForMember(x => x.StreetcodeType, conf => conf.MapFrom(s => GetStreetcodeType(s)))
            .ReverseMap();

        CreateMap<StreetcodeContent, StreetcodeShortDTO>().ReverseMap();

        CreateMap<StreetcodeContent, StreetcodeAdminFormDTO>(MemberList.None)
            .ForMember(d => d.IsPublished, opt => opt.MapFrom(s => s.Status == StreetcodeStatus.Published))
            .ForMember(d => d.StreetcodeType, opt => opt.MapFrom(s => GetStreetcodeType(s)));

        CreateMap<PersonStreetcode, StreetcodeAdminFormDTO>()
            .IncludeBase<StreetcodeContent, StreetcodeAdminFormDTO>();

        CreateMap<StreetcodeAdminFormDTO, StreetcodeContent>(MemberList.None)
            .ForMember(d => d.StartDatePrecision, opt => opt.PreCondition(s => s.StartDatePrecision.HasValue))
            .ForMember(d => d.EventEndOrPersonDeathDate, opt => opt.PreCondition(s => s.EndDateSpecified))
            .ForMember(d => d.EndDatePrecision, opt =>
            {
                opt.PreCondition(s => s.EndDateSpecified);
                opt.MapFrom(s => s.EventEndOrPersonDeathDate.HasValue ? s.EndDatePrecision : null);
            });

        CreateMap<StreetcodeAdminFormDTO, EventStreetcode>(MemberList.None)
            .IncludeBase<StreetcodeAdminFormDTO, StreetcodeContent>();

        CreateMap<StreetcodeAdminFormDTO, PersonStreetcode>(MemberList.None)
            .IncludeBase<StreetcodeAdminFormDTO, StreetcodeContent>()
            .ForMember(d => d.FirstName, opt => opt.MapFrom(s =>
                s.StreetcodeType == StreetcodeType.Person
                    ? s.FirstName ?? string.Empty
                    : string.Empty))
            .ForMember(d => d.LastName, opt => opt.MapFrom(s =>
                s.StreetcodeType == StreetcodeType.Person
                    ? s.LastName ?? string.Empty
                    : string.Empty));

        CreateMap<StreetcodeContent, StreetcodeMainPageDTO>()
             .ForPath(dto => dto.Text, conf => conf
                .MapFrom(e => e.Text.Title))
            .ForPath(dto => dto.ImageId, conf => conf
                .MapFrom(e => e.Images.Select(i => i.Id).LastOrDefault()));
    }

    private StreetcodeType GetStreetcodeType(StreetcodeContent streetcode)
    {
        if (streetcode is EventStreetcode)
        {
            return StreetcodeType.Event;
        }

        return StreetcodeType.Person;
    }
}
