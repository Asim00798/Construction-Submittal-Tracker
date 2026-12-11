namespace SubmittalTracker.Infrastructure.FileStorage.Configurations;

public sealed class FileStorageOptions
{
    /// <summary>Absolute path to the directory where file bytes are stored. Required.</summary>
    public string RootPath { get; set; } = null!;
}