using Microsoft.EntityFrameworkCore;
public class Entity { public int Id { get; set; } }
[Index(nameof(Email), IsUnique = true)]
public class Learner : Entity { public string Name { get; set; } = ""; public string Email { get; set; } = ""; public string Hash { get; set; } = ""; public int Session { get; set; } }
public class Course : Entity { public string Name { get; set; } = ""; }
public class Unit : Entity { public int CourseId { get; set; } public string Name { get; set; } = ""; }
public class Chapter : Entity { public int UnitId { get; set; } public string Name { get; set; } = ""; }
public class Topic : Entity { public int ChapterId { get; set; } public string Name { get; set; } = ""; }
public class Lesson : Entity { public int TopicId { get; set; } public string Text { get; set; } = ""; }
public class LearningResource : Entity { public int LessonId { get; set; } public string Url { get; set; } = ""; }
public class Exercise : Entity { public int TopicId { get; set; } public string Tests { get; set; } = ""; public string Solution { get; set; } = ""; }
public class Assessment : Entity { public int TopicId { get; set; } }
public class Question : Entity { public int AssessmentId { get; set; } public string Data { get; set; } = ""; }
public class AnswerOption : Entity { public int QuestionId { get; set; } public string Value { get; set; } = ""; }
public interface IActivity { int LearnerId { get; set; } }
public class Submission : Entity, IActivity { public int LearnerId { get; set; } public int ExerciseId { get; set; } public string Code { get; set; } = ""; public bool Passed { get; set; } public DateTime At { get; set; } = DateTime.UtcNow; }
public class Attempt : Entity, IActivity { public int LearnerId { get; set; } public int AssessmentId { get; set; } public string Items { get; set; } = ""; public string Answers { get; set; } = ""; public int? Score { get; set; } public DateTime At { get; set; } = DateTime.UtcNow; }
[Index(nameof(LearnerId), nameof(TopicId), IsUnique = true)]
public class Progress : Entity, IActivity { public int LearnerId { get; set; } public int TopicId { get; set; } public int Stage { get; set; } = 1; public int? Best { get; set; } public int? Latest { get; set; } public DateTime Tick { get; set; } = DateTime.UtcNow; }
[Index(nameof(LearnerId), nameof(TopicId), IsUnique = true)]
public class TopicUnlock : Entity, IActivity { public int LearnerId { get; set; } public int TopicId { get; set; } public DateTime At { get; set; } = DateTime.UtcNow; }
public class Activity : Entity, IActivity { public int LearnerId { get; set; } public int TopicId { get; set; } public string Label { get; set; } = ""; public int Seconds { get; set; } public DateTime At { get; set; } = DateTime.UtcNow; }
public class Achievement : Entity, IActivity { public int LearnerId { get; set; } public int UnitId { get; set; } public DateTime At { get; set; } = DateTime.UtcNow; }
