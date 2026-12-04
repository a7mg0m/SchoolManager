using AutoMapper;

namespace SchoolManager.Management.Application
{
    public class SchoolInfoMappingProfile : Profile
    {
        public SchoolInfoMappingProfile()
        {
            CreateMap<CreateSchoolInfoDto, CreateSchoolInfoCommand>()
                .ConstructUsing(src => new CreateSchoolInfoCommand(
                    src.NameAr,
                    src.NameEn,
                    src.Address,
                    src.Phone,
                    src.Email,
                    src.Logo,
                    src.Latitude,
                    src.Longitude,
                    src.CardDetails,
                    src.Governorate,
                    src.City,
                    src.PrincipalName));

            CreateMap<UpdateSchoolInfoDto, UpdateSchoolInfoCommand>()
                .ConstructUsing(src => new UpdateSchoolInfoCommand(
                    src.Id,
                    src.NameAr,
                    src.NameEn,
                    src.Address,
                    src.Phone,
                    src.Email,
                    src.Logo,
                    src.Latitude,
                    src.Longitude,
                    src.CardDetails,
                    src.Governorate,
                    src.City,
                    src.PrincipalName));

            CreateMap<Domain.SchoolInfo, SchoolCardDetailsDto>();

            CreateMap<Domain.SchoolInfo, SchoolInfoDto>()
                .ForMember(d => d.NameAr, o => o.MapFrom(s => s.Name.Arabic))
                .ForMember(d => d.NameEn, o => o.MapFrom(s => s.Name.English))
                .ForMember(d => d.Album, o => o.MapFrom(s => s.Album.OrderBy(a => a.AuditInfo.CreatedOn)));

            CreateMap<Domain.SchoolAlbumItem, SchoolAlbumItemDto>()
                .ForMember(d => d.UploadedOn, o => o.MapFrom(s => s.AuditInfo.CreatedOn));
        }
    }
}
