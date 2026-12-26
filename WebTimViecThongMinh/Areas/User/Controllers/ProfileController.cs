using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WebTimViecThongMinh.Data;
using WebTimViecThongMinh.Models;
using WebTimViecThongMinh.Services;
using WebTimViecThongMinh.Repositories;

namespace WebTimViecThongMinh.Areas.User.Controllers
{
    [Area("User")]
    [Authorize(Roles = SD.Role_User)]
    public class ProfileController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IEducationRepository _educationRepository;
        private readonly IUniversity _universityRepository;
        private readonly IMajorRepository _majorRepository;
        private readonly ApplicationDbContext _context;
        public ProfileController(UserManager<ApplicationUser> userManager,
            ApplicationDbContext context,
            IUniversity universityRepository,
            IMajorRepository majorRepository,
            IEducationRepository educationRepository)
        {
            _userManager = userManager;
            _context = context;
            _universityRepository = universityRepository;
            _majorRepository = majorRepository;
            _educationRepository = educationRepository;
        }

        public async Task<IActionResult> Index()
        {
            var find_user = await _userManager.GetUserAsync(User);
            if (find_user != null)
            {
                var educations = await _educationRepository.GetByIdUserAsync(find_user.Id);
                ViewBag.Educations = educations;
                return View(find_user);
            }
            else
            {
                return NotFound();
            }

        }
        // GET: Company/Profile/Edit/id_company
        [HttpGet]
        public async Task<IActionResult> UpdateProfile()
        {
            var find_user = await _userManager.GetUserAsync(User);
            var major = await _majorRepository.GetAllAsync();
            var university = await _universityRepository.GetAllAsync();
            ViewBag.major = new SelectList(major, "Id", "major_name");
            ViewBag.university = new SelectList(university, "Id", "university_name");

            return View(find_user);
        }
        [HttpGet]
        public Task<IActionResult> AddEducation() => EducationForm(new Education());

        private async Task<IActionResult> EducationForm(Education education)
        {
            ViewBag.Majors = new SelectList(await _majorRepository.GetAllAsync(), "Id", "major_name");
            ViewBag.Universities = new SelectList(await _universityRepository.GetAllAsync(), "Id", "university_name");
            return View(education);
        }

        [HttpGet]
        public async Task<IActionResult> UpdateEducation(int id)
        {
            var education = await _context.educations.FindAsync(id);
            if (education == null || education.applicationUserId != _userManager.GetUserId(User))
                return NotFound();
            return await EducationForm(education);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(string id, [Bind("fullname,mobile_no,introduce_yourself,address,poisition_user")] ApplicationUser input, IFormFile? image_url)
        {
            var profile = await _userManager.GetUserAsync(User);
            if (profile == null || id != profile.Id) return NotFound();

            await ProfileImage.UpdateAsync(profile, image_url, ModelState);
            if (!ModelState.IsValid) return View(profile);

            profile.fullname = input.fullname;
            profile.mobile_no = input.mobile_no;
            profile.introduce_yourself = input.introduce_yourself;
            profile.address = input.address;
            profile.poisition_user = input.poisition_user;
            profile.update_at = DateTime.Now;
            var result = await _userManager.UpdateAsync(profile);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors) ModelState.AddModelError("", error.Description);
                return View(profile);
            }
            return RedirectToAction(nameof(Index));
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateEducation(int id, [Bind("gpa,start_date,end_date,universityId,MajorId")] Education input)
        {
            var education = await _context.educations.FindAsync(id);
            if (education == null || education.applicationUserId != _userManager.GetUserId(User))
                return NotFound();
            input.Id = id;
            if (!await ValidateEducationAsync(input)) return await EducationForm(input);

            education.gpa = input.gpa;
            education.start_date = input.start_date;
            education.end_date = input.end_date;
            education.universityId = input.universityId;
            education.MajorId = input.MajorId;
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddEducation([Bind("gpa,start_date,end_date,universityId,MajorId")] Education input)
        {
            if (!await ValidateEducationAsync(input)) return await EducationForm(input);
            input.applicationUserId = _userManager.GetUserId(User);
            await _educationRepository.AddAsync(input);
            return RedirectToAction(nameof(Index));
        }

        private async Task<bool> ValidateEducationAsync(Education input)
        {
            if (input.universityId == null || await _context.universities.FindAsync(input.universityId) == null)
                ModelState.AddModelError(nameof(input.universityId), "Vui lòng chọn trường.");
            if (input.MajorId == null || await _context.majors.FindAsync(input.MajorId) == null)
                ModelState.AddModelError(nameof(input.MajorId), "Vui lòng chọn chuyên ngành.");
            if (input.start_date > input.end_date)
                ModelState.AddModelError(nameof(input.end_date), "Ngày kết thúc phải từ ngày bắt đầu trở đi.");
            return ModelState.IsValid;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteEducation(int id)
        {
            var education = await _context.educations.FindAsync(id);
            if (education == null || education.applicationUserId != _userManager.GetUserId(User))
                return NotFound();
            _context.educations.Remove(education);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

    }
}
