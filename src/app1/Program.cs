using Microsoft.EntityFrameworkCore;
using EmployeeLeaveManagement.Services.Hubs;
using EmployeeLeaveManagement.Repository;
using EmployeeLeaveManagement.Services;
using EmployeeLeaveManagement.Services.Factories;
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddSignalR();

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

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapHub<VacationHub>("/vacationHub");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
