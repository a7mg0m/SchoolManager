using AutoMapper;
using BuildingBlocks.CQRS;
using SchoolManager.Management.Domain;

namespace SchoolManager.Management.Application
{
    public class GetSchoolCardDetailsQueryHandler : ICommandHandler<GetSchoolCardDetailsQuery, SchoolCardDetailsDto?>
    {
        private readonly ISchoolInfoRepository _repository;
        private readonly IMapper _mapper;

        public GetSchoolCardDetailsQueryHandler(ISchoolInfoRepository repository, IMapper mapper)
        {
            _repository = repository;
            _mapper = mapper;
        }

        public async Task<SchoolCardDetailsDto?> Handle(GetSchoolCardDetailsQuery request, CancellationToken cancellationToken)
        {
            // The same school info as GET api/school-info/get
            var entity = (await _repository.GetAllAsync()).FirstOrDefault();

            return entity is null ? null : _mapper.Map<SchoolCardDetailsDto>(entity);
        }
    }
}
