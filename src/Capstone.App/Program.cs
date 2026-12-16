using Capstone.Core.Checks;
using SharpQuest.Contracts;

var results = CheckRunner.RunAll(typeof(CheckAttribute).Assembly, typeof(CheckAttribute));
foreach (var r in results)
    Console.WriteLine($"{r.Outcome,-8} {r.Fixture}.{r.Check}{(r.Message is null ? "" : "  - " + r.Message)}");

Console.WriteLine($"{results.Count(r => r.Outcome == CheckOutcome.Passed)} passed, " +
                  $"{results.Count(r => r.Outcome == CheckOutcome.Failed)} failed, " +
                  $"{results.Count(r => r.Outcome == CheckOutcome.Skipped)} skipped.");
return;
// Your capstone starts here. Run it with:  dotnet run --project src/Capstone.App
//
// Keep this file short. Real logic belongs in Capstone.Core, where the tests can reach it.

