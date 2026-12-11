using System.Security.Claims;
using System.Text.RegularExpressions;
using JobFlow.Web.Data;
using JobFlow.Web.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobFlow.Web.Controllers;

[Route("admin")]
public sealed class AdminController(JobFlowDbContext db, IPasswordHasher<AdminUser> hasher, IWebHostEnvironment environment) : Controller
{
    [AllowAnonymous, HttpGet("login")]
    public IActionResult Login() { ViewData["NoIndex"] = true; return User.Identity?.IsAuthenticated == true ? RedirectToAction(nameof(Index)) : View(); }

    [AllowAnonymous, HttpPost("login"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string email, string password)
    {
        var admin = await db.Admins.SingleOrDefaultAsync(x => x.Email == email.Trim().ToLowerInvariant());
        if (admin is null || hasher.VerifyHashedPassword(admin, admin.PasswordHash, password) == PasswordVerificationResult.Failed) { ViewData["NoIndex"] = true; ModelState.AddModelError("", "Email or password is incorrect."); return View(); }
        var claims = new[] { new Claim(ClaimTypes.NameIdentifier, admin.Id.ToString()), new Claim(ClaimTypes.Name, admin.Name), new Claim(ClaimTypes.Email, admin.Email), new Claim(ClaimTypes.Role, "ADMIN") };
        await HttpContext.SignInAsync("JobFlow.Admin", new ClaimsPrincipal(new ClaimsIdentity(claims, "JobFlow.Admin")));
        return RedirectToAction(nameof(Index));
    }

    [Authorize, HttpPost("logout"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout() { await HttpContext.SignOutAsync("JobFlow.Admin"); return RedirectToAction(nameof(Login)); }

    [Authorize, HttpGet("")]
    public async Task<IActionResult> Index() { ViewBag.JobCount = await db.Jobs.CountAsync(); ViewBag.BlogCount = await db.BlogPosts.CountAsync(); ViewBag.ApplicationCount = await db.Applications.CountAsync(); ViewBag.RecentJobs = await db.Jobs.OrderByDescending(x => x.CreatedAt).Take(5).ToListAsync(); return View(); }

    [Authorize, HttpGet("jobs")]
    public async Task<IActionResult> Jobs() => View(await db.Jobs.OrderByDescending(x => x.CreatedAt).ToListAsync());
    [Authorize, HttpGet("jobs/create")]
    public IActionResult CreateJob() { ViewData["IsEdit"] = false; return View("JobForm", new Job()); }
    [Authorize, HttpPost("jobs/create"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateJob(Job job) { if (!ModelState.IsValid) { ViewData["IsEdit"] = false; return View("JobForm", job); } job.CreatedAt = job.UpdatedAt = DateTime.UtcNow; db.Jobs.Add(job); await db.SaveChangesAsync(); return RedirectToAction(nameof(Jobs)); }
    [Authorize, HttpGet("jobs/{id:guid}/edit")]
    public async Task<IActionResult> EditJob(Guid id) { var job = await db.Jobs.FindAsync(id); ViewData["IsEdit"] = true; return job is null ? NotFound() : View("JobForm", job); }
    [Authorize, HttpPost("jobs/{id:guid}/edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EditJob(Guid id, Job input) { if (id != input.Id) return BadRequest(); if (!ModelState.IsValid) { ViewData["IsEdit"] = true; return View("JobForm", input); } var job = await db.Jobs.FindAsync(id); if (job is null) return NotFound(); var createdAt = job.CreatedAt; db.Entry(job).CurrentValues.SetValues(input); job.CreatedAt = createdAt; job.UpdatedAt = DateTime.UtcNow; await db.SaveChangesAsync(); return RedirectToAction(nameof(Jobs)); }
    [Authorize, HttpPost("jobs/{id:guid}/delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteJob(Guid id) { var job = await db.Jobs.FindAsync(id); if (job is not null) { db.Jobs.Remove(job); await db.SaveChangesAsync(); } return RedirectToAction(nameof(Jobs)); }

    [Authorize, HttpGet("blogs")]
    public async Task<IActionResult> Blogs() => View(await db.BlogPosts.OrderByDescending(x => x.CreatedAt).ToListAsync());
    [Authorize, HttpGet("blogs/create")]
    public IActionResult CreateBlog() { ViewData["IsEdit"] = false; return View("BlogForm", new BlogPost()); }
    [Authorize, HttpPost("blogs/create"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateBlog(BlogPost post, bool isPublished) { post.Slug = Slug(post.Slug.Length == 0 ? post.Title : post.Slug); ModelState.Remove(nameof(post.Slug)); if (!ModelState.IsValid || await db.BlogPosts.AnyAsync(x => x.Slug == post.Slug)) { ViewData["IsEdit"] = false; if (await db.BlogPosts.AnyAsync(x => x.Slug == post.Slug)) ModelState.AddModelError(nameof(post.Slug), "That URL slug is already in use."); return View("BlogForm", post); } post.CreatedAt = post.UpdatedAt = DateTime.UtcNow; post.PublishedAt = isPublished ? DateTime.UtcNow : null; db.BlogPosts.Add(post); await db.SaveChangesAsync(); return RedirectToAction(nameof(Blogs)); }
    [Authorize, HttpGet("blogs/{id:guid}/edit")]
    public async Task<IActionResult> EditBlog(Guid id) { var post = await db.BlogPosts.FindAsync(id); ViewData["IsEdit"] = true; return post is null ? NotFound() : View("BlogForm", post); }
    [Authorize, HttpPost("blogs/{id:guid}/edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EditBlog(Guid id, BlogPost input, bool isPublished) { if (id != input.Id) return BadRequest(); input.Slug = Slug(input.Slug.Length == 0 ? input.Title : input.Slug); ModelState.Remove(nameof(input.Slug)); if (!ModelState.IsValid || await db.BlogPosts.AnyAsync(x => x.Slug == input.Slug && x.Id != id)) { ViewData["IsEdit"] = true; if (await db.BlogPosts.AnyAsync(x => x.Slug == input.Slug && x.Id != id)) ModelState.AddModelError(nameof(input.Slug), "That URL slug is already in use."); return View("BlogForm", input); } var post = await db.BlogPosts.FindAsync(id); if (post is null) return NotFound(); var originalCreated = post.CreatedAt; var originalPublished = post.PublishedAt; db.Entry(post).CurrentValues.SetValues(input); post.CreatedAt = originalCreated; post.PublishedAt = isPublished ? originalPublished ?? DateTime.UtcNow : null; post.UpdatedAt = DateTime.UtcNow; await db.SaveChangesAsync(); return RedirectToAction(nameof(Blogs)); }
    [Authorize, HttpPost("blogs/{id:guid}/delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteBlog(Guid id) { var post = await db.BlogPosts.FindAsync(id); if (post is not null) { db.BlogPosts.Remove(post); await db.SaveChangesAsync(); } return RedirectToAction(nameof(Blogs)); }

    [Authorize, HttpGet("applications")]
    public async Task<IActionResult> Applications() => View(await db.Applications.Include(x => x.Job).OrderByDescending(x => x.AppliedAt).ToListAsync());
    [Authorize, HttpGet("applications/{id:guid}/resume")]
    public async Task<IActionResult> Resume(Guid id) { var app = await db.Applications.FindAsync(id); if (app is null) return NotFound(); var path = Path.Combine(environment.ContentRootPath, "uploads", "resumes", app.ResumeFileName); return System.IO.File.Exists(path) ? PhysicalFile(path, "application/pdf", $"resume-{id:N}.pdf") : NotFound(); }
    [Authorize, HttpPost("applications/{id:guid}/delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteApplication(Guid id) { var application = await db.Applications.FindAsync(id); if (application is not null) { var path = Path.Combine(environment.ContentRootPath, "uploads", "resumes", application.ResumeFileName); if (System.IO.File.Exists(path)) System.IO.File.Delete(path); db.Applications.Remove(application); await db.SaveChangesAsync(); } return RedirectToAction(nameof(Applications)); }

    private static string Slug(string value) => Regex.Replace(value.Trim().ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
}
