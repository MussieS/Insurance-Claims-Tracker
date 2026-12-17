using Microsoft.EntityFrameworkCore;
using PolicyService.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();
builder.Services.AddDbContext<PolicyDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("PolicyDatabase")));
builder.Services.AddHttpClient("CustomerService", client =>
{
    var customerServiceUrl = builder.Configuration["CustomerService:BaseUrl"]
        ?? throw new InvalidOperationException("CustomerService:BaseUrl must be configured.");

    client.BaseAddress = new Uri(customerServiceUrl);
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
    var database = scope.ServiceProvider.GetRequiredService<PolicyDbContext>();
    await database.Database.EnsureCreatedAsync();
}

app.Run();
