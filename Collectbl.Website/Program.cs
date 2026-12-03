using Collectbl.Website;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCollectblWebsite(builder.Configuration);

var app = builder.Build();
app.UseCollectblWebsite();
await app.RunAsync();
