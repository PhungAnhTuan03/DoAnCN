using Microsoft.AspNetCore.Mvc.ModelBinding;
using WebTimViecThongMinh.Models;

namespace WebTimViecThongMinh.Services;

internal static class ProfileImage
{
    public static async Task UpdateAsync(ApplicationUser profile, IFormFile? image, ModelStateDictionary state)
    {
        if (image == null || !state.IsValid) return;
        var extension = Path.GetExtension(image.FileName).ToLowerInvariant();
        if (extension is not (".jpg" or ".jpeg" or ".png" or ".gif") ||
            image.Length is <= 0 or > 5 * 1024 * 1024)
        {
            state.AddModelError(nameof(profile.image_url), "Chọn ảnh JPG, PNG hoặc GIF tối đa 5 MB.");
            return;
        }

        var fileName = Guid.NewGuid().ToString("N") + extension;
        try
        {
            Directory.CreateDirectory("wwwroot/img");
            await using (var stream = File.Create(Path.Combine("wwwroot/img", fileName)))
                await image.CopyToAsync(stream);
            profile.image_url = "/img/" + fileName;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            state.AddModelError(nameof(profile.image_url), "Không lưu được ảnh. Vui lòng thử lại.");
        }
    }
}
