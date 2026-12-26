using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WebTimViecThongMinh.Models.Vnpay;
using WebTimViecThongMinh.Models;
using WebTimViecThongMinh.Repositories;
using WebTimViecThongMinh.Services.Vnpay;

namespace WebTimViecThongMinh.Areas.Company.Controllers
{
    [Area("Company")]
    [Authorize(Roles = SD.Role_Company)]
    [ServiceFilter(typeof(PaymentUi))]
    public class PaymentController : Controller
    {
        private readonly IVnPayService _vnPayService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IVnPayRepository _vnPayRepository;
        public PaymentController(IVnPayService vnPayService, UserManager<ApplicationUser> userManager, IVnPayRepository vnPayRepository)
        {
            _vnPayService = vnPayService;
            _userManager = userManager;
            _vnPayRepository = vnPayRepository;
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreatePaymentUrlVnpay([FromForm] int amount)
        {
            if (!ModelState.IsValid || PostingPackages.PostsFor(amount) == 0)
                return BadRequest("Gói đăng tin không hợp lệ.");
            var company = await _userManager.GetUserAsync(User);
            if (company == null || company.is_active != 1) return Forbid();
            if (!_vnPayService.IsConfigured)
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "VNPay chưa được cấu hình. Vui lòng liên hệ quản trị viên.");
            return Redirect(await _vnPayService.CreatePaymentUrlAsync(company.Id, amount, HttpContext));
        }

        [HttpGet]
        public async Task<IActionResult> ListHistoryPayment()
        {
            var find_company = await _userManager.GetUserAsync(User);
            if (find_company == null) return NotFound();
            ViewBag.User = find_company;
            return View(await _vnPayRepository.GetAllHistoryPayByIdCompany(find_company.Id));
        }
        [HttpGet]
        public async Task<IActionResult> DetailPayment(int id)
        {
            var companyId = _userManager.GetUserId(User);
            if (companyId == null) return Forbid();
            var receipt = await _vnPayRepository.GetHistoryById(id, companyId);
            return receipt == null ? NotFound() : View(receipt);
        }
        [HttpGet]
        public async Task<IActionResult> Purchase()
        {
            var find_company = await _userManager.GetUserAsync(User);
            if (find_company != null)
            {
                ViewBag.PaymentReady = _vnPayService.IsConfigured;
                return View(find_company);
            }
            else
            {
                return NotFound();
            }
        }

    }
}
