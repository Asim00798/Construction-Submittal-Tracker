using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SubmittalTracker.Application.Shared.Files.Contracts;
using SubmittalTracker.Infrastructure.FileStorage.Configurations;
using SubmittalTracker.Infrastructure.FileStorage.Services;

namespace SubmittalTracker.Infrastructure.FileStorage.Extensions;

public static class FileStorageExtension
{
    public static IServiceCollection AddFileStorage(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<FileStorageOptions>(configuration.GetSection("FileStorage"));
        services.AddScoped<IFileStorageService, LocalFileStorageService>();
        services.AddScoped<IFileUploadValidator, FileUploadValidator>();
        return services;
    }
}