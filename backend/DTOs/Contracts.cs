public record Credentials(string? Name, string Email, string Password);
public record Input(string Text);
public record Answers(int Attempt, string[] Values);
public record Check(string Input, string Output);
public record Quiz(string Kind, string Prompt, string Answer, string Why, string[] Options);
public record Entry(int Id, int Unit, string Module, string Chapter, string Name, string Concept, string Walk, string Task, string Trap, string Solution, Check[] Tests, string Url, Quiz[] Quiz);
public record Run(bool Ok, string Output, string Error);
