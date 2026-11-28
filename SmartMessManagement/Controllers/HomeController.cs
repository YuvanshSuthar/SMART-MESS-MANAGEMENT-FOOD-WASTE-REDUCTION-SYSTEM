using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartMessManagement.Data;
using SmartMessManagement.Models;
using SmartMessManagement.Models.ViewModels;
using System.Diagnostics;
using System.Security.Claims;

namespace SmartMessManagement.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly PasswordHasher<User> _passwordHasher;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
            _passwordHasher = new PasswordHasher<User>();
        }

        public IActionResult Index()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                var role = User.FindFirst(ClaimTypes.Role)?.Value;
                return role switch
                {
                    "Student" => RedirectToAction("Dashboard", "Student"),
                    "Staff" => RedirectToAction("Dashboard", "Staff"),
                    "Administrator" => RedirectToAction("Dashboard", "Admin"),
                    _ => View()
                };
            }
            return View();
        }

        [HttpGet]
        public IActionResult Login(string role = "Student")
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction(nameof(Index));
            }

            if (role != "Student" && role != "Staff" && role != "Administrator")
                role = "Student";

            return View(new LoginViewModel { Role = role });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (model.Role != "Student" && model.Role != "Staff" && model.Role != "Administrator")
            {
                ModelState.AddModelError("", "Invalid portal selected.");
                return View(model);
            }

            if (!ModelState.IsValid)
                return View(model);

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == model.UserId && u.Role == model.Role);

            if (user == null)
            {
                ModelState.AddModelError("", "Invalid email or password.");
                return View(model);
            }

            var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, model.Password);
            if (result == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError("", "Invalid email or password.");
                return View(model);
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserID.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties
                {
                    IsPersistent = model.RememberMe,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
                });

            TempData["Success"] = $"Welcome, {user.FullName}!";

            return user.Role switch
            {
                "Student" => RedirectToAction("Dashboard", "Student"),
                "Staff" => RedirectToAction("Dashboard", "Staff"),
                "Administrator" => RedirectToAction("Dashboard", "Admin"),
                _ => RedirectToAction(nameof(Index))
            };
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View(new RegisterViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var existingUser = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == model.Email);

            if (existingUser != null)
            {
                ModelState.AddModelError("Email", "An account with this email already exists.");
                return View(model);
            }

            var user = new User
            {
                FullName = model.FullName,
                Email = model.Email,
                Role = "Student",
                CreatedAt = DateTime.Now
            };
            user.PasswordHash = _passwordHasher.HashPassword(user, model.Password);

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Registration successful! Please login with your credentials.";
            return RedirectToAction("Login", new { role = "Student" });
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["Success"] = "You have been logged out successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> SeedData()
        {
            // Create Admin account if not exists
            if (!await _context.Users.AnyAsync(u => u.Email == "admin@smartmess.com"))
            {
                var admin = new User
                {
                    FullName = "System Admin",
                    Email = "admin@smartmess.com",
                    Role = "Administrator",
                    CreatedAt = DateTime.Now
                };
                admin.PasswordHash = _passwordHasher.HashPassword(admin, "Admin@123");
                _context.Users.Add(admin);
            }

            // Create Staff account if not exists
            if (!await _context.Users.AnyAsync(u => u.Email == "staff@smartmess.com"))
            {
                var staff = new User
                {
                    FullName = "Mess Staff",
                    Email = "staff@smartmess.com",
                    Role = "Staff",
                    CreatedAt = DateTime.Now
                };
                staff.PasswordHash = _passwordHasher.HashPassword(staff, "Staff@123");
                _context.Users.Add(staff);
            }

            // Create Student account if not exists
            if (!await _context.Users.AnyAsync(u => u.Email == "student@smartmess.com"))
            {
                var student = new User
                {
                    FullName = "Test Student",
                    Email = "student@smartmess.com",
                    Role = "Student",
                    CreatedAt = DateTime.Now
                };
                student.PasswordHash = _passwordHasher.HashPassword(student, "Student@123");
                _context.Users.Add(student);
            }

            await _context.SaveChangesAsync();

            // Seed Marwadi University Pure Veg 7-day timetable
            DbInitializer.SeedMarwadiUniversityWeeklyMenu(_context, forceReload: true);

            TempData["Success"] = "Marwadi University 7-Day Menu & Test accounts successfully updated! Admin: admin@smartmess.com / Admin@123 | Staff: staff@smartmess.com / Staff@123 | Student: student@smartmess.com / Student@123";
            return RedirectToAction(nameof(Index));
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}
