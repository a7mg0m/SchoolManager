using BuildingBlocks;
using FluentValidation;
using Microsoft.AspNetCore.DataProtection;
using SchoolManager.Management.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddManagementInfrastructure(builder.Configuration);

builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(SchoolManager.Management.Application.CreateGradeCommand).Assembly));

builder.Services.AddAutoMapper(cfg => { }, typeof(SchoolManager.Management.Application.CreateGradeCommand).Assembly);

builder.Services.AddValidatorsFromAssembly(typeof(SchoolManager.Management.Application.CreateGradeCommand).Assembly);

// Validates the JWT and exposes the logged-in user (ICurrentUserService) for CreatedBy/UpdatedBy
builder.Services.AddJwtCurrentUser(builder.Configuration);

// Uploaded files (school album) are saved under wwwroot
builder.Services.AddSingleton<SchoolManager.Management.Application.IFileStorage, SchoolManager.Management.API.Services.WebRootFileStorage>();

// ID documents are kept outside wwwroot and only sent after checking who is asking
builder.Services.AddSingleton<SchoolManager.Management.Application.IPrivateFileStorage, SchoolManager.Management.API.Services.PrivateFileStorage>();
builder.Services.AddDataProtection();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// Serves wwwroot, e.g. /upload/school-album/{file} (reached through the gateway's /upload route)
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
