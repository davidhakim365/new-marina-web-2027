using Azure.Core;
using EFCore.BulkExtensions;
using LearnMS.API.Common;
using LearnMS.API.Common.StorageService;
using LearnMS.API.Data;
using LearnMS.API.Entities;
using LearnMS.API.Features.Centers;
using LearnMS.API.Features.Courses.Contracts;
using LearnMS.API.Features.Profile;
using LearnMS.API.Features.Students;
using LearnMS.API.ThirdParties;
using LearnMS.API.ThirdParties.VdoCipher;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LearnMS.API.Features.Courses;

public sealed class CoursesService : ICoursesService
{
    private readonly AppDbContext _context;
    private readonly VdoService _vdoService;
    private readonly IOptions<StorageConfig> _storageCfg;
    private readonly StorageService _storageService;

    public CoursesService(
        AppDbContext contextContext,
        VdoService vdoService,
        IOptions<StorageConfig> storageCfg,
        StorageService storageService
    )
    {
        _context = contextContext;
        _vdoService = vdoService;
        _storageCfg = storageCfg;
        _storageService = storageService;
    }

    public async Task ExecuteAsync(CreateLectureCommand command)
    {
        var course =
            await _context
                .Courses.Include(x => x.Lectures)
                .FirstOrDefaultAsync(x => x.Id == command.CourseId)
            ?? throw new ApiException(CoursesErrors.NotFound);

        var lecture = new Lecture { Title = command.Title };
        course.AddItem(lecture);
        _context.Courses.Update(course);
        await _context.SaveChangesAsync();
    }

    public async Task ExecuteAsync(UpdateLectureCommand command)
    {
        var lecture =
            await _context.Lectures.FirstOrDefaultAsync(x =>
                x.Id == command.Id && x.CourseId == command.CourseId
            ) ?? throw new ApiException(LecturesErrors.NotFound);

        if (!string.IsNullOrEmpty(command.Title))
            lecture.Title = command.Title;

        if (!string.IsNullOrEmpty(command.Description))
            lecture.Description = command.Description;

        if (!string.IsNullOrEmpty(command.ImageUrl))
            lecture.ImageUrl = command.ImageUrl;

        if (command.HomeworkVideoUrl is not null)
            lecture.HomeworkVideoUrl = string.IsNullOrWhiteSpace(command.HomeworkVideoUrl)
                ? null
                : command.HomeworkVideoUrl.Trim();

        if (command.HomeworkFullMark is not null)
            lecture.HomeworkFullMark = command.HomeworkFullMark;

        if (command.QuizFullMark is not null)
            lecture.QuizFullMark = command.QuizFullMark;

        if (command.Price is not null)
            lecture.Price = command.Price.Value;

        if (command.RenewalPrice is not null)
            lecture.RenewalPrice = command.RenewalPrice.Value;

        if (command.ExpirationDays is not null)
            lecture.ExpirationDays = command.ExpirationDays;

        _context.Update(lecture);

        await _context.SaveChangesAsync();
    }

    public async Task ExecuteAsync(PublishLectureCommand command)
    {
        var lecture =
            await _context.Lectures.FirstOrDefaultAsync(x =>
                x.Id == command.Id && x.CourseId == command.CourseId
            ) ?? throw new ApiException(LecturesErrors.NotFound);

        if (!lecture.IsPublishable)
            throw new ApiException(LecturesErrors.NotPublishable);

        lecture.IsPublished = true;

        _context.Update(lecture);

        await _context.SaveChangesAsync();
    }

    public async Task ExecuteAsync(UnPublishLectureCommand command)
    {
        var lecture =
            await _context.Lectures.FirstOrDefaultAsync(x => x.Id == command.Id)
            ?? throw new ApiException(LecturesErrors.NotFound);

        lecture.IsPublished = false;

        _context.Update(lecture);

        await _context.SaveChangesAsync();
    }

    public async Task ExecuteAsync(CreateLessonCommand command)
    {
        var lecture =
            await _context
                .Lectures.Include(x => x.Lessons)
                .Include(x => x.Quizzes)
                .FirstOrDefaultAsync(x =>
                    x.Id == command.LectureId && x.CourseId == command.CourseId
                ) ?? throw new ApiException(LecturesErrors.NotFound);

        var lesson = new Lesson
        {
            Title = command.Title,
            RenewalPrice = command.RenewalPrice,
            ExpirationHours = command.ExpirationHours,
            Description = command.Description
        };

        lecture.AddItem(lesson);

        _context.Lectures.Update(lecture);

        await _context.SaveChangesAsync();
    }

    public async Task ExecuteAsync(UpdateLessonCommand command)
    {
        var lecture =
            await _context
                .Lectures.Include(x => x.Lessons.Where(x => x.Id == command.Id))
                .FirstOrDefaultAsync(x =>
                    x.Id == command.LectureId && x.CourseId == command.CourseId
                ) ?? throw new ApiException(LecturesErrors.NotFound);

        var lesson =
            lecture.Lessons.FirstOrDefault(x => x.Id == command.Id)
            ?? throw new ApiException(LessonsErrors.NotFound);

        if (!string.IsNullOrWhiteSpace(command.Title))
            lesson.Title = command.Title;

        if (!string.IsNullOrWhiteSpace(command.Description))
            lesson.Description = command.Description;

        if (command.ExpirationHours is not null && command.ExpirationHours > 0)
            lesson.ExpirationHours = command.ExpirationHours.Value;

        if (command.RenewalPrice is not null)
            lesson.RenewalPrice = command.RenewalPrice.Value;

        if (!string.IsNullOrWhiteSpace(command.VideoId))
        {
            lesson.VideoId = command.VideoId;
        }

        _context.Lessons.Update(lesson);

        await _context.SaveChangesAsync();
    }

    public async Task<CreateCourseResult> ExecuteAsync(CreateCourseCommand command)
    {
        var course = new Course { Id = Guid.NewGuid(), Title = command.Title };

        await _context.Courses.AddAsync(course);
        await _context.SaveChangesAsync();

        return new CreateCourseResult(course.Id);
    }

    public async Task ExecuteAsync(UpdateCourseCommand command)
    {
        var course = await _context.Courses.FirstOrDefaultAsync(x => x.Id == command.Id);

        if (course is null)
            throw new ApiException(CoursesErrors.NotFound);

        if (!string.IsNullOrWhiteSpace(command.Title))
            course.Title = command.Title;

        if (!string.IsNullOrWhiteSpace(command.Description))
            course.Description = command.Description;

        if (command.Price is not null)
            course.Price = command.Price;

        if (command.RenewalPrice is not null)
            course.RenewalPrice = command.RenewalPrice;

        if (command.ExpirationDays is not null)
            course.ExpirationDays = command.ExpirationDays;

        if (!string.IsNullOrWhiteSpace(command.ImageUrl))
            course.ImageUrl = command.ImageUrl;

        if (command.Level is not null)
            course.Level = command.Level;

        _context.Courses.Update(course);
        await _context.SaveChangesAsync();
    }

    public async Task ExecuteAsync(PublishCourseCommand command)
    {
        var course = await _context.Courses.FirstOrDefaultAsync(x => x.Id == command.Id);

        if (course is null)
            throw new ApiException(CoursesErrors.NotFound);

        if (!course.IsPublishable)
            throw new ApiException(CoursesErrors.NotPublishable);

        course.IsPublished = true;

        _context.Courses.Update(course);

        await _context.SaveChangesAsync();
    }

    public async Task ExecuteAsync(UnPublishCourseCommand command)
    {
        var course = await _context.Courses.FirstOrDefaultAsync(x => x.Id == command.Id);

        if (course is null)
            throw new ApiException(CoursesErrors.NotFound);

        course.IsPublished = false;

        _context.Courses.Update(course);

        await _context.SaveChangesAsync();
    }

    public async Task ExecuteAsync(BuyCourseCommand command)
    {
        var student =
            await _context.Students.FirstOrDefaultAsync(x => x.Id == command.StudentId)
            ?? throw new ApiException(ProfileErrors.NoStudentFound);

        var course =
            await _context
                .Courses.Include(x =>
                    x.CourseEnrollments.Where(x => x.StudentId == command.StudentId).Take(1)
                )
                .FirstOrDefaultAsync(x =>
                    x.Id == command.CourseId && x.IsPublished && x.Level == student.Level
                ) ?? throw new ApiException(CoursesErrors.NotFound);

        student.BuyOrRenewCourse(course);

        _context.Update(student);

        await _context.SaveChangesAsync();
    }

    public async Task ExecuteAsync(BuyLectureCommand command)
    {
        var student =
            await _context.Students.FirstOrDefaultAsync(x => x.Id == command.StudentId)
            ?? throw new ApiException(ProfileErrors.NoStudentFound);

        var lecture =
            await _context
                .Set<Lecture>()
                .FirstOrDefaultAsync(x =>
                    x.Id == command.LectureId && x.CourseId == command.CourseId
                ) ?? throw new ApiException(LecturesErrors.NotFound);

        var coursePublished = await _context
            .Set<Course>()
            .AnyAsync(x => x.Id == command.CourseId && x.IsPublished);
        if (!coursePublished)
            throw new ApiException(CoursesErrors.NotFound);

        var courseExpirationDays = await _context
            .Set<Course>()
            .Where(x => x.Id == command.CourseId)
            .Select(x => x.ExpirationDays)
            .FirstOrDefaultAsync();

        var courseEnrollment = await _context
            .Set<CourseEnrollment>()
            .FirstOrDefaultAsync(x =>
                x.StudentId == command.StudentId && x.CourseId == command.CourseId
            );

        // Read the enrollment row itself. Do not trust lecture.LectureEnrollments —
        // that navigation has been unreliable and caused repeat full-price charges.
        var lectureEnrollment = await _context
            .Set<LectureEnrollment>()
            .FirstOrDefaultAsync(x =>
                x.StudentId == command.StudentId && x.LectureId == command.LectureId
            );

        if (EnrollmentRules.IsActive(courseEnrollment?.ExpiresAt, courseExpirationDays))
            return;

        var historicalAccess = await ResolveAndRepairLectureAccessAsync(
            command.StudentId,
            command.LectureId,
            lecture.Title,
            lecture.ExpirationDays,
            lectureEnrollment?.ExpiresAt
        );
        if (historicalAccess.IsActive)
            return;

        var purchasedOrRenewed = student.ApplyLecturePurchase(lecture, lectureEnrollment);

        if (!purchasedOrRenewed)
            return;

        if (lectureEnrollment is null)
        {
            _context.Set<LectureEnrollment>().Add(
                new LectureEnrollment
                {
                    StudentId = command.StudentId,
                    LectureId = command.LectureId,
                    ExpiresAt = EnrollmentRules.ComputeExpiresAt(lecture.ExpirationDays),
                    EnrolledAt = DateTime.UtcNow
                }
            );
        }

        var lessonAttendances = await _context
            .Set<LessonAttendance>()
            .Where(x =>
                x.StudentId == command.StudentId && x.Lesson.LectureId == command.LectureId
            )
            .ToListAsync();

        _context.RemoveRange(lessonAttendances);
        await _context.SaveChangesAsync();
    }

    public async Task ExecuteAsync(DeleteCourseCommand command)
    {
        var course =
            _context.Courses.FirstOrDefault(x => x.Id == command.Id)
            ?? throw new ApiException(CoursesErrors.NotFound);

        _context.Remove(course);

        await _context.SaveChangesAsync();
    }

    public async Task ExecuteAsync(DeleteLectureCommand command)
    {
        var course =
            await _context
                .Set<Course>()
                .Include(x => x.Exams)
                .Include(x => x.Lectures)
                .FirstOrDefaultAsync(x => x.Id == command.CourseId)
            ?? throw new ApiException(CoursesErrors.NotFound);

        if (
            course.Lectures.FirstOrDefault(x => x.Id == command.Id) is { } lecture
            && !string.IsNullOrWhiteSpace(lecture.ImageUrl)
        )
            course.RemoveItem(command.Id);

        _context.Update(course);

        await _context.SaveChangesAsync();
    }

    public async Task ExecuteAsync(ReorderCourseItemsCommand command)
    {
        var course =
            await _context
                .Courses.Include(x => x.Lectures)
                .Include(x => x.Exams)
                .FirstOrDefaultAsync(x => x.Id == command.CourseId)
            ?? throw new ApiException(CoursesErrors.NotFound);

        var lecturesById = course.Lectures.ToDictionary(x => x.Id);
        var examsById = course.Exams.ToDictionary(x => x.Id);
        var expectedCount = lecturesById.Count + examsById.Count;

        if (
            command.ItemIds.Count != expectedCount
            || command.ItemIds.Distinct().Count() != expectedCount
        )
            throw new ApiException(CoursesErrors.InvalidItemOrder);

        for (var i = 0; i < command.ItemIds.Count; i++)
        {
            var itemId = command.ItemIds[i];
            if (lecturesById.TryGetValue(itemId, out var lecture))
                lecture.Order = i;
            else if (examsById.TryGetValue(itemId, out var exam))
                exam.Order = i;
            else
                throw new ApiException(CoursesErrors.InvalidItemOrder);
        }

        await _context.SaveChangesAsync();
    }

    public async Task ExecuteAsync(DeleteLessonCommand command)
    {
        var lecture =
            await _context
                .Set<Lecture>()
                .Include(x => x.Lessons)
                .Include(x => x.Quizzes)
                .FirstOrDefaultAsync(x =>
                    x.Id == command.LectureId && x.CourseId == command.CourseId
                ) ?? throw new ApiException(LecturesErrors.NotFound);

        lecture.RemoveItem(command.Id);
        _context.Update(lecture);
        await _context.SaveChangesAsync();
    }

    public async Task ExecuteAsync(RenewLessonExpirationCommand command)
    {
        var student =
            await _context.Students.FirstOrDefaultAsync(x => x.Id == command.StudentId)
            ?? throw new ApiException(StudentsErrors.NotFound);

        var course =
            await _context
                .Set<Course>()
                .Include(x => x.EnrolledStudents.Where(x => x.Id == command.StudentId))
                .Include(x => x.Lectures.Where(x => x.Id == command.LectureId))
                .ThenInclude(x =>
                    x.Lessons.Where(x => x.Id == command.LessonId && x.VideoId != null)
                )
                .ThenInclude(x => x.AttendedStudents.Where(x => x.Id == command.StudentId))
                .Include(x => x.Lectures.Where(x => x.Id == command.LectureId))
                .ThenInclude(x => x.EnrolledStudents.Where(x => x.Id == command.StudentId))
                .FirstOrDefaultAsync(x => x.Id == command.CourseId && x.IsPublished)
            ?? throw new ApiException(CoursesErrors.NotFound);

        if (course.Lectures.FirstOrDefault(x => x.Id == command.LectureId) is not { } lecture)
            throw new ApiException(LecturesErrors.NotFound);

        if (lecture.Lessons.FirstOrDefault(x => x.Id == command.LessonId) is not { } lesson)
            throw new ApiException(LessonsErrors.NotFound);

        if (
            !await HasActiveLectureAccessAsync(
                command.StudentId,
                command.CourseId,
                command.LectureId,
                course.ExpirationDays,
                lecture.ExpirationDays
            )
        )
            throw new ApiException(LessonsErrors.NotAccessible);

        student.RenewLesson(lesson);

        _context.Update(student);
        await _context.SaveChangesAsync();
    }

    public async Task ExecuteAsync(AttendLessonCommand command)
    {
        var course =
            await _context
                .Set<Course>()
                .Include(x => x.EnrolledStudents.Where(x => x.Id == command.StudentId))
                .Include(x => x.Lectures.Where(x => x.Id == command.LectureId))
                .ThenInclude(x =>
                    x.Lessons.Where(x => x.Id == command.LessonId && x.VideoId != null)
                )
                .ThenInclude(x => x.AttendedStudents.Where(x => x.Id == command.StudentId))
                .Include(x => x.Lectures.Where(x => x.Id == command.LectureId))
                .ThenInclude(x => x.EnrolledStudents.Where(x => x.Id == command.StudentId))
                .Include(x => x.Lectures.Where(x => x.Id == command.LectureId))
                .ThenInclude(x => x.Quizzes)
                .ThenInclude(x => x.QuizSubmissions.Where(x => x.StudentId == command.StudentId))
                .FirstOrDefaultAsync(x => x.Id == command.CourseId && x.IsPublished)
            ?? throw new ApiException(CoursesErrors.NotFound);

        if (course.Lectures.FirstOrDefault(x => x.Id == command.LectureId) is not { } lecture)
            throw new ApiException(LecturesErrors.NotFound);

        if (lecture.Lessons.FirstOrDefault(x => x.Id == command.LessonId) is not { } lesson)
            throw new ApiException(LessonsErrors.NotFound);

        if (
            !await HasActiveLectureAccessAsync(
                command.StudentId,
                command.CourseId,
                command.LectureId,
                course.ExpirationDays,
                lecture.ExpirationDays
            )
        )
            throw new ApiException(LessonsErrors.NotAccessible);

        foreach (var quiz in lecture.Quizzes.Where(x => x.Order < lesson.Order))
        {
            var submission = quiz.QuizSubmissions.FirstOrDefault(x => x.StudentId == command.StudentId);
            if (submission is null || submission.NumOfCorrect < quiz.PassCount)
                throw new ApiException(LessonsErrors.Blocked);
        }

        LessonAttendance? existingAttendance = null;
        try
        {
            existingAttendance = await _context
                .Set<LessonAttendance>()
                .FirstOrDefaultAsync(x =>
                    x.StudentId == command.StudentId && x.LessonId == command.LessonId
                );
        }
        catch
        {
            existingAttendance = lesson.LessonAttendances.FirstOrDefault(x =>
                x.StudentId == command.StudentId
            );
        }
        if (existingAttendance is not null)
            return;

        lesson.LessonAttendances.Add(
            new LessonAttendance
            {
                ExpirationDate =
                    lesson.ExpirationHours == 0
                        ? null
                        : DateTime.UtcNow.AddHours(lesson.ExpirationHours),
                StartedAt = DateTime.UtcNow,
                StudentId = command.StudentId
            }
        );

        _context.Update(course);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            var alreadyRecorded = await _context
                .Set<LessonAttendance>()
                .AnyAsync(x =>
                    x.StudentId == command.StudentId && x.LessonId == command.LessonId
                );
            if (!alreadyRecorded)
                throw;
        }
    }

    public async Task ExecuteAsync(UploadLessonVideoCommand command)
    {
        var lesson =
            await _context
                .Set<Lesson>()
                .FirstOrDefaultAsync(x =>
                    x.Id == command.LessonId
                    && x.LectureId == command.LectureId
                    && x.Lecture.CourseId == command.CourseId
                ) ?? throw new ApiException(LessonsErrors.NotFound);

        var videoId = await _vdoService.UploadVideoAsync(command.FS, lesson.VideoId);
        lesson.VideoId = videoId;

        _context.Update(lesson);

        await _context.SaveChangesAsync();
    }

    public async Task ExecuteAsync(ChangeLectureHomeworkScoreCommand command)
    {
        var lecture =
            await _context
                .Set<Lecture>()
                .FirstOrDefaultAsync(x =>
                    x.Id == command.LectureId
                    && x.CourseId == command.CourseId
                ) ?? throw new ApiException(LecturesErrors.NotFound);

        if (lecture.HomeworkFullMark is null or <= 0)
            throw new ApiException(LecturesErrors.HomeworkFullMarkRequired);

        if (command.Score < 0 || command.Score > lecture.HomeworkFullMark.Value)
            throw new ApiException(LecturesErrors.InvalidHomeworkScore);

        var student =
            await _context.Students.FirstOrDefaultAsync(x => x.Id == command.StudentId)
            ?? throw new ApiException(StudentsErrors.NotFound);

        var updated = await _context
            .Set<LectureHomework>()
            .Where(x => x.LectureId == command.LectureId && x.StudentId == command.StudentId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.Score, command.Score));

        if (updated == 0)
        {
            await _context.AddAsync(new LectureHomework
            {
                LectureId = command.LectureId,
                StudentId = command.StudentId,
                Score = command.Score
            });
            await _context.SaveChangesAsync();
        }
    }

    public async Task<SubmitLectureHomeworkResult> ExecuteAsync(SubmitLectureHomeworkCommand command)
    {
        const long maxBytes = 15L * 1024 * 1024;
        var file = command.File;

        if (file is null || file.Length <= 0 || file.Length > maxBytes)
            throw new ApiException(LecturesErrors.InvalidHomeworkFile);

        var originalName = Path.GetFileName(file.FileName ?? "");
        var ext = Path.GetExtension(originalName);
        var contentType = file.ContentType ?? "";
        var isPdf =
            ext.Equals(".pdf", StringComparison.OrdinalIgnoreCase)
            || contentType.Equals("application/pdf", StringComparison.OrdinalIgnoreCase);

        if (!isPdf)
            throw new ApiException(LecturesErrors.InvalidHomeworkFile);

        var lecture =
            await _context
                .Set<Lecture>()
                .FirstOrDefaultAsync(x =>
                    x.Id == command.LectureId && x.CourseId == command.CourseId
                ) ?? throw new ApiException(LecturesErrors.NotFound);

        var identity = await ResolveStudentIdentityAsync(command.StudentId);

        await using var upload = file.OpenReadStream();
        using var buffer = new MemoryStream();
        await upload.CopyToAsync(buffer);
        var content = buffer.ToArray();
        if (content.Length == 0)
            throw new ApiException(LecturesErrors.InvalidHomeworkFile);

        var submittedAt = DateTime.UtcNow;
        var fileName = SanitizeHomeworkFileName(originalName);

        var homework = await _context
            .Set<LectureHomework>()
            .FirstOrDefaultAsync(x =>
                x.LectureId == command.LectureId && identity.CandidateIds.Contains(x.StudentId)
            );

        if (homework is null)
        {
            homework = new LectureHomework
            {
                LectureId = command.LectureId,
                StudentId = identity.StudentId,
                Score = null,
                SubmissionFileName = fileName,
                SubmittedAt = submittedAt
            };
            await _context.AddAsync(homework);
        }
        else
        {
            homework.SubmissionFileName = fileName;
            homework.SubmittedAt = submittedAt;
        }

        homework.FileContent = content;

        await _context.SaveChangesAsync();

        await TrySaveHomeworkToDiskAsync(
            command.LectureId,
            identity.CandidateIds.Prepend(homework.StudentId),
            content
        );

        return new SubmitLectureHomeworkResult
        {
            FileName = fileName,
            SubmittedAt = submittedAt,
            Score = homework.Score,
            FullMark = lecture.HomeworkFullMark
        };
    }

    public async Task<LectureHomeworkFileResult> QueryAsync(GetLectureHomeworkFileQuery query)
    {
        var lectureExists = await _context
            .Set<Lecture>()
            .AnyAsync(x => x.Id == query.LectureId && x.CourseId == query.CourseId);

        if (!lectureExists)
            throw new ApiException(LecturesErrors.NotFound);

        var identity = await ResolveStudentIdentityAsync(query.StudentId);

        var homework = await _context
            .Set<LectureHomework>()
            .AsNoTracking()
            .Where(x =>
                x.LectureId == query.LectureId && identity.CandidateIds.Contains(x.StudentId)
            )
            .Select(x => new
            {
                x.StudentId,
                x.SubmissionFileName,
                x.FileContent
            })
            .FirstOrDefaultAsync();

        var diskIds = identity.CandidateIds.ToList();
        if (homework is not null)
            diskIds.Insert(0, homework.StudentId);

        byte[]? content = homework?.FileContent is { Length: > 0 } ? homework.FileContent : null;
        if (content is null)
            content = TryReadHomeworkFromDisk(query.LectureId, diskIds);

        if (content is null || content.Length == 0)
            throw new ApiException(LecturesErrors.HomeworkFileNotFound);

        return new LectureHomeworkFileResult
        {
            Content = content,
            DownloadName = homework?.SubmissionFileName ?? "homework.pdf"
        };
    }

    private async Task<StudentIdentity> ResolveStudentIdentityAsync(Guid userOrStudentId)
    {
        var studentId = await _context.Students
            .AsNoTracking()
            .Where(s => s.Id == userOrStudentId || s.Accounts.Any(a => a.Id == userOrStudentId))
            .Select(s => (Guid?)s.Id)
            .FirstOrDefaultAsync()
            ?? throw new ApiException(StudentsErrors.NotFound);

        var accountIds = await _context.Students
            .AsNoTracking()
            .Where(s => s.Id == studentId)
            .SelectMany(s => s.Accounts.Select(a => a.Id))
            .ToListAsync();

        var candidateIds = new List<Guid> { userOrStudentId, studentId };
        candidateIds.AddRange(accountIds);

        return new StudentIdentity(studentId, candidateIds.Distinct().ToList());
    }

    private readonly record struct StudentIdentity(Guid StudentId, List<Guid> CandidateIds);

    private async Task TrySaveHomeworkToDiskAsync(Guid lectureId, IEnumerable<Guid> studentIds, byte[] content)
    {
        foreach (var studentId in studentIds.Distinct())
        {
            try
            {
                await using var stream = new MemoryStream(content, writable: false);
                await _storageService.SaveAsync(
                    Path.Combine("homework", lectureId.ToString()),
                    stream,
                    ".pdf",
                    $"{studentId}.pdf"
                );
            }
            catch
            {
                // Disk is optional; the PDF is stored on the homework row.
            }

            try
            {
                var path = GetHomeworkDiskPath(lectureId, studentId);
                if (path is null)
                    continue;
                var directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                    Directory.CreateDirectory(directory);
                await File.WriteAllBytesAsync(path, content);
            }
            catch
            {
                // Disk is optional; the PDF is stored on the homework row.
            }
        }
    }

    private byte[]? TryReadHomeworkFromDisk(Guid lectureId, IEnumerable<Guid> studentIds)
    {
        foreach (var studentId in studentIds.Distinct())
        {
            foreach (var path in GetHomeworkDiskPathCandidates(lectureId, studentId))
            {
                try
                {
                    if (File.Exists(path))
                        return File.ReadAllBytes(path);
                }
                catch
                {
                    // Try the next candidate path.
                }
            }
        }

        return null;
    }

    private IEnumerable<string> GetHomeworkDiskPathCandidates(Guid lectureId, Guid studentId)
    {
        var fileName = $"{studentId}.pdf";
        var relative = Path.Combine("homework", lectureId.ToString(), fileName);
        var roots = new List<string>();

        var configured = _storageCfg.Value.AssetsDirectory;
        if (!string.IsNullOrWhiteSpace(configured))
            roots.Add(configured);

        roots.Add(Path.Combine(AppContext.BaseDirectory, "assets"));
        roots.Add(Path.Combine(Directory.GetCurrentDirectory(), "assets"));

        foreach (var root in roots.Distinct(StringComparer.OrdinalIgnoreCase))
            yield return Path.Combine(root, relative);

        yield return relative;
    }

    private string? GetHomeworkDiskPath(Guid lectureId, Guid studentId)
    {
        var root = _storageCfg.Value.AssetsDirectory;
        if (string.IsNullOrWhiteSpace(root))
            root = Path.Combine(AppContext.BaseDirectory, "assets");

        return Path.Combine(root, "homework", lectureId.ToString(), $"{studentId}.pdf");
    }

    private async Task<Dictionary<Guid, LectureHomework>> GetHomeworkMetaByStudentAsync(
        Guid lectureId,
        IEnumerable<Guid> studentIds
    )
    {
        var ids = studentIds.Distinct().ToList();
        if (ids.Count == 0)
            return new Dictionary<Guid, LectureHomework>();

        return await _context
            .Set<LectureHomework>()
            .AsNoTracking()
            .Where(h => h.LectureId == lectureId && ids.Contains(h.StudentId))
            .Select(h => new LectureHomework
            {
                LectureId = h.LectureId,
                StudentId = h.StudentId,
                Score = h.Score,
                SubmissionFileName = h.SubmissionFileName,
                SubmittedAt = h.SubmittedAt
            })
            .ToDictionaryAsync(h => h.StudentId);
    }

    private static string SanitizeHomeworkFileName(string originalName)
    {
        var fileName = string.IsNullOrWhiteSpace(originalName) ? "homework.pdf" : originalName;
        foreach (var c in Path.GetInvalidFileNameChars())
            fileName = fileName.Replace(c, '_');
        if (!fileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            fileName += ".pdf";
        return fileName.Length > 180 ? fileName[^180..] : fileName;
    }

    public async Task ExecuteAsync(ChangeLectureQuizScoreCommand command)
    {
        var lecture =
            await _context
                .Set<Lecture>()
                .FirstOrDefaultAsync(x =>
                    x.Id == command.LectureId
                    && x.CourseId == command.CourseId
                ) ?? throw new ApiException(LecturesErrors.NotFound);

        if (lecture.QuizFullMark is null or <= 0)
            throw new ApiException(LecturesErrors.QuizFullMarkRequired);

        if (command.Score < 0 || command.Score > lecture.QuizFullMark.Value)
            throw new ApiException(LecturesErrors.InvalidQuizScore);

        var student =
            await _context.Students.FirstOrDefaultAsync(x => x.Id == command.StudentId)
            ?? throw new ApiException(StudentsErrors.NotFound);

        var quiz = await _context
            .Set<LectureQuiz>()
            .FirstOrDefaultAsync(x =>
                x.LectureId == command.LectureId && x.StudentId == command.StudentId
            );

        if (quiz is null)
        {
            quiz = new LectureQuiz
            {
                LectureId = command.LectureId,
                StudentId = command.StudentId,
                Score = command.Score
            };
            await _context.AddAsync(quiz);
        }
        else
        {
            quiz.Score = command.Score;
            _context.Update(quiz);
        }

        await _context.SaveChangesAsync();
    }

    public async Task<UpdateQuizResult> ExecuteAsync(UpdateQuizCommand command)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();

        var lecture =
            await _context
                .Set<Lecture>()
                .Include(x => x.Quizzes)
                .ThenInclude(x => x.Questions.OrderBy(x => x.CreatedAt))
                .Include(x => x.Lessons)
                .FirstOrDefaultAsync(x =>
                    x.Id == command.LectureId && x.CourseId == command.CourseId
                ) ?? throw new ApiException(LecturesErrors.NotFound);

        Quiz quiz;

        var isNew = command.Id == null;

        if (!isNew)
        {
            quiz =
                lecture.Quizzes.FirstOrDefault(x => x.Id == command.Id)
                ?? throw new ApiException(QuizzesErrors.NotFound);
        }
        else
        {
            quiz = new Quiz { Id = Guid.NewGuid() };
            lecture.AddItem(quiz);
        }

        quiz.Description = command.Description;
        quiz.Title = command.Title;
        quiz.ResultType = command.ResultType;
        quiz.PassCount = command.PassCount;
        quiz.ExpiryMinutes = command.ExpiryMinutes;

        var existingQuestions = await _context
            .Set<Question>()
            .Where(x => command.Questions.Contains(x.Id))
            .ToListAsync();

        var startIndex = existingQuestions.Count + 1;
        var inlineQuestions = AssessmentHelpers.CreateInlineQuestions(
            quiz.Title,
            command.NewQuestions,
            startIndex);
        if (inlineQuestions.Count > 0)
            await _context.Set<Question>().AddRangeAsync(inlineQuestions);

        var allQuestions = existingQuestions.Concat(inlineQuestions).ToList();
        if (allQuestions.Count == 0)
            throw new ApiException(QuizzesErrors.NotFound);

        _context.Update(lecture);
        if (!isNew)
            _context.Update(quiz);
        else
            await _context.AddAsync(quiz);
        await _context.SaveChangesAsync();

        quiz.QuizQuestions.Clear();
        _context.Update(quiz);
        await _context.SaveChangesAsync();

        foreach (var question in allQuestions)
            quiz.Questions.Add(question);
        _context.Update(quiz);
        await _context.SaveChangesAsync();

        await transaction.CommitAsync();

        return new UpdateQuizResult
        {
            PassCount = quiz.PassCount,
            Description = quiz.Description,
            ResultType = quiz.ResultType,
            Title = quiz.Title,
            Id = quiz.Id,
            ExpiryMinutes = quiz.ExpiryMinutes,
            Questions = allQuestions
        };
    }

    public async Task ExecuteAsync(DeleteQuizCommand command)
    {
        var lecture =
            await _context
                .Set<Lecture>()
                .Include(x => x.Lessons)
                .Include(x => x.Quizzes)
                .FirstOrDefaultAsync(x =>
                    x.Id == command.LectureId && x.CourseId == command.CourseId
                ) ?? throw new ApiException(LecturesErrors.NotFound);

        lecture.RemoveItem(command.Id);
        _context.Update(lecture);
        await _context.SaveChangesAsync();
    }

    public async Task ExecuteAsync(SubmitQuizCommand command)
    {
        var course =
            await _context
                .Set<Course>()
                .Include(x => x.EnrolledStudents.Where(x => x.Id == command.StudentId))
                .Include(x => x.Lectures.Where(x => x.Id == command.LectureId))
                .ThenInclude(x => x.Quizzes.Where(x => x.Id == command.QuizId))
                .ThenInclude(x => x.SubmittedStudents.Where(x => x.Id == command.StudentId))
                .Include(x => x.Lectures.Where(x => x.Id == command.LectureId))
                .ThenInclude(x => x.Quizzes.Where(x => x.Id == command.QuizId))
                .ThenInclude(x => x.Questions)
                .Include(x => x.Lectures.Where(x => x.Id == command.LectureId))
                .ThenInclude(x => x.Quizzes.Where(x => x.Id == command.QuizId))
                .ThenInclude(x => x.QuizAttempts.Where(x => x.StudentId == command.StudentId))
                .Include(x => x.Lectures.Where(x => x.Id == command.LectureId))
                .ThenInclude(x => x.EnrolledStudents.Where(x => x.Id == command.StudentId))
                .FirstOrDefaultAsync(x => x.Id == command.CourseId && x.IsPublished)
            ?? throw new ApiException(CoursesErrors.NotFound);

        if (course.Lectures.FirstOrDefault(x => x.Id == command.LectureId) is not { } lecture)
            throw new ApiException(LecturesErrors.NotFound);

        if (lecture.Quizzes.FirstOrDefault(x => x.Id == command.QuizId) is not { } quiz)
            throw new ApiException(QuizzesErrors.NotFound);

        if (
            !await HasActiveLectureAccessAsync(
                command.StudentId,
                command.CourseId,
                command.LectureId,
                course.ExpirationDays,
                lecture.ExpirationDays
            )
        )
            throw new ApiException(QuizzesErrors.NotAccessible);

        if (
            quiz.QuizSubmissions.FirstOrDefault(x => x.StudentId == command.StudentId) is
            { } submission
        )
            throw new ApiException(QuizzesErrors.AlreadySubmitted);

        var attempt = quiz.QuizAttempts.FirstOrDefault(x => x.StudentId == command.StudentId);
        if (quiz.ExpiryMinutes > 0)
        {
            if (attempt is null)
                throw new ApiException(new ApiError("quizzes/not-started", "Start the quiz before submitting",
                    StatusCodes.Status400BadRequest));
            if (attempt.ExpiresAt is { } expiresAt && expiresAt.AddSeconds(45) < DateTime.UtcNow)
                throw new ApiException(new ApiError("quizzes/expired", "Quiz time has expired",
                    StatusCodes.Status400BadRequest));
        }
        else if (attempt?.ExpiresAt is { } expiresAt && expiresAt.AddSeconds(45) < DateTime.UtcNow)
        {
            throw new ApiException(new ApiError("quizzes/expired", "Quiz time has expired",
                StatusCodes.Status400BadRequest));
        }

        var questionsIds = quiz
            .Questions.Select(x => x.Id)
            .Intersect(command.QuestionAnswers.Select(x => x.QuestionId));

        List<QuestionSubmission> questionSubmissions = [];

        foreach (var qId in questionsIds)
        {
            var question = quiz.Questions.Single(x => x.Id == qId);
            var studentQuestion = command.QuestionAnswers.Single(x => x.QuestionId == qId);
            questionSubmissions.Add(AssessmentHelpers.BuildSubmission(question, studentQuestion.Answer));
        }

        quiz.QuizSubmissions.Add(
            new QuizSubmission
            {
                QuizId = command.QuizId,
                NumOfQuestions = questionSubmissions.Count,
                NumOfCorrect = AssessmentHelpers.CountCorrect(questionSubmissions),
                QuestionSubmissions = questionSubmissions,
                PassCount = quiz.PassCount,
                StudentId = command.StudentId
            }
        );
        _context.Update(quiz);
        await _context.SaveChangesAsync();
    }

    public async Task ExecuteAsync(BuyExamCommand command)
    {
        var student =
            await _context
                .Set<Student>()
                .Include(x =>
                    x.ExamEnrollments.Where(x =>
                        x.ExamId == command.ExamId && x.Exam.CourseId == command.CourseId
                    )
                )
                .ThenInclude(x => x.Submission)
                .FirstOrDefaultAsync(x => x.Id == command.StudentId)
            ?? throw new ApiException(ProfileErrors.NoStudentFound);

        var exam =
            await _context
                .Set<Exam>()
                .FirstOrDefaultAsync(x => x.Id == command.ExamId && x.CourseId == command.CourseId)
            ?? throw new ApiException(ExamsErrors.NotFound);

        student.BuyOrRetakeExam(exam);

        _context.Update(student);
        await _context.SaveChangesAsync();
    }

    public async Task ExecuteAsync(UpdateLectureAssetsCommand command)
    {
        var lecture =
            await _context
                .Set<Lecture>()
                .Include(x => x.Assets)
                .FirstOrDefaultAsync(x =>
                    x.Id == command.LectureId && x.CourseId == command.CourseId
                ) ?? throw new ApiException(LecturesErrors.NotFound);

        var assets = await _context
            .Set<Asset>()
            .Where(x => command.AssetsIds.Contains(x.Id))
            .ToListAsync();

        lecture.Assets.Clear();

        foreach (var asset in assets)
            lecture.Assets.Add(asset);

        _context.Update(lecture);
        await _context.SaveChangesAsync();
    }

    public async Task<AddLecturePdfLinksResult> ExecuteAsync(AddLecturePdfLinksCommand command)
    {
        if (command.Items is null || command.Items.Count == 0)
            throw new ApiException(LecturesErrors.InvalidPdfLink);

        var lecture =
            await _context
                .Set<Lecture>()
                .Include(x => x.Assets)
                .FirstOrDefaultAsync(x =>
                    x.Id == command.LectureId && x.CourseId == command.CourseId
                ) ?? throw new ApiException(LecturesErrors.NotFound);

        var created = new List<Asset>();

        foreach (var item in command.Items)
        {
            var title = item.Title?.Trim();
            var url = item.Url?.Trim();

            if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(url))
                throw new ApiException(LecturesErrors.InvalidPdfLink);

            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                throw new ApiException(LecturesErrors.InvalidPdfLink);

            var asset = new Asset
            {
                Id = Guid.NewGuid().ToString(),
                Name = title,
                Type = AssetType.Pdf,
                Url = url,
                LectureName = lecture.Title
            };

            await _context.AddAsync(asset);
            lecture.Assets.Add(asset);
            created.Add(asset);
        }

        _context.Update(lecture);
        await _context.SaveChangesAsync();

        return new AddLecturePdfLinksResult { Assets = created };
    }

    public async Task<UpdateExamResult> ExecuteAsync(UpdateExamCommand command)
    {
        var course =
            await _context
                .Set<Course>()
                .Include(x => x.Lectures)
                .Include(x => x.Exams)
                .ThenInclude(x => x.Questions)
                .FirstOrDefaultAsync(x => x.Id == command.CourseId)
            ?? throw new ApiException(CoursesErrors.NotFound);

        Exam exam;

        if (course.Exams.FirstOrDefault(x => x.Id == command.Id) is { } existing)
        {
            exam = existing;
        }
        else
        {
            exam = new Exam();
            course.AddItem(exam);
        }

        exam.Title = command.Title;
        exam.Description = command.Description;
        exam.ResultType = command.ResultType;
        exam.Price = command.Price;
        exam.RetakePrice = command.RetakePrice;
        exam.PassCount = command.PassCount;
        exam.ExpiryHours = command.ExpiryHours;
        exam.Questions.Clear();

        var existingQuestions = await _context.Set<Question>()
            .Where(x => command.Questions.Contains(x.Id))
            .ToListAsync();
        var inlineQuestions = AssessmentHelpers.CreateInlineQuestions(
            exam.Title,
            command.NewQuestions,
            existingQuestions.Count + 1);
        if (inlineQuestions.Count > 0)
            await _context.Set<Question>().AddRangeAsync(inlineQuestions);

        var allQuestions = existingQuestions.Concat(inlineQuestions).ToList();
        foreach (var q in allQuestions)
            exam.Questions.Add(q);

        _context.Update(exam);
        await _context.SaveChangesAsync();

        return new UpdateExamResult
        {
            Id = exam.Id,
            Description = exam.Description,
            PassCount = exam.PassCount,
            Price = exam.Price,
            Questions = exam.Questions.ToList(),
            ResultType = exam.ResultType,
            ExpiryHours = exam.ExpiryHours,
            RetakePrice = exam.RetakePrice,
            Title = exam.Title
        };
    }

    public async Task ExecuteAsync(DeleteExamCommand command)
    {
        var course =
            await _context
                .Set<Course>()
                .Include(x => x.Exams)
                .Include(x => x.Lectures)
                .FirstOrDefaultAsync(x => x.Id == command.CourseId)
            ?? throw new ApiException(CoursesErrors.NotFound);

        course.RemoveItem(command.Id);

        _context.Update(course);
        await _context.SaveChangesAsync();
    }

    public async Task ExecuteAsync(SubmitExamCommand command)
    {
        var exam =
            await _context
                .Set<Exam>()
                .Include(x => x.Questions)
                .Include(x => x.ExamEnrollments.Where(x => x.StudentId == command.StudentId))
                .Include(x => x.ExamEnrollments)
                .ThenInclude(x => x.Submission)
                .FirstOrDefaultAsync(x => x.Id == command.ExamId && x.CourseId == command.CourseId)
            ?? throw new ApiException(ExamsErrors.NotFound);

        var enrollment =
            exam.ExamEnrollments.FirstOrDefault(x => x.StudentId == command.StudentId)
            ?? throw new ApiException(ExamsErrors.NotAccessible);

        if (enrollment.Submission != null)
            throw new ApiException(ExamsErrors.AlreadySubmitted);

        if (enrollment.ExpiresAt < DateTime.UtcNow)
        {
            throw new ApiException(ExamsErrors.ExamExpired);
        }

        var questionsIds = exam
            .Questions.Select(x => x.Id)
            .Intersect(command.QuestionAnswers.Select(x => x.QuestionId));

        List<QuestionSubmission> questionSubmissions = [];

        foreach (var qId in questionsIds)
        {
            var question = exam.Questions.Single(x => x.Id == qId);
            var studentQuestion = command.QuestionAnswers.Single(x => x.QuestionId == qId);
            questionSubmissions.Add(AssessmentHelpers.BuildSubmission(question, studentQuestion.Answer));
        }

        enrollment.Submission = new ExamSubmission
        {
            StudentId = command.StudentId,
            ExamId = exam.Id,
            NumOfQuestions = questionSubmissions.Count,
            NumOfCorrect = AssessmentHelpers.CountCorrect(questionSubmissions),
            QuestionSubmissions = questionSubmissions,
            PassCount = exam.PassCount
        };
        _context.Update(exam);
        await _context.SaveChangesAsync();
    }

    public async Task ExecuteAsync(ToggleStudentAttendance command)
    {
        var lecture =
            await _context
                .Set<Lecture>()
                .Include(x => x.LectureAttendances.Where(x => x.StudentId == command.StudentId))
                .FirstOrDefaultAsync(x => x.Id == command.LectureId)
            ?? throw new ApiException(LecturesErrors.NotFound);

        if (
            lecture.LectureAttendances.FirstOrDefault(x => x.StudentId == command.StudentId) is
            { } attendance
        )
        {
            if (attendance.AttendedAt == null)
            {
                if (command.CenterId is null)
                    throw new ApiException(CentersErrors.Required);

                var center = await _context.Set<Center>()
                    .FirstOrDefaultAsync(c => c.Id == command.CenterId && c.IsActive)
                    ?? throw new ApiException(CentersErrors.NotFound);

                attendance.AttendedAt = DateTime.UtcNow;
                attendance.CenterId = center.Id;
            }
            else
            {
                attendance.AttendedAt = null;
                attendance.CenterId = null;
            }
        }
        else
        {
            if (command.CenterId is null)
                throw new ApiException(CentersErrors.Required);

            var center = await _context.Set<Center>()
                .FirstOrDefaultAsync(c => c.Id == command.CenterId && c.IsActive)
                ?? throw new ApiException(CentersErrors.NotFound);

            lecture.LectureAttendances.Add(
                new LectureAttendance
                {
                    StudentId = command.StudentId,
                    AttendedAt = DateTime.UtcNow,
                    CenterId = center.Id
                }
            );
        }

        _context.Update(lecture);
        await _context.SaveChangesAsync();
    }

    public async Task ExecuteAsync(EnrollStudentInLectureCommand command)
    {
        var lecture =
            await _context
                .Set<Lecture>()
                .Include(x =>
                    x.LectureEnrollments.Where(x => x.StudentId == command.StudentId).Take(1)
                )
                .FirstOrDefaultAsync(x =>
                    x.Id == command.LectureId && x.CourseId == command.CourseId
                ) ?? throw new ApiException(LecturesErrors.NotFound);

        var enrollment = lecture.LectureEnrollments.SingleOrDefault();

        if (enrollment == null)
            lecture.LectureEnrollments.Add(
                new LectureEnrollment
                {
                    StudentId = command.StudentId,
                    ExpiresAt = EnrollmentRules.ComputeExpiresAt(lecture.ExpirationDays)
                }
            );
        else
            enrollment.ExpiresAt = EnrollmentRules.ComputeExpiresAt(lecture.ExpirationDays);

        _context.Update(lecture);
        await _context.SaveChangesAsync();
    }

    public async Task ExecuteAsync(EnrollStudentInExamCommand command)
    {
        var exam =
            await _context
                .Set<Exam>()
                .Include(x =>
                    x.ExamEnrollments.Where(x => x.StudentId == command.StudentId).Take(1)
                )
                .ThenInclude(x => x.Submission)
                .FirstOrDefaultAsync(x => x.Id == command.ExamId && x.CourseId == command.CourseId)
            ?? throw new ApiException(ExamsErrors.NotFound);

        var enrollment = exam.ExamEnrollments.SingleOrDefault();

        if (enrollment == null)
            exam.ExamEnrollments.Add(
                new ExamEnrollment
                {
                    StudentId = command.StudentId,
                    ExpiresAt = DateTime.UtcNow.AddHours(exam.ExpiryHours)
                }
            );
        else
            enrollment.Submission = null;

        _context.Update(exam);
        await _context.SaveChangesAsync();
    }

    public async Task ExecuteAsync(RetakeQuizCommand command)
    {
        var quiz =
            await _context
                .Set<Quiz>()
                .Include(x =>
                    x.QuizSubmissions.Where(x => x.StudentId == command.StudentId).Take(1)
                )
                .FirstOrDefaultAsync(x =>
                    x.Id == command.QuizId
                    && x.LectureId == command.LectureId
                    && x.Lecture.CourseId == command.CourseId
                ) ?? throw new ApiException(QuizzesErrors.NotFound);

        quiz.QuizSubmissions.RemoveAll(x => x.StudentId == command.StudentId);

        var attempt = await _context.Set<QuizAttempt>()
            .FirstOrDefaultAsync(x => x.QuizId == command.QuizId && x.StudentId == command.StudentId);
        if (attempt is not null)
            _context.Remove(attempt);

        _context.Update(quiz);
        await _context.SaveChangesAsync();
    }

    public async Task<StartQuizResult> ExecuteAsync(StartQuizCommand command)
    {
        var course =
            await _context
                .Set<Course>()
                .Include(x => x.Lectures.Where(x => x.Id == command.LectureId))
                .ThenInclude(x => x.Quizzes.Where(x => x.Id == command.QuizId))
                .ThenInclude(x => x.QuizAttempts.Where(x => x.StudentId == command.StudentId))
                .Include(x => x.Lectures.Where(x => x.Id == command.LectureId))
                .ThenInclude(x => x.Quizzes.Where(x => x.Id == command.QuizId))
                .ThenInclude(x => x.QuizSubmissions.Where(x => x.StudentId == command.StudentId))
                .Include(x => x.Lectures.Where(x => x.Id == command.LectureId))
                .ThenInclude(x => x.LectureEnrollments.Where(x => x.StudentId == command.StudentId))
                .Include(x => x.CourseEnrollments.Where(x => x.StudentId == command.StudentId))
                .FirstOrDefaultAsync(x => x.Id == command.CourseId && x.IsPublished)
            ?? throw new ApiException(CoursesErrors.NotFound);

        if (course.Lectures.FirstOrDefault(x => x.Id == command.LectureId) is not { } lecture)
            throw new ApiException(LecturesErrors.NotFound);

        if (lecture.Quizzes.FirstOrDefault(x => x.Id == command.QuizId) is not { } quiz)
            throw new ApiException(QuizzesErrors.NotFound);

        if (
            !await HasActiveLectureAccessAsync(
                command.StudentId,
                command.CourseId,
                command.LectureId,
                course.ExpirationDays,
                lecture.ExpirationDays
            )
        )
            throw new ApiException(QuizzesErrors.NotAccessible);

        if (quiz.QuizSubmissions.Any(x => x.StudentId == command.StudentId))
            throw new ApiException(QuizzesErrors.AlreadySubmitted);

        var attempt = quiz.QuizAttempts.FirstOrDefault(x => x.StudentId == command.StudentId);
        var now = DateTime.UtcNow;

        if (attempt is null)
        {
            attempt = new QuizAttempt
            {
                QuizId = quiz.Id,
                StudentId = command.StudentId,
                StartedAt = now,
                ExpiresAt = quiz.ExpiryMinutes > 0
                    ? now.AddMinutes(quiz.ExpiryMinutes)
                    : null
            };
            await _context.Set<QuizAttempt>().AddAsync(attempt);
            await _context.SaveChangesAsync();
        }
        else if (QuizAttemptRules.MustReset(attempt, quiz.ExpiryMinutes, now))
        {
            attempt.StartedAt = now;
            attempt.ExpiresAt = quiz.ExpiryMinutes > 0
                ? now.AddMinutes(quiz.ExpiryMinutes)
                : null;
            await _context.SaveChangesAsync();
        }

        return new StartQuizResult
        {
            ExpiresAt = QuizAttemptRules.ToUtcOffset(attempt.ExpiresAt),
            ExpiryMinutes = quiz.ExpiryMinutes
        };
    }

    public async Task ExecuteAsync(GradeQuizEssayCommand command)
    {
        var submission = await _context.Set<QuizSubmission>()
            .FirstOrDefaultAsync(x => x.QuizId == command.QuizId && x.StudentId == command.StudentId)
            ?? throw new ApiException(QuizzesErrors.NotFound);

        var quiz = await _context.Set<Quiz>()
            .FirstOrDefaultAsync(x =>
                x.Id == command.QuizId
                && x.LectureId == command.LectureId
                && x.Lecture.CourseId == command.CourseId)
            ?? throw new ApiException(QuizzesErrors.NotFound);
        _ = quiz;

        var subs = submission.QuestionSubmissions;
        var essay = subs.OfType<EssaySubmission>().FirstOrDefault(x => x.QuestionId == command.QuestionId)
            ?? throw new ApiException(new ApiError("essay/not-found", "Essay answer not found", 404));

        essay.IsGradedCorrect = command.IsCorrect;
        essay.GradedAt = DateTime.UtcNow;
        essay.GradedBy = command.GradedBy;

        submission.QuestionSubmissions = subs;
        submission.NumOfCorrect = AssessmentHelpers.CountCorrect(subs);
        _context.Entry(submission).Property(x => x.QuestionSubmissionsJson).IsModified = true;
        _context.Update(submission);
        await _context.SaveChangesAsync();
    }

    public async Task ExecuteAsync(GradeExamEssayCommand command)
    {
        var enrollment = await _context.Set<ExamEnrollment>()
            .Include(x => x.Submission)
            .FirstOrDefaultAsync(x => x.ExamId == command.ExamId && x.StudentId == command.StudentId)
            ?? throw new ApiException(ExamsErrors.NotAccessible);

        _ = await _context.Set<Exam>()
            .FirstOrDefaultAsync(x => x.Id == command.ExamId && x.CourseId == command.CourseId)
            ?? throw new ApiException(ExamsErrors.NotFound);

        if (enrollment.Submission is null)
            throw new ApiException(ExamsErrors.NotAccessible);

        var submission = enrollment.Submission;
        var subs = submission.QuestionSubmissions;
        var essay = subs.OfType<EssaySubmission>().FirstOrDefault(x => x.QuestionId == command.QuestionId)
            ?? throw new ApiException(new ApiError("essay/not-found", "Essay answer not found", 404));

        essay.IsGradedCorrect = command.IsCorrect;
        essay.GradedAt = DateTime.UtcNow;
        essay.GradedBy = command.GradedBy;

        submission.QuestionSubmissions = subs;
        submission.NumOfCorrect = AssessmentHelpers.CountCorrect(subs);
        _context.Entry(submission).Property(x => x.QuestionSubmissionsJson).IsModified = true;
        _context.Update(submission);
        await _context.SaveChangesAsync();
    }

    public async Task ExecuteAsync(UpdateLectureGradesCommand command)
    {
        // Ensure the command is not null
        if (command == null)
        {
            throw new ApiException(new ApiError("Null Command", "The command provided is null.", 400));
        }

        if (command.Grades == null)
        {
            throw new ApiException(new ApiError("Null Grades", "The Grades list in the command is null.", 400));
        }

        if (command.LectureId == Guid.Empty)
        {
            throw new ApiException(new ApiError("Invalid Lecture ID", "The provided Lecture ID is empty.", 400));
        }

        if (command.CourseId == Guid.Empty)
        {
            throw new ApiException(new ApiError("Invalid Course ID", "The provided Course ID is empty.", 400));
        }

        // Fetch the lecture and ensure it exists
        var lecture = await _context.Lectures
            .FirstOrDefaultAsync(x => x.Id == command.LectureId && x.CourseId == command.CourseId);

        if (lecture == null)
        {
            throw new ApiException(new ApiError("Lecture Not Found", "The specified lecture was not found.", 404));
        }

        // Extract student codes from the command
        var codes = command.Grades.Select(g => g.Code).ToList();

        if (!codes.Any())
        {
            throw new ApiException(new ApiError("No Student ID", "No student ID were provided.", 400));
        }

        // Fetch students that match the provided codes
        var students = await _context.Students
            .Where(s => codes.Contains(s.StudentCode))
            .ToListAsync();

        if (!students.Any())
        {
            throw new ApiException(new ApiError("Students Not Found",
                "No matching students found for the provided codes.", 404));
        }

        // Proceed with further logic
        var homeworks = students.Select(s => new LectureHomework
        {
            StudentId = s.Id,
            Score = 1,
            LectureId = command.LectureId
        }).ToList();

        // Check for existing homeworks
        var studentIds = homeworks.Select(h => h.StudentId).ToList();
        var existingHomeworks = await _context.Set<LectureHomework>()
            .Where(lh => lh.LectureId == command.LectureId && studentIds.Contains(lh.StudentId))
            .ToListAsync();

        // Ensure existingHomeworks is not null
        if (existingHomeworks == null)
        {
            existingHomeworks = new List<LectureHomework>();
        }

        // Update scores for existing homeworks
        foreach (var existingHomework in existingHomeworks)
        {
            if (!homeworks.Any(h => h.StudentId == existingHomework.StudentId))
            {
                var newHomework = homeworks.First(h => h.StudentId == existingHomework.StudentId);
                existingHomework.Score = newHomework.Score;
            }
        }

        // Determine which homeworks are new and need to be added
        var newHomeworks = homeworks
            .Where(h => !existingHomeworks.Any(eh => eh.StudentId == h.StudentId))
            .ToList();

        // Insert new LectureHomework records into the database
        await _context.Set<LectureHomework>().AddRangeAsync(newHomeworks);

        // Save all changes to the database
        await _context.SaveChangesAsync();
    }


    public async Task<GetStudentCoursesResult> QueryAsync(GetStudentCoursesQuery query)
    {
        var student = await _context.Students.FirstOrDefaultAsync(x => x.Id == query.StudentId);

        if (student is null)
            throw new ApiException(ProfileErrors.NoStudentFound);

        var result =
            from courses in _context.Courses
            join studentCourse in _context.Set<CourseEnrollment>()
                on new { CourseId = courses.Id, query.StudentId } equals new
                {
                    studentCourse.CourseId,
                    studentCourse.StudentId
                }
                into groupedStudentCourse
            from gsc in groupedStudentCourse.DefaultIfEmpty()
            where courses.IsPublished && courses.Level == student.Level
            select new SingleStudentCourse
            {
                Id = courses.Id,
                Title = courses.Title,
                Level = courses.Level,
                Description = courses.Description,
                ExpiresAt = gsc != null ? gsc.ExpiresAt : null,
                Enrollment =
                    gsc != null
                        ? gsc.ExpiresAt > DateTime.UtcNow
                            ? "Active"
                            : "Expired"
                        : "NotEnrolled",
                RenewalPrice = courses.RenewalPrice,
                Price = courses.Price,
                ImageUrl = courses.ImageUrl
            };

        return new GetStudentCoursesResult { Items = await result.ToListAsync() };
    }

    public async Task<GetCoursesResult> QueryAsync(GetCoursesQuery query)
    {
        var courses =
            from c in _context.Set<Course>()
            select new SingleCourse
            {
                Id = c.Id,
                Title = c.Title,
                Description = c.Description,
                ImageUrl = c.ImageUrl,
                Level = c.Level,
                IsPublished = c.IsPublished,
                Price = c.Price,
                RenewalPrice = c.RenewalPrice
            };

        if (query.IsPublished is not null)
            courses = courses.Where(x => x.IsPublished);

        return new GetCoursesResult { Items = await courses.OrderBy(x => x.Level).ToListAsync() };
    }

    public async Task<GetDashboardCourseResult> QueryAsync(GetCourseQuery query)
    {
        var course =
            await _context
                .Courses.Include(x => x.Lectures)
                .Include(x => x.Exams)
                .FirstOrDefaultAsync(x => x.Id == query.Id)
            ?? throw new ApiException(CoursesErrors.NotFound);

        var lectures = course
            .Lectures.OrderBy(i => i.Order)
            .Select(l => new SingleCourseItem
            {
                Id = l.Id,
                ImageUrl = l.ImageUrl,
                Order = l.Order,
                Title = l.Title,
                Type = CourseItemType.Lecture,
                IsImportant = l.IsImportant
            });

        var exams = course
            .Exams.OrderBy(i => i.Order)
            .Select(e => new SingleCourseItem
            {
                Id = e.Id,
                Order = e.Order,
                Title = e.Title,
                Type = CourseItemType.Exam,
                IsImportant = false
            });

        var items = exams.Union(lectures).OrderBy(x => x.Order).ToList();

        return new GetDashboardCourseResult
        {
            Level = course.Level,
            ExpirationDays = course.ExpirationDays,
            Id = course.Id,
            IsPublished = course.IsPublished,
            Title = course.Title,
            Description = course.Description,
            ImageUrl = course.ImageUrl,
            Price = course.Price,
            RenewalPrice = course.RenewalPrice,
            Items = items
        };
    }

    public async Task<GetStudentCourseResult> QueryAsync(GetStudentCourseQuery query)
    {
        var student =
            await _context.Set<Student>().FirstOrDefaultAsync(x => x.Id == query.StudentId)
            ?? throw new ApiException(ProfileErrors.NoStudentFound);

        var course =
            await _context
                .Set<Course>()
                .Include(x => x.CourseEnrollments.Where(e => e.StudentId == query.StudentId))
                .Include(x => x.Lectures)
                .ThenInclude(x => x.LectureEnrollments.Where(e => e.StudentId == query.StudentId))
                .Include(x => x.Exams)
                .FirstOrDefaultAsync(x =>
                    x.Id == query.Id && x.IsPublished && x.Level == student.Level
                ) ?? throw new ApiException(CoursesErrors.NotFound);

        var lectures = course.Lectures.Select(l => new SingleStudentCourseItem
        {
            ExpiresAt = EffectiveExpiresAt(
                l.LectureEnrollments.FirstOrDefault(x => x.StudentId == query.StudentId)?.ExpiresAt,
                l.ExpirationDays
            ),
            Id = l.Id,
            ImageUrl = l.ImageUrl,
            Order = l.Order,
            Description = l.Description,
            Title = l.Title,
            Type = CourseItemType.Lecture,
            IsImportant = l.IsImportant
        });

        var exams = course.Exams.Select(e => new SingleStudentCourseItem
        {
            Id = e.Id,
            Order = e.Order,
            Title = e.Title,
            Type = CourseItemType.Exam,
            Description = e.Description,
            IsImportant = false
        });

        var items = exams.Union(lectures).OrderBy(x => x.Order).ToList();

        return new GetStudentCourseResult
        {
            ExpirationDays = course.ExpirationDays ?? 0,
            Id = course.Id,
            Level = course.Level ?? student.Level,
            Title = course.Title,
            Description = course.Description!,
            ImageUrl = course.ImageUrl!,
            Price = course.Price ?? 0,
            RenewalPrice = course.RenewalPrice ?? 0,
            ExpiresAt = EffectiveExpiresAt(
                course.CourseEnrollments.FirstOrDefault(x => x.StudentId == query.StudentId)?.ExpiresAt,
                course.ExpirationDays
            ),
            Items = items
        };
    }

    public async Task<GetLectureResult> QueryAsync(GetLectureQuery query)
    {
        var lecture =
            await _context
                .Set<Lecture>()
                .Where(x =>
                    x.Id == query.LectureId
                    && x.Course.Id == query.CourseId
                    && (
                        query.IsCoursePublished == null
                        || x.Course.IsPublished == query.IsCoursePublished
                    )
                    && (query.IsPublished == null || x.IsPublished == query.IsPublished)
                )
                .Include(x => x.Quizzes)
                .Include(x => x.Assets)
                .Include(x => x.Lessons)
                .FirstOrDefaultAsync() ?? throw new ApiException(LecturesErrors.NotFound);

        var lesson = lecture
            .Lessons.OrderBy(i => i.Order)
            .Select(l => new SingleLectureItem
            {
                Id = l.Id,
                Title = l.Title,
                Order = l.Order,
                Type = LectureItemType.Lesson,
                Description = l.Description
            });

        var quizzes = lecture
            .Quizzes.OrderBy(i => i.Order)
            .Select(q => new SingleLectureItem
            {
                Id = q.Id,
                Title = q.Title,
                Order = q.Order,
                Type = LectureItemType.Quiz,
                Description = q.Description
            });

        var result = new GetLectureDashboardResult
        {
            Id = lecture.Id,
            CourseId = lecture.CourseId,
            ExpirationDays = lecture.ExpirationDays,
            Title = lecture.Title,
            Description = lecture.Description,
            ImageUrl = lecture.ImageUrl,
            HomeworkVideoUrl = lecture.HomeworkVideoUrl,
            HomeworkFullMark = lecture.HomeworkFullMark,
            QuizFullMark = lecture.QuizFullMark,
            IsPublished = lecture.IsPublished,
            Price = lecture.Price,
            RenewalPrice = lecture.RenewalPrice,
            Assets = lecture.Assets,
            Items = lesson.Union(quizzes).OrderBy(x => x.Order).ToList(),
            IsImportant = lecture.IsImportant
        };

        return result;
    }

    public async Task<GetStudentLectureResult> QueryAsync(GetStudentLectureQuery query)
    {
        var student =
            await _context.Set<Student>().FirstOrDefaultAsync(x => x.Id == query.StudentId)
            ?? throw new ApiException(ProfileErrors.NoStudentFound);

        var course =
            await _context
                .Set<Course>()
                .Include(x => x.CourseEnrollments.Where(e => e.StudentId == query.StudentId))
                .Include(x => x.Lectures.Where(x => x.Id == query.LectureId))
                .ThenInclude(x => x.LectureEnrollments.Where(e => e.StudentId == query.StudentId))
                // added
                .Include(x => x.Lectures.Where(x => x.Id == query.LectureId))
                // added
                .ThenInclude(x => x.LectureAttendances.Where(x => x.StudentId == query.StudentId))
                .Include(x => x.Lectures.Where(x => x.Id == query.LectureId))
                .ThenInclude(x => x.Assets)
                .Include(x => x.Lectures.Where(x => x.Id == query.LectureId))
                .ThenInclude(x => x.Quizzes)
                .ThenInclude(x => x.QuizSubmissions.Where(x => x.StudentId == query.StudentId))
                .Include(x => x.Lectures.Where(x => x.Id == query.LectureId))
                .ThenInclude(x => x.Lessons.Where(x => x.VideoId != null))
                .Include(x => x.Exams)
                .ThenInclude(x => x.ExamEnrollments.Where(x => x.StudentId == query.StudentId))
                .ThenInclude(x => x.Submission)
                .FirstOrDefaultAsync(x => x.Id == query.CourseId)
            ?? throw new ApiException(CoursesErrors.NotFound);

        if (course.Lectures.FirstOrDefault(x => x.Id == query.LectureId) is not { } lecture)
            throw new ApiException(LecturesErrors.NotFound);

        if (
            course
            .Exams.Where(x => x.Order < lecture.Order)
            .Any(x =>
                !(
                    x.ExamEnrollments.FirstOrDefault(x =>
                        x.StudentId == query.StudentId
                    )?.Submission?.IsPassed ?? false
                )
            )
        )
            throw new ApiException(LecturesErrors.NotAccessible);

        var quizSubmissionsByQuizId = lecture.Quizzes
            .Select(q => (q.Id, Submission: q.QuizSubmissions.FirstOrDefault()))
            .Where(x => x.Submission is not null)
            .GroupBy(x => x.Id)
            .ToDictionary(g => g.Key, g => g.First().Submission!);

        bool IsQuizPassed(Quiz quiz)
        {
            if (!quizSubmissionsByQuizId.TryGetValue(quiz.Id, out var sub))
                return false;
            return sub.NumOfCorrect >= quiz.PassCount;
        }

        var lessons = lecture.Lessons.Select(l =>
        {
            var blocked = lecture.Quizzes
                .Where(q => q.Order < l.Order)
                .Any(q => !IsQuizPassed(q));
            return new SingleLectureItem
            {
                Id = l.Id,
                Title = l.Title,
                Order = l.Order,
                Type = LectureItemType.Lesson,
                Description = l.Description,
                IsLockedByQuiz = blocked
            };
        });

        var quizzes = lecture.Quizzes.Select(q =>
        {
            quizSubmissionsByQuizId.TryGetValue(q.Id, out var sub);
            return new SingleLectureItem
            {
                Id = q.Id,
                Title = q.Title,
                Order = q.Order,
                Type = LectureItemType.Quiz,
                Description = q.Description,
                IsSubmitted = sub is not null,
                NumOfCorrect = sub?.NumOfCorrect,
                NumOfQuestions = sub?.NumOfQuestions,
                PassCount = q.PassCount,
                IsPassed = sub is not null ? sub.NumOfCorrect >= q.PassCount : null,
                IsLockedByQuiz = false
            };
        });

        var lectureExpiresAt =
            lecture.LectureEnrollments.FirstOrDefault(x => x.StudentId == query.StudentId)?.ExpiresAt
            ?? await _context
                .Set<LectureEnrollment>()
                .Where(x => x.StudentId == query.StudentId && x.LectureId == query.LectureId)
                .Select(x => (DateTime?)x.ExpiresAt)
                .FirstOrDefaultAsync();
        var courseExpiresAt =
            course.CourseEnrollments.FirstOrDefault(x => x.StudentId == query.StudentId)?.ExpiresAt
            ?? await _context
                .Set<CourseEnrollment>()
                .Where(x => x.StudentId == query.StudentId && x.CourseId == query.CourseId)
                .Select(x => (DateTime?)x.ExpiresAt)
                .FirstOrDefaultAsync();
        var hasActiveCourse = EnrollmentRules.IsActive(courseExpiresAt, course.ExpirationDays);
        var lectureAccess = await ResolveAndRepairLectureAccessAsync(
            query.StudentId,
            query.LectureId,
            lecture.Title,
            lecture.ExpirationDays,
            lectureExpiresAt
        );
        var expiresAt = hasActiveCourse
            ? EffectiveExpiresAt(courseExpiresAt, course.ExpirationDays)
            : lectureAccess.ExpiresAt
                ?? EffectiveExpiresAt(courseExpiresAt, course.ExpirationDays);

        // Assets: show only after all quizzes in this lecture are passed (or no quizzes / attended)
        var hasQuizzes = lecture.Quizzes.Any();
        var hasCompletedQuizzes = !hasQuizzes || lecture.Quizzes.All(IsQuizPassed);

        var hasAttendedLecture = lecture.LectureAttendances
            .Any(la => la.StudentId == query.StudentId && la.AttendedAt != null);
        var assets =
            hasCompletedQuizzes || hasAttendedLecture || (!hasQuizzes && expiresAt != null)
                ? lecture.Assets
                : [];


        var homework = await _context
            .Set<LectureHomework>()
            .AsNoTracking()
            .Where(h =>
                h.LectureId == query.LectureId
                && (h.StudentId == query.StudentId || h.StudentId == student.Id)
            )
            .Select(h => new LectureHomework
            {
                LectureId = h.LectureId,
                StudentId = h.StudentId,
                Score = h.Score,
                SubmissionFileName = h.SubmissionFileName,
                SubmittedAt = h.SubmittedAt
            })
            .FirstOrDefaultAsync();

        return new GetStudentLectureResult
        {
            Id = lecture.Id,
            Title = lecture.Title,
            Description = lecture.Description,
            CourseId = lecture.CourseId,
            ExpiresAt = expiresAt,
            Enrollment = hasActiveCourse || lectureAccess.IsActive
                ? Enrollment.Active
                : EnrollmentRules.ToStatus(expiresAt, lecture.ExpirationDays),
            ImageUrl = lecture.ImageUrl!,
            HomeworkVideoUrl = lecture.HomeworkVideoUrl,
            HomeworkFullMark = lecture.HomeworkFullMark,
            HomeworkScore = homework?.Score,
            HomeworkSubmitted = homework?.HasSubmission == true,
            HomeworkFileName = homework?.SubmissionFileName,
            HomeworkSubmittedAt = homework?.SubmittedAt,
            Price = lecture.Price ?? 0,
            ExpirationDays = lecture.ExpirationDays ?? 0,
            RenewalPrice = lecture.RenewalPrice ?? 0,
            IsPublished = lecture!.IsPublished,
            // added
            Assets = assets,
            Items = lessons.Union(quizzes).OrderBy(x => x.Order).ToList(),
            IsImportant = lecture.IsImportant
        };
    }

    public async Task<GetStudentLessonResult> QueryAsync(GetStudentLessonQuery query)
    {
        var course =
            await _context
                .Set<Course>()
                .Include(x => x.EnrolledStudents.Where(x => x.Id == query.StudentId))
                .Include(x => x.Lectures.Where(x => x.Id == query.LectureId))
                .ThenInclude(x => x.Lessons.Where(x => x.Id == query.LessonId && x.VideoId != null))
                .ThenInclude(x => x.AttendedStudents.Where(x => x.Id == query.StudentId))
                .Include(x => x.Lectures.Where(x => x.Id == query.LectureId))
                .ThenInclude(x => x.EnrolledStudents.Where(x => x.Id == query.StudentId))
                .Include(x => x.Lectures.Where(x => x.Id == query.LectureId))
                .ThenInclude(x => x.Quizzes)
                .ThenInclude(x => x.QuizSubmissions.Where(x => x.StudentId == query.StudentId))
                .FirstOrDefaultAsync(x => x.Id == query.CourseId && x.IsPublished)
            ?? throw new ApiException(CoursesErrors.NotFound);

        if (course.Lectures.FirstOrDefault(x => x.Id == query.LectureId) is not { } lecture)
            throw new ApiException(LecturesErrors.NotFound);

        if (lecture.Lessons.FirstOrDefault(x => x.Id == query.LessonId) is not { } lesson)
            throw new ApiException(LessonsErrors.NotFound);

        var courseExpiresAt = await _context
            .Set<CourseEnrollment>()
            .Where(x => x.StudentId == query.StudentId && x.CourseId == query.CourseId)
            .Select(x => (DateTime?)x.ExpiresAt)
            .FirstOrDefaultAsync();
        var hasActiveCourse = EnrollmentRules.IsActive(courseExpiresAt, course.ExpirationDays);

        var lectureExpiresAt = await _context
            .Set<LectureEnrollment>()
            .Where(x => x.StudentId == query.StudentId && x.LectureId == query.LectureId)
            .Select(x => (DateTime?)x.ExpiresAt)
            .FirstOrDefaultAsync();
        var lectureAccess = await ResolveAndRepairLectureAccessAsync(
            query.StudentId,
            query.LectureId,
            lecture.Title,
            lecture.ExpirationDays,
            lectureExpiresAt
        );

        if (!hasActiveCourse && !lectureAccess.IsActive)
        {
            var lectureWasEnrolled = lectureExpiresAt is not null || lectureAccess.ExpiresAt is not null;
            if (!lectureWasEnrolled)
                throw new ApiException(LessonsErrors.NotAccessible);

            return new GetStudentLessonResult()
            {
                Id = lesson.Id,
                Title = lesson.Title,
                Description = lesson.Description,
                VideoOTP = null,
                ExpirationHours = lesson.ExpirationHours,
                ExpiresAt = lectureAccess.ExpiresAt ?? lectureExpiresAt,
                RenewalPrice = lecture.RenewalPrice ?? 0,
                RequiresLectureRenewal = true,
                LectureRenewalPrice = lecture.RenewalPrice ?? 0,
                LectureExpirationDays = lecture.ExpirationDays ?? 0,
            };
        }

        foreach (var quiz in lecture.Quizzes.Where(x => x.Order < lesson.Order))
            if (
                quiz.QuizSubmissions.FirstOrDefault(x => x.StudentId == query.StudentId)
                    is not { } submission
                || submission.NumOfCorrect < quiz.PassCount
            )
                throw new ApiException(LessonsErrors.Blocked);

        var attendance = await TryGetOrRecordLessonWatchAsync(
            query.StudentId,
            query.LessonId,
            lesson.ExpirationHours
        );

        var attendanceExpired =
            attendance?.ExpirationDate is DateTime expiration && expiration < DateTime.UtcNow;
        var canWatch =
            lesson.ExpirationHours == 0 || (attendance is not null && !attendanceExpired);

        return new GetStudentLessonResult()
        {
            Id = lesson.Id,
            Title = lesson.Title,
            Description = lesson.Description,
            VideoOTP = canWatch ? await TryGetVideoOtpAsync(lesson.VideoId) : null,
            ExpirationHours = lesson.ExpirationHours,
            ExpiresAt = attendance?.ExpirationDate,
            HasAcceptedExpiration = attendance is not null,
            RenewalPrice = lesson.RenewalPrice,
            RequiresLectureRenewal = false,
            LectureRenewalPrice = lecture.RenewalPrice ?? 0,
            LectureExpirationDays = lecture.ExpirationDays ?? 0,
        };
    }

    public async Task<GetDashboardLessonResult> QueryAsync(GetLessonQuery query)
    {
        var result =
            await _context
                .Set<Lesson>()
                .FirstOrDefaultAsync(x =>
                    x.Id == query.LessonId
                    && x.Lecture.CourseId == query.CourseId
                    && x.LectureId == query.LectureId
                ) ?? throw new ApiException(LessonsErrors.NotFound);

        return new GetDashboardLessonResult()
        {
            Description = result.Description,
            ExpirationHours = result.ExpirationHours,
            VideoId = result.VideoId,
            Id = result.Id,
            RenewalPrice = result.RenewalPrice,
            Title = result.Title,
            VideoOTP = !string.IsNullOrEmpty(result.VideoId)
                ? await _vdoService.GetVideoOTPAsync(result.VideoId)
                : null
        };
    }

    public async Task<GetLessonVideoUploadPolicyResult> QueryAsync(GetLessonVideoUploadPolicyQuery query)
    {
        var lesson =
            await _context
                .Set<Lesson>()
                .FirstOrDefaultAsync(x =>
                    x.Id == query.LessonId
                    && x.Lecture.CourseId == query.CourseId
                    && x.LectureId == query.LectureId
                ) ?? throw new ApiException(LessonsErrors.NotFound);

        var policy = await _vdoService.GetUploadPolicyAsync(null);

        return new GetLessonVideoUploadPolicyResult
        {
            VideoId = policy.VideoId,
            Policy = policy.Policy,
            Key = policy.Key,
            XAmzSignature = policy.XAmzSignature,
            XAmzAlgorithm = policy.XAmzAlgorithm,
            XAmzDate = policy.XAmzDate,
            XAmzCredential = policy.XAmzCredential,
            UploadLink = policy.UploadLink,
        };
    }

    public async Task<ValidateLessonVideoStatusResult> QueryAsync(ValidateLessonVideoStatusQuery query)
    {
        var lesson =
            await _context
                .Set<Lesson>()
                .FirstOrDefaultAsync(x =>
                    x.Id == query.LessonId
                    && x.Lecture.CourseId == query.CourseId
                    && x.LectureId == query.LectureId
                ) ?? throw new ApiException(LessonsErrors.NotFound);

        if (string.IsNullOrWhiteSpace(lesson.VideoId))
            throw new ApiException(LessonsErrors.NotFound);

        var video = await _vdoService.GetVideoAsync(lesson.VideoId);

        return new ValidateLessonVideoStatusResult
        {
            VideoId = lesson.VideoId,
            Status = video.Status,
        };
    }

    public async Task<PageList<SingleLectureStudent>> QueryAsync(GetLectureStudentsQuery query)
    {
        var search = query.Search?.Trim().ToLower();

        var lecture =
            await _context
                .Set<Lecture>()
                .Include(x => x.Lessons)
                .Include(x => x.Course)
                .Include(x => x.Quizzes)
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == query.LectureId)
            ?? throw new ApiException(LecturesErrors.NotFound);

        var studentsQuery = _context
            .Set<Student>()
            .Where(x => x.Level == lecture.Course.Level)
            .Include(x => x.Accounts)
            .Include(x => x.LectureQuizzes.Where(x => x.LectureId == query.LectureId).Take(1))
            .Include(x => x.AttendedLessons.Where(x => x.LectureId == query.LectureId))
            .Include(x => x.LectureEnrollments.Where(x => x.LectureId == query.LectureId).Take(1))
            .Include(x => x.QuizSubmissions.Where(x => x.Quiz.LectureId == query.LectureId))
            .ThenInclude(x => x.Quiz)
            .OrderBy(x => x.StudentCode)
            .AsNoTracking();

        if (!string.IsNullOrEmpty(search))
            studentsQuery = studentsQuery.Where(x =>
                x.FullName.ToLower().Contains(search)
                || x.StudentCode.ToLower().Contains(search)
                || x.Accounts.First().Email.ToLower().Contains(search)
            );

        var students = await PageList<Student>.CreateAsync(
            studentsQuery,
            query.Page,
            query.PageSize
        );

        var studentIds = students.Items.Select(s => s.Id).ToList();
        var homeworkByStudent = await GetHomeworkMetaByStudentAsync(query.LectureId, studentIds);
        var attendances = await _context.Set<LectureAttendance>()
            .AsNoTracking()
            .Include(a => a.Center)
            .Where(a => a.LectureId == query.LectureId && studentIds.Contains(a.StudentId))
            .ToDictionaryAsync(a => a.StudentId);

        List<SingleLectureStudent> result = new();

        foreach (var student in students.Items)
        {
            attendances.TryGetValue(student.Id, out var attendance);
            homeworkByStudent.TryGetValue(student.Id, out var homework);

            var enrollment = student.LectureEnrollments.SingleOrDefault(x => x.LectureId == query.LectureId);

            // Safely handle Accounts collection
            var account = student.Accounts.SingleOrDefault();
            if (account == null)
            {
                // Handle missing account case (e.g., skip or log the issue)
                continue;
            }

            result.Add(
                new SingleLectureStudent
                {
                    Id = student.Id,
                    Email = account.Email,
                    FullName = student.FullName,
                    StudentCode = student.StudentCode,
                    HomeworkScore = homework?.Score,
                    HomeworkSubmitted = homework?.HasSubmission == true,
                    HomeworkFileName = homework?.SubmissionFileName,
                    HomeworkSubmittedAt = homework?.SubmittedAt,
                    QuizScore = student.LectureQuizzes.SingleOrDefault()?.Score,
                    StudentQuizzesScore = student.QuizSubmissions.Sum(x => x.NumOfCorrect),
                    TotalQuizzesScore = student.QuizSubmissions.Sum(x => x.NumOfQuestions),
                    Attended = attendance is { AttendedAt: not null },
                    Enrolled = enrollment != null,
                    CenterId = attendance?.CenterId,
                    CenterName = attendance?.Center?.Name,
                }
            );
        }

        return new PageList<SingleLectureStudent>(
            result,
            students.Page,
            students.PageSize,
            students.TotalCount
        );
    }

    public async Task<QuizResult> QueryAsync(GetQuizQuery query)
    {
        var result =
            await _context
                .Set<Quiz>()
                .Include(x => x.Questions)
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.Id == query.Id
                    && x.LectureId == query.LectureId
                    && x.Lecture.CourseId == query.CourseId
                ) ?? throw new ApiException(QuizzesErrors.NotFound);

        return new QuizDashboard()
        {
            Id = result.Id,
            PassCount = result.PassCount,
            Description = result.Description,
            Title = result.Title,
            Questions = result.Questions.OrderBy(q => q.CreatedAt).ToList(),
            ResultType = result.ResultType,
            ExpiryMinutes = result.ExpiryMinutes
        };
    }

    public async Task<QuizResult> QueryAsync(GetStudentQuizQuery query)
    {
        var course =
            await _context
                .Set<Course>()
                .Include(x => x.CourseEnrollments.Where(x => x.StudentId == query.StudentId))
                .Include(x => x.Lectures.Where(x => x.Id == query.LectureId))
                .ThenInclude(x => x.Quizzes.Where(x => x.Id == query.QuizId))
                .ThenInclude(x => x.QuizSubmissions.Where(x => x.StudentId == query.StudentId))
                .Include(x => x.Lectures.Where(x => x.Id == query.LectureId))
                .ThenInclude(x => x.Quizzes.Where(x => x.Id == query.QuizId))
                .ThenInclude(x => x.Questions.OrderBy(x => x.CreatedAt))
                .Include(x => x.Lectures.Where(x => x.Id == query.LectureId))
                .ThenInclude(x => x.Quizzes.Where(x => x.Id == query.QuizId))
                .ThenInclude(x => x.QuizAttempts.Where(x => x.StudentId == query.StudentId))
                .Include(x => x.Lectures.Where(x => x.Id == query.LectureId))
                .ThenInclude(x => x.LectureEnrollments.Where(x => x.StudentId == query.StudentId))
                .FirstOrDefaultAsync(x => x.Id == query.CourseId && x.IsPublished)
            ?? throw new ApiException(CoursesErrors.NotFound);

        if (course.Lectures.FirstOrDefault(x => x.Id == query.LectureId) is not { } lecture)
            throw new ApiException(LecturesErrors.NotFound);

        if (lecture.Quizzes.FirstOrDefault(x => x.Id == query.QuizId) is not { } quiz)
            throw new ApiException(QuizzesErrors.NotFound);

        if (
            !await HasActiveLectureAccessAsync(
                query.StudentId,
                query.CourseId,
                query.LectureId,
                course.ExpirationDays,
                lecture.ExpirationDays
            )
        )
            throw new ApiException(QuizzesErrors.NotAccessible);

        var submission = quiz.QuizSubmissions.FirstOrDefault(x => x.StudentId == query.StudentId);

        if (submission is null)
        {
            var attempt = quiz.QuizAttempts.FirstOrDefault(x => x.StudentId == query.StudentId);
            if (QuizAttemptRules.MustReset(attempt, quiz.ExpiryMinutes, DateTime.UtcNow) &&
                attempt is not null)
            {
                _context.Remove(attempt);
                await _context.SaveChangesAsync();
            }

            return new QuizNotAnswered
            {
                Description = quiz.Description,
                Title = quiz.Title,
                Id = quiz.Id,
                MultipleChoiceQuestions = AssessmentHelpers.MapMcNotAnswered(quiz.Questions),
                ValueToleranceQuestions = AssessmentHelpers.MapVtNotAnswered(quiz.Questions),
                EssayQuestions = AssessmentHelpers.MapEssayNotAnswered(quiz.Questions),
                PassCount = quiz.PassCount,
                ExpiryMinutes = quiz.ExpiryMinutes,
                // Never send a leftover timer. Old phones treated any expiresAt
                // as "already over" and opened on Retake. Start creates a new one.
                ExpiresAt = null
            };
        }

        var questionsById = quiz.Questions.ToDictionary(q => q.Id);
        var pendingEssays = submission.QuestionSubmissions.OfType<EssaySubmission>()
            .Count(x => x.IsPendingGrade);

        if (quiz.ResultType == ResultType.ResultWithAnswer)
            return new QuizResultWithAnswer
            {
                Description = quiz.Description,
                NumOfCorrect = submission.NumOfCorrect,
                NumOfQuestions = submission.QuestionSubmissions.Count,
                MultipleChoiceQuestions = AssessmentHelpers.MapMcWithCorrect(
                    submission.QuestionSubmissions.OfType<MultipleChoiceSubmission>(), questionsById),
                ValueToleranceQuestions = AssessmentHelpers.MapVtWithCorrect(
                    submission.QuestionSubmissions.OfType<ValueToleranceSubmission>(), questionsById),
                EssayQuestions = AssessmentHelpers.MapEssayWithCorrect(
                    submission.QuestionSubmissions.OfType<EssaySubmission>(), questionsById),
                PassCount = quiz.PassCount,
                Title = quiz.Title,
                Id = quiz.Id,
                PendingEssayCount = pendingEssays
            };

        if (quiz.ResultType == ResultType.ResultOnly)
            return new QuizResultOnly
            {
                Description = quiz.Description,
                NumOfQuestions = submission.QuestionSubmissions.Count,
                PassCount = quiz.PassCount,
                Title = quiz.Title,
                Id = quiz.Id,
                MultipleChoiceQuestions = AssessmentHelpers.MapMcWithStudent(
                    submission.QuestionSubmissions.OfType<MultipleChoiceSubmission>(), questionsById),
                ValueToleranceQuestions = AssessmentHelpers.MapVtWithStudent(
                    submission.QuestionSubmissions.OfType<ValueToleranceSubmission>(), questionsById),
                EssayQuestions = AssessmentHelpers.MapEssayWithStudent(
                    submission.QuestionSubmissions.OfType<EssaySubmission>(), questionsById),
                NumOfCorrect = submission.NumOfCorrect,
                PendingEssayCount = pendingEssays
            };

        return new QuizHidden()
        {
            Description = quiz.Description,
            NumOfQuestions = submission.QuestionSubmissions.Count,
            Title = quiz.Title,
            Id = quiz.Id,
            MultipleChoiceQuestions = AssessmentHelpers.MapMcWithStudent(
                submission.QuestionSubmissions.OfType<MultipleChoiceSubmission>(), questionsById),
            ValueToleranceQuestions = AssessmentHelpers.MapVtWithStudent(
                submission.QuestionSubmissions.OfType<ValueToleranceSubmission>(), questionsById),
            EssayQuestions = AssessmentHelpers.MapEssayWithStudent(
                submission.QuestionSubmissions.OfType<EssaySubmission>(), questionsById),
            PassCount = quiz.PassCount
        };
    }

    public async Task<ExamResult> QueryAsync(GetExamQuery query)
    {
        if (query.StudentId == null)
        {
            var dashboardExam =
                await _context
                    .Set<Exam>()
                    .Include(x => x.Questions.OrderBy(x => x.CreatedAt))
                    .FirstOrDefaultAsync(x => x.Id == query.Id && x.CourseId == query.CourseId)
                ?? throw new ApiException(ExamsErrors.NotFound);

            return new ExamDashboard
            {
                Id = dashboardExam.Id,
                Description = dashboardExam.Description,
                PassCount = dashboardExam.PassCount,
                ExpiryHours = dashboardExam.ExpiryHours,
                Price = dashboardExam.Price,
                Questions = dashboardExam.Questions,
                ResultType = dashboardExam.ResultType,
                RetakePrice = dashboardExam.RetakePrice,
                Title = dashboardExam.Title
            };
        }

        var course =
            await _context
                .Set<Course>()
                .Include(x => x.Exams.Where(x => x.Id == query.Id))
                .ThenInclude(x => x.ExamEnrollments.Where(x => x.StudentId == query.StudentId))
                .ThenInclude(x => x.Submission)
                .Include(x => x.Exams.Where(x => x.Id == query.Id))
                .ThenInclude(x => x.Questions.OrderBy(x => x.CreatedAt))
                .Include(x =>
                    x.CourseEnrollments.Where(x =>
                        x.StudentId == query.StudentId && x.ExpiresAt > DateTime.UtcNow
                    )
                )
                .FirstOrDefaultAsync(x => x.Id == query.CourseId)
            ?? throw new ApiException(CoursesErrors.NotFound);

        var exam =
            course.Exams.FirstOrDefault(x => x.Id == query.Id)
            ?? throw new ApiException(ExamsErrors.NotFound);

        if (exam.EnrolledStudents.FirstOrDefault(x => x.Id == query.StudentId) is null)
            return new ExamNotBought
            {
                Id = exam.Id,
                Description = exam.Description,
                PassCount = exam.PassCount,
                ExpiryHours = exam.ExpiryHours,
                Price = exam.Price,
                Title = exam.Title,
                NumOfQuestions = exam.Questions.Count
            };

        var enrollment = exam.ExamEnrollments.First(x => x.StudentId == query.StudentId);

        var submission = enrollment.Submission;

        if (submission == null)
            return new ExamNotAnswered
            {
                Id = exam.Id,
                Price = exam.Price,
                RetakePrice = exam.RetakePrice,
                Description = exam.Description,
                PassCount = exam.PassCount,
                ExpiresAt = enrollment.ExpiresAt,
                Title = exam.Title,
                MultipleChoiceQuestions = AssessmentHelpers.MapMcNotAnswered(exam.Questions),
                ValueToleranceQuestions = AssessmentHelpers.MapVtNotAnswered(exam.Questions),
                EssayQuestions = AssessmentHelpers.MapEssayNotAnswered(exam.Questions)
            };

        var questionsById = exam.Questions.ToDictionary(x => x.Id, x => x);
        var pendingEssays = submission.QuestionSubmissions.OfType<EssaySubmission>()
            .Count(x => x.IsPendingGrade);

        if (exam.ResultType == ResultType.ResultWithAnswer)
            return new ExamResultWithAnswer
            {
                Id = exam.Id,
                Description = exam.Description,
                PassCount = exam.PassCount,
                Title = exam.Title,
                NumOfQuestions = exam.Questions.Count,
                MultipleChoiceQuestions = AssessmentHelpers.MapMcWithCorrect(
                    submission.QuestionSubmissions.OfType<MultipleChoiceSubmission>(), questionsById),
                ValueToleranceQuestions = AssessmentHelpers.MapVtWithCorrect(
                    submission.QuestionSubmissions.OfType<ValueToleranceSubmission>(), questionsById),
                EssayQuestions = AssessmentHelpers.MapEssayWithCorrect(
                    submission.QuestionSubmissions.OfType<EssaySubmission>(), questionsById),
                NumOfCorrect = submission.NumOfCorrect,
                RetakePrice = exam.RetakePrice,
                PendingEssayCount = pendingEssays
            };

        if (exam.ResultType == ResultType.ResultOnly)
            return new ExamResultOnly
            {
                Id = exam.Id,
                Description = exam.Description,
                PassCount = exam.PassCount,
                Title = exam.Title,
                MultipleChoiceQuestions = AssessmentHelpers.MapMcWithStudent(
                    submission.QuestionSubmissions.OfType<MultipleChoiceSubmission>(), questionsById),
                ValueToleranceQuestions = AssessmentHelpers.MapVtWithStudent(
                    submission.QuestionSubmissions.OfType<ValueToleranceSubmission>(), questionsById),
                EssayQuestions = AssessmentHelpers.MapEssayWithStudent(
                    submission.QuestionSubmissions.OfType<EssaySubmission>(), questionsById),
                NumOfQuestions = submission.NumOfQuestions,
                NumOfCorrect = submission.NumOfCorrect,
                RetakePrice = exam.RetakePrice,
                PendingEssayCount = pendingEssays
            };

        return new ExamHidden
        {
            Description = exam.Description,
            Id = exam.Id,
            PassCount = exam.PassCount,
            Title = exam.Title,
            MultipleChoiceQuestions = AssessmentHelpers.MapMcWithStudent(
                submission.QuestionSubmissions.OfType<MultipleChoiceSubmission>(), questionsById),
            ValueToleranceQuestions = AssessmentHelpers.MapVtWithStudent(
                submission.QuestionSubmissions.OfType<ValueToleranceSubmission>(), questionsById),
            EssayQuestions = AssessmentHelpers.MapEssayWithStudent(
                submission.QuestionSubmissions.OfType<EssaySubmission>(), questionsById),
            NumOfQuestions = submission.NumOfQuestions
        };
    }

    public async Task<PageList<SingleExamStudent>> QueryAsync(GetExamStudentsQuery query)
    {
        var search = query.Search?.Trim().ToLower();

        var lecture =
            await _context.Set<Exam>().AsNoTracking().FirstOrDefaultAsync(x => x.Id == query.ExamId)
            ?? throw new ApiException(LecturesErrors.NotFound);

        var studentsQuery = _context
            .Set<Student>()
            .Include(x => x.Accounts)
            .Include(x => x.ExamEnrollments.Where(x => x.ExamId == query.ExamId).Take(1))
            .ThenInclude(x => x.Submission)
            .AsNoTracking();

        if (!string.IsNullOrEmpty(search))
            studentsQuery = studentsQuery.Where(x =>
                x.FullName.ToLower().Contains(search)
                || x.StudentCode.ToLower().Contains(search)
                || x.Accounts.First().Email.ToLower().Contains(search)
            );

        var students = await PageList<Student>.CreateAsync(
            studentsQuery,
            query.Page,
            query.PageSize
        );

        List<SingleExamStudent> result = new();

        foreach (var student in students.Items)
        {
            var enrollment = student.ExamEnrollments.SingleOrDefault();

            ExamState state;

            if (enrollment == null)
            {
                state = ExamState.NotEnrolled;
            }
            else
            {
                if (enrollment.Submission == null)
                    state = ExamState.WaitingSubmission;
                else if (enrollment.Submission.IsPassed)
                    state = ExamState.Passed;
                else
                    state = ExamState.Failed;
            }

            result.Add(
                new SingleExamStudent
                {
                    Id = student.Id,
                    Email = student.Accounts.Single().Email,
                    FullName = student.FullName,
                    StudentCode = student.StudentCode,
                    StudentExamScore = enrollment?.Submission?.NumOfCorrect,
                    TotalExamScore = enrollment?.Submission?.NumOfQuestions,
                    State = state
                }
            );
        }

        return new PageList<SingleExamStudent>(
            result,
            students.Page,
            students.PageSize,
            students.TotalCount
        );
    }


    public async IAsyncEnumerable<IEnumerable<ExportSingleLectureStudentResult>> QueryAsync(
        ExportLectureStudentsQuery query
    )
    {
        var lecture =
            await _context
                .Set<Lecture>()
                .Include(x => x.Course)
                .Include(x => x.Lessons)
                .Include(x => x.Quizzes)
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == query.LectureId && query.CourseId == x.CourseId)
            ?? throw new ApiException(LecturesErrors.NotFound);

        var chunkSize = 100;
        var totalRecords = await _context
            .Set<Student>()
            .CountAsync(x => x.Level == lecture.Course.Level);
        var chunks = (int)Math.Ceiling((double)totalRecords / chunkSize);

        var q = _context
            .Set<Student>()
            .Where(x => x.Level == lecture.Course.Level)
            .Include(x => x.Accounts)
            .Include(x => x.LectureQuizzes.Where(x => x.LectureId == query.LectureId).Take(1))
            .Include(x => x.AttendedLessons.Where(x => x.LectureId == query.LectureId))
            .Include(x => x.LectureAttendances.Where(x => x.LectureId == query.LectureId).Take(1))
            .Include(x => x.LectureEnrollments.Where(x => x.LectureId == query.LectureId).Take(1))
            .Include(x => x.QuizSubmissions.Where(x => x.Quiz.LectureId == query.LectureId))
            .ThenInclude(x => x.Quiz)
            .OrderBy(x => x.Id)
            .AsNoTracking();

        for (var i = 0; i < chunks; i++)
        {
            var students = await q.Skip(i * chunkSize).Take(chunkSize).ToListAsync();
            var homeworkByStudent = await GetHomeworkMetaByStudentAsync(
                query.LectureId,
                students.Select(s => s.Id)
            );

            List<ExportSingleLectureStudentResult> result = new();

            foreach (var student in students)
            {
                var attendance = student.LectureAttendances.SingleOrDefault();

                var enrollment = student.LectureEnrollments.SingleOrDefault(x =>
                    x.LectureId == query.LectureId
                );
                homeworkByStudent.TryGetValue(student.Id, out var homework);

                result.Add(
                    new ExportSingleLectureStudentResult
                    {
                        Id = student.Id,
                        Email = student.Accounts.Single().Email,
                        FullName = student.FullName,
                        StudentCode = student.StudentCode,
                        CourseTitle = lecture.Course.Title,
                        HomeworkScore = homework?.Score,
                        HomeworkSubmitted = homework?.HasSubmission == true,
                        HomeworkFileName = homework?.SubmissionFileName,
                        QuizScore = student.LectureQuizzes.SingleOrDefault()?.Score,
                        StudentQuizzesScore = student.QuizSubmissions.Sum(x => x.NumOfCorrect),
                        TotalQuizzesScore = student.QuizSubmissions.Sum(x => x.NumOfQuestions),
                        Attended =
                            attendance != null ? true : false,

                        Enrollment =
                            enrollment == null
                                ? Enrollment.NotEnrolled
                                : enrollment.ExpiresAt > DateTime.UtcNow
                                    ? Enrollment.Active
                                    : Enrollment.Expired
                    }
                );
            }

            yield return result;
        }
    }

    private async Task EnsureStudentEnrollmentsLoadedAsync(Course course, Lecture lecture, Guid studentId)
    {
        var courseEnrollment = await _context
            .Set<CourseEnrollment>()
            .FirstOrDefaultAsync(x => x.StudentId == studentId && x.CourseId == course.Id);
        if (
            courseEnrollment != null
            && course.CourseEnrollments.All(x => x.StudentId != studentId)
        )
            course.CourseEnrollments.Add(courseEnrollment);

        var lectureEnrollment = await _context
            .Set<LectureEnrollment>()
            .FirstOrDefaultAsync(x => x.StudentId == studentId && x.LectureId == lecture.Id);
        if (
            lectureEnrollment != null
            && lecture.LectureEnrollments.All(x => x.StudentId != studentId)
        )
            lecture.LectureEnrollments.Add(lectureEnrollment);
    }

    private async Task<bool> HasActiveLectureAccessAsync(
        Guid studentId,
        Guid courseId,
        Guid lectureId,
        int? courseExpirationDays,
        int? lectureExpirationDays
    )
    {
        var courseExpiresAt = await _context
            .Set<CourseEnrollment>()
            .Where(x => x.StudentId == studentId && x.CourseId == courseId)
            .Select(x => (DateTime?)x.ExpiresAt)
            .FirstOrDefaultAsync();
        if (EnrollmentRules.IsActive(courseExpiresAt, courseExpirationDays))
            return true;

        var lecture = await _context
            .Set<Lecture>()
            .AsNoTracking()
            .Where(x => x.Id == lectureId)
            .Select(x => new { x.Title, x.ExpirationDays })
            .FirstOrDefaultAsync();

        var lectureExpiresAt = await _context
            .Set<LectureEnrollment>()
            .Where(x => x.StudentId == studentId && x.LectureId == lectureId)
            .Select(x => (DateTime?)x.ExpiresAt)
            .FirstOrDefaultAsync();

        var access = await ResolveAndRepairLectureAccessAsync(
            studentId,
            lectureId,
            lecture?.Title ?? string.Empty,
            lectureExpirationDays ?? lecture?.ExpirationDays,
            lectureExpiresAt
        );
        return access.IsActive;
    }

    private sealed record LectureAccessResolution(bool IsActive, DateTime? ExpiresAt);

    /// <summary>
    /// If the student already paid or watched this lecture but the enrollment row is missing,
    /// recreate the row so they stay enrolled and are not charged again.
    /// </summary>
    private async Task<LectureAccessResolution> ResolveAndRepairLectureAccessAsync(
        Guid studentId,
        Guid lectureId,
        string lectureTitle,
        int? lectureExpirationDays,
        DateTime? lectureExpiresAt
    )
    {
        if (EnrollmentRules.IsActive(lectureExpiresAt, lectureExpirationDays))
        {
            return new LectureAccessResolution(
                true,
                EffectiveExpiresAt(lectureExpiresAt, lectureExpirationDays)
            );
        }

        if (lectureExpiresAt is not null)
        {
            return new LectureAccessResolution(
                false,
                EffectiveExpiresAt(lectureExpiresAt, lectureExpirationDays)
            );
        }

        var lectureLessonIds = await _context
            .Set<Lesson>()
            .Where(l => l.LectureId == lectureId)
            .Select(l => l.Id)
            .ToListAsync();
        var watched = lectureLessonIds.Count > 0
            && await _context
                .Set<LessonAttendance>()
                .AnyAsync(a => a.StudentId == studentId && lectureLessonIds.Contains(a.LessonId));

        var purchased = false;
        if (!watched && !string.IsNullOrWhiteSpace(lectureTitle))
        {
            var events = await _context
                .Set<StudentEvent>()
                .AsNoTracking()
                .Where(e => e.StudentId == studentId)
                .Select(e => e.Message)
                .ToListAsync();
            purchased = events.Any(m => EnrollmentRules.IndicatesLecturePurchase(m, lectureTitle));
        }

        if (!watched && !purchased)
            return new LectureAccessResolution(false, null);

        var lifetime = DateTime.UtcNow.AddYears(50);
        var existing = await _context
            .Set<LectureEnrollment>()
            .FirstOrDefaultAsync(e => e.StudentId == studentId && e.LectureId == lectureId);
        if (existing is null)
        {
            _context.Set<LectureEnrollment>().Add(
                new LectureEnrollment
                {
                    StudentId = studentId,
                    LectureId = lectureId,
                    ExpiresAt = lifetime,
                    EnrolledAt = DateTime.UtcNow
                }
            );
            try
            {
                await _context.SaveChangesAsync();
            }
            catch
            {
                // Another request may have already written the missing row.
            }
        }

        return new LectureAccessResolution(true, lifetime);
    }

    private static DateTime? EffectiveExpiresAt(DateTime? expiresAt, int? expirationDays)
    {
        if (expiresAt is null)
            return null;

        if (expirationDays is <= 0)
            return DateTime.UtcNow.AddYears(50);

        return expiresAt;
    }

    private async Task<LessonAttendance?> TryGetOrRecordLessonWatchAsync(
        Guid studentId,
        Guid lessonId,
        int expirationHours
    )
    {
        try
        {
            var attendance = await _context
                .Set<LessonAttendance>()
                .FirstOrDefaultAsync(x => x.StudentId == studentId && x.LessonId == lessonId);

            if (attendance is not null || expirationHours != 0)
                return attendance;

            attendance = new LessonAttendance
            {
                StudentId = studentId,
                LessonId = lessonId,
                StartedAt = DateTime.UtcNow,
                ExpirationDate = null
            };
            _context.Set<LessonAttendance>().Add(attendance);
            await _context.SaveChangesAsync();
            return attendance;
        }
        catch
        {
            // Watch date is best-effort. Never fail the lesson page because of it.
            return null;
        }
    }

    private async Task<VideoOTP?> TryGetVideoOtpAsync(string? videoId)
    {
        if (string.IsNullOrWhiteSpace(videoId))
            return null;

        try
        {
            return await _vdoService.GetVideoOTPAsync(videoId);
        }
        catch
        {
            return null;
        }
    }
}