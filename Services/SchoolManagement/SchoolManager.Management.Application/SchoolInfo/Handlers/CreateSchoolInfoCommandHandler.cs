using BuildingBlocks;
using BuildingBlocks.CQRS;
using SchoolManager.Management.Domain;

namespace SchoolManager.Management.Application
{
    public class CreateSchoolInfoCommandHandler : ICommandHandler<CreateSchoolInfoCommand, Guid>
    {
        private readonly ISchoolInfoRepository _repository;
        private readonly IUnitOfWork _unitOfWork;

        private readonly ICurrentUserService _currentUser;

        public CreateSchoolInfoCommandHandler(ICurrentUserService currentUser, ISchoolInfoRepository repository, IUnitOfWork unitOfWork)
        {
            _currentUser = currentUser;
            _repository = repository;
            _unitOfWork = unitOfWork;
        }

        public async Task<Guid> Handle(CreateSchoolInfoCommand command, CancellationToken cancellationToken)
        {
            var entity = new Domain.SchoolInfo(
                new NameLocalized(command.NameAr, command.NameEn),
                command.Address,
                command.Phone,
                command.Email,
                command.Logo,
                command.Latitude,
                command.Longitude,
                new AuditInfo(DateTime.Now, _currentUser.UserId));

            entity.SetSchoolDetails(command.Governorate, command.City, command.PrincipalName);
            if (command.CardDetails is { } card)
                entity.SetCardDetails(card.SpecialistClinic, card.Hospital, card.InsuranceBranchManager);

            await _repository.AddAsync(entity);
            await _unitOfWork.SaveChangesAsync();

            return entity.Id;
        }
    }
}
