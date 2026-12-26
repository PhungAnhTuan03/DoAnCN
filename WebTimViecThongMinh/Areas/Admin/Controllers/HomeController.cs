using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebTimViecThongMinh.Data;
using WebTimViecThongMinh.Models;
using WebTimViecThongMinh.Repositories;
using WebTimViecThongMinh.Services.Vnpay;

namespace WebTimViecThongMinh.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = SD.Role_Admin)]

    public class HomeController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IPostJobRepository _post_job;
        private readonly IApplyJobRepository _apply_job;
        private readonly IUserRepository _userRepository;
        private readonly IEducationRepository _educationRepository;
        private readonly IVnPayRepository _vpnPayRepository;

        public HomeController(IPostJobRepository postJob, UserManager<ApplicationUser> users,
            IApplyJobRepository applications, IUserRepository userRepository,
            IVnPayRepository payments, IEducationRepository educationRepository)
        {
            _post_job = postJob;
            _userManager = users;
            _apply_job = applications;
            _userRepository = userRepository;
            _educationRepository = educationRepository;
            _vpnPayRepository = payments;
        }

        public async Task<IActionResult> Index([FromServices] PaymentUi paymentUi)
        {
            var find_admin = await _userManager.GetUserAsync(User);
            var souser = await _userRepository.CountUsersAsync();
            var soNhaTuyenDung = await _userRepository.CountUsersInRoleNTDAsync();
            var soUngVien = await _userRepository.CountUsersInRoleUVAsync();
            var soBaiTuyenDUng = await _post_job.CountBaiTuyenDungAsync();
            var soUngTuyen = await _apply_job.CountUngTuyenAsync();
            ViewBag.TotalUsers = souser;
            ViewBag.TotalCompanies = soNhaTuyenDung;
            ViewBag.TotalCandidates = soUngVien;
            ViewBag.TotalJobs = soBaiTuyenDUng;
            ViewBag.TotalApplies = soUngTuyen;
            if (paymentUi.Enabled)
                ViewBag.TotalPayment = await _vpnPayRepository.TotalMoneyByAdmin();
            //Tổng ứng viên nôp cv
            ViewBag.CountAllJobSeekerByIdCompany = await _apply_job.CountAllJobSeekerByIdAdmin();
            //Tổng ứng viên nộp cv chưa được duyệt
            ViewBag.CountAllunapprovedByIdCompany = await _apply_job.CountAllunapprovedByIdAdmin();
            //Tổng số lượng bài đã đăng
            ViewBag.CountPosted = await _post_job.CountAllPostByAdmin();
            if (find_admin == null)
            {
                return NotFound("Chưa đăng nhập");
            }
            return View(find_admin);
        }
        public async Task<IActionResult> ViewPost()
        {
            var post_jobs = _post_job.GetAllAsync();
            return View(await post_jobs);
        }



        // GET: Company/Home/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var post_job = await _post_job.GetByIdAsync(id);
            if (post_job == null)
            {
                return NotFound();
            }

            return View(post_job);
        }

        public async Task<IActionResult> ListUser()
        {
            var listUser = await _userRepository.GetAllAsync();
            return View(listUser);
        }

        public async Task<IActionResult> ListCompany()
        {
            var listUser = await _userRepository.GetAllCompanyAsync();
            return View(listUser);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetActive(string id, string role, bool? active)
        {
            if (string.IsNullOrWhiteSpace(id) || active == null || role is not (SD.Role_User or SD.Role_Company))
                return BadRequest();
            var account = await _userManager.FindByIdAsync(id);
            if (account == null || !await _userManager.IsInRoleAsync(account, role)
                || await _userManager.IsInRoleAsync(account, SD.Role_Admin)) return NotFound();

            account.is_active = active.Value ? 1 : 0;
            var result = await _userManager.UpdateSecurityStampAsync(account);
            if (!result.Succeeded) return Conflict("Không thể cập nhật tài khoản. Vui lòng tải lại trang.");
            return RedirectToAction(role == SD.Role_User ? nameof(ListUser) : nameof(ListCompany));
        }

        public async Task<IActionResult> DetailsUser(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return NotFound();
            var find_user = await _userRepository.GetByIdAsync(id);
            if (find_user != null && await _userManager.IsInRoleAsync(find_user, SD.Role_User))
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
        public async Task<IActionResult> DetailsCompany(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return NotFound();
            var find_user = await _userRepository.GetByIdAsync(id);
            if (find_user != null && await _userManager.IsInRoleAsync(find_user, SD.Role_Company))
            {
                return View(find_user);
            }
            else
            {
                return NotFound();
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            if (await _post_job.GetByIdAsync(id) == null) return NotFound();
            await _post_job.DeleteAsync(id);
            return RedirectToAction(nameof(ViewPost));
        }

        public IActionResult ThongKe() => RedirectToAction(nameof(Index));
    }
}
