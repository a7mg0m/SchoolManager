using BuildingBlocks.Messaging;
using BuildingBlocks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SchoolManager.ExamsHomework.Application;
using SchoolManager.ExamsHomework.Domain;

namespace SchoolManager.ExamsHomework.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddExamsHomeworkInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddDbContext<ExamsHomeworkDbContext>(options =>
                options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

            services.AddScoped<IExamRepository, ExamRepository>();
            services.AddScoped<IExamResultRepository, ExamResultRepository>();
            services.AddScoped<IHomeworkRepository, HomeworkRepository>();
            services.AddScoped<IHomeworkPublishRepository, HomeworkPublishRepository>();
            services.AddScoped<IHomeworkQuestionRepository, HomeworkQuestionRepository>();
            services.AddScoped<IExamCommitteeRepository, ExamCommitteeRepository>();
            services.AddScoped<ICommitteeStudentRepository, CommitteeStudentRepository>();
            services.AddScoped<IExamCommitteeProctorRepository, ExamCommitteeProctorRepository>();
            services.AddScoped<IExamAttendanceRepository, ExamAttendanceRepository>();
            services.AddScoped<IUnitOfWork, UnitOfWork>();

            // Parent app: the parent's children and subject names (Management service, through the gateway)
            services.AddHttpClient<IManagementClient, ManagementClient>(client =>
            {
                client.BaseAddress = new Uri(configuration["ManagementService:BaseUrl"] ?? "http://localhost:53607/");
                client.Timeout = TimeSpan.FromSeconds(15);
            });

            // Employees (proctors) from the Identity service, and employee permissions ([RequirePermission])
            services.AddHttpClient<IIdentityClient, IdentityClient>(client =>
            {
                client.BaseAddress = new Uri(configuration["IdentityService:BaseUrl"] ?? "http://localhost:53607/");
                client.Timeout = TimeSpan.FromSeconds(15);
            });
            services.AddIdentityPermissionChecker(configuration);

            // Kafka: events (homework published → Notification service) are stored in the outbox with the business change,

            // then published in the background

            services.AddKafkaPublisher(configuration);

            services.AddScoped<IIntegrationEventOutbox, IntegrationEventOutbox>();

            services.AddHostedService<OutboxPublisherService>();


            return services;
        }
    }
}
