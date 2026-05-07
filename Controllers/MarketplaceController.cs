using StudMarket;
using StudMarket.Data;
using StudMarket.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[Authorize(Roles = "User,Admin")]
public class MarketplaceController : Controller
{
    private readonly SQLiteDBContext _context;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly IWebHostEnvironment _webHostEnvironment;

    public MarketplaceController(
        SQLiteDBContext context,
        UserManager<IdentityUser> userManager,
        IWebHostEnvironment webHostEnvironment)
    {
        _context = context;
        _userManager = userManager;
        _webHostEnvironment = webHostEnvironment;
    }

    public async Task<IActionResult> Index(string category, string search)
    {
        // Only show available products
        var products = _context.Products
            .Include(p => p.Seller)
            .Where(p => !p.IsSold)
            .AsQueryable();

        if (!string.IsNullOrEmpty(category))
        {
            products = products.Where(p => p.Category == category);
        }

        if (!string.IsNullOrEmpty(search))
        {
            products = products.Where(p =>
                p.Name.Contains(search) ||
                p.Description.Contains(search) ||
                p.Seller.FirstName.Contains(search) ||
                p.Seller.Surname.Contains(search));
        }

        ViewBag.Categories = await _context.Products
            .Select(p => p.Category)
            .Distinct()
            .ToListAsync();

        return View(await products.ToListAsync());
    }

    [Authorize(Roles = "User")]
    public IActionResult CreateProduct()
    {
        return View();
    }

    [Authorize(Roles = "User")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateProduct(Product product)
    {
        if (ModelState.IsValid)
        {
            // Get current student (seller)
            var user = await _userManager.GetUserAsync(User);
            var student = await _context.Students.FirstOrDefaultAsync(s => s.UserId == user.Id);

            if (student == null)
            {
                return RedirectToAction("Create", "Student");
            }

            // Handle image upload
            if (product.ImageFile != null && product.ImageFile.Length > 0)
            {
                string webRootPath = _webHostEnvironment.WebRootPath;
                string uploadPath = Path.Combine(webRootPath, WebConstants.ImagePath.TrimStart('\\'));

                if (!Directory.Exists(uploadPath))
                {
                    Directory.CreateDirectory(uploadPath);
                }

                string uniqueFileName = Guid.NewGuid().ToString() + Path.GetExtension(product.ImageFile.FileName);
                string filePath = Path.Combine(uploadPath, uniqueFileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await product.ImageFile.CopyToAsync(fileStream);
                }

                product.ImagePath = uniqueFileName;
            }

            product.SellerId = student.StudentNumber;
            product.PostedDate = DateTime.Now;
            product.IsSold = false;

            _context.Add(product);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(product);
    }
}