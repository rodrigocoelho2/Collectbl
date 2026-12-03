using Collectbl.WebApi;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCollectbl(builder.Configuration, builder.Environment);

var app = builder.Build();
app.UseCollectbl();
await app.RunAsync();
