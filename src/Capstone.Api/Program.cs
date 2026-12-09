using Capstone.Api;
using Capstone.Core.Model;
using SharpQuest.Contracts;

var builder = WebApplication.CreateBuilder(args);

// The same two calls the tests make: what the tests start is the app you run.
var wiring = new Lab10Wiring();
wiring.AddServices(builder.Services);

var app = builder.Build();

// Start with what the library file holds (the Lab 08 file), if there is one.
var libraryFile = app.Configuration["Capstone:LibraryFile"]
                  ?? Path.Combine(AppContext.BaseDirectory, "library.json");
var store = app.Services.GetRequiredService<IItemStore>();
foreach (var item in await LibraryStorage.LoadAsync(libraryFile))
    store.Add(item);

wiring.MapEndpoints(app);

app.Run();
