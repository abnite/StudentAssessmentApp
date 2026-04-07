using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Project_Articles.ApplicationClass;
using StudentAssessmentApp.Data;
using StudentAssessmentApp.Interfaces;
using StudentAssessmentApp.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

// ── Data Protection ────────────────────────────────────────────────────────
// Keys MUST be persisted outside of process memory so that auth cookies remain
// valid across app restarts, redeployments, and IIS app-pool recycles.
// Without this, every restart silently logs out all users in production.
var dpKeysPath = builder.Configuration["DataProtection:KeysPath"]
    ?? Path.Combine(builder.Environment.ContentRootPath, "App_Data", "DataProtection-Keys");
Directory.CreateDirectory(dpKeysPath); // ensure the folder exists at startup

builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(dpKeysPath))
    .SetApplicationName("StudentAssessmentApp")       // stable name prevents cookie invalidation if the IIS site name changes
    .SetDefaultKeyLifetime(TimeSpan.FromDays(90));    // rotate keys every 90 days

// Add services to the container.

builder.Services.AddHttpContextAccessor();
builder.Services.AddDbContext<StudentAssesmentDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("AssessmentDefault")), ServiceLifetime.Scoped);
builder.Services.AddIdentity<ApplicationUser, ApplicationRole>(o =>
{
    o.Password.RequireDigit = true;
    o.Password.RequireNonAlphanumeric = true;
    o.Password.RequireUppercase = true;
    o.Password.RequireLowercase = true;
    o.Password.RequiredLength = 8;
    o.Lockout.MaxFailedAccessAttempts = 6;
    o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(60);
}).AddDefaultTokenProviders().AddEntityFrameworkStores<StudentAssesmentDbContext>();

// Configure session
//builder.Services.AddDistributedMemoryCache();
builder.Services.AddControllersWithViews().AddSessionStateTempDataProvider();
builder.Services.AddDistributedSqlServerCache(options =>
{
    options.ConnectionString = builder.Configuration.GetConnectionString("AssessmentDefault");
    options.SchemaName = "absoftgh_absoftgh";
    options.TableName = "AppCache";
});
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;//.None;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
  
});

builder.Services.Configure<CookiePolicyOptions>(o =>
{
    //o.Cookie.Name = "AssessmentApp";
    o.CheckConsentNeeded = context => true;
    o.MinimumSameSitePolicy = SameSiteMode.Lax;
});
builder.Services.ConfigureApplicationCookie(a =>
{
    a.Cookie.Name = "AssessmentApp";
    a.Cookie.IsEssential = true; 
    a.AccessDeniedPath = "/Error/403";
    a.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    a.LoginPath = "/Account/Login";
    a.LogoutPath = "/Account/Login";
    a.ReturnUrlParameter = CookieAuthenticationDefaults.ReturnUrlParameter;
    a.SlidingExpiration = true;
    a.Cookie.SameSite = SameSiteMode.Lax;
    a.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    a.Cookie.HttpOnly = true;
});
builder.Services.AddScoped<IStudentProgressNoteService, StudentProgressNoteService>();
builder.Services.AddScoped<IAssessmentGroupService, AssessmentGroupService>();
builder.Services.AddScoped<ISkillService, SkillService>();
builder.Services.AddScoped<IInvitationService, InvitationService>();
builder.Services.AddScoped<IStudentAssessmentService, StudentAssessmentService>();
builder.Services.AddScoped<IFeedbackService, FeedbackService>();
builder.Services.AddScoped<IEmailService, SmtpEmailService>();
builder.Services.AddScoped<seed>();
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database_health_check");

// Add services to the container.
//builder.Services.AddControllersWithViews();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var context = services.GetRequiredService<StudentAssesmentDbContext>();
    var seed = services.GetRequiredService<seed>();
    await seed.InsertDBAsync();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    // Development: Show detailed exception page for debugging
    app.UseDeveloperExceptionPage();
   // app.UseExceptionHandler("/Error");
   // app.UseStatusCodePagesWithReExecute("/Error/{0}");
}
else
{
    // Production: Use custom error pages
    app.UseExceptionHandler("/Error");
    app.UseStatusCodePagesWithReExecute("/Error/{0}");
    
    app.Use(async (context, next) =>
    {
        try
        {
            await next();
        }
        catch (Exception ex)
        {
            // Log the exception
            var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
            logger.LogError(ex, "An unhandled exception occurred");
            throw;
        }
    });
    
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseCookiePolicy();
app.UseSession();

app.UseRouting();
app.UseAuthentication();
/*
app.Use(async (ctx, next) =>
{
#if DEBUG
    // Only auto-login in Development
    if (!ctx.User?.Identity?.IsAuthenticated ?? true)
    {
        // Avoid auto-login for static files and Identity endpoints if you prefer
        // if (ctx.Request.Path.StartsWithSegments("/css") || ctx.Request.Path.StartsWithSegments("/js")) { }
        using var scope = ctx.RequestServices.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var signInManager = scope.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>();

        // Adjust to however you seeded the admin
        var adminUser = await userManager.FindByNameAsync("admin@admin.com")
                        ?? await userManager.FindByEmailAsync("admin@admin.com");

        if (adminUser != null)
        {
            // Sign in with Identity’s cookie
            await signInManager.SignInAsync(adminUser, isPersistent: false);
        }
    }
#endif
    await next();
});*/
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");

app.MapHealthChecks("/health");
app.Run();