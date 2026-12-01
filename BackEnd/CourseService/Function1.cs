using System.Net;
using System.Security.Claims;
using CourseService.Models;
using CourseService.Repositories;
using CourseService.Security;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace CourseService;

public sealed class Function1
{
    private readonly ICourseRepository _repository;
    private readonly ITokenValidator _tokenValidator;
    private readonly ILogger<Function1> _logger;

    public Function1(
        ICourseRepository repository,
        ITokenValidator tokenValidator,
        ILogger<Function1> logger)
    {
        _repository = repository;
        _tokenValidator = tokenValidator;
        _logger = logger;
    }

    [Function("ListPublishedCourses")]
    public async Task<HttpResponseData> ListPublishedCourses(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "courses")]
        HttpRequestData request,
        CancellationToken cancellationToken)
    {
        var summaries = await _repository.GetPublishedSummariesAsync(cancellationToken);
        return await JsonResponseAsync(request, HttpStatusCode.OK, summaries);
    }

    [Function("GetCourse")]
    public async Task<HttpResponseData> GetCourse(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get",
            Route = "courses/{partitionKey}/{courseId}/{version:int}")]
        HttpRequestData request,
        string partitionKey,
        string courseId,
        int version,
        CancellationToken cancellationToken)
    {
        var principal = await AuthenticateAsync(request, cancellationToken);
        if (principal is null)
        {
            return request.CreateResponse(HttpStatusCode.Unauthorized);
        }

        var course = await _repository.GetAsync(
            partitionKey,
            courseId,
            version,
            cancellationToken);
        if (course is null)
        {
            return request.CreateResponse(HttpStatusCode.NotFound);
        }

        var canManage =
            principal.IsInRole("SiteAdmin") ||
            (principal.IsInRole("CourseCreate") &&
             string.Equals(GetUserId(principal), course.OwnerID, StringComparison.Ordinal));

        if (!canManage && course.Status != CourseStatus.Published)
        {
            return request.CreateResponse(HttpStatusCode.NotFound);
        }

        if (!canManage)
        {
            RemoveAnswersFromLearnerResponse(course);
        }

        return await JsonResponseAsync(request, HttpStatusCode.OK, course);
    }

    [Function("SaveCourse")]
    public async Task<HttpResponseData> SaveCourse(
        [HttpTrigger(AuthorizationLevel.Anonymous, "put",
            Route = "courses/{partitionKey}/{courseId}/{version:int}")]
        HttpRequestData request,
        string partitionKey,
        string courseId,
        int version,
        CancellationToken cancellationToken)
    {
        var principal = await AuthenticateAsync(request, cancellationToken);
        if (principal is null)
        {
            return request.CreateResponse(HttpStatusCode.Unauthorized);
        }

        if (!principal.IsInRole("CourseCreate"))
        {
            return request.CreateResponse(HttpStatusCode.Forbidden);
        }

        var course = await request.ReadFromJsonAsync<CourseStorage>(cancellationToken);
        if (course is null ||
            !string.Equals(course.PartitionKey, partitionKey, StringComparison.Ordinal) ||
            !string.Equals(course.CourseID, courseId, StringComparison.Ordinal) ||
            course.Version != version)
        {
            return request.CreateResponse(HttpStatusCode.BadRequest);
        }

        var existing = await _repository.GetAsync(
            partitionKey,
            courseId,
            version,
            cancellationToken);
        var userId = GetUserId(principal);

        if (existing is not null &&
            !string.Equals(existing.OwnerID, userId, StringComparison.Ordinal))
        {
            return request.CreateResponse(HttpStatusCode.Forbidden);
        }

        if (existing is not null &&
            existing.Status is not CourseStatus.Draft and not CourseStatus.Rejected)
        {
            return await JsonResponseAsync(
                request,
                HttpStatusCode.Conflict,
                new { message = "Only draft or rejected courses can be edited." });
        }

        course.OwnerID = existing?.OwnerID ?? userId;
        course.Status = CourseStatus.Draft;
        course.CreatedAt = existing?.CreatedAt ?? DateTimeOffset.UtcNow;
        course.UpdatedAt = DateTimeOffset.UtcNow;
        course.SubmittedAt = null;
        course.ApprovedAt = null;
        course.ApprovedByID = null;

        var saved = await _repository.UpsertAsync(course, cancellationToken);
        return await JsonResponseAsync(request, HttpStatusCode.OK, saved);
    }

    [Function("SubmitCourse")]
    public async Task<HttpResponseData> SubmitCourse(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post",
            Route = "courses/{partitionKey}/{courseId}/{version:int}/submit")]
        HttpRequestData request,
        string partitionKey,
        string courseId,
        int version,
        CancellationToken cancellationToken)
    {
        var principal = await AuthenticateAsync(request, cancellationToken);
        if (principal is null)
        {
            return request.CreateResponse(HttpStatusCode.Unauthorized);
        }

        if (!principal.IsInRole("CourseCreate"))
        {
            return request.CreateResponse(HttpStatusCode.Forbidden);
        }

        var course = await _repository.GetAsync(
            partitionKey,
            courseId,
            version,
            cancellationToken);
        if (course is null)
        {
            return request.CreateResponse(HttpStatusCode.NotFound);
        }

        if (!string.Equals(course.OwnerID, GetUserId(principal), StringComparison.Ordinal))
        {
            return request.CreateResponse(HttpStatusCode.Forbidden);
        }

        if (course.Status is not CourseStatus.Draft and not CourseStatus.Rejected)
        {
            return await JsonResponseAsync(
                request,
                HttpStatusCode.Conflict,
                new { message = "Only draft or rejected courses can be submitted." });
        }

        course.Status = CourseStatus.Submitted;
        course.SubmittedAt = DateTimeOffset.UtcNow;
        course.UpdatedAt = DateTimeOffset.UtcNow;
        return await JsonResponseAsync(
            request,
            HttpStatusCode.OK,
            await _repository.UpsertAsync(course, cancellationToken));
    }

    [Function("ApproveCourse")]
    public async Task<HttpResponseData> ApproveCourse(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post",
            Route = "courses/{partitionKey}/{courseId}/{version:int}/approve")]
        HttpRequestData request,
        string partitionKey,
        string courseId,
        int version,
        CancellationToken cancellationToken)
    {
        var principal = await AuthenticateAsync(request, cancellationToken);
        if (principal is null)
        {
            return request.CreateResponse(HttpStatusCode.Unauthorized);
        }

        if (!principal.IsInRole("SiteAdmin"))
        {
            return request.CreateResponse(HttpStatusCode.Forbidden);
        }

        var course = await _repository.GetAsync(
            partitionKey,
            courseId,
            version,
            cancellationToken);
        if (course is null)
        {
            return request.CreateResponse(HttpStatusCode.NotFound);
        }

        if (course.Status != CourseStatus.Submitted)
        {
            return await JsonResponseAsync(
                request,
                HttpStatusCode.Conflict,
                new { message = "Only submitted courses can be approved." });
        }

        course.Status = CourseStatus.Published;
        course.ApprovedByID = GetUserId(principal);
        course.ApprovedAt = DateTimeOffset.UtcNow;
        course.CommentsOnNotApproved = null;
        course.UpdatedAt = DateTimeOffset.UtcNow;
        return await JsonResponseAsync(
            request,
            HttpStatusCode.OK,
            await _repository.UpsertAsync(course, cancellationToken));
    }

    [Function("RejectCourse")]
    public async Task<HttpResponseData> RejectCourse(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post",
            Route = "courses/{partitionKey}/{courseId}/{version:int}/reject")]
        HttpRequestData request,
        string partitionKey,
        string courseId,
        int version,
        CancellationToken cancellationToken)
    {
        var principal = await AuthenticateAsync(request, cancellationToken);
        if (principal is null)
        {
            return request.CreateResponse(HttpStatusCode.Unauthorized);
        }

        if (!principal.IsInRole("SiteAdmin"))
        {
            return request.CreateResponse(HttpStatusCode.Forbidden);
        }

        var rejection = await request.ReadFromJsonAsync<RejectCourseRequest>(cancellationToken);
        if (rejection is null || string.IsNullOrWhiteSpace(rejection.Comment))
        {
            return await JsonResponseAsync(
                request,
                HttpStatusCode.BadRequest,
                new { message = "A rejection comment is required." });
        }

        var course = await _repository.GetAsync(
            partitionKey,
            courseId,
            version,
            cancellationToken);
        if (course is null)
        {
            return request.CreateResponse(HttpStatusCode.NotFound);
        }

        if (course.Status != CourseStatus.Submitted)
        {
            return await JsonResponseAsync(
                request,
                HttpStatusCode.Conflict,
                new { message = "Only submitted courses can be rejected." });
        }

        course.Status = CourseStatus.Rejected;
        course.CommentsOnNotApproved = rejection.Comment.Trim();
        course.UpdatedAt = DateTimeOffset.UtcNow;
        return await JsonResponseAsync(
            request,
            HttpStatusCode.OK,
            await _repository.UpsertAsync(course, cancellationToken));
    }

    private async Task<ClaimsPrincipal?> AuthenticateAsync(
        HttpRequestData request,
        CancellationToken cancellationToken)
    {
        return await _tokenValidator.ValidateAsync(request, cancellationToken);
    }

    private static string GetUserId(ClaimsPrincipal principal)
    {
        var tenantId = principal.FindFirst("tid")?.Value;
        var objectId = principal.FindFirst("oid")?.Value;
        var subject = principal.FindFirst("sub")?.Value;
        return !string.IsNullOrWhiteSpace(tenantId) && !string.IsNullOrWhiteSpace(objectId)
            ? $"{tenantId}:{objectId}"
            : subject ?? throw new InvalidOperationException("Token has no stable user identifier.");
    }

    private static void RemoveAnswersFromLearnerResponse(CourseStorage course)
    {
        foreach (var question in course.Pages
                     .SelectMany(page => page.Sections)
                     .SelectMany(section => section.Questions))
        {
            foreach (var answer in question.Answers)
            {
                answer.IsCorrect = false;
                answer.Feedback = string.Empty;
            }
        }
    }

    private static async Task<HttpResponseData> JsonResponseAsync(
        HttpRequestData request,
        HttpStatusCode statusCode,
        object body)
    {
        var response = request.CreateResponse(statusCode);
        await response.WriteAsJsonAsync(body);
        return response;
    }
}
