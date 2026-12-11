using JobFlow.Web.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobFlow.Web.Controllers;

public sealed class BlogsController(JobFlowDbContext db) : Controller
{
    public async Task<IActionResult> Index() { ViewData["Title"] = "Career advice and news"; ViewData["Description"] = "Ideas, guidance, and updates to help you build your career."; return View(await db.BlogPosts.AsNoTracking().Where(x => x.PublishedAt != null).OrderByDescending(x => x.PublishedAt).ToListAsync()); }
    public async Task<IActionResult> Details(string slug)
    {
        var post = await db.BlogPosts.AsNoTracking().FirstOrDefaultAsync(x => x.Slug == slug && x.PublishedAt != null);
        if (post is null) return NotFound();
        ViewData["Title"] = post.Title; ViewData["Description"] = post.Excerpt; ViewData["Image"] = post.CoverImage; ViewData["OgType"] = "article";
        return View(post);
    }
}
