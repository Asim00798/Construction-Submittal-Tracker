using Microsoft.Extensions.Options;
using SubmittalTracker.Application.Shared.Contracts;

namespace SubmittalTracker.Infrastructure.Time.Services;

internal sealed class SystemClock : IClock
{

    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}