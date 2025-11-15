using RateLimiter.helper;
using RateLimiter.Middleware;
using RateLimiter.Model;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.Configure<AppSettingsModel>(builder.Configuration);
var appSettings = builder.Configuration.Get<AppSettingsModel>();

builder.Services.AddBusinessDependencies(appSettings);

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.UseSqlRateLimiter();    // our middleware

app.MapControllers();

app.Run();
