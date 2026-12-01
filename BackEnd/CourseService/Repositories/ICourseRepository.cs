using CourseService.Models;

namespace CourseService.Repositories;

public interface ICourseRepository
{
    Task<IReadOnlyList<CourseSummary>> GetPublishedSummariesAsync(
        CancellationToken cancellationToken);

    Task<CourseStorage?> GetAsync(
        string partitionKey,
        string courseId,
        int version,
        CancellationToken cancellationToken);

    Task<CourseStorage> UpsertAsync(
        CourseStorage course,
        CancellationToken cancellationToken);
}
