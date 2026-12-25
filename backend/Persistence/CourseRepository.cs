using System.Text.Json;
using Microsoft.EntityFrameworkCore;
public class CourseRepository
{
    public readonly Entry[] All = JsonSerializer.Deserialize<Entry[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "course.json")), JsonSerializerOptions.Web)!;
    public async Task Seed(AcademyDb db)
    {
        await db.Database.MigrateAsync();
        if (await db.Set<Course>().AnyAsync()) return;
        db.Add(new Course { Id = 1, Name = "AI developer" });
        int chapter = 0, question = 0;
        foreach (var module in All.GroupBy(e => e.Unit))
        {
            db.Add(new Unit { Id = module.Key, CourseId = 1, Name = module.First().Module });
            foreach (var group in module.GroupBy(x => x.Chapter))
            {
                db.Add(new Chapter { Id = ++chapter, Name = group.Key, UnitId = module.Key });
                foreach (var e in group)
                {
                    db.Add(new Topic { Id = e.Id, ChapterId = chapter, Name = e.Name });
                    db.Add(new Lesson { Id = e.Id, TopicId = e.Id, Text = e.Concept });
                    db.Add(new LearningResource { LessonId = e.Id, Url = e.Url });
                    db.Add(new Exercise { Id = e.Id, TopicId = e.Id, Tests = JsonSerializer.Serialize(e.Tests), Solution = e.Solution });
                    db.Add(new Assessment { Id = e.Id, TopicId = e.Id });
                    foreach (var q in e.Quiz)
                    {
                        db.Add(new Question { Id = ++question, AssessmentId = e.Id, Data = JsonSerializer.Serialize(q) });
                        foreach (var opt in q.Options) db.Add(new AnswerOption { QuestionId = question, Value = opt });
                    }
                }
            }
        }
        await db.SaveChangesAsync();
    }
}
