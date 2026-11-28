using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartMessManagement.Data;
using SmartMessManagement.Models;
using SmartMessManagement.Models.ViewModels;
using System.Security.Claims;

namespace SmartMessManagement.Controllers
{
    [Authorize(Roles = "Student")]
    public class StudentController : Controller
    {
        private readonly ApplicationDbContext _context;

        public StudentController(ApplicationDbContext context)
        {
            _context = context;
        }

        private int GetUserId() =>
            int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        public async Task<IActionResult> Dashboard()
        {
            var userId = GetUserId();
            var today = DateTime.Today;

            var todayMeals = (await _context.Meals
                .Where(m => m.MealDate.Date == today)
                .ToListAsync())
                .OrderBy(m => m.StartTime)
                .ToList();

            var todayMealIds = todayMeals.Select(m => m.MealID).ToList();

            var todayMenuItems = await _context.MenuItems
                .Where(mi => todayMealIds.Contains(mi.MealID))
                .ToListAsync();

            var myAttendance = await _context.MealAttendances
                .Include(a => a.Meal)
                .Where(a => a.UserID == userId)
                .OrderByDescending(a => a.MarkedAt)
                .Take(10)
                .ToListAsync();

            var recentRatings = await _context.MealRatings
                .Include(r => r.MenuItem)
                .Include(r => r.Meal)
                .Where(r => r.UserID == userId)
                .OrderByDescending(r => r.RatedAt)
                .Take(5)
                .ToListAsync();

            var unreadCount = await _context.Notifications
                .CountAsync(n => n.UserID == userId && !n.IsRead);

            var notifications = await _context.Notifications
                .Where(n => n.UserID == userId)
                .OrderByDescending(n => n.CreatedAt)
                .Take(5)
                .ToListAsync();

            var vm = new StudentDashboardViewModel
            {
                UserName = User.Identity?.Name ?? "Student",
                TodayMeals = todayMeals,
                TodayMenuItems = todayMenuItems,
                MyAttendance = myAttendance,
                RecentRatings = recentRatings,
                UnreadNotifications = unreadCount,
                Notifications = notifications
            };

            return View(vm);
        }

        public async Task<IActionResult> TodayMenu()
        {
            var today = DateTime.Today;
            var meals = (await _context.Meals
                .Where(m => m.MealDate.Date == today)
                .ToListAsync())
                .OrderBy(m => m.StartTime)
                .ToList();

            var mealIds = meals.Select(m => m.MealID).ToList();
            var menuItems = await _context.MenuItems
                .Where(mi => mealIds.Contains(mi.MealID))
                .ToListAsync();

            ViewBag.MenuItems = menuItems;
            return View(meals);
        }

        [HttpGet]
        public async Task<IActionResult> MarkAttendance()
        {
            var userId = GetUserId();
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);

            // Fetch only 2 days: Present Day (Today) and Next Day (Tomorrow)
            var meals = (await _context.Meals
                .Where(m => m.MealDate.Date == today || m.MealDate.Date == tomorrow)
                .ToListAsync())
                .OrderBy(m => m.MealDate)
                .ThenBy(m => m.StartTime)
                .ToList();

            var mealIds = meals.Select(m => m.MealID).ToList();

            var existingAttendance = await _context.MealAttendances
                .Where(a => a.UserID == userId && mealIds.Contains(a.MealID))
                .ToListAsync();

            var existingPortions = await _context.PortionPreferences
                .Where(p => p.UserID == userId && mealIds.Contains(p.MealID))
                .ToListAsync();

            var menuItems = await _context.MenuItems
                .Where(mi => mealIds.Contains(mi.MealID))
                .ToListAsync();

            var viewModels = meals.Select(m =>
            {
                var att = existingAttendance.FirstOrDefault(a => a.MealID == m.MealID);
                var portion = existingPortions.FirstOrDefault(p => p.MealID == m.MealID);
                return new MealAttendanceViewModel
                {
                    MealID = m.MealID,
                    MealName = m.MealName,
                    MealDate = m.MealDate,
                    MenuDescription = m.MenuDescription,
                    StartTime = m.StartTime,
                    EndTime = m.EndTime,
                    WillAttend = att?.WillAttend ?? false,
                    PortionSize = portion?.PortionSize ?? "Medium",
                    MenuItems = menuItems.Where(mi => mi.MealID == m.MealID).ToList()
                };
            }).ToList();

            return View(viewModels);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAttendance(List<MealAttendanceViewModel> model)
        {
            var userId = GetUserId();

            foreach (var item in model)
            {
                var existing = await _context.MealAttendances
                    .FirstOrDefaultAsync(a => a.UserID == userId && a.MealID == item.MealID);

                if (existing != null)
                {
                    existing.WillAttend = item.WillAttend;
                    existing.MarkedAt = DateTime.Now;
                }
                else
                {
                    _context.MealAttendances.Add(new MealAttendance
                    {
                        UserID = userId,
                        MealID = item.MealID,
                        WillAttend = item.WillAttend,
                        MarkedAt = DateTime.Now
                    });
                }

                // Save portion preference
                var existingPortion = await _context.PortionPreferences
                    .FirstOrDefaultAsync(p => p.UserID == userId && p.MealID == item.MealID);

                if (existingPortion != null)
                {
                    existingPortion.PortionSize = item.PortionSize;
                    existingPortion.SelectedAt = DateTime.Now;
                }
                else if (item.WillAttend)
                {
                    _context.PortionPreferences.Add(new PortionPreference
                    {
                        UserID = userId,
                        MealID = item.MealID,
                        PortionSize = item.PortionSize,
                        SelectedAt = DateTime.Now
                    });
                }
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Attendance marked successfully!";
            return RedirectToAction("Dashboard");
        }

        [HttpGet]
        public async Task<IActionResult> RateMeal(int id)
        {
            var userId = GetUserId();
            var meal = await _context.Meals.FindAsync(id);
            if (meal == null) return NotFound();

            var menuItems = await _context.MenuItems
                .Where(mi => mi.MealID == id)
                .ToListAsync();

            var existingRatings = await _context.MealRatings
                .Where(r => r.UserID == userId && r.MealID == id)
                .ToListAsync();

            var vm = new MealRatingViewModel
            {
                MealID = meal.MealID,
                MealName = meal.MealName,
                MealDate = meal.MealDate,
                Items = menuItems.Select(mi =>
                {
                    var existing = existingRatings.FirstOrDefault(r => r.MenuItemID == mi.MenuItemID);
                    return new MenuItemRating
                    {
                        MenuItemID = mi.MenuItemID,
                        DishName = mi.DishName,
                        Category = mi.Category,
                        IsVegetarian = mi.IsVegetarian,
                        Rating = existing?.Rating ?? 0,
                        ExistingRating = existing?.Rating
                    };
                }).ToList()
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RateMeal(MealRatingViewModel model)
        {
            var userId = GetUserId();

            foreach (var item in model.Items)
            {
                if (item.Rating < 1 || item.Rating > 5) continue;

                var existing = await _context.MealRatings
                    .FirstOrDefaultAsync(r => r.UserID == userId && r.MenuItemID == item.MenuItemID && r.MealID == model.MealID);

                if (existing != null)
                {
                    existing.Rating = item.Rating;
                    existing.RatedAt = DateTime.Now;
                }
                else
                {
                    _context.MealRatings.Add(new MealRating
                    {
                        UserID = userId,
                        MenuItemID = item.MenuItemID,
                        MealID = model.MealID,
                        Rating = item.Rating,
                        RatedAt = DateTime.Now
                    });
                }
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Ratings submitted successfully!";
            return RedirectToAction("Dashboard");
        }

        [HttpGet]
        public async Task<IActionResult> SubmitFeedback(int id)
        {
            var meal = await _context.Meals.FindAsync(id);
            if (meal == null) return NotFound();

            var vm = new FeedbackViewModel
            {
                MealID = meal.MealID,
                MealName = meal.MealName,
                MealDate = meal.MealDate
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitFeedback(FeedbackViewModel model)
        {
            if (!ModelState.IsValid)
            {
                var meal = await _context.Meals.FindAsync(model.MealID);
                model.MealName = meal?.MealName;
                model.MealDate = meal?.MealDate;
                return View(model);
            }

            var userId = GetUserId();

            _context.Feedbacks.Add(new Feedback
            {
                UserID = userId,
                MealID = model.MealID,
                Comment = model.Comment,
                Category = model.Category,
                SubmittedAt = DateTime.Now
            });

            await _context.SaveChangesAsync();
            TempData["Success"] = "Feedback submitted successfully! Thank you.";
            return RedirectToAction("Dashboard");
        }

        public async Task<IActionResult> MyHistory()
        {
            var userId = GetUserId();

            var attendance = await _context.MealAttendances
                .Include(a => a.Meal)
                .Where(a => a.UserID == userId)
                .OrderByDescending(a => a.MarkedAt)
                .Take(50)
                .ToListAsync();

            var ratings = await _context.MealRatings
                .Include(r => r.MenuItem)
                .Include(r => r.Meal)
                .Where(r => r.UserID == userId)
                .OrderByDescending(r => r.RatedAt)
                .Take(50)
                .ToListAsync();

            var feedback = await _context.Feedbacks
                .Include(f => f.Meal)
                .Where(f => f.UserID == userId)
                .OrderByDescending(f => f.SubmittedAt)
                .Take(50)
                .ToListAsync();

            ViewBag.Attendance = attendance;
            ViewBag.Ratings = ratings;
            ViewBag.Feedback = feedback;

            return View();
        }

        public async Task<IActionResult> Notifications()
        {
            var userId = GetUserId();
            var notifications = await _context.Notifications
                .Where(n => n.UserID == userId)
                .OrderByDescending(n => n.CreatedAt)
                .Take(50)
                .ToListAsync();

            return View(notifications);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkNotificationRead(int id)
        {
            var userId = GetUserId();
            var notification = await _context.Notifications
                .FirstOrDefaultAsync(n => n.NotificationID == id && n.UserID == userId);

            if (notification != null)
            {
                notification.IsRead = true;
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Notifications");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAllNotificationsRead()
        {
            var userId = GetUserId();
            var unread = await _context.Notifications
                .Where(n => n.UserID == userId && !n.IsRead)
                .ToListAsync();

            foreach (var n in unread)
                n.IsRead = true;

            await _context.SaveChangesAsync();
            TempData["Success"] = "All notifications marked as read.";
            return RedirectToAction("Notifications");
        }
    }
}
