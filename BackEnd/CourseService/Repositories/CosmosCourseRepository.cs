using CourseService.Models;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace CourseService.Repositories;

public sealed class CosmosCourseRepository : ICourseRepository
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<CosmosCourseRepository> _logger;
    private readonly Lazy<Task<Container>> _container;

    public CosmosCourseRepository(
        IConfiguration configuration,
        ILogger<CosmosCourseRepository> logger)
    {
        _configuration = configuration;
        _logger = logger;
        _container = new Lazy<Task<Container>>(CreateContainerAsync);
    }

    public async Task<IReadOnlyList<CourseSummary>> GetPublishedSummariesAsync(
        CancellationToken cancellationToken)
    {
        var container = await GetContainerAsync();
        var query = new QueryDefinition(
                "SELECT c.id AS ID, c.PartitionKey, c.CourseGroup, " +
                "c.CourseID, c.Version, c.Headline, c.Description " +
                "FROM c WHERE c.DocumentType = @documentType AND c.Status = @status")
            .WithParameter("@documentType", CourseStorage.DocumentTypeName)
            .WithParameter("@status", CourseStatus.Published.ToString());

        var summaries = new List<CourseSummary>();
        using var iterator = container.GetItemQueryIterator<CourseSummary>(
            query,
            requestOptions: new QueryRequestOptions { MaxItemCount = 100 });

        while (iterator.HasMoreResults)
        {
            foreach (var summary in await iterator.ReadNextAsync(cancellationToken))
            {
                summaries.Add(summary);
            }
        }

        return summaries
            .GroupBy(summary => $"{summary.PartitionKey}:{summary.CourseID}")
            .Select(group => group.OrderByDescending(summary => summary.Version).First())
            .OrderBy(summary => summary.PartitionKey)
            .ThenBy(summary => summary.CourseGroup)
            .ThenBy(summary => summary.Headline)
            .ToArray();
    }

    public async Task<CourseStorage?> GetAsync(
        string partitionKey,
        string courseId,
        int version,
        CancellationToken cancellationToken)
    {
        var container = await GetContainerAsync();
        try
        {
            var response = await container.ReadItemAsync<CourseStorage>(
                CourseStorage.CreateId(courseId, version),
                new PartitionKey(partitionKey),
                cancellationToken: cancellationToken);
            return response.Resource;
        }
        catch (CosmosException exception) when (exception.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task<CourseStorage> UpsertAsync(
        CourseStorage course,
        CancellationToken cancellationToken)
    {
        var container = await GetContainerAsync();
        var response = await container.UpsertItemAsync(
            course,
            new PartitionKey(course.PartitionKey),
            cancellationToken: cancellationToken);
        return response.Resource;
    }

    private async Task<Container> GetContainerAsync()
    {
        return await _container.Value;
    }

    private async Task<Container> CreateContainerAsync()
    {
        var connectionString = _configuration["CosmosDbConnectionString"];
        var databaseName = _configuration["CosmosDbDatabaseName"] ?? "BejoLearn";
        var containerName = _configuration["CosmosDbContainerName"] ?? "Courses";

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "CosmosDbConnectionString is not configured.");
        }

        var client = new CosmosClient(connectionString);
        var databaseResponse = await client.CreateDatabaseIfNotExistsAsync(databaseName);
        var containerResponse = await databaseResponse.Database.CreateContainerIfNotExistsAsync(
            new ContainerProperties(containerName, "/PartitionKey"));

        _logger.LogInformation(
            "Using Cosmos DB database {DatabaseName} and container {ContainerName}.",
            databaseName,
            containerName);

        return containerResponse.Container;
    }
}
