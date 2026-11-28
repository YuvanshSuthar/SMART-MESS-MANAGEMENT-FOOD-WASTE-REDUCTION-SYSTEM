using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartMessManagement.Data;
using SmartMessManagement.Models;
using SmartMessManagement.Models.ViewModels;
using System.Security.Claims;
using System.Text;

namespace SmartMessManagement.Controllers
{
    [Authorize(Roles = "Administrator")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Dashboard()
        {
            var today = DateTime.Today;

            var totalStudents = await _context.Users.CountAsync(u => u.Role == "Student");
            var totalStaff = await _context.Users.CountAsync(u => u.Role == "Staff");

            var todayMealIds = await _context.Meals
                .Where(m => m.MealDate.Date == today)
                .Select(m => m.MealID)
                .ToListAsync();

            var mealsToday = todayMealIds.Count;

            var todayWaste = await _context.FoodWaste
                .Where(w => w.WasteDate.Date == today)
                .ToListAsync();

            var foodPrepared = todayWaste.Sum(w => w.QuantityPrepared);
            var foodServed = todayWaste.Sum(w => w.QuantityServed);
            var foodWasted = todayWaste.Sum(w => w.QuantityWasted);
            var wastePercentage = foodPrepared > 0 ? (foodWasted / foodPrepared) * 100 : 0;

            var avgRating = await _context.MealRatings
                .Where(r => todayMealIds.Contains(r.MealID))
                .Select(r => (decimal?)r.Rating)
                .AverageAsync() ?? 0;

            var todayAttendance = await _context.MealAttendances
                .CountAsync(a => todayMealIds.Contains(a.MealID) && a.WillAttend);

            // Weekly waste data (last 7 days)
            var weekAgo = today.AddDays(-6);
            var weeklyWaste = await _context.FoodWaste
                .Where(w => w.WasteDate.Date >= weekAgo && w.WasteDate.Date <= today)
                .GroupBy(w => w.WasteDate.Date)
                .Select(g => new DailyWasteData
                {
                    Date = g.Key,
                    Prepared = g.Sum(w => w.QuantityPrepared),
                    Served = g.Sum(w => w.QuantityServed),
                    Wasted = g.Sum(w => w.QuantityWasted),
                    WastePercentage = g.Sum(w => w.QuantityPrepared) > 0
                        ? (g.Sum(w => w.QuantityWasted) / g.Sum(w => w.QuantityPrepared)) * 100
                        : 0
                })
                .OrderBy(d => d.Date)
                .ToListAsync();

            // Monthly waste data (last 30 days)
            var monthAgo = today.AddDays(-29);
            var monthlyWaste = await _context.FoodWaste
                .Where(w => w.WasteDate.Date >= monthAgo && w.WasteDate.Date <= today)
                .GroupBy(w => w.WasteDate.Date)
                .Select(g => new DailyWasteData
                {
                    Date = g.Key,
                    Prepared = g.Sum(w => w.QuantityPrepared),
                    Served = g.Sum(w => w.QuantityServed),
                    Wasted = g.Sum(w => w.QuantityWasted),
                    WastePercentage = g.Sum(w => w.QuantityPrepared) > 0
                        ? (g.Sum(w => w.QuantityWasted) / g.Sum(w => w.QuantityPrepared)) * 100
                        : 0
                })
                .OrderBy(d => d.Date)
                .ToListAsync();

            // Top rated dishes
            var topDishes = await _context.MealRatings
                .Include(r => r.MenuItem)
                .GroupBy(r => r.MenuItem!.DishName)
                .Select(g => new DishRatingData
                {
                    DishName = g.Key,
                    AverageRating = (decimal)g.Average(r => r.Rating),
                    TotalRatings = g.Count()
                })
                .OrderByDescending(d => d.AverageRating)
                .Take(10)
                .ToListAsync();

            // Most wasted dishes
            var wastedDishes = await _context.FoodWaste
                .GroupBy(w => w.FoodItem)
                .Select(g => new DishWasteData
                {
                    DishName = g.Key,
                    TotalWasted = g.Sum(w => w.QuantityWasted),
                    TotalPrepared = g.Sum(w => w.QuantityPrepared),
                    WastePercentage = g.Sum(w => w.QuantityPrepared) > 0
                        ? (g.Sum(w => w.QuantityWasted) / g.Sum(w => w.QuantityPrepared)) * 100
                        : 0
                })
                .OrderByDescending(d => d.TotalWasted)
                .Take(10)
                .ToListAsync();

            // Recent feedback
            var recentFeedback = await _context.Feedbacks
                .Include(f => f.User)
                .Include(f => f.Meal)
                .OrderByDescending(f => f.SubmittedAt)
                .Take(10)
                .ToListAsync();

            // Rule-based Recommendations
            var recommendations = new List<string>();

            // Dishes with low rating AND high waste
            var dishRatings = await _context.MealRatings
                .Include(r => r.MenuItem)
                .GroupBy(r => r.MenuItem!.DishName)
                .Select(g => new { DishName = g.Key, AvgRating = (decimal)g.Average(r => r.Rating) })
                .ToListAsync();

            var dishWaste = await _context.FoodWaste
                .GroupBy(w => w.FoodItem)
                .Select(g => new
                {
                    DishName = g.Key,
                    WastePercent = g.Sum(w => w.QuantityPrepared) > 0
                        ? (g.Sum(w => w.QuantityWasted) / g.Sum(w => w.QuantityPrepared)) * 100
                        : 0
                })
                .ToListAsync();

            foreach (var dish in dishRatings)
            {
                var waste = dishWaste.FirstOrDefault(w => w.DishName == dish.DishName);
                if (dish.AvgRating < 2.5m && waste != null && waste.WastePercent > 30)
                {
                    recommendations.Add($"⚠️ \"{dish.DishName}\" has low rating ({dish.AvgRating:F1}/5) and high waste ({waste.WastePercent:F0}%). Consider reducing quantity or improving the recipe.");
                }
                else if (dish.AvgRating < 2.5m)
                {
                    recommendations.Add($"📉 \"{dish.DishName}\" has low rating ({dish.AvgRating:F1}/5). Consider improving the recipe or replacing it.");
                }
            }

            foreach (var waste in dishWaste.Where(w => w.WastePercent > 30))
            {
                if (!recommendations.Any(r => r.Contains(waste.DishName)))
                {
                    recommendations.Add($"🗑️ \"{waste.DishName}\" has {waste.WastePercent:F0}% waste. Consider reducing preparation quantity.");
                }
            }

            if (wastePercentage > 25)
            {
                recommendations.Add($"📊 Today's overall waste is {wastePercentage:F1}%. Review portion sizes and preparation quantities.");
            }

            if (!recommendations.Any())
            {
                recommendations.Add("✅ Everything looks good! Waste levels and ratings are within acceptable ranges.");
            }

            var vm = new AdminDashboardViewModel
            {
                TotalStudents = totalStudents,
                TotalStaff = totalStaff,
                MealsServedToday = mealsToday,
                FoodPreparedToday = foodPrepared,
                FoodWastedToday = foodWasted,
                FoodServedToday = foodServed,
                WastePercentageToday = wastePercentage,
                AverageMealRating = avgRating,
                TodayAttendance = todayAttendance,
                WeeklyWasteData = weeklyWaste,
                MonthlyWasteData = monthlyWaste,
                TopRatedDishes = topDishes,
                MostWastedDishes = wastedDishes,
                RecentFeedback = recentFeedback,
                Recommendations = recommendations
            };

            return View(vm);
        }

        public async Task<IActionResult> ManageUsers(string? role, string? search)
        {
            var query = _context.Users.AsQueryable();

            if (!string.IsNullOrWhiteSpace(role))
                query = query.Where(u => u.Role == role);
            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(u => u.FullName.Contains(search) || u.Email.Contains(search));

            var users = await query.OrderBy(u => u.Role).ThenBy(u => u.FullName).ToListAsync();
            ViewBag.RoleFilter = role;
            ViewBag.Search = search;
            return View(users);
        }

        [HttpGet]
        public async Task<IActionResult> EditUser(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();
            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditUser(int id, User model)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            user.FullName = model.FullName;
            user.Email = model.Email;
            user.Role = model.Role;

            await _context.SaveChangesAsync();
            TempData["Success"] = "User updated successfully.";
            return RedirectToAction("ManageUsers");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
            TempData["Success"] = "User deleted successfully.";
            return RedirectToAction("ManageUsers");
        }

        public async Task<IActionResult> ManageMenus(DateTime? date, string? search)
        {
            var query = _context.Meals.AsQueryable();

            if (date.HasValue)
                query = query.Where(m => m.MealDate.Date == date.Value.Date);
            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(m => m.MealName.Contains(search) || (m.MenuDescription != null && m.MenuDescription.Contains(search)));

            var meals = (await query.OrderByDescending(m => m.MealDate).ToListAsync())
                .OrderByDescending(m => m.MealDate)
                .ThenBy(m => m.StartTime)
                .ToList();

            var mealIds = meals.Select(m => m.MealID).ToList();
            var itemCounts = await _context.MenuItems
                .Where(mi => mealIds.Contains(mi.MealID))
                .GroupBy(mi => mi.MealID)
                .Select(g => new { MealID = g.Key, Count = g.Count() })
                .ToListAsync();

            ViewBag.ItemCounts = itemCounts.ToDictionary(x => x.MealID, x => x.Count);
            ViewBag.DateFilter = date;
            ViewBag.Search = search;
            return View(meals);
        }

        public async Task<IActionResult> ViewFeedback(string? category, DateTime? startDate, DateTime? endDate)
        {
            var query = _context.Feedbacks
                .Include(f => f.User)
                .Include(f => f.Meal)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(category))
                query = query.Where(f => f.Category == category);
            if (startDate.HasValue)
                query = query.Where(f => f.SubmittedAt.Date >= startDate.Value.Date);
            if (endDate.HasValue)
                query = query.Where(f => f.SubmittedAt.Date <= endDate.Value.Date);

            var feedback = await query.OrderByDescending(f => f.SubmittedAt).Take(100).ToListAsync();

            ViewBag.CategoryFilter = category;
            ViewBag.StartDate = startDate;
            ViewBag.EndDate = endDate;
            return View(feedback);
        }

        public async Task<IActionResult> ViewRatings(string? search)
        {
            var ratingsQuery = _context.MealRatings
                .Include(r => r.User)
                .Include(r => r.MenuItem)
                .Include(r => r.Meal)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
                ratingsQuery = ratingsQuery.Where(r => r.MenuItem!.DishName.Contains(search));

            var ratings = await ratingsQuery
                .OrderByDescending(r => r.RatedAt)
                .Take(100)
                .ToListAsync();

            // Dish averages
            var dishAverages = await _context.MealRatings
                .Include(r => r.MenuItem)
                .GroupBy(r => r.MenuItem!.DishName)
                .Select(g => new DishRatingData
                {
                    DishName = g.Key,
                    AverageRating = (decimal)g.Average(r => r.Rating),
                    TotalRatings = g.Count()
                })
                .OrderByDescending(d => d.AverageRating)
                .ToListAsync();

            ViewBag.DishAverages = dishAverages;
            ViewBag.Search = search;
            return View(ratings);
        }

        public async Task<IActionResult> WasteAnalytics(DateTime? startDate, DateTime? endDate)
        {
            var start = startDate ?? DateTime.Today.AddDays(-30);
            var end = endDate ?? DateTime.Today;

            var wasteData = await _context.FoodWaste
                .Where(w => w.WasteDate.Date >= start.Date && w.WasteDate.Date <= end.Date)
                .ToListAsync();

            var dailyData = wasteData
                .GroupBy(w => w.WasteDate.Date)
                .Select(g => new DailyWasteData
                {
                    Date = g.Key,
                    Prepared = g.Sum(w => w.QuantityPrepared),
                    Served = g.Sum(w => w.QuantityServed),
                    Wasted = g.Sum(w => w.QuantityWasted),
                    WastePercentage = g.Sum(w => w.QuantityPrepared) > 0
                        ? (g.Sum(w => w.QuantityWasted) / g.Sum(w => w.QuantityPrepared)) * 100
                        : 0
                })
                .OrderBy(d => d.Date)
                .ToList();

            var topWasted = wasteData
                .GroupBy(w => w.FoodItem)
                .Select(g => new DishWasteData
                {
                    DishName = g.Key,
                    TotalWasted = g.Sum(w => w.QuantityWasted),
                    TotalPrepared = g.Sum(w => w.QuantityPrepared),
                    WastePercentage = g.Sum(w => w.QuantityPrepared) > 0
                        ? (g.Sum(w => w.QuantityWasted) / g.Sum(w => w.QuantityPrepared)) * 100
                        : 0
                })
                .OrderByDescending(d => d.TotalWasted)
                .Take(10)
                .ToList();

            ViewBag.DailyData = dailyData;
            ViewBag.TopWasted = topWasted;
            ViewBag.TotalPrepared = wasteData.Sum(w => w.QuantityPrepared);
            ViewBag.TotalServed = wasteData.Sum(w => w.QuantityServed);
            ViewBag.TotalWasted = wasteData.Sum(w => w.QuantityWasted);
            ViewBag.StartDate = start;
            ViewBag.EndDate = end;

            return View();
        }

        [HttpGet]
        public IActionResult Reports()
        {
            return View(new ReportViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reports(ReportViewModel model)
        {
            model.HasData = true;

            var wasteData = await _context.FoodWaste
                .Where(w => w.WasteDate.Date >= model.StartDate.Date && w.WasteDate.Date <= model.EndDate.Date)
                .ToListAsync();

            model.TotalPrepared = wasteData.Sum(w => w.QuantityPrepared);
            model.TotalServed = wasteData.Sum(w => w.QuantityServed);
            model.TotalWasted = wasteData.Sum(w => w.QuantityWasted);
            model.OverallWastePercentage = model.TotalPrepared > 0
                ? (model.TotalWasted / model.TotalPrepared) * 100 : 0;

            model.DailyWaste = wasteData
                .GroupBy(w => w.WasteDate.Date)
                .Select(g => new DailyWasteData
                {
                    Date = g.Key,
                    Prepared = g.Sum(w => w.QuantityPrepared),
                    Served = g.Sum(w => w.QuantityServed),
                    Wasted = g.Sum(w => w.QuantityWasted),
                    WastePercentage = g.Sum(w => w.QuantityPrepared) > 0
                        ? (g.Sum(w => w.QuantityWasted) / g.Sum(w => w.QuantityPrepared)) * 100 : 0
                })
                .OrderBy(d => d.Date)
                .ToList();

            model.DishRatings = await _context.MealRatings
                .Include(r => r.MenuItem)
                .Where(r => r.RatedAt.Date >= model.StartDate.Date && r.RatedAt.Date <= model.EndDate.Date)
                .GroupBy(r => r.MenuItem!.DishName)
                .Select(g => new DishRatingData
                {
                    DishName = g.Key,
                    AverageRating = (decimal)g.Average(r => r.Rating),
                    TotalRatings = g.Count()
                })
                .OrderByDescending(d => d.AverageRating)
                .ToListAsync();

            model.DishWaste = wasteData
                .GroupBy(w => w.FoodItem)
                .Select(g => new DishWasteData
                {
                    DishName = g.Key,
                    TotalWasted = g.Sum(w => w.QuantityWasted),
                    TotalPrepared = g.Sum(w => w.QuantityPrepared),
                    WastePercentage = g.Sum(w => w.QuantityPrepared) > 0
                        ? (g.Sum(w => w.QuantityWasted) / g.Sum(w => w.QuantityPrepared)) * 100 : 0
                })
                .OrderByDescending(d => d.TotalWasted)
                .ToList();

            model.FeedbackList = await _context.Feedbacks
                .Include(f => f.User)
                .Include(f => f.Meal)
                .Where(f => f.SubmittedAt.Date >= model.StartDate.Date && f.SubmittedAt.Date <= model.EndDate.Date)
                .OrderByDescending(f => f.SubmittedAt)
                .ToListAsync();

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> ExportReport(string type, DateTime startDate, DateTime endDate)
        {
            var sb = new StringBuilder();

            if (type == "Waste" || type == "Daily")
            {
                sb.AppendLine("Date,Food Item,Prepared (kg),Served (kg),Wasted (kg),Waste %,Remarks");
                var records = await _context.FoodWaste
                    .Where(w => w.WasteDate.Date >= startDate.Date && w.WasteDate.Date <= endDate.Date)
                    .OrderBy(w => w.WasteDate)
                    .ToListAsync();

                foreach (var r in records)
                {
                    var pct = r.QuantityPrepared > 0 ? (r.QuantityWasted / r.QuantityPrepared) * 100 : 0;
                    sb.AppendLine($"{r.WasteDate:yyyy-MM-dd},{r.FoodItem},{r.QuantityPrepared},{r.QuantityServed},{r.QuantityWasted},{pct:F1},{r.Remarks?.Replace(",", " ")}");
                }
            }
            else if (type == "Feedback")
            {
                sb.AppendLine("Date,Student,Meal,Category,Comment");
                var records = await _context.Feedbacks
                    .Include(f => f.User)
                    .Include(f => f.Meal)
                    .Where(f => f.SubmittedAt.Date >= startDate.Date && f.SubmittedAt.Date <= endDate.Date)
                    .OrderByDescending(f => f.SubmittedAt)
                    .ToListAsync();

                foreach (var r in records)
                {
                    sb.AppendLine($"{r.SubmittedAt:yyyy-MM-dd},{r.User?.FullName},{r.Meal?.MealName},{r.Category},{r.Comment.Replace(",", " ")}");
                }
            }
            else if (type == "Popular")
            {
                sb.AppendLine("Dish Name,Average Rating,Total Ratings");
                var records = await _context.MealRatings
                    .Include(r => r.MenuItem)
                    .Where(r => r.RatedAt.Date >= startDate.Date && r.RatedAt.Date <= endDate.Date)
                    .GroupBy(r => r.MenuItem!.DishName)
                    .Select(g => new { DishName = g.Key, Avg = g.Average(r => r.Rating), Count = g.Count() })
                    .OrderByDescending(d => d.Avg)
                    .ToListAsync();

                foreach (var r in records)
                {
                    sb.AppendLine($"{r.DishName},{r.Avg:F1},{r.Count}");
                }
            }

            var bytes = Encoding.UTF8.GetBytes(sb.ToString());
            return File(bytes, "text/csv", $"SmartMess_{type}_Report_{startDate:yyyyMMdd}_{endDate:yyyyMMdd}.csv");
        }
    }
}
