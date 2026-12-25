using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Text.Json.Nodes;

[ApiController, Authorize, Route("api")]
public class Learning(AcademyDb db, CourseRepository course, IHttpClientFactory clients, IConfiguration cfg) : ControllerBase
{
    int U => int.Parse(User.FindFirst("sub")!.Value);
    async Task<Progress?> Access(int id, int level = 1) => await db.Mine<Progress>(U).SingleOrDefaultAsync(x => x.TopicId == id && x.Stage >= level);
    async Task<Progress?> Lock(int id, int level = 1)
    {
        await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({U})");
        return await Access(id, level);
    }
    void Log(int id, string label, int seconds = 0) => db.Add(new Activity { LearnerId = U, TopicId = id, Label = label, Seconds = seconds });
    async Task<IActionResult> Save(object result)
    {
        await db.SaveChangesAsync();
        if (db.Database.CurrentTransaction != null) await db.Database.CommitTransactionAsync();
        return Ok(result);
    }
    [HttpGet("home")]
    public async Task<IActionResult> Home()
    {
        var user = await db.FindAsync<Learner>(U);
        var progress = await db.Mine<Progress>(U).ToDictionaryAsync(x => x.TopicId);
        var topics = course.All.Select(e =>
        {
            progress.TryGetValue(e.Id, out var p);
            return new { e.Id, e.Unit, e.Module, e.Chapter, e.Name, stage = p?.Stage ?? 0, p?.Best, p?.Latest };
        });
        var acts = db.Mine<Activity>(U);
        var recent = await acts.Where(x => x.Seconds == 0).OrderByDescending(x => x.Id).Take(8).ToListAsync();
        var days = await acts.GroupBy(a => a.At.Date).Select(g => new { day = g.Key, seconds = g.Sum(a => a.Seconds) }).ToArrayAsync();
        var history = await db.Mine<Attempt>(U).Where(a => a.Score != null).OrderByDescending(a => a.Id).Select(a => new { a.Id, a.AssessmentId, a.Score, a.At }).ToListAsync();
        return Ok(new { user!.Name, user.Email, topics, recent, days, history, tutor = !string.IsNullOrEmpty(cfg["OLLAMA_MODEL"]) });
    }
    [HttpPost("profile")]
    public async Task<IActionResult> Profile(Input input)
    {
        if (input.Text.Trim().Length is < 1 or > 50) return BadRequest();
        (await db.FindAsync<Learner>(U))!.Name = input.Text.Trim(); return await Save(new { });
    }
    [HttpGet("topic/{id:int}")]
    public async Task<IActionResult> Read(int id)
    {
        var p = await Access(id); if (p == null) return Forbid();
        var e = course.All[id - 1];
        return Ok(new { e.Id, e.Name, e.Concept, e.Walk, e.Task, e.Trap, e.Url, e.Module, e.Chapter, p.Stage, sample = e.Tests[0], example = "x = " + e.Tests[0].Input + "\n" + e.Solution });
    }
    [HttpPost("topic/{id:int}/{actionName:regex(^(open|finish|tick)$)}")]
    public async Task<IActionResult> Move(int id, string actionName)
    {
        var p = await Lock(id); if (p == null) return Forbid();
        if (actionName == "open" && p.Stage == 1) { p.Stage = 2; Log(id, "Started lesson"); }
        if (actionName == "finish" && p.Stage == 2) { p.Stage = 3; Log(id, "Completed lesson"); }
        if (actionName == "tick" && (DateTime.UtcNow - p.Tick).TotalSeconds >= 28)
        {
            p.Tick = DateTime.UtcNow; Log(id, "Study", 30);
        }
        return await Save(new { p.Stage });
    }
    [HttpPost("topic/{id:int}/run"), EnableRateLimiting("work")]
    public async Task<IActionResult> RunCode(int id, Input input, [FromQuery] bool submit = false)
    {
        if (await Access(id, 3) == null) return Forbid();
        if (input.Text.Length is < 1 or > 8000) return BadRequest(new { error = "Use 1–8000 characters." });
        var e = course.All[id - 1];
        var client = clients.CreateClient("services");
        client.DefaultRequestHeaders.Add("X-Runner-Key", cfg["RUNNER_KEY"]);
        try
        {
            var checks = submit ? e.Tests : e.Tests.Take(1).ToArray();
            using var r = await client.PostAsync(cfg["RUNNER_URL"] ?? "http://runner:9000/", new StringContent(JsonSerializer.Serialize(new { code = input.Text, inputs = checks.Select(t => t.Input) }), System.Text.Encoding.UTF8, "application/json"));
            r.EnsureSuccessStatusCode();
            var runs = (await r.Content.ReadFromJsonAsync<Run[]>())!;
            if (runs.Length != checks.Length) throw new HttpRequestException();
            var n = runs.Zip(checks).Count(z => z.First.Ok && Grading.Equal(z.First.Output, z.Second.Output));
            var passed = n == checks.Length;
            var result = new { passed, n, total = checks.Length, output = runs[0].Output, error = runs[0].Error };
            if (!submit) return Ok(result);
            var p = await Lock(id, 3); if (p == null) return Forbid();
            db.Add(new Submission { LearnerId = U, ExerciseId = id, Code = input.Text, Passed = passed });
            if (passed && p.Stage == 3) { p.Stage = 4; Log(id, "Passed practice"); }
            return await Save(result);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return StatusCode(503, new { error = "Python runner unavailable. Check runner logs and image. Your progress is unchanged." });
        }
    }
    [HttpPost("topic/{id:int}/quiz")]
    public async Task<IActionResult> Start(int id)
    {
        if (await Access(id, 4) == null) return Forbid();
        var e = course.All[id - 1]; var ids = Grading.Select(e);
        var a = new Attempt { LearnerId = U, AssessmentId = id, Items = string.Join(",", ids) };
        db.Add(a); await db.SaveChangesAsync();
        return Ok(new { attempt = a.Id, questions = ids.Select(i => e.Quiz[int.Parse(i)]).Select(q => new { q.Kind, q.Prompt, options = q.Options.OrderBy(_ => Random.Shared.Next()) }) });
    }
    [HttpPost("topic/{id:int}/grade")]
    public async Task<IActionResult> Grade(int id, Answers req)
    {
        var p = await Lock(id, 4); if (p == null) return Forbid();
        var a = await db.Mine<Attempt>(U).SingleOrDefaultAsync(x => x.Id == req.Attempt && x.AssessmentId == id);
        if (a == null || a.Score != null) return Conflict(new { error = "Attempt unavailable. Start a fresh test." });
        if (req.Values.Length != 5 || req.Values.Any(v => string.IsNullOrWhiteSpace(v) || v.Length > 500)) return BadRequest();
        var e = course.All[id - 1];
        var qs = a.Items.Split(',').Select(i => e.Quiz[int.Parse(i)]).ToArray();
        var score = qs.Zip(req.Values).Count(z => Grading.Equal(z.Second, z.First.Answer)) * 20;
        a.Answers = JsonSerializer.Serialize(req.Values); a.Score = score; a.At = DateTime.UtcNow;
        p.Latest = score; p.Best = Math.Max(p.Best ?? 0, score);
        if (score >= 80 && p.Stage != 5)
        {
            p.Stage = 5;
            if (id < course.All.Length) db.Unlock(U, id + 1);
            if (id == course.All.Length || course.All[id].Unit != e.Unit) db.Add(new Achievement { LearnerId = U, UnitId = e.Unit });
        }
        Log(id, "Assessment · " + score + "%");
        return await Save(new { score, review = qs.Zip(req.Values, Grading.Review) });
    }
    [HttpPost("topic/{id:int}/tutor"), EnableRateLimiting("work")]
    public async Task<IActionResult> Tutor(int id, Input req)
    {
        if (await Access(id) == null) return Forbid();
        if (string.IsNullOrWhiteSpace(cfg["OLLAMA_MODEL"])) return BadRequest(new { error = "Configure Ollama in .env first." });
        if (req.Text.Length > 4000) return BadRequest();
        var e = course.All[id - 1];
        try
        {
            using var r = await clients.CreateClient("services").PostAsJsonAsync((cfg["OLLAMA_URL"] ?? "http://host.docker.internal:11434") + "/api/generate", new { model = cfg["OLLAMA_MODEL"], stream = false, system = "Teach one beginner step at a time. Give hints before answers. Stay on this topic: " + e.Name + " " + e.Concept + " " + e.Task, prompt = req.Text });
            r.EnsureSuccessStatusCode();
            return Ok(new { reply = (await r.Content.ReadFromJsonAsync<JsonObject>())!["response"] });
        }
        catch (HttpRequestException) { return StatusCode(503, new { error = "Check the Ollama host and model name." }); }
    }
}
