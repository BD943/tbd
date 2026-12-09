using System.Security.Cryptography;
using System.Text;
using Capstone.Core.Model;
using Capstone.Core.Wiring;
using Microsoft.AspNetCore.Routing;
using SharpQuest.Contracts;

namespace Capstone.Api;

/// <summary>
/// The four endpoints of the web API, and what they need from the container.
/// Program.cs and the Lab 10 tests call exactly the same two methods.
/// </summary>
public sealed class Lab10Wiring : ILab10Wiring
{
    //What the tests ask for, reusing earlier labs 

    public IItemStore CreateStore() => new Library();

    public IItem CreateSample(int seed) => new Lab02Wiring().CreateSample(seed);

    //The mapper is the wire format: the API speaks exactly the JSON it reads and writes.
    public IItemMapper CreateMapper() => new TrackMapper();

    public IReadOnlyList<Type> KindTypes => new Lab04Wiring().KindTypes;

    public IItem CreateOfKind(int kindIndex, int seed) => new Lab04Wiring().CreateOfKind(kindIndex, seed);

    //Dependency injection

    /// <summary>
    /// Registers the store (as IItemStore, one for the life of the application) and the mapper.
    /// Endpoints ask the container for them on every request, so a store registered later wins.
    /// The API key is deliberately not here: it is configuration, read when a request arrives.
    /// </summary>
    public void AddServices(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<IItemStore, Library>();
        services.AddSingleton<IItemMapper, TrackMapper>();
    }

    //The four endpoints

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var items = endpoints.MapGroup(ApiConventions.ItemsRoute);

        items.MapGet("/", GetAll);               // GET    /items         public
        items.MapGet("/{id}", GetOne);           // GET    /items/{id}    public
        items.MapPost("/", Post);                // POST   /items         needs the key
        items.MapDelete("/{id}", Delete);        // DELETE /items/{id}    needs the key
    }

    private static IResult GetAll(IItemStore store, IItemMapper mapper)
    {
        IReadOnlyList<IItem> snapshot;
        lock (store)   // one request at a time touches the store: its lists are not thread-safe
        {
            snapshot = store.All();
        }

        // Each element is exactly what the mapper writes, so the mapper can read it back.
        var json = "[" + string.Join(",", snapshot.Select(mapper.ToJson)) + "]";
        return new JsonTextResult(json, StatusCodes.Status200OK);
    }

    private static IResult GetOne(string id, IItemStore store, IItemMapper mapper)
    {
        IItem? item;
        lock (store)
        {
            item = store.FindById(id);
        }

        return item is null
            ? Results.NotFound()   // no such Id is a 404, never a 200 with null in the body
            : new JsonTextResult(mapper.ToJson(item), StatusCodes.Status200OK);
    }

    private static async Task<IResult> Post(
        HttpContext context, IItemStore store, IItemMapper mapper, IConfiguration configuration)
    {
        // The key comes first: someone without it learns nothing, not even whether an Id is taken.
        if (!HasValidKey(context, configuration))
            return Results.Unauthorized();

        string body;
        using (var reader = new StreamReader(context.Request.Body, Encoding.UTF8))
            body = await reader.ReadToEndAsync();

        var item = mapper.FromJson(body);
        if (item is null)
            return Results.BadRequest();   // not JSON, or missing something an item needs

        lock (store)
        {
            try
            {
                store.Add(item);
            }
            catch (ArgumentException)      // the store's own rule: that Id is taken
            {
                return Results.Conflict();
            }
        }

        var location = $"{ApiConventions.ItemsRoute}/{Uri.EscapeDataString(item.Id)}";
        return new JsonTextResult(mapper.ToJson(item), StatusCodes.Status201Created, location);
    }

    private static IResult Delete(string id, HttpContext context, IItemStore store, IConfiguration configuration)
    {
        if (!HasValidKey(context, configuration))
            return Results.Unauthorized();

        bool removed;
        lock (store)
        {
            removed = store.Remove(id);
        }

        return removed ? Results.NoContent() : Results.NotFound();
    }

    // The key

    /// <summary>
    /// True only when a key is configured and the request carries exactly that key.
    /// No key configured means nothing can be changed: a server that lost its key locks up, not open.
    /// </summary>
    private static bool HasValidKey(HttpContext context, IConfiguration configuration)
    {
        var expected = configuration[ApiConventions.ApiKeySetting];
        if (string.IsNullOrWhiteSpace(expected))
            return false;

        var supplied = context.Request.Headers[ApiConventions.ApiKeyHeader].ToString();

        // A fixed-time comparison: how long it takes must not hint at how many characters were right.
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(supplied), Encoding.UTF8.GetBytes(expected));
    }

    // Sending JSON that is already text

    /// <summary>
    /// The mapper already produced JSON text, so it is written as it is: running it through the JSON
    /// serializer again would turn it into a quoted string. Optionally sets the Location header.
    /// </summary>
    private sealed class JsonTextResult(string json, int statusCode, string? location = null) : IResult
    {
        public async Task ExecuteAsync(HttpContext httpContext)
        {
            httpContext.Response.StatusCode = statusCode;
            httpContext.Response.ContentType = "application/json; charset=utf-8";
            if (location is not null)
                httpContext.Response.Headers.Location = location;

            await httpContext.Response.WriteAsync(json);
        }
    }
}