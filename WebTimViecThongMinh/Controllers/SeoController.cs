using System.Xml.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebTimViecThongMinh.Data;
using WebTimViecThongMinh.Services;

namespace WebTimViecThongMinh.Controllers;

public sealed class SeoController(ApplicationDbContext db, SearchMetadata seo) : Controller
{
    [HttpGet("/robots.txt")]
    public IActionResult Robots() => seo.Origin(Request) is string origin
        ? Content($"User-agent: *\nAllow: /\nSitemap: {origin}/sitemap.xml\n", "text/plain")
        : Content("User-agent: *\nDisallow: /\n", "text/plain");

    [HttpGet("/sitemap.xml")]
    public async Task<IActionResult> Sitemap()
    {
        var origin = seo.Origin(Request);
        if (origin == null) return NotFound();
        var jobs = await db.post_Jobs.AsNoTracking()
            .Where(j => j.is_active == 1 && j.applicationUserId != null && j.applicationUserId != ""
                && (j.apply_date == null || j.apply_date >= DateTime.Today))
            .OrderBy(j => j.Id).Select(j => j.Id).ToListAsync();
        string[] pages = ["/", "/Home/ListJob", "/Home/ListCompany", "/Home/About", "/Home/Contact"];
        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        var xml = new XElement(ns + "urlset", pages.Concat(jobs.Select(id => "/Home/Details/" + id))
            .Select(path => new XElement(ns + "url", new XElement(ns + "loc", origin + path))));
        return Content(xml.ToString(), "application/xml");
    }
}
