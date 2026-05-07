using StudMarket.Data;
using StudMarket.Interfaces;
using StudMarket.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace StudMarket.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly SQLiteDBContext _context;
        private readonly IDBInitializer _seedDatabase;
        private readonly UserManager<IdentityUser> _userManager;

        public HomeController(ILogger<HomeController> logger, SQLiteDBContext context, IDBInitializer seedDatabase, UserManager<IdentityUser> userManager)
        {
            _logger = logger;
            _context = context;
            _seedDatabase = seedDatabase;
            _userManager = userManager;
        }


        [HttpPost]
        public IActionResult SendContactEmail(string name, string email, string phone, string subject, string message)
        {
            // TODO: Implement email sending logic here

            // For now, just return to the contact page with success message
            TempData["SuccessMessage"] = "Thank you for your inquiry! We'll get back to you soon.";
            return RedirectToAction("Contact");
        }

        public IActionResult Index()
        {
            ViewData["UserID"] = _userManager.GetUserId(this.User);
            ViewData["UserName"] = _userManager.GetUserName(this.User);

            if (this.User.IsInRole("Admin"))
            {
                ViewData["UserRole"] = "Admin";
            }
            else if (this.User.IsInRole("User"))
            {
                ViewData["UserRole"] = "User";
            }

            return View();
        }

        public IActionResult SeedDatabase()
        {
            _seedDatabase.Initialize(_context);
            ViewBag.SeedDbFeedback = "Database created and Student Table populated with Data. Check Database folder.";
            return View("SeedDatabase");
        }

        public IActionResult Privacy()
        {
            return View();
        }

        public IActionResult Contact()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        public IActionResult About()
        {
            return View(); // This will look for Views/Home/About.cshtml
        }


        public IActionResult Details()
        {
            return View(); // This will look for Views/Home/About.cshtml
        }

    }
}