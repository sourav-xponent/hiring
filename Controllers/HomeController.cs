using System.Diagnostics;
using System.Xml.Linq;
using JobFlow.Web.Data;
using JobFlow.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobFlow.Web.Controllers;

public sealed class HomeController(JobFlowDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Find work that moves you forward";
        ViewData["Description"] = "Explore open jobs, discover career advice, and find a role that fits your goals.";
        ViewBag.Jobs = await db.Jobs.AsNoTracking().Where(x => x.IsActive).OrderByDescending(x => x.CreatedAt).Take(6).ToListAsync();
        ViewBag.Blogs = await db.BlogPosts.AsNoTracking().Where(x => x.PublishedAt != null).OrderByDescending(x => x.PublishedAt).Take(3).ToListAsync();
        return View();
    }

    [Route("sitemap.xml")]
    public async Task<IActionResult> Sitemap()
    {
        var origin = $"{Request.Scheme}://{Request.Host}";
        var jobs = await db.Jobs.AsNoTracking().Where(x => x.IsActive).Select(x => x.Id).ToListAsync();
        var blogs = await db.BlogPosts.AsNoTracking().Where(x => x.PublishedAt != null).Select(x => x.Slug).ToListAsync();
        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        var urls = new List<string> { "", "/jobs", "/blogs" }.Concat(jobs.Select(x => $"/jobs/{x}")).Concat(blogs.Select(x => $"/blogs/{x}"));
        var xml = new XDocument(new XElement(ns + "urlset", urls.Select(path => new XElement(ns + "url", new XElement(ns + "loc", origin + path)))));
        return Content(xml.ToString(), "application/xml");
    }

    [Route("robots.txt")]
    public IActionResult Robots() => Content("User-agent: *\nAllow: /\nDisallow: /admin\nSitemap: " + $"{Request.Scheme}://{Request.Host}/sitemap.xml", "text/plain");

    public IActionResult Error() => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
