using JobFlow.Web.Data;
using JobFlow.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobFlow.Web.Controllers;

public sealed class JobsController(JobFlowDbContext db, IWebHostEnvironment environment) : Controller
{
    public async Task<IActionResult> Index(string? q, string? location)
    {
        var query = db.Jobs.AsNoTracking().Where(x => x.IsActive);
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(x => x.Title.Contains(q) || (x.Department != null && x.Department.Contains(q)) || x.RequiredSkills.Contains(q));
        if (!string.IsNullOrWhiteSpace(location)) query = query.Where(x => x.Location.Contains(location));
        ViewBag.Query = q; ViewBag.Location = location;
        ViewData["Title"] = "Open positions"; ViewData["Description"] = "Browse open jobs and find your next career opportunity.";
        return View(await query.OrderByDescending(x => x.CreatedAt).ToListAsync());
    }

    public async Task<IActionResult> Details(Guid id)
    {
        var job = await db.Jobs.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && x.IsActive);
        if (job is null) return NotFound();
        ViewData["Title"] = $"{job.Title} in {job.Location}";
        ViewData["Description"] = string.Join(' ', job.JobSummary.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(28));
        return View(job);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Apply(JobApplicationInput input)
    {
        var job = await db.Jobs.FirstOrDefaultAsync(x => x.Id == input.JobId && x.IsActive);
        if (job is null) return NotFound();
        if (input.Resume is null || input.Resume.Length < 5 || input.Resume.Length > 10 * 1024 * 1024 || !Path.GetExtension(input.Resume.FileName).Equals(".pdf", StringComparison.OrdinalIgnoreCase))
            ModelState.AddModelError(nameof(input.Resume), "Please upload a PDF resume no larger than 10 MB.");
        if (!ModelState.IsValid) { ViewData["Title"] = $"{job.Title} in {job.Location}"; ViewBag.Application = input; return View("Details", job); }

        var header = new byte[5]; await using (var inputStream = input.Resume!.OpenReadStream()) await inputStream.ReadExactlyAsync(header);
        if (!header.AsSpan().SequenceEqual("%PDF-"u8)) { ModelState.AddModelError(nameof(input.Resume), "The uploaded file is not a valid PDF."); ViewData["Title"] = job.Title; ViewBag.Application = input; return View("Details", job); }
        var folder = Path.Combine(environment.ContentRootPath, "uploads", "resumes"); Directory.CreateDirectory(folder);
        var name = $"{Guid.NewGuid():N}.pdf";
        await using (var output = System.IO.File.Create(Path.Combine(folder, name))) await input.Resume.CopyToAsync(output);
        db.Applications.Add(new JobApplication { JobId = job.Id, FirstName = input.FirstName.Trim(), LastName = input.LastName.Trim(), Email = input.Email.Trim(), PhoneNumber = input.PhoneNumber, LinkedInUrl = input.LinkedInUrl, ResumeFileName = name });
        await db.SaveChangesAsync();
        TempData["ApplicationSubmitted"] = "Your application has been submitted. Thank you for applying.";
        return RedirectToAction(nameof(Details), new { id = job.Id });
    }
}
