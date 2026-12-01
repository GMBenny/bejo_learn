using System.Text.Json.Serialization;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace CourseService.Models;

public enum CourseStatus { Draft, Submitted, Rejected, Published, Archived }

public sealed class CourseStorage
{
    public const string DocumentTypeName = "Course";

    public string DocumentType => DocumentTypeName;

    [JsonPropertyName("id")]
    [JsonProperty("id")]
    public string ID => CreateId(CourseID, Version);

    public static string CreateId(string courseId, int version) =>
        $"Course_{courseId}_{version}";

    // Keep this property name stable. It is the Cosmos DB partition key.
    public string PartitionKey { get; set; } = string.Empty;

    public string CourseGroup { get; set; } = string.Empty;
    public string CourseID { get; set; } = string.Empty;
    public int Version { get; set; }

    public string OwnerID { get; set; } = string.Empty;
    public string? ApprovedByID { get; set; }
    public string? CommentsOnNotApproved { get; set; }

    [Newtonsoft.Json.JsonConverter(typeof(StringEnumConverter))]
    public CourseStatus Status { get; set; } = CourseStatus.Draft;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? SubmittedAt { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }

    public string[] RequiredExamIDs { get; set; } = [];

    public string Headline { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public Page[] Pages { get; set; } = [];

    public sealed class Page
    {
        public string PageID { get; set; } = Guid.NewGuid().ToString("N");
        public int PageNumber { get; set; }
        public string Headline { get; set; } = string.Empty;
        public Section[] Sections { get; set; } = [];
    }

    public enum SectionType
    {
        TextWithImage,
        ShowHide,
        Slider,
        Questions,
    }

    public sealed class Section
    {
        public string SectionID { get; set; } = Guid.NewGuid().ToString("N");
        public int SectionNumber { get; set; }
        public string SectionHeadline { get; set; } = string.Empty;
        [Newtonsoft.Json.JsonConverter(typeof(StringEnumConverter))]
        public SectionType Type { get; set; }

        public TextWithImage? TextWithImages { get; set; }
        public SliderOption[] Slider { get; set; } = [];
        public ShowHideTextWithImage? ShowHide { get; set; }
        public Question[] Questions { get; set; } = [];
    }

    public sealed class ShowHideTextWithImage
    {
        public string Headline { get; set; } = string.Empty;
        public bool DefaultShown { get; set; }
        public string Text { get; set; } = string.Empty;
        public string ImgSrc { get; set; } = string.Empty;
    }

    public sealed class TextWithImage
    {
        public string Text { get; set; } = string.Empty;
        public string ImgSrc { get; set; } = string.Empty;
    }

    public sealed class SliderOption
    {
        public string OptionID { get; set; } = Guid.NewGuid().ToString("N");
        public string Label { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public string ImgSrc { get; set; } = string.Empty;
    }

    public sealed class Question
    {
        public int QuestionNumber { get; set; }
        public string Text { get; set; } = string.Empty;
        public string ImgSrc { get; set; } = string.Empty;
        public Answer[] Answers { get; set; } = [];
    }

    public sealed class Answer
    {
        public string AnswerNumber { get; set; } = string.Empty;
        public string AnswerText { get; set; } = string.Empty;
        public bool IsCorrect { get; set; }
        public string Feedback { get; set; } = string.Empty;
    }
}
