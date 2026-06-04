using Gulafshan.Identity.Application.Common.Interfaces;

namespace Gulafshan.Identity.Infrastructure.Services;

internal sealed class DateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
