using Capstone.Core.Model;
using Capstone.Core.ViewModels;

namespace Capstone.Core.Checks;

/// <summary>
/// The project's own checks, run by its own runner (CheckRunner), marked with its own attribute ([Check]).
/// They test the feature this lab added: a [Show] label decides what the details panel lists.
/// Every check gets a fresh instance of this class, so none of them can leave a mess for the next.
/// </summary>
public class ModelChecks
{
    private static Song MakeSong(int? rating = null) =>
        new("song-001", "Come Together", new Credit("The Beatles"), Genre.Rock, new TimeSpan(0, 4, 20), 1969,
            new Album("Abbey Road", "The Beatles", 1969), playCount: 12, rating: rating);

    [Check]
    public void A_labelled_property_is_listed_under_its_label()
    {
        var rows = ItemDescriber.Describe(MakeSong());

        var length = rows.FirstOrDefault(row => row.Label == "Length");

        Expect.True(length is not null, "A song's duration is marked [Show(\"Length\")], so a row called Length was expected.");
        Expect.Equal("00:04:20", length!.Value, "The Length row");
    }

    [Check]
    public void Properties_without_the_attribute_stay_out()
    {
        var rows = ItemDescriber.Describe(MakeSong());

        Expect.True(rows.All(row => row.Label != "DisplayName"), "DisplayName has no [Show], so it must not be listed.");
        Expect.Equal(9, rows.Count, "The number of rows for a song");
    }

    [Check]
    public void Rows_follow_the_Order_written_on_the_attribute()
    {
        var labels = ItemDescriber.Describe(MakeSong()).Select(row => row.Label);

        Expect.Equal("Id,Title,Artist,Genre,Length,Year,Album,Plays,Rating", string.Join(",", labels), "The order of the rows");
    }

    [Check]
    public void A_value_that_is_not_there_shows_as_empty_text()
    {
        var unrated = ItemDescriber.Describe(MakeSong(rating: null)).Single(row => row.Label == "Rating");
        var rated = ItemDescriber.Describe(MakeSong(rating: 4)).Single(row => row.Label == "Rating");

        Expect.Equal("", unrated.Value, "An unrated track's Rating row");
        Expect.Equal("4", rated.Value, "A rated track's Rating row");
    }

    [Check]
    public void A_kind_adds_its_own_labelled_properties_to_the_shared_ones()
    {
        var episode = new PodcastEpisode("pod-007", "Pilot", new Credit("The Host"), Genre.Pop, new TimeSpan(0, 30, 0), 2020,
                                         new Album("The Show", "The Host", 2020), episodeNumber: 7);

        var episodeRows = ItemDescriber.Describe(episode);
        var songRows = ItemDescriber.Describe(MakeSong());

        Expect.Equal("7", episodeRows.Single(row => row.Label == "Episode").Value, "A podcast episode's Episode row");
        Expect.Equal(10, episodeRows.Count, "The number of rows for a podcast episode");
        Expect.True(songRows.All(row => row.Label != "Episode"), "A song has no episode number to show.");
    }

    [Check]
    public void Describing_nothing_is_refused()
    {
        try
        {
            ItemDescriber.Describe(null!);
        }
        catch (ArgumentNullException)
        {
            return;   // exactly what should happen
        }

        throw new InvalidOperationException("Describe(null) should have thrown ArgumentNullException.");
    }

    [Check]
    public void The_details_panel_lists_what_the_labels_say()
    {
        var song = MakeSong();
        var library = new Library();
        library.Add(song);
        var viewModel = new CatalogueViewModel(library);

        viewModel.Selected = song;

        Expect.True(viewModel.Details.Contains("Length: 00:04:20"), "The details should list \"Length: 00:04:20\", but say: " + viewModel.Details);
        Expect.True(viewModel.Details.Contains("Rating: —"), "A track that was never rated should show a dash.");
        Expect.True(!viewModel.Details.Contains("DisplayName"), "An unlabelled property should never appear in the details.");
    }
}