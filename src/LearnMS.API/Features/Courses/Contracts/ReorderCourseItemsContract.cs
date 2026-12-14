namespace LearnMS.API.Features.Courses.Contracts;

public sealed record ReorderCourseItemsRequest
{
    public required List<Guid> ItemIds { get; init; }
}

public sealed record ReorderCourseItemsCommand
{
    public required Guid CourseId { get; init; }
    public required List<Guid> ItemIds { get; init; }
}
