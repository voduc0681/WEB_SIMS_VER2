using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using SIMS_VER2.Data;
using SIMS_VER2.Services;
using SIMS_VER2.Services.Implementations;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Add DbContext with improved configuration
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") 
    ?? "Server=(localdb)\\mssqllocaldb;Database=SIMS_DB2;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    options.UseSqlServer(connectionString, sqlOptions =>
    {
        sqlOptions.EnableRetryOnFailure(
            maxRetryCount: 3,
            maxRetryDelay: TimeSpan.FromSeconds(30),
            errorNumbersToAdd: null);
    });
    
    // Enable sensitive data logging in development
    if (builder.Environment.IsDevelopment())
    {
        options.EnableSensitiveDataLogging();
        options.EnableDetailedErrors();
    }
});

// Add Authentication
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Auth/Login";
        options.AccessDeniedPath = "/Auth/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
    });

// Add Authorization
builder.Services.AddAuthorization();

// Register Services
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IStudentService, StudentService>();
builder.Services.AddScoped<ICourseService, CourseService>();
builder.Services.AddScoped<ICourseOfferingService, CourseOfferingService>();
builder.Services.AddScoped<IEnrollmentService, EnrollmentService>();
builder.Services.AddScoped<IClassService, ClassService>();
builder.Services.AddScoped<IClassCourseService, ClassCourseService>();
builder.Services.AddScoped<IClassEnrollmentService, ClassEnrollmentService>();
builder.Services.AddScoped<ICourseGradeService, CourseGradeService>();

var app = builder.Build();

// Initialize database and seed data if needed
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        var logger = services.GetRequiredService<ILogger<Program>>();
        
        // Test database connection
        logger.LogInformation("Testing database connection...");
        logger.LogInformation("Connection String: {ConnectionString}", connectionString);
        
        try
        {
            // Try to connect to database
            if (context.Database.CanConnect())
            {
                logger.LogInformation("✓ Database connection successful!");
                
                // Initialize database with seed data if empty
                await DbInitializer.InitializeAsync(context);
                logger.LogInformation("✓ Database initialization completed.");
            }
            else
            {
                logger.LogWarning("⚠ Cannot connect to database. Attempting to create database...");
                await context.Database.EnsureCreatedAsync();
                logger.LogInformation("✓ Database created successfully!");
                await DbInitializer.InitializeAsync(context);
                logger.LogInformation("✓ Database seeded with initial data.");
            }
        }
        catch (Microsoft.Data.SqlClient.SqlException sqlEx)
        {
            logger.LogError(sqlEx, "✗ SQL Server connection error:");
            logger.LogError("Error Number: {Number}", sqlEx.Number);
            logger.LogError("Error Message: {Message}", sqlEx.Message);
            throw;
        }
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while connecting to the database.");
        logger.LogError("Connection String: {ConnectionString}", connectionString);
        logger.LogError("Please ensure:");
        logger.LogError("1. SQL Server is running");
        logger.LogError("2. Database server name is correct");
        logger.LogError("3. Database 'SIMS_DB2' exists or can be created");
        logger.LogError("4. You have proper permissions");
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Map API routes for debug controller
app.MapControllers();

app.Run();
