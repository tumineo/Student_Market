using StudMarket.Data;
using StudMarket.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace StudMarket.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly SQLiteDBContext _context;

        public AdminController(SQLiteDBContext context)
        {
            _context = context;
        }

        // GET: /Admin/Books
        public async Task<IActionResult> Books()
        {
            return View(await _context.Products.ToListAsync());
        }

        // GET: /Admin/Customers
        public async Task<IActionResult> Customers()
        {
            return View(await _context.Consumers.ToListAsync());
        }

        // GET: /Admin/CustomerDetails/5
        public async Task<IActionResult> CustomerDetails(int id)
        {
            var customer = await _context.Consumers
                .FirstOrDefaultAsync(c => c.Id == id);

            if (customer == null)
            {
                return NotFound();
            }

            return View(customer);
        }
    }
}