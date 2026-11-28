using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartMessManagement.Data;
using SmartMessManagement.Models;
using SmartMessManagement.Models.ViewModels;
using System.Security.Claims;

namespace SmartMessManagement.Controllers
{
    [Authorize(Roles = "Staff")]
    public class StaffController : Controller
    {
        private readonly ApplicationDbContext _context;

        public StaffController(ApplicationDbContext context)
        {
            _context = context;
        }

        private int GetUserId() =>
            int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        public async Task<IActionResult> Dashboard()
        {
            var today = DateTime.Today;

            var todayMeals = (await _context.Meals
                .Where(m => m.MealDate.Date == today)
                .ToListAsync())
                .OrderBy(m => m.StartTime)
                .ToList();

            var todayMealIds = todayMeals.Select(m => m.MealID).ToList();

            var expectedCount = await _context.MealAttendances
                .CountAsync(a => todayMealIds.Contains(a.MealID) && a.WillAttend);

            var totalAttendance = await _context.MealAttendances
                .CountAsync(a => todayMealIds.Contains(a.MealID));

            var todayWaste = await _context.FoodWaste
                .Where(w => w.WasteDate.Date == today)
                .ToListAsync();

            var recentWaste = await _context.FoodWaste
                .Include(w => w.Meal)
                .OrderByDescending(w => w.WasteDate)
                .Take(10)
                .ToListAsync();

            var vm = new StaffDashboardViewModel
            {
                TodayMeals = todayMeals,
                TodayExpectedCount = expectedCount,
                TodayAttendanceCount = totalAttendance,
                TotalFoodPreparedToday = todayWaste.Sum(w => w.QuantityPrepared),
                TotalFoodServedToday = todayWaste.Sum(w => w.QuantityServed),
                TotalFoodWastedToday = todayWaste.Sum(w => w.QuantityWasted),
                RecentWasteRecords = recentWaste
            };

            return View(vm);
        }

        public async Task<IActionResult> ManageMenu(DateTime? date)
        {
            var targetDate = date ?? DateTime.Today;
            var meals = await _context.Meals
                .Where(m => m.MealDate.Date == targetDate.Date)
                .ToListAsync();

            var mealIds = meals.Select(m => m.MealID).ToList();
            var menuItems = await _context.MenuItems
                .Where(mi => mealIds.Contains(mi.MealID))
                .ToListAsync();

            ViewBag.MenuItems = menuItems;
            ViewBag.SelectedDate = targetDate;
            return View(meals);
        }

        [HttpGet]
        public IActionResult CreateMeal()
        {
            var vm = new CreateMealViewModel
            {
                MealDate = DateTime.Today,
                StartTime = new TimeSpan(8, 0, 0),
                EndTime = new TimeSpan(9, 0, 0),
                MenuItems = new List<CreateMenuItemViewModel>
                {
                    new CreateMenuItemViewModel()
                }
            };
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateMeal(CreateMealViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var meal = new Meal
            {
                MealName = model.MealName,
                MealDate = model.MealDate,
                StartTime = model.StartTime,
                EndTime = model.EndTime,
                MenuDescription = model.MenuDescription,
                CreatedAt = DateTime.Now
            };

            _context.Meals.Add(meal);
            await _context.SaveChangesAsync();

            // Add menu items
            if (model.MenuItems != null)
            {
                foreach (var item in model.MenuItems.Where(i => !string.IsNullOrWhiteSpace(i.DishName)))
                {
                    _context.MenuItems.Add(new MenuItem
                    {
                        MealID = meal.MealID,
                        DishName = item.DishName,
                        Category = item.Category,
                        Calories = item.Calories,
                        Protein = item.Protein,
                        IsVegetarian = item.IsVegetarian
                    });
                }
                await _context.SaveChangesAsync();
            }

            // Send notification to all students
            var students = await _context.Users
                .Where(u => u.Role == "Student")
                .Select(u => u.UserID)
                .ToListAsync();

            foreach (var studentId in students)
            {
                _context.Notifications.Add(new Notification
                {
                    UserID = studentId,
                    Title = "New Menu Added",
                    Message = $"{model.MealName} menu for {model.MealDate:dd MMM yyyy} has been posted. Check it out!",
                    Type = "MenuUpdate",
                    CreatedAt = DateTime.Now
                });
            }
            await _context.SaveChangesAsync();

            TempData["Success"] = "Meal created successfully!";
            return RedirectToAction("ManageMenu", new { date = model.MealDate.ToString("yyyy-MM-dd") });
        }

        [HttpGet]
        public async Task<IActionResult> EditMeal(int id)
        {
            var meal = await _context.Meals.FindAsync(id);
            if (meal == null) return NotFound();

            var menuItems = await _context.MenuItems
                .Where(mi => mi.MealID == id)
                .ToListAsync();

            var vm = new CreateMealViewModel
            {
                MealName = meal.MealName,
                MealDate = meal.MealDate,
                StartTime = meal.StartTime,
                EndTime = meal.EndTime,
                MenuDescription = meal.MenuDescription,
                MenuItems = menuItems.Select(mi => new CreateMenuItemViewModel
                {
                    DishName = mi.DishName,
                    Category = mi.Category,
                    Calories = mi.Calories,
                    Protein = mi.Protein,
                    IsVegetarian = mi.IsVegetarian
                }).ToList()
            };

            ViewBag.MealID = id;
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditMeal(int id, CreateMealViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.MealID = id;
                return View(model);
            }

            var meal = await _context.Meals.FindAsync(id);
            if (meal == null) return NotFound();

            meal.MealName = model.MealName;
            meal.MealDate = model.MealDate;
            meal.StartTime = model.StartTime;
            meal.EndTime = model.EndTime;
            meal.MenuDescription = model.MenuDescription;

            // Remove old menu items and add new ones
            var oldItems = await _context.MenuItems
                .Where(mi => mi.MealID == id)
                .ToListAsync();
            _context.MenuItems.RemoveRange(oldItems);

            if (model.MenuItems != null)
            {
                foreach (var item in model.MenuItems.Where(i => !string.IsNullOrWhiteSpace(i.DishName)))
                {
                    _context.MenuItems.Add(new MenuItem
                    {
                        MealID = id,
                        DishName = item.DishName,
                        Category = item.Category,
                        Calories = item.Calories,
                        Protein = item.Protein,
                        IsVegetarian = item.IsVegetarian
                    });
                }
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Meal updated successfully!";
            return RedirectToAction("ManageMenu", new { date = model.MealDate.ToString("yyyy-MM-dd") });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteMeal(int id)
        {
            var meal = await _context.Meals.FindAsync(id);
            if (meal == null) return NotFound();

            var menuItems = await _context.MenuItems.Where(mi => mi.MealID == id).ToListAsync();
            _context.MenuItems.RemoveRange(menuItems);
            _context.Meals.Remove(meal);

            await _context.SaveChangesAsync();
            TempData["Success"] = "Meal deleted successfully.";
            return RedirectToAction("ManageMenu");
        }

        [HttpGet]
        public async Task<IActionResult> RecordWaste()
        {
            var today = DateTime.Today;
            var meals = await _context.Meals
                .Where(m => m.MealDate.Date == today)
                .ToListAsync();

            var vm = new FoodWasteRecordViewModel
            {
                AvailableMeals = meals
            };
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RecordWaste(FoodWasteRecordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.AvailableMeals = await _context.Meals
                    .Where(m => m.MealDate.Date == DateTime.Today)
                    .ToListAsync();
                return View(model);
            }

            var userId = GetUserId();

            _context.FoodWaste.Add(new FoodWaste
            {
                MealID = model.MealID,
                FoodItem = model.FoodItem,
                QuantityPrepared = model.QuantityPrepared,
                QuantityServed = model.QuantityServed,
                QuantityWasted = model.QuantityWasted,
                WasteDate = DateTime.Now,
                RecordedBy = userId,
                Remarks = model.Remarks
            });

            await _context.SaveChangesAsync();
            TempData["Success"] = "Waste record saved successfully!";
            return RedirectToAction("Dashboard");
        }

        public async Task<IActionResult> ViewAttendance()
        {
            var today = DateTime.Today;
            var meals = await _context.Meals
                .Where(m => m.MealDate.Date == today)
                .ToListAsync();

            var mealIds = meals.Select(m => m.MealID).ToList();

            var attendance = await _context.MealAttendances
                .Include(a => a.User)
                .Include(a => a.Meal)
                .Where(a => mealIds.Contains(a.MealID))
                .ToListAsync();

            var portions = await _context.PortionPreferences
                .Where(p => mealIds.Contains(p.MealID))
                .ToListAsync();

            ViewBag.Meals = meals;
            ViewBag.Portions = portions;
            return View(attendance);
        }

        public async Task<IActionResult> WasteHistory(DateTime? startDate, DateTime? endDate, string? search)
        {
            var query = _context.FoodWaste
                .Include(w => w.Meal)
                .Include(w => w.RecordedByUser)
                .AsQueryable();

            if (startDate.HasValue)
                query = query.Where(w => w.WasteDate.Date >= startDate.Value.Date);
            if (endDate.HasValue)
                query = query.Where(w => w.WasteDate.Date <= endDate.Value.Date);
            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(w => w.FoodItem.Contains(search));

            var records = await query
                .OrderByDescending(w => w.WasteDate)
                .Take(100)
                .ToListAsync();

            ViewBag.StartDate = startDate;
            ViewBag.EndDate = endDate;
            ViewBag.Search = search;
            return View(records);
        }
    }
}
