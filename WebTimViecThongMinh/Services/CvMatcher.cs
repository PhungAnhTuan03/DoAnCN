using System.Text;
using System.Text.RegularExpressions;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace WebTimViecThongMinh.Services;

public record SkillMatch(int Score, string[] Found, string[] Missing);

public static class CvMatcher
{
    public static bool TryRead(IFormFile file, bool extract, out string text)
    {
        text = "";
        if (file.Length is <= 0 or > 10 * 1024 * 1024 ||
            !Path.GetExtension(file.FileName).Equals(".pdf", StringComparison.OrdinalIgnoreCase)) return false;
        try
        {
            using var stream = file.OpenReadStream();
            using var reader = PdfDocument.Open(stream);
            if (reader.NumberOfPages <= 0) return false;
            if (extract)
            {
                var buffer = new StringBuilder();
                for (int i = 1; i <= Math.Min(10, reader.NumberOfPages) && buffer.Length < 100000; i++)
                    buffer.AppendLine(ContentOrderTextExtractor.GetText(reader.GetPage(i)));
                text = buffer.ToString();
            }
            return true;
        }
        catch (Exception e) when (e is not OutOfMemoryException) { return false; }
    }

    private static string Normalize(string value) =>
        Regex.Replace(value.Normalize().ToLowerInvariant(), @"\s+", " ").Trim();

    private static IEnumerable<string> Skills(string? value) =>
        (value ?? "").Split([',', ';', '\n', '\r', '•', '|'], StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim().TrimStart('-', ' ', '*')).Where(s => s.Length is > 0 and <= 90)
            .DistinctBy(Normalize).Take(60);

    // Binary term frequency over the job's own requirements. Repeating keywords cannot raise the score.
    public static SkillMatch? Compare(string text, string? requirements, IEnumerable<string?> corpus)
    {
        var skills = Skills(requirements).ToArray();
        if (skills.Length == 0) return null;
        var docs = corpus.Select(s => Skills(s).Select(Normalize).ToHashSet()).ToList();
        var cv = Normalize(text);
        var found = new List<string>();
        var missing = new List<string>();
        double sum = 0, dot = 0;
        foreach (var skill in skills)
        {
            var key = Normalize(skill);
            var weight = 1 + Math.Log((1.0 + docs.Count) / (1 + docs.Count(d => d.Contains(key))));
            sum += weight * weight;
            var pattern = @"(?<![\p{L}\p{N}])" + Regex.Escape(key) + @"(?![\p{L}\p{N}+#])";
            if (Regex.IsMatch(cv, pattern, RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(250)))
            {
                found.Add(skill);
                dot += weight * weight;
            }
            else missing.Add(skill);
        }
        // Cosine of binary TF-IDF vectors; the CV vector is a subset of the job vector.
        return new SkillMatch((int)Math.Round(100 * Math.Sqrt(dot / sum)), found.ToArray(), missing.ToArray());
    }
}
