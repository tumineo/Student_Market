using StudMarket.Data;
using StudMarket.Interfaces;
using StudMarket.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace StudMarket.Controllers
{
    [TypeFilter(typeof(CustomExceptionFilter))]
    public class StudentController : Controller
    {
        private readonly IStudent _studentRepo;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SQLiteDBContext _context;

        public StudentController(
            IStudent studentRepo,
            IHttpContextAccessor httpContextAccessor,
            IWebHostEnvironment webHostEnvironment,
            UserManager<IdentityUser> userManager,
            SQLiteDBContext context)
        {
            _studentRepo = studentRepo;
            _httpContextAccessor = httpContextAccessor;
            _webHostEnvironment = webHostEnvironment;
            _userManager = userManager;
            _context = context;
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Index(string sortOrder, string currentFilter, string searchString, int? pageNumber)
        {
            ViewData["CurrentSort"] = sortOrder;
            ViewData["StudentNumberSortParm"] = string.IsNullOrEmpty(sortOrder) ? "number_desc" : "";
            ViewData["NameSortParm"] = sortOrder == "name_asc" ? "name_desc" : "name_asc";
            ViewData["DateSortParm"] = sortOrder == "Date" ? "date_desc" : "Date";

            if (searchString != null)
            {
                pageNumber = 1;
            }
            else
            {
                searchString = currentFilter;
            }

            ViewData["CurrentFilter"] = searchString;

            var students = _context.Students.AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                students = students.Where(s =>
                    s.StudentNumber.Contains(searchString) ||
                    s.FirstName.Contains(searchString) ||
                    s.Surname.Contains(searchString));
            }

            switch (sortOrder)
            {
                case "number_desc":
                    students = students.OrderByDescending(s => s.StudentNumber);
                    break;
                case "name_desc":
                    students = students.OrderByDescending(s => s.Surname);
                    break;
                case "name_asc":
                    students = students.OrderBy(s => s.Surname);
                    break;
                case "Date":
                    students = students.OrderBy(s => s.EnrollmentDate);
                    break;
                case "date_desc":
                    students = students.OrderByDescending(s => s.EnrollmentDate);
                    break;
                default:
                    students = students.OrderBy(s => s.Surname);
                    break;
            }

            int pageSize = 3;
            var studentList = await PaginatedList<Student>.CreateAsync(students.AsNoTracking(), pageNumber ?? 1, pageSize);

            // Add roles to each student
            foreach (var student in studentList)
            {
                var user = await _userManager.FindByIdAsync(student.UserId);
                if (user != null)
                {
                    student.RoleNames = await _userManager.GetRolesAsync(user);
                }
                else
                {
                    student.RoleNames = new List<string>();
                }
            }

            return View(studentList);
        }

        [Authorize(Roles = "User, Admin")]
        public async Task<IActionResult> Details(string id)
        {
            Student student;
            if (string.IsNullOrEmpty(id))
            {
                // If no ID provided, show current user's details
                var currentUserId = _userManager.GetUserId(User);
                student = _context.Students.FirstOrDefault(s => s.UserId == currentUserId);

                if (student == null)
                {
                    return RedirectToAction("Create");
                }
            }
            else
            {
                student = _context.Students.FirstOrDefault(s => s.StudentNumber == id);
                if (student == null)
                {
                    return NotFound();
                }

                // Verify access for non-admin users
                if (!User.IsInRole("Admin"))
                {
                    var currentUserId = _userManager.GetUserId(User);
                    if (student.UserId != currentUserId)
                    {
                        return Forbid();
                    }
                }
            }

            // Get user's role
            var user = await _userManager.FindByIdAsync(student.UserId);
            var roles = await _userManager.GetRolesAsync(user);
            ViewBag.UserRole = roles.FirstOrDefault() ?? "Not Assigned";

            return View(student);
        }

        [Authorize(Roles = "User")]
        [HttpGet]
        public IActionResult Create()
        {
            var currentUserEmail = User.Identity.Name;
            var existingStudent = _context.Students.FirstOrDefault(s => s.Email == currentUserEmail);

            if (existingStudent != null)
            {
                return RedirectToAction("Details", new { id = existingStudent.StudentNumber });
            }

            var newStudent = new Student
            {
                Email = currentUserEmail,
                UserId = _userManager.GetUserId(User),
                Photo = "DefaultPic.png",
                EnrollmentDate = DateTime.Now
            };

            return View(newStudent);
        }

        [Authorize(Roles = "User")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("StudentNumber,FirstName,Surname,EnrollmentDate,Photo,Email,ImageFile")] Student student)
        {
            if (ModelState.IsValid)
            {
                // Handle image upload
                if (student.ImageFile != null && student.ImageFile.Length > 0)
                {
                    var uploads = Path.Combine(_webHostEnvironment.WebRootPath, "images");
                    if (!Directory.Exists(uploads))
                    {
                        Directory.CreateDirectory(uploads);
                    }

                    var fileName = Guid.NewGuid().ToString() + Path.GetExtension(student.ImageFile.FileName);
                    var filePath = Path.Combine(uploads, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await student.ImageFile.CopyToAsync(stream);
                    }
                    student.Photo = fileName;
                }

                student.UserId = _userManager.GetUserId(User);
                _context.Add(student);
                await _context.SaveChangesAsync();

                // Ensure the user has the User role
                var user = await _userManager.FindByIdAsync(student.UserId);
                if (user != null && !await _userManager.IsInRoleAsync(user, "User"))
                {
                    await _userManager.AddToRoleAsync(user, "User");
                }

                return RedirectToAction("Details", new { id = student.StudentNumber });
            }
            return View(student);
        }

        [Authorize(Roles = "User")]
        [HttpGet]
        public IActionResult Edit(string id)
        {
            var student = _context.Students.FirstOrDefault(s => s.StudentNumber == id);
            if (student == null)
            {
                return NotFound();
            }

            // Verify the current user owns this student record unless admin
            var currentUserId = _userManager.GetUserId(User);
            if (student.UserId != currentUserId && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            return View(student);
        }

        [Authorize(Roles = "User")]
        [ValidateAntiForgeryToken]
        [HttpPost]
        public async Task<IActionResult> Edit(string id, [Bind("StudentNumber,FirstName,Surname,EnrollmentDate,Photo,Email,ImageFile")] Student student)
        {
            if (id != student.StudentNumber)
            {
                return NotFound();
            }

            // Verify the current user owns this student record unless admin
            var existingStudent = await _context.Students.AsNoTracking().FirstOrDefaultAsync(s => s.StudentNumber == id);
            var currentUserId = _userManager.GetUserId(User);
            if (existingStudent.UserId != currentUserId && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Handle image upload if new file was provided
                    if (student.ImageFile != null && student.ImageFile.Length > 0)
                    {
                        var uploads = Path.Combine(_webHostEnvironment.WebRootPath, "images");
                        var fileName = Guid.NewGuid().ToString() + Path.GetExtension(student.ImageFile.FileName);
                        var filePath = Path.Combine(uploads, fileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await student.ImageFile.CopyToAsync(stream);
                        }
                        student.Photo = fileName;
                    }
                    else
                    {
                        // Keep the existing photo if no new file was uploaded
                        student.Photo = existingStudent.Photo;
                    }

                    // Preserve the UserId
                    student.UserId = existingStudent.UserId;

                    _context.Update(student);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!StudentExists(student.StudentNumber))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Details), new { id = student.StudentNumber });
            }
            return View(student);
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult Delete(string id)
        {
            var student = _context.Students.FirstOrDefault(s => s.StudentNumber == id);
            if (student == null)
            {
                return NotFound();
            }

            return View(student);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var student = await _context.Students.FindAsync(id);
            _context.Students.Remove(student);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "User")]
        public async Task<IActionResult> MyProducts()
        {
            var user = await _userManager.GetUserAsync(User);
            var student = await _context.Students.FirstOrDefaultAsync(s => s.UserId == user.Id);

            if (student == null)
            {
                return RedirectToAction("Create");
            }

            var products = await _context.Products
                .Where(p => p.SellerId == student.StudentNumber)
                .ToListAsync();

            return View(products);
        }

        private bool StudentExists(string id)
        {
            return _context.Students.Any(e => e.StudentNumber == id);
        }
    }
}