using JobFlow.Web.Data;
using JobFlow.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<JobFlowDbContext>(options => options.UseSqlServer(builder.Configuration.GetConnectionString("JobFlow")));
builder.Services.AddScoped<IPasswordHasher<AdminUser>, PasswordHasher<AdminUser>>();
builder.Services.AddAuthentication("JobFlow.Admin").AddCookie("JobFlow.Admin", options => {
    options.Cookie.Name = "JobFlow.Admin"; options.Cookie.HttpOnly = true; options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    options.LoginPath = "/admin/login"; options.AccessDeniedPath = "/admin/login"; options.ExpireTimeSpan = TimeSpan.FromHours(8); options.SlidingExpiration = true;
});
builder.Services.AddAuthorization();

var app = builder.Build();
if (!app.Environment.IsDevelopment()) { app.UseExceptionHandler("/Home/Error"); app.UseHsts(); }
app.UseHttpsRedirection(); app.UseStaticFiles(); app.UseRouting(); app.UseAuthentication(); app.UseAuthorization();
app.MapControllerRoute(name: "jobs-detail", pattern: "jobs/{id:guid}", defaults: new { controller = "Jobs", action = "Details" });
app.MapControllerRoute(name: "blog-detail", pattern: "blogs/{slug}", defaults: new { controller = "Blogs", action = "Details" });
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");

await using (var scope = app.Services.CreateAsyncScope()) {
    var db = scope.ServiceProvider.GetRequiredService<JobFlowDbContext>();
    await db.Database.EnsureCreatedAsync();
    var email = app.Configuration["Admin:Email"] ?? Environment.GetEnvironmentVariable("ADMIN_EMAIL");
    var password = app.Configuration["Admin:Password"] ?? Environment.GetEnvironmentVariable("ADMIN_PASSWORD");
    if (!string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(password) && !await db.Admins.AnyAsync(x => x.Email == email.Trim().ToLowerInvariant())) {
        var admin = new AdminUser { Email = email.Trim().ToLowerInvariant(), Name = "Administrator" };
        admin.PasswordHash = scope.ServiceProvider.GetRequiredService<IPasswordHasher<AdminUser>>().HashPassword(admin, password);
        db.Admins.Add(admin); await db.SaveChangesAsync();
    }
}
app.Run();
