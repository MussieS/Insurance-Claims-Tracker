using System.Text.Json.Serialization;
using ClaimsService.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();
builder.Services.AddDbContext<ClaimsDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("ClaimsDatabase")));
builder.Services.AddHttpClient("PolicyService", client =>
{
    var policyServiceUrl = builder.Configuration["PolicyService:BaseUrl"]
        ?? throw new InvalidOperationException("PolicyService:BaseUrl must be configured.");

    client.BaseAddress = new Uri(policyServiceUrl);
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var database = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();
    await database.Database.EnsureCreatedAsync();
}

app.Run();
