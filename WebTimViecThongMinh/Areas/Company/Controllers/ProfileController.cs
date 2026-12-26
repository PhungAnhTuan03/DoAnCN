using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebTimViecThongMinh.Data;
using WebTimViecThongMinh.Models;
using WebTimViecThongMinh.Services;
using WebTimViecThongMinh.Repositories;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace WebTimViecThongMinh.Areas.Company.Controllers
{
    [Area("Company")]
    [Authorize(Roles = SD.Role_Company)]
    public class ProfileController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILocationRepository _locationRepository;
        private readonly ApplicationDbContext _context;
        public ProfileController(UserManager<ApplicationUser> userManager, ILocationRepository locationRepository, ApplicationDbContext context)
        {
            _userManager = userManager;
            _locationRepository = locationRepository;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var find_company = await _userManager.GetUserAsync(User);
            if (find_company != null)
            {
                return View(find_company);
            }
            else
            {
                return NotFound();
            }

        }
        // GET: Company/Profile/Edit/id_company
        public async Task<IActionResult> UpdateProfile()
        {
            var find_company = await _userManager.GetUserAsync(User);
            var locations = await _locationRepository.GetAllAsync();
            ViewBag.Locations = new SelectList(locations, "Id", "province_name");
            return View(find_company);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(string id, [Bind("company_name,address,introduce_company,position_title,mobile_no,fullname,contact_no,Email,website,category")] ApplicationUser input, IFormFile? image_url)
        {
            var profile = await _userManager.GetUserAsync(User);
            if (profile == null || id != profile.Id) return NotFound();

            if (string.IsNullOrWhiteSpace(input.Email) ||
                !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(input.Email))
                ModelState.AddModelError("Email", "Email không hợp lệ.");
            await ProfileImage.UpdateAsync(profile, image_url, ModelState);
            if (!ModelState.IsValid) return View(profile);

            profile.company_name = input.company_name;
            profile.address = input.address;
            profile.introduce_company = input.introduce_company;
            profile.position_title = input.position_title;
            profile.mobile_no = input.mobile_no;
            profile.fullname = input.fullname;
            profile.contact_no = input.contact_no;
            if (!string.Equals(profile.Email, input.Email, StringComparison.OrdinalIgnoreCase))
                profile.EmailConfirmed = false;
            profile.UserName = profile.Email = input.Email!.Trim();
            profile.website = input.website;
            profile.category = input.category;
            profile.update_at = DateTime.Now;
            var result = await _userManager.UpdateAsync(profile);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors) ModelState.AddModelError("", error.Description);
                return View(profile);
            }
            return RedirectToAction(nameof(Index));
        }

    }
}
