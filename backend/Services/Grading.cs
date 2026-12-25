public static class Grading
{
    public static string[] Select(Entry e)
    {
        // Include one prediction, one practical question, and a mix of other formats.
        return new[] { 3, 1 }.Concat(new[] { 0, 2, 4, 5, 6 }.OrderBy(_ => Random.Shared.Next()).Take(3)).OrderBy(_ => Random.Shared.Next()).Select(i => i.ToString()).ToArray();
    }
    public static bool Equal(string actual, string expected) => actual.Trim() == expected.Trim();
    public static object Review(Quiz q, string answer) => new { q.Prompt, q.Answer, q.Why, submitted = answer, correct = Equal(answer, q.Answer) };
}
