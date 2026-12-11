using System.Security.Claims;
using System.Text;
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
    public async Task<IActionResult> CreateJob(Job job)
    {
        job.JobSummary = RichTextContent.Sanitize(job.JobSummary);
        job.AboutCompany = RichTextContent.SanitizeOptional(job.AboutCompany);
        if (!RichTextContent.HasText(job.JobSummary)) ModelState.AddModelError(nameof(job.JobSummary), "Enter a job summary.");
        if (!ModelState.IsValid) { ViewData["IsEdit"] = false; return View("JobForm", job); }

        job.CreatedAt = job.UpdatedAt = DateTime.UtcNow;
        db.Jobs.Add(job);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Jobs));
    }
    [Authorize, HttpGet("jobs/{id:guid}/edit")]
    public async Task<IActionResult> EditJob(Guid id) { var job = await db.Jobs.FindAsync(id); ViewData["IsEdit"] = true; return job is null ? NotFound() : View("JobForm", job); }
    [Authorize, HttpPost("jobs/{id:guid}/edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EditJob(Guid id, Job input)
    {
        if (id != input.Id) return BadRequest();
        var job = await db.Jobs.FindAsync(id);
        if (job is null) return NotFound();

        input.JobSummary = RichTextContent.Sanitize(input.JobSummary);
        input.AboutCompany = RichTextContent.SanitizeOptional(input.AboutCompany);
        if (!RichTextContent.HasText(input.JobSummary)) ModelState.AddModelError(nameof(input.JobSummary), "Enter a job summary.");
        if (!ModelState.IsValid) { ViewData["IsEdit"] = true; return View("JobForm", input); }

        var createdAt = job.CreatedAt;
        db.Entry(job).CurrentValues.SetValues(input);
        job.CreatedAt = createdAt;
        job.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Jobs));
    }
    [Authorize, HttpPost("jobs/{id:guid}/delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteJob(Guid id) { var job = await db.Jobs.FindAsync(id); if (job is not null) { db.Jobs.Remove(job); await db.SaveChangesAsync(); } return RedirectToAction(nameof(Jobs)); }

    [Authorize, HttpGet("blogs")]
    public async Task<IActionResult> Blogs() => View(await db.BlogPosts.OrderByDescending(x => x.CreatedAt).ToListAsync());
    [Authorize, HttpGet("blogs/create")]
    public IActionResult CreateBlog() { ViewData["IsEdit"] = false; ViewData["PublishChecked"] = true; return View("BlogForm", new BlogPost()); }
    [Authorize, HttpPost("blogs/create"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateBlog(BlogPost post, IFormFile? coverUpload, bool isPublished)
    {
        ViewData["PublishChecked"] = isPublished;
        post.Content = RichTextContent.Sanitize(post.Content);
        post.CoverImage = null;
        post.Slug = Slug(string.IsNullOrWhiteSpace(post.Slug) ? post.Title : post.Slug);
        ModelState.Remove(nameof(post.Slug));
        if (!RichTextContent.HasText(post.Content)) ModelState.AddModelError(nameof(post.Content), "Enter article content.");
        var duplicateSlug = await db.BlogPosts.AnyAsync(x => x.Slug == post.Slug);
        if (!ModelState.IsValid || duplicateSlug)
        {
            ViewData["IsEdit"] = false;
            if (duplicateSlug) ModelState.AddModelError(nameof(post.Slug), "That URL slug is already in use.");
            return View("BlogForm", post);
        }

        var upload = await SaveBlogCoverAsync(coverUpload);
        if (upload.Error is not null)
        {
            ModelState.AddModelError("coverUpload", upload.Error);
            ViewData["IsEdit"] = false;
            return View("BlogForm", post);
        }

        post.CoverImage = upload.Url;
        post.CreatedAt = post.UpdatedAt = DateTime.UtcNow;
        post.PublishedAt = isPublished ? DateTime.UtcNow : null;
        db.BlogPosts.Add(post);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Blogs));
    }
    [Authorize, HttpGet("blogs/{id:guid}/edit")]
    public async Task<IActionResult> EditBlog(Guid id) { var post = await db.BlogPosts.FindAsync(id); ViewData["IsEdit"] = true; if (post is not null) ViewData["PublishChecked"] = post.PublishedAt is not null; return post is null ? NotFound() : View("BlogForm", post); }
    [Authorize, HttpPost("blogs/{id:guid}/edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EditBlog(Guid id, BlogPost input, IFormFile? coverUpload, bool removeCover, bool isPublished)
    {
        ViewData["PublishChecked"] = isPublished;
        if (id != input.Id) return BadRequest();
        var post = await db.BlogPosts.FindAsync(id);
        if (post is null) return NotFound();

        input.Content = RichTextContent.Sanitize(input.Content);
        input.CoverImage = post.CoverImage;
        input.Slug = Slug(string.IsNullOrWhiteSpace(input.Slug) ? input.Title : input.Slug);
        ModelState.Remove(nameof(input.Slug));
        if (!RichTextContent.HasText(input.Content)) ModelState.AddModelError(nameof(input.Content), "Enter article content.");
        var duplicateSlug = await db.BlogPosts.AnyAsync(x => x.Slug == input.Slug && x.Id != id);
        if (!ModelState.IsValid || duplicateSlug)
        {
            ViewData["IsEdit"] = true;
            if (duplicateSlug) ModelState.AddModelError(nameof(input.Slug), "That URL slug is already in use.");
            return View("BlogForm", input);
        }

        var upload = await SaveBlogCoverAsync(coverUpload);
        if (upload.Error is not null)
        {
            ModelState.AddModelError("coverUpload", upload.Error);
            ViewData["IsEdit"] = true;
            return View("BlogForm", input);
        }

        var oldCover = post.CoverImage;
        var originalCreated = post.CreatedAt;
        var originalPublished = post.PublishedAt;
        db.Entry(post).CurrentValues.SetValues(input);
        post.CoverImage = upload.Url ?? (removeCover ? null : oldCover);
        post.CreatedAt = originalCreated;
        post.PublishedAt = isPublished ? originalPublished ?? DateTime.UtcNow : null;
        post.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        if (!string.Equals(oldCover, post.CoverImage, StringComparison.Ordinal)) DeleteLocalBlogCover(oldCover);
        return RedirectToAction(nameof(Blogs));
    }
    [Authorize, HttpPost("blogs/{id:guid}/delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteBlog(Guid id) { var post = await db.BlogPosts.FindAsync(id); if (post is not null) { var cover = post.CoverImage; db.BlogPosts.Remove(post); await db.SaveChangesAsync(); DeleteLocalBlogCover(cover); } return RedirectToAction(nameof(Blogs)); }

    [Authorize, HttpGet("applications")]
    public async Task<IActionResult> Applications() => View(await db.Applications.Include(x => x.Job).OrderByDescending(x => x.AppliedAt).ToListAsync());
    [Authorize, HttpGet("applications/{id:guid}/resume")]
    public async Task<IActionResult> Resume(Guid id) { var app = await db.Applications.FindAsync(id); if (app is null) return NotFound(); var path = Path.Combine(environment.ContentRootPath, "uploads", "resumes", app.ResumeFileName); return System.IO.File.Exists(path) ? PhysicalFile(path, "application/pdf", $"resume-{id:N}.pdf") : NotFound(); }
    [Authorize, HttpPost("applications/{id:guid}/delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteApplication(Guid id) { var application = await db.Applications.FindAsync(id); if (application is not null) { var path = Path.Combine(environment.ContentRootPath, "uploads", "resumes", application.ResumeFileName); if (System.IO.File.Exists(path)) System.IO.File.Delete(path); db.Applications.Remove(application); await db.SaveChangesAsync(); } return RedirectToAction(nameof(Applications)); }

    private async Task<(string? Url, string? Error)> SaveBlogCoverAsync(IFormFile? file)
    {
        if (file is null || file.Length == 0) return (null, null);
        if (file.Length > 4 * 1024 * 1024) return (null, "The cover image must be 4 MB or smaller.");

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (extension is not (".jpg" or ".jpeg" or ".png" or ".webp" or ".gif"))
            return (null, "Choose a JPG, PNG, WebP, or GIF image.");

        await using var input = file.OpenReadStream();
        var signature = new byte[12];
        var read = await input.ReadAsync(signature.AsMemory(0, signature.Length));
        var validImage = extension switch
        {
            ".jpg" or ".jpeg" => read >= 3 && signature[0] == 0xff && signature[1] == 0xd8 && signature[2] == 0xff,
            ".png" => read >= 8 && signature.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a }),
            ".webp" => read >= 12 && signature[0] == 'R' && signature[1] == 'I' && signature[2] == 'F' && signature[3] == 'F' && signature[8] == 'W' && signature[9] == 'E' && signature[10] == 'B' && signature[11] == 'P',
            ".gif" => read >= 6 && (Encoding.ASCII.GetString(signature, 0, 6) is "GIF87a" or "GIF89a"),
            _ => false
        };
        if (!validImage) return (null, "The selected file is not a valid image of that type.");
        input.Position = 0;

        var webRoot = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        var uploadDirectory = Path.Combine(webRoot, "uploads", "blog-covers");
        Directory.CreateDirectory(uploadDirectory);
        var fileName = $"{Guid.NewGuid():N}{extension}";
        var destination = Path.Combine(uploadDirectory, fileName);
        await using (var output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
        {
            await input.CopyToAsync(output);
        }

        return ($"/uploads/blog-covers/{fileName}", null);
    }

    private void DeleteLocalBlogCover(string? coverUrl)
    {
        const string prefix = "/uploads/blog-covers/";
        if (string.IsNullOrWhiteSpace(coverUrl) || !coverUrl.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return;
        var webRoot = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        var uploadDirectory = Path.GetFullPath(Path.Combine(webRoot, "uploads", "blog-covers"));
        var fileName = Path.GetFileName(coverUrl);
        if (string.IsNullOrWhiteSpace(fileName)) return;
        var filePath = Path.GetFullPath(Path.Combine(uploadDirectory, fileName));
        if (!filePath.StartsWith(uploadDirectory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return;
        if (System.IO.File.Exists(filePath)) System.IO.File.Delete(filePath);
    }

    private static string Slug(string value) => Regex.Replace(value.Trim().ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
}
