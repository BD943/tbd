namespace Capstone.Core.Model;


// The abstract base of every kind of audio in the library.

public abstract class Track : ITrack
{
    private int? rating;
 
    protected Track(
        string id,
        string title,
        Credit credit,
        Genre genre,
        TimeSpan duration,
        int year,
        Album album,
        int playCount = 0,
        int? rating = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(credit);
        ArgumentNullException.ThrowIfNull(album);
        if (duration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(duration), "Duration must be positive.");
        ArgumentOutOfRangeException.ThrowIfNegative(playCount);
 
        Id = id;
        Title = title;
        Credit = credit;
        Genre = genre;
        Duration = duration;
        Year = year;
        Album = album;
        PlayCount = playCount;
        Rating = rating; // goes through the validating setter
 
        album.AddTrack(this);
    }
 
    [Show("Id", Order = 0)] public string Id { get; }
    [Show("Title", Order = 1)] public string Title { get; }
    [Show("Artist", Order = 2)] public Credit Credit { get; }
    [Show("Genre", Order = 3)] public Genre Genre { get; }
    [Show("Length", Order = 4)] public TimeSpan Duration { get; } //remove during lab
    [Show("Year", Order = 5)] public int Year { get; }
    [Show("Album", Order = 6)] public Album Album { get; }
    [Show("Plays", Order = 7)] public int PlayCount { get; private set; }
 
     
    public string DisplayName => $"{Title} — {Credit}";
 
    //1–5 stars. null means "not rated yet", which is not the same as 0.
    [Show("Rating", Order = 8)]
    public int? Rating
    {
        get => rating;
        set
        {
            if (value is < 1 or > 5)
                throw new ArgumentOutOfRangeException(nameof(value), "Rating must be 1–5, or null.");
            rating = value;
        }
    }
 
    public void RegisterPlay() => PlayCount++;
 
    //Every kind must describe itself. There is no default.
    public abstract string Describe();
 
    //The length as minutes:seconds. Minutes keep counting past 59, so 75 minutes is "75:00".
    protected string LengthText => $"{(int)Duration.TotalMinutes}:{Duration.Seconds:D2}";
 
    public override string ToString() =>
        $"{DisplayName} ({Year}, {Genre}, {LengthText}, " +  $"{(Rating is { } r ? $"{r}/5" : "not rated yet")})";
}
