using Microsoft.EntityFrameworkCore;
using EmployeeLeaveManagement.Services.Hubs;
using EmployeeLeaveManagement.Repository;
using EmployeeLeaveManagement.Services;
using EmployeeLeaveManagement.Services.Factories;

var builder = WebApplication.CreateBuilder(args);

// API Controllers instead of Views
builder.Services.AddControllers();
builder.Services.AddSignalR();

// SWAGGER SETUP: These two lines generate the documentation
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IEmployeeService, EmployeeService>();
builder.Services.AddScoped<IVacationStrategyFactory, VacationStrategyFactory>();
builder.Services.AddScoped<IVacationRequestService, VacationRequestService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<AppDbContext>();
        var env = services.GetRequiredService<IWebHostEnvironment>();
        await context.Database.MigrateAsync();
        var seedFolder = Path.Combine(env.ContentRootPath, "SeedData");
        await DataSeeder.SeedAsync(context, seedFolder);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while migrating or seeding the database.");
    }
}

// SWAGGER SETUP: Enable the interactive UI when running locally
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthorization();

// Map real-time SignalR Hub
app.MapHub<VacationHub>("/vacationHub");

// Map API Controllers
app.MapControllers(); 

app.Run();
