using Microsoft.EntityFrameworkCore;
using SchoolManager.Management.Domain;

namespace SchoolManager.Management.Infrastructure
{
	public class ManagementDbContext : DbContext
	{
		public ManagementDbContext(DbContextOptions<ManagementDbContext> options) : base(options)
		{
		}

        public DbSet<AcademicYear> AcademicYears => Set<AcademicYear>();
        public DbSet<Grade> Grades => Set<Grade>();
        public DbSet<Parent> Parents => Set<Parent>();
        public DbSet<SchoolInfo> SchoolInfos => Set<SchoolInfo>();
        public DbSet<Section> Sections => Set<Section>();
        public DbSet<Semester> Semesters => Set<Semester>();
        public DbSet<Stage> Stages => Set<Stage>();
        public DbSet<Student> Students => Set<Student>();
        public DbSet<Subject> Subjects => Set<Subject>();
        public DbSet<SubjectTeacher> SubjectTeachers => Set<SubjectTeacher>();
        public DbSet<Teacher> Teachers => Set<Teacher>();
        public DbSet<Timetable> Timetables => Set<Timetable>();
        public DbSet<TimetableSlot> TimetableSlots => Set<TimetableSlot>();
        public DbSet<StudentMedicalProfile> StudentMedicalProfiles => Set<StudentMedicalProfile>();
        public DbSet<StudentHealthInsurance> StudentHealthInsurances => Set<StudentHealthInsurance>();
        public DbSet<StudentHealthInsuranceYear> StudentHealthInsuranceYears => Set<StudentHealthInsuranceYear>();
        public DbSet<Vaccine> Vaccines => Set<Vaccine>();
        public DbSet<VaccinationCampaign> VaccinationCampaigns => Set<VaccinationCampaign>();
        public DbSet<StudentVaccination> StudentVaccinations => Set<StudentVaccination>();
        public DbSet<ClinicVisit> ClinicVisits => Set<ClinicVisit>();
        public DbSet<VisitMedication> VisitMedications => Set<VisitMedication>();
        public DbSet<FamilyDocument> FamilyDocuments => Set<FamilyDocument>();
        public DbSet<TeacherDocument> TeacherDocuments => Set<TeacherDocument>();

        /// <summary>Integration events waiting to be published to Kafka (transactional outbox).</summary>
        public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

		protected override void OnModelCreating(ModelBuilder modelBuilder)
		{
			modelBuilder.ApplyConfigurationsFromAssembly(typeof(ManagementDbContext).Assembly);
			base.OnModelCreating(modelBuilder);
		}
	}
}
