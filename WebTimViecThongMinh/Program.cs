using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;
using WebTimViecThongMinh.Areas.Identity.Pages.Account;
using WebTimViecThongMinh.Data;
using WebTimViecThongMinh.Models;
using WebTimViecThongMinh.Repositories;
using WebTimViecThongMinh.Services.Vnpay;
using WebTimViecThongMinh.Services;

var builder = WebApplication.CreateBuilder(args);

// Local fallback outside the web project for debuggers without access to User Secrets.
if (builder.Environment.IsDevelopment() &&
    string.IsNullOrWhiteSpace(builder.Configuration["Vnpay:TmnCode"]) &&
    string.IsNullOrWhiteSpace(builder.Configuration["Vnpay:HashSecret"]))
{
    var path = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, "..", "obj", "vnpay.local.json"));
    if (File.Exists(path))
    {
        var local = new ConfigurationBuilder().AddJsonFile(path).Build();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Vnpay:TmnCode"] = local["Vnpay:TmnCode"],
            ["Vnpay:HashSecret"] = local["Vnpay:HashSecret"]
        });
    }
}

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));



builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{

})
    .AddDefaultUI()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();


builder.Services.AddSingleton<SearchMetadata>();
builder.Services.AddSignalR();
builder.Services.AddScoped<HiringUpdates>();
builder.Services.AddScoped<ILocationRepository, EFLocationRepository>();
builder.Services.AddScoped<IExperienceRepository, EFExperienceRepository>();
builder.Services.AddScoped<IMajorRepository, EFMajorRepository>();
builder.Services.AddScoped<IPostJobRepository, EFPostJobRepository>();
builder.Services.AddScoped<IApplyJobRepository, EFApply_job>();
builder.Services.AddSingleton<WebTimViecThongMinh.Services.CvStorage>();
builder.Services.AddScoped<IUniversity, EFUniversityRepository>();
builder.Services.AddScoped<IEducationRepository, EFEducationRepository>();
builder.Services.AddScoped<IUserRepository, EFUserRepository>();
builder.Services.AddScoped<IVnPayRepository, EFVnPayRepository>();
//Vnpay
builder.Services.AddScoped<IVnPayService, VnPayService>();
builder.Services.AddSingleton<PaymentUi>();
builder.Services.AddHttpClient<SandboxQuery>(client => client.Timeout = TimeSpan.FromSeconds(10))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });

// Kiểm tra lại dấu bảo mật để phiên cũ hết hiệu lực ngay khi quản trị viên khóa tài khoản.
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.Zero);

builder.Services.ConfigureApplicationCookie(options => {
    options.LoginPath = $"/Identity/Account/Login";
    options.LogoutPath = $"/Identity/Account/Logout";
    options.AccessDeniedPath = $"/Identity/Account/AccessDenied";
});


builder.Services.AddControllers();
builder.Services.AddRazorPages();


builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 104857600; // Set the max file size (100 MB in this case)
});



//Cau hình session
var app = builder.Build();

if (app.Services.GetRequiredService<PaymentUi>().Enabled &&
    string.IsNullOrWhiteSpace(app.Configuration["Vnpay:HashSecret"]))
    app.Logger.LogWarning("VNPay is disabled. Configure Vnpay:HashSecret for {Environment}.", app.Environment.EnvironmentName);

await using (var scope = app.Services.CreateAsyncScope())
{
    await DatabaseInitializer.InitializeAsync(scope.ServiceProvider);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// Local HTTP-only launches have no HTTPS destination.
if (!app.Environment.IsDevelopment() ||
    !string.IsNullOrWhiteSpace(app.Configuration["HTTPS_PORT"]) ||
    !string.IsNullOrWhiteSpace(app.Configuration["HTTPS_PORTS"]) ||
    app.Configuration["urls"]?.Split(';', StringSplitOptions.TrimEntries)
        .Any(url => url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) == true)
{
    app.UseHttpsRedirection();
}
// Old CVs are served only through the application ownership check.
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/cv", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }
    await next();
});
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        const int durationInSeconds = 60 * 60 * 24 * 30;
        ctx.Context.Response.Headers[HeaderNames.CacheControl] =
            $"public,max-age={durationInSeconds}";
    }
});

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "Admin",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");


app.MapControllerRoute(
    name: "Company",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "User",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");


app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");


app.MapHub<HiringHub>("/hiring-hub");
app.MapRazorPages();

app.Run();
