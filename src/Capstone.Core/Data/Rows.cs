using Capstone.Core.Model;

namespace Capstone.Core.Data;

// One row of the Albums table: the "one" side of Album → Tracks.

public sealed class AlbumRow
{
    //The key. It only grows, so it is also the order the albums were created in.
    public int Position { get; set; }

    //Unique and never blank.
    public required string Name { get; set; }

    //The navigation property: every track on this album.
    public List<TrackRow> Tracks { get; set; } = [];
}

/// <summary>
/// One row of the Tracks table: every field  has, plus what a table needs.
/// The domain classes validate in their constructors and Track is abstract, so a row wants neither:
/// stays the one place that decides what a valid track is.
/// </summary>
public sealed class TrackRow
{
    //The key. It only grows, so it is the store's order.
    public int Position { get; set; }

    public required string Id { get; set; }

    //Which kind of track: "song" or "podcast".
    public required string Kind { get; set; }

    public required string Title { get; set; }
    public required string Artist { get; set; }
    public string? FeaturedArtist { get; set; }
    public Genre Genre { get; set; }
    public double DurationSeconds { get; set; }
    public int Year { get; set; }

    // What the track itself says about its release (Track.Album), so the object comes back exactly as it went in.
    public required string AlbumTitle { get; set; }
    public required string AlbumArtist { get; set; }
    public int AlbumYear { get; set; }

    public int PlayCount { get; set; }
    public int? Rating { get; set; }
    public int? EpisodeNumber { get; set; }

    //The foreign key to Albums. Nullable: a track on no album is a single.
    public int? AlbumPosition { get; set; }

    // The navigation property: the album this track belongs to, or null for a single.
    public AlbumRow? Album { get; set; }

    internal static TrackRow From(Track track)
    {
        var dto = TrackMapper.ToDto(track);
        return new TrackRow
        {
            Id = dto.Id!,
            Kind = dto.Kind!,
            Title = dto.Title!,
            Artist = dto.Artist!,
            FeaturedArtist = dto.FeaturedArtist,
            Genre = dto.Genre!.Value,
            DurationSeconds = dto.DurationSeconds!.Value,
            Year = dto.Year!.Value,
            AlbumTitle = dto.AlbumTitle!,
            AlbumArtist = dto.AlbumArtist!,
            AlbumYear = dto.AlbumYear!.Value,
            PlayCount = dto.PlayCount,
            Rating = dto.Rating,
            EpisodeNumber = dto.EpisodeNumber,
        };
    }

    internal Track ToTrack() =>
        TrackMapper.FromDto(new TrackDto(
            Id, Title, Artist, FeaturedArtist, Genre, DurationSeconds, Year,
            AlbumTitle, AlbumArtist, AlbumYear, PlayCount, Rating, Kind, EpisodeNumber))
        ?? throw new InvalidDataException($"The database holds a row that is not a valid track (Id '{Id}').");
}
