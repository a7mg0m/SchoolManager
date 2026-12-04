using BuildingBlocks;
using BuildingBlocks.CQRS;
using SchoolManager.Management.Domain;

namespace SchoolManager.Management.Application
{
    public class UpdateSchoolInfoCommandHandler : ICommandHandler<UpdateSchoolInfoCommand, bool>
    {
        private readonly ISchoolInfoRepository _repository;
        private readonly IUnitOfWork _unitOfWork;

        private readonly ICurrentUserService _currentUser;

        public UpdateSchoolInfoCommandHandler(ICurrentUserService currentUser, ISchoolInfoRepository repository, IUnitOfWork unitOfWork)
        {
            _currentUser = currentUser;
            _repository = repository;
            _unitOfWork = unitOfWork;
        }

        public async Task<bool> Handle(UpdateSchoolInfoCommand request, CancellationToken cancellationToken)
        {
            var entity = await _repository.GetByIdAsync(request.Id);

            if (entity is null)
                return false;

            entity.Update(
                new NameLocalized(request.NameAr, request.NameEn),
                request.Address,
                request.Phone,
                request.Email,
                request.Logo,
                request.Latitude,
                request.Longitude,
                new AuditInfo(DateTime.Now, _currentUser.UserId));

            // Card details left out: the saved ones are kept
            entity.SetSchoolDetails(request.Governorate, request.City, request.PrincipalName);
            if (request.CardDetails is { } card)
                entity.SetCardDetails(card.SpecialistClinic, card.Hospital, card.InsuranceBranchManager);

            await _unitOfWork.SaveChangesAsync();

            return true;
        }
    }
}
