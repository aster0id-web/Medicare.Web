global using MediCare.Data;
global using MediCare.Data.Entities;
using MediCare.Services;
using MediCare.Data.Repositories;
using MediCare.Data.UnitOfWork;
using MediCare.Web;
using MediCare.Web.Hubs;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

var builder = WebApplication.CreateBuilder(args);

// 1. Configure the Database Connection
builder.Services.AddDbContext<MediCareDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
           .ConfigureWarnings(warnings => warnings.Ignore(RelationalEventId.PendingModelChangesWarning)));

// 2. Configure Identity (Using ApplicationUser and IdentityRole as designed)
builder.Services.AddDefaultIdentity<ApplicationUser>(options => options.SignIn.RequireConfirmedAccount = false)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<MediCareDbContext>();

// Add services to the container.
builder.Services.AddScoped<IDoctorService, DoctorService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddScoped<IMedicalRecordService, MedicalRecordService>();
builder.Services.AddScoped<IRegistrationService, RegistrationService>();
builder.Services.AddHttpClient<IAiAssistantService, AiAssistantService>();
builder.Services.AddAntiforgery(options => options.HeaderName = "RequestVerificationToken");
builder.Services.AddControllersWithViews();
builder.Services.AddSignalR();

    // Register Repository and Unit of Work
    builder.Services.AddScoped(typeof(MediCare.Data.Repositories.IGenericRepository<>), typeof(MediCare.Data.Repositories.GenericRepository<>));
    builder.Services.AddScoped<MediCare.Data.UnitOfWork.IUnitOfWork, MediCare.Data.UnitOfWork.UnitOfWork>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();
app.MapHub<NotificationHub>("/notificationHub");

// 3. Map the Identity UI pages (Login/Register)
app.MapRazorPages();

// Execute Database Migrations & Seeder
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var dbContext = services.GetRequiredService<MediCareDbContext>();
    await dbContext.Database.MigrateAsync();
    await MediCare.Web.DbSeeder.SeedAsync(services);
}


app.Run(); // This MUST be the absolute last line in the file