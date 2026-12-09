using Capstone.Core.Model;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SharpQuest.Contracts;

namespace Capstone.Core.Data;

/// <summary>
/// The music library, kept in a SQLite file. Albums are the groups: an album has many tracks,
/// a track is on one album or none (a single). Every call opens its own DbContext and closes it
/// again, so nothing is held between calls and the store is safe to share.
/// </summary>
public sealed class TrackDatabase : IItemDatabase
{
    private static readonly byte[] SqliteHeader = "SQLite format 3\0"u8.ToArray();

    private readonly string path;
    private bool disposed;

    private TrackDatabase(string path) => this.path = path;

    /// <summary>
    /// Opens the database at <paramref name="path"/>, creating it and its folder if needed,
    /// and applies every migration the file hasn't had yet.
    /// </summary>
    public static TrackDatabase Open(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        path = Path.GetFullPath(path);

        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);   // SQLite creates the file

        // Corrupt is not the same as missing
        if (File.Exists(path) && !LooksLikeSqlite(path))
            throw new InvalidDataException($"'{path}' is not a SQLite database.");

        var store = new TrackDatabase(path);
        try
        {
            using var db = store.Connect();
            db.Database.Migrate();   // never EnsureCreated(): it can build a database but never change one
        }
        catch (SqliteException ex)
        {
            throw new InvalidDataException($"'{path}' could not be opened as the library's database: {ex.Message}", ex);
        }
        return store;
    }

    private static bool LooksLikeSqlite(string path)
    {
        using var file = File.OpenRead(path);
        if (file.Length == 0)
            return true;   // an empty file is a database nobody has written to yet

        var header = new byte[SqliteHeader.Length];
        return file.ReadAtLeast(header, header.Length, throwOnEndOfStream: false) == header.Length
            && header.AsSpan().SequenceEqual(SqliteHeader);
    }

    private CapstoneDb Connect()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        return CapstoneDb.Connect(path);
    }

    //IItemStore 

    public int Count
    {
        get
        {
            using var db = Connect();
            return db.Tracks.Count();
        }
    }

    public void Add(IItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item is not Track track)
            throw new ArgumentException($"Only tracks can be stored, not {item.GetType().Name}.", nameof(item));

        using var db = Connect();
        // Check first: the unique index would refuse it too, but with DbUpdateException, not the contract's exception.
        if (db.Tracks.Any(t => t.Id == track.Id))
            throw new ArgumentException($"An item with Id '{track.Id}' is already stored.", nameof(item));

        db.Tracks.Add(TrackRow.From(track));
        db.SaveChanges();
    }

    public IItem? FindById(string id)
    {
        if (id is null)
            return null;

        using var db = Connect();
        return db.Tracks.AsNoTracking().FirstOrDefault(t => t.Id == id)?.ToTrack();
    }

    //A snapshot, in the order the tracks were added. A table has no order: ORDER BY gives it one.
    public IReadOnlyList<IItem> All()
    {
        using var db = Connect();
        return db.Tracks.AsNoTracking()
            .OrderBy(t => t.Position)
            .AsEnumerable()
            .Select(IItem (row) => row.ToTrack())
            .ToList();
    }

    public bool Remove(string id)
    {
        if (id is null)
            return false;

        using var db = Connect();
        var row = db.Tracks.FirstOrDefault(t => t.Id == id);
        if (row is null)
            return false;

        db.Tracks.Remove(row);
        db.SaveChanges();
        return true;
    }

    // Albums: the groups 

    public IReadOnlyList<string> Groups()
    {
        using var db = Connect();
        return db.Albums.OrderBy(a => a.Position).Select(a => a.Name).ToList();
    }

    public void AddGroup(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("An album needs a name.", nameof(name));

        using var db = Connect();
        if (db.Albums.Any(a => a.Name == name))
            throw new ArgumentException($"There is already an album called '{name}'.", nameof(name));

        db.Albums.Add(new AlbumRow { Name = name });
        db.SaveChanges();
    }

    //Deletes the album. Its tracks stay in the library as singles (ON DELETE SET NULL).
    public bool RemoveGroup(string name)
    {
        if (name is null)
            return false;

        using var db = Connect();
        var album = db.Albums.FirstOrDefault(a => a.Name == name);
        if (album is null)
            return false;

        db.Albums.Remove(album);
        db.SaveChanges();
        return true;
    }

    // Puts the track on the album, taking it off whichever album it was on before.
    public void Assign(string itemId, string group)
    {
        using var db = Connect();
        var track = db.Tracks.FirstOrDefault(t => t.Id == itemId)
            ?? throw new ArgumentException($"There is no track with Id '{itemId}'.", nameof(itemId));
        var album = db.Albums.FirstOrDefault(a => a.Name == group)
            ?? throw new ArgumentException($"There is no album called '{group}'.", nameof(group));

        track.AlbumPosition = album.Position;   // one key, so one album at a time
        db.SaveChanges();
    }

    public string? GroupOf(string itemId)
    {
        if (itemId is null)
            return null;

        using var db = Connect();
        return db.Tracks
            .Where(t => t.Id == itemId)
            .Select(t => t.Album == null ? null : t.Album.Name)
            .FirstOrDefault();
    }

    public IReadOnlyList<IItem> ItemsIn(string group)
    {
        if (group is null)
            return [];

        using var db = Connect();
        return db.Tracks.AsNoTracking()
            .Where(t => t.Album != null && t.Album.Name == group)
            .OrderBy(t => t.Position)   // store order, the same column All() sorts by
            .AsEnumerable()
            .Select(IItem (row) => row.ToTrack())
            .ToList();
    }

    public void Dispose()
    {
        if (disposed)
            return;
        disposed = true;
        // Pooling is off, so every connection is already closed; nothing is left holding the file.
    }
}
