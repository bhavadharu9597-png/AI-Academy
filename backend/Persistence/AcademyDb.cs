using Microsoft.EntityFrameworkCore;
public class AcademyDb(DbContextOptions<AcademyDb> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder b)
    {
        void Link<T, U>() where T : Entity where U : Entity =>
          b.Entity<T>().HasOne<U>().WithMany().HasForeignKey(typeof(U).Name + "Id").OnDelete(DeleteBehavior.Restrict);
        Link<Unit, Course>(); Link<Chapter, Unit>(); Link<Topic, Chapter>(); Link<Lesson, Topic>(); Link<LearningResource, Lesson>();
        Link<Exercise, Topic>(); Link<Assessment, Topic>(); Link<Question, Assessment>(); Link<AnswerOption, Question>();
        Link<Submission, Learner>(); Link<Submission, Exercise>(); Link<Attempt, Learner>(); Link<Attempt, Assessment>();
        Link<Progress, Learner>(); Link<Progress, Topic>(); Link<TopicUnlock, Learner>(); Link<TopicUnlock, Topic>();
        Link<Activity, Learner>(); Link<Activity, Topic>(); Link<Achievement, Learner>(); Link<Achievement, Unit>();
        b.Entity<Activity>().HasIndex(x => new { x.LearnerId, x.At });
        foreach (var t in new[] { typeof(Course), typeof(Unit), typeof(Chapter), typeof(Topic), typeof(Lesson), typeof(Exercise), typeof(Assessment), typeof(Question) })
            b.Entity(t).Property("Id").ValueGeneratedNever();
    }
    public void Unlock(int uid, int id)
    {
        Add(new Progress { LearnerId = uid, TopicId = id }); Add(new TopicUnlock { LearnerId = uid, TopicId = id });
    }
    public IQueryable<T> Mine<T>(int uid) where T : Entity, IActivity => Set<T>().Where(x => x.LearnerId == uid);
}
