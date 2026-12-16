using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Application.Shared.Files.Contracts;
using SubmittalTracker.Application.Shared.Files.Dtos;

namespace SubmittalTracker.Tests.Application.Shared.Files.Doubles;

/// <summary>
/// Configurable validator. Defaults to accepting every upload; tests set
/// <see cref="RejectionException"/> to simulate policy failure.
/// </summary>
public sealed class FakeFileUploadValidator : IFileUploadValidator
{
    public Exception? RejectionException { get; set; }
    public int ValidateCallCount { get; private set; }

    public Task ValidateAsync(FileUpload upload, CancellationToken ct = default)
    {
        ValidateCallCount++;

        if (RejectionException is not null)
            throw RejectionException;

        return Task.CompletedTask;
    }
}