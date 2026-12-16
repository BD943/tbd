using Capstone.Core.Checks;
using Capstone.Core.Model;
using Capstone.Core.ViewModels;
using SharpQuest.Contracts;

namespace Capstone.Tests;

public class ReflectionTests
{
    //Fixtures for the runner. They are not xUnit tests (no [Fact]); the runner is told to look for [Check].

    public sealed class Stranger
    {
        [Show("Second", Order = 2)] public int B { get; } = 42;
        [Show("First", Order = 1)] public string A { get; } = "a-value";
        public string Hidden { get; } = "never shown";
    }

    public sealed class Mixed
    {
        [Check] public void Passes() { }
        [Check] public void Fails() => throw new InvalidOperationException("boom");
        [Check(Skip = "not today")] public void Skipped() => throw new InvalidOperationException("must never run");
        [Check]
        public async Task FailsAfterAnAwait()
        {
            await Task.Delay(5);
            throw new InvalidOperationException("late");
        }
        [Check] public void NeedsAnArgument(int n) { }
        public void NotACheck() => throw new InvalidOperationException("not marked, so never run");
    }

    // Run on another thread, as the contract tests do: a runner that waits on a Task must not depend on the caller's thread.
    private static IReadOnlyList<CheckResult> RunMixed() =>
        Task.Run(() => CheckRunner.Run(typeof(Mixed), typeof(CheckAttribute))).GetAwaiter().GetResult();

    private static CheckResult Result(IReadOnlyList<CheckResult> results, string check) =>
        Assert.Single(results, r => r.Check == check);

    private static Song MakeSong() =>
        new("song-001", "Come Together", new Credit("The Beatles"), Genre.Rock, new TimeSpan(0, 3, 0), 1969,
            new Album("Abbey Road", "The Beatles", 1969));

    //Describe

    [Fact]
    public void A_song_lists_its_labelled_properties_in_the_order_of_the_attribute()
    {
        var labels = ItemDescriber.Describe(MakeSong()).Select(row => row.Label);

        Assert.Equal(new[] { "Id", "Title", "Artist", "Genre", "Length", "Year", "Album", "Plays", "Rating" }, labels);
    }

    [Fact]
    public void A_podcast_episode_adds_episode_number()
    {
        var episode = new PodcastEpisode("pod-007", "Pilot", new Credit("Host"), Genre.Pop, new TimeSpan(0, 30, 0), 2020,
                                         new Album("Show", "Host", 2020), episodeNumber: 7);

        var rows = ItemDescriber.Describe(episode);

        Assert.Equal("7", Assert.Single(rows, row => row.Label == "Episode").Value);
    }

    [Fact]
    public void Describe_works_for_class_it_was_never_written_for()
    {
        var rows = ItemDescriber.Describe(new Stranger());

        Assert.Equal(new[] { "First", "Second" }, rows.Select(row => row.Label));
        Assert.Equal(new[] { "a-value", "42" }, rows.Select(row => row.Value));
    }

    [Fact]
    public void Describing_null_is_programming_error()
    {
        Assert.Throws<ArgumentNullException>(() => ItemDescriber.Describe(null!));
    }

    //The runner 

    [Fact]
    public void The_runner_runs_only_marked_methods_and_reports_each_one()
    {
        var results = RunMixed();

        Assert.Equal(5, results.Count);
        Assert.DoesNotContain(results, r => r.Check == nameof(Mixed.NotACheck));
        Assert.Equal(CheckOutcome.Passed, Result(results, nameof(Mixed.Passes)).Outcome);
    }

    [Fact]
    public void A_failing_check_reports_its_own_message_not_the_reflection_wrapper()
    {
        var failed = Result(RunMixed(), nameof(Mixed.Fails));

        Assert.Equal(CheckOutcome.Failed, failed.Outcome);
        Assert.Equal("boom", failed.Message);
    }

    [Fact]
    public void An_async_check_is_awaited_so_late_failure_is_a_failure()
    {
        var failed = Result(RunMixed(), nameof(Mixed.FailsAfterAnAwait));

        Assert.Equal(CheckOutcome.Failed, failed.Outcome);
        Assert.Equal("late", failed.Message);
    }

    [Fact]
    public void A_skipped_check_never_runs_and_carries_its_reason()
    {
        var skipped = Result(RunMixed(), nameof(Mixed.Skipped));

        Assert.Equal(CheckOutcome.Skipped, skipped.Outcome);
        Assert.Equal("not today", skipped.Message);
    }

    [Fact]
    public void A_check_that_needs_arguments_fails_without_stopping_the_run()
    {
        var results = RunMixed();

        Assert.Equal(CheckOutcome.Failed, Result(results, nameof(Mixed.NeedsAnArgument)).Outcome);
        Assert.Equal(CheckOutcome.Passed, Result(results, nameof(Mixed.Passes)).Outcome);
    }

    [Fact]
    public void A_marker_that_is_not_an_attribute_is_refused()
    {
        Assert.Throws<ArgumentNullException>(() => CheckRunner.Run(null!, typeof(CheckAttribute)));
        Assert.Throws<ArgumentException>(() => CheckRunner.Run(typeof(Mixed), typeof(string)));
    }

    //The project's own checks

    [Fact]
    public void The_projects_own_checks_all_pass()
    {
        var results = CheckRunner.RunAll(typeof(ModelChecks).Assembly, typeof(CheckAttribute));

        Assert.True(results.Count >= 3, "At least three checks should have been found.");
        Assert.All(results, r => Assert.True(r.Outcome == CheckOutcome.Passed, $"{r.Fixture}.{r.Check}: {r.Message}"));
    }

    //The details panel

    [Fact]
    public void The_details_panel_lists_one_line_per_labelled_property()
    {
        var library = new Library();
        var song = MakeSong();
        library.Add(song);
        var viewModel = new CatalogueViewModel(library);

        viewModel.Selected = song;

        var lines = viewModel.Details.Split(Environment.NewLine);
        Assert.Equal(9, lines.Length);
        Assert.Equal("Id: song-001", lines[0]);
        Assert.Contains("Length: 00:03:00", lines);
    }
}