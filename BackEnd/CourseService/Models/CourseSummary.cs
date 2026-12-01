namespace CourseService.Models;

public sealed class CourseSummary
{
    public string PartitionKey { get; set; } = string.Empty;
    public string ID { get; set; } = string.Empty;
    public string CourseGroup { get; set; } = string.Empty;
    public string CourseID { get; set; } = string.Empty;
    public int Version { get; set; }
    public string Headline { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}
