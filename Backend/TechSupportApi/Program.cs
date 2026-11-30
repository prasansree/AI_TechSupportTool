using Microsoft.EntityFrameworkCore;
using Npgsql;
using Pgvector.EntityFrameworkCore;
using TechSupportApi.Data;
using TechSupportApi.Middleware;
using TechSupportApi.Services;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("WarehouseDatabase")
    ?? throw new InvalidOperationException("ConnectionStrings:WarehouseDatabase is required.");
var databasePassword = builder.Configuration["Postgres:Password"];
var connection = new NpgsqlConnectionStringBuilder(connectionString);
if (!string.IsNullOrWhiteSpace(databasePassword))
{
    connection.Password = databasePassword;
}
if (string.IsNullOrWhiteSpace(connection.Password))
{
    throw new InvalidOperationException(
        "Configure Postgres:Password using user secrets or Postgres__Password in the environment.");
}
builder.Services.AddDbContext<WarehouseDbContext>(options =>
    options.UseNpgsql(connection.ConnectionString, postgres => postgres.UseVector()));

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddControllers();
builder.Services.AddScoped<IShuttleService, ShuttleService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddExceptionHandler<DatabaseExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();


var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.MapControllers();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();


app.Run();

