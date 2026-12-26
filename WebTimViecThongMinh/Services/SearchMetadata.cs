using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using WebTimViecThongMinh.Models;

namespace WebTimViecThongMinh.Services;

public sealed class SearchMetadata(IConfiguration configuration, IWebHostEnvironment environment)
{
    public string? Origin(HttpRequest request)
    {
        if (Uri.TryCreate(configuration["Seo:BaseUrl"], UriKind.Absolute, out var uri) &&
            uri.Scheme == "https" && uri.UserInfo.Length == 0)
            return uri.GetLeftPart(UriPartial.Authority);
        return environment.IsDevelopment() && request.Host.Host is "localhost" or "127.0.0.1" or "::1"
            ? $"{request.Scheme}://{request.Host}" : null;
    }

    private sealed class SchemaNaming : JsonNamingPolicy
    {
        public override string ConvertName(string name) => name is "context" or "type" ? "@" + name : name;
    }

    private static readonly JsonSerializerOptions Options = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNamingPolicy = new SchemaNaming()
    };

    public string? JobJson(PostJob job, string url)
    {
        var company = job.applicationUser?.company_name;
        var city = job.job_Location?.province_name;
        if (!job.AcceptsApplications || job.create_at == null || string.IsNullOrWhiteSpace(company) ||
            string.IsNullOrWhiteSpace(job.job_name) || string.IsNullOrWhiteSpace(city) ||
            string.IsNullOrWhiteSpace(job.job_description) ||
            (!environment.IsDevelopment() && !configuration.GetValue<bool>("Seo:PublishJobPosting"))) return null;

        var description = string.Concat(new[] { job.job_description, job.required_skill, job.benefit }
            .Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => $"<p>{WebUtility.HtmlEncode(t)}</p>"));
        return JsonSerializer.Serialize(new
        {
            @context = "https://schema.org", @type = "JobPosting", url,
            title = job.job_name, description, datePosted = job.create_at.Value.ToString("yyyy-MM-dd"),
            validThrough = job.apply_date?.ToString("yyyy-MM-dd'T'23:59:59'+07:00'"),
            hiringOrganization = new { @type = "Organization", name = company },
            jobLocation = new { @type = "Place", address = new { @type = "PostalAddress", addressLocality = city, addressCountry = "VN" } },
            employmentType = job.employmentType switch {
                "Intern" => "INTERN", "Full-Time" => "FULL_TIME", "Part-Time" => "PART_TIME", _ => null }
        }, Options);
    }
}
