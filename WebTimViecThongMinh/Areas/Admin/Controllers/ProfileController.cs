using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WebTimViecThongMinh.Models;

namespace WebTimViecThongMinh.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = SD.Role_Admin)]
public class ProfileController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn) : Controller
{
    public async Task<IActionResult> Index() => View(await users.GetUserAsync(User));

    [HttpGet]
    public async Task<IActionResult> UpdateProfile() => View(await users.GetUserAsync(User));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProfile(string id, [Bind("fullname,mobile_no,Email")] ApplicationUser input, IFormFile? image_url)
    {
        var admin = await users.GetUserAsync(User);
        if (admin == null || id != admin.Id) return NotFound();
        if (string.IsNullOrWhiteSpace(input.Email) ||
            !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(input.Email))
            ModelState.AddModelError("Email", "Email không hợp lệ.");

        var extension = Path.GetExtension(image_url?.FileName)?.ToLowerInvariant();
        if (image_url != null && (extension is not (".jpg" or ".jpeg" or ".png" or ".gif")
            || image_url.Length is <= 0 or > 5242880))
            ModelState.AddModelError("image_url", "Chọn ảnh JPG, PNG hoặc GIF tối đa 5 MB.");
        if (!ModelState.IsValid) return View(admin);

        if (image_url != null)
        {
            var fileName = Guid.NewGuid().ToString("N") + extension;
            Directory.CreateDirectory("wwwroot/img");
            await using var stream = System.IO.File.Create(Path.Combine("wwwroot/img", fileName));
            await image_url.CopyToAsync(stream);
            admin.image_url = "/img/" + fileName;
        }
        admin.fullname = input.fullname;
        admin.mobile_no = input.mobile_no;
        if (!string.Equals(admin.Email, input.Email, StringComparison.OrdinalIgnoreCase))
            admin.EmailConfirmed = false;
        admin.UserName = admin.Email = input.Email!.Trim();
        admin.update_at = DateTime.Now;
        var result = await users.UpdateAsync(admin);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError("", error.Description);
            return View(admin);
        }
        await signIn.RefreshSignInAsync(admin);
        return RedirectToAction(nameof(Index));
    }
}
