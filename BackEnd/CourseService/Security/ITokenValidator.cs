using System.Security.Claims;
using FunctionHttpRequestData = Microsoft.Azure.Functions.Worker.Http.HttpRequestData;

namespace CourseService.Security;

public interface ITokenValidator
{
    Task<ClaimsPrincipal?> ValidateAsync(
        FunctionHttpRequestData request,
        CancellationToken cancellationToken);
}
