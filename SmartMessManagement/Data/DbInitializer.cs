using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SmartMessManagement.Models;

namespace SmartMessManagement.Data
{
    public static class DbInitializer
    {
        public static void Initialize(ApplicationDbContext context)
        {
            context.Database.EnsureCreated();

            var passwordHasher = new PasswordHasher<User>();

            // 1. Seed Administrator
            if (!context.Users.Any(u => u.Email == "admin@smartmess.com"))
            {
                var admin = new User
                {
                    FullName = "College Mess Admin",
                    Email = "admin@smartmess.com",
                    Role = "Administrator",
                    CreatedAt = DateTime.Now
                };
                admin.PasswordHash = passwordHasher.HashPassword(admin, "Admin@123");
                context.Users.Add(admin);
            }

            // 2. Seed Mess Staff
            if (!context.Users.Any(u => u.Email == "staff@smartmess.com"))
            {
                var staff = new User
                {
                    FullName = "Marwadi Mess Staff",
                    Email = "staff@smartmess.com",
                    Role = "Staff",
                    CreatedAt = DateTime.Now
                };
                staff.PasswordHash = passwordHasher.HashPassword(staff, "Staff@123");
                context.Users.Add(staff);
            }

            // 3. Seed Student
            if (!context.Users.Any(u => u.Email == "student@smartmess.com"))
            {
                var student = new User
                {
                    FullName = "Aryan Sharma",
                    Email = "student@smartmess.com",
                    Role = "Student",
                    CreatedAt = DateTime.Now
                };
                student.PasswordHash = passwordHasher.HashPassword(student, "Student@123");
                context.Users.Add(student);
            }

            context.SaveChanges();

            // 4. Clean out any legacy non-Marwadi menus and deduplicate
            CleanLegacyAndDuplicateMeals(context);

            // 5. Seed / Sync Marwadi University 7-Day Timetable
            SeedMarwadiUniversityWeeklyMenu(context);
        }

        public static void CleanLegacyAndDuplicateMeals(ApplicationDbContext context)
        {
            // 1. Remove all legacy meals that are NOT Marwadi University meals
            var legacyMeals = context.Meals
                .Where(m => m.MenuDescription == null || !m.MenuDescription.Contains("Marwadi University"))
                .ToList();

            if (legacyMeals.Any())
            {
                var legacyIds = legacyMeals.Select(m => m.MealID).ToList();

                var items = context.MenuItems.Where(i => legacyIds.Contains(i.MealID)).ToList();
                context.MenuItems.RemoveRange(items);

                var att = context.MealAttendances.Where(a => legacyIds.Contains(a.MealID)).ToList();
                context.MealAttendances.RemoveRange(att);

                var portions = context.PortionPreferences.Where(p => legacyIds.Contains(p.MealID)).ToList();
                context.PortionPreferences.RemoveRange(portions);

                var ratings = context.MealRatings.Where(r => legacyIds.Contains(r.MealID)).ToList();
                context.MealRatings.RemoveRange(ratings);

                var waste = context.FoodWaste.Where(w => legacyIds.Contains(w.MealID)).ToList();
                context.FoodWaste.RemoveRange(waste);

                var bookings = context.MealBookings.Where(b => legacyIds.Contains(b.MealID)).ToList();
                context.MealBookings.RemoveRange(bookings);

                context.Meals.RemoveRange(legacyMeals);
                context.SaveChanges();
            }

            // 2. Remove any duplicate meals for the same date and meal type (keeping only the newest one)
            var allMeals = context.Meals.OrderByDescending(m => m.MealID).ToList();
            var seenKeys = new HashSet<string>();
            var duplicatesToDelete = new List<Meal>();

            foreach (var m in allMeals)
            {
                string key = $"{m.MealDate:yyyy-MM-dd}_{m.MealName.Trim().ToLower()}";
                if (seenKeys.Contains(key))
                {
                    duplicatesToDelete.Add(m);
                }
                else
                {
                    seenKeys.Add(key);
                }
            }

            if (duplicatesToDelete.Any())
            {
                var dupIds = duplicatesToDelete.Select(m => m.MealID).ToList();
                var dupItems = context.MenuItems.Where(i => dupIds.Contains(i.MealID)).ToList();
                context.MenuItems.RemoveRange(dupItems);

                var dupAtt = context.MealAttendances.Where(a => dupIds.Contains(a.MealID)).ToList();
                context.MealAttendances.RemoveRange(dupAtt);

                var dupPortions = context.PortionPreferences.Where(p => dupIds.Contains(p.MealID)).ToList();
                context.PortionPreferences.RemoveRange(dupPortions);

                var dupRatings = context.MealRatings.Where(r => dupIds.Contains(r.MealID)).ToList();
                context.MealRatings.RemoveRange(dupRatings);

                var dupWaste = context.FoodWaste.Where(w => dupIds.Contains(w.MealID)).ToList();
                context.FoodWaste.RemoveRange(dupWaste);

                context.Meals.RemoveRange(duplicatesToDelete);
                context.SaveChanges();
            }
        }

        public static void SeedMarwadiUniversityWeeklyMenu(ApplicationDbContext context, bool forceReload = false)
        {
            CleanLegacyAndDuplicateMeals(context);

            var today = DateTime.Today;

            // Check if upcoming Marwadi University meals exist for today
            bool hasTodayMenu = context.Meals.Any(m => m.MealDate.Date == today && m.MenuDescription != null && m.MenuDescription.Contains("Marwadi University"));

            if (hasTodayMenu && !forceReload)
            {
                return;
            }

            var breakfastStart = new TimeSpan(7, 0, 0);
            var breakfastEnd = new TimeSpan(9, 0, 0);

            var lunchStart = new TimeSpan(11, 30, 0);
            var lunchEnd = new TimeSpan(14, 15, 0);

            var hiTeaStart = new TimeSpan(16, 0, 0);
            var hiTeaEnd = new TimeSpan(17, 30, 0);

            var dinnerStart = new TimeSpan(19, 30, 0);
            var dinnerEnd = new TimeSpan(21, 30, 0);

            // Calculate start of current week (Monday)
            int diff = (7 + (today.DayOfWeek - DayOfWeek.Monday)) % 7;
            var currentMonday = today.AddDays(-1 * diff);

            // 7 Days Weekly Pure Veg Menu
            var weekSchedule = new Dictionary<DayOfWeek, (
                (string desc, (string dish, string cat, int cal, decimal prot)[] items) breakfast,
                (string desc, (string dish, string cat, int cal, decimal prot)[] items) lunch,
                (string desc, (string dish, string cat, int cal, decimal prot)[] items) hiTea,
                (string desc, (string dish, string cat, int cal, decimal prot)[] items) dinner
            )>
            {
                // MONDAY
                [DayOfWeek.Monday] = (
                    ("Tea, Coffee, Milk, Papdi/Kadhi, Sambhara, Poha, Seasonal Fruits", new[]
                    {
                        ("Poha", "Main Course", 210, 4.0m),
                        ("Papdi & Kadhi", "Main Course", 280, 6.5m),
                        ("Sambhara (Gujarati Salad)", "Side", 65, 1.5m),
                        ("Seasonal Fruits (Banana)", "Side", 105, 1.3m),
                        ("Tea / Coffee / Milk", "Beverage", 90, 2.8m)
                    }),
                    ("Roti, White Rice, Dal Tadka, Bhindi Masala, Aloo, Rajma Masala, Butter Milk, Pickle, Lemon, Onion", new[]
                    {
                        ("Roti", "Breads", 110, 3.5m),
                        ("White Rice", "Main Course", 180, 3.8m),
                        ("Dal Tadka", "Main Course", 175, 8.5m),
                        ("Bhindi Masala", "Main Course", 140, 3.0m),
                        ("Aloo Curry", "Main Course", 160, 2.5m),
                        ("Rajma Masala", "Main Course", 210, 9.0m),
                        ("Fresh Butter Milk", "Beverage", 55, 2.2m),
                        ("Pickle, Lemon & Onion", "Side", 30, 0.5m)
                    }),
                    ("Tea, Coffee, Milk, Poha-mix / Spicy Chavdo Ghatiya", new[]
                    {
                        ("Poha-mix / Spicy Chavdo", "Snacks", 190, 3.5m),
                        ("Ghatiya & Papdi", "Snacks", 220, 4.0m),
                        ("Tea / Coffee / Milk", "Beverage", 90, 2.8m)
                    }),
                    ("Roti, Masala Khichdi (spicy), Sev Tamatar, Plain Paratha, Bhakhri, Lahsun Chutney, Butter Milk, Lemon, Onion, Tea", new[]
                    {
                        ("Spicy Masala Khichdi", "Main Course", 230, 6.8m),
                        ("Sev Tamatar Sabzi", "Main Course", 195, 4.5m),
                        ("Plain Paratha & Roti", "Breads", 180, 4.0m),
                        ("Kathiyawadi Bhakhri", "Breads", 160, 3.8m),
                        ("Spicy Lahsun (Garlic) Chutney", "Side", 50, 1.0m),
                        ("Butter Milk", "Beverage", 55, 2.2m),
                        ("Hot Tea", "Beverage", 80, 2.0m)
                    })
                ),

                // TUESDAY
                [DayOfWeek.Tuesday] = (
                    ("Tea, Coffee, Milk, Masala Poha, Moong", new[]
                    {
                        ("Masala Poha", "Main Course", 220, 4.2m),
                        ("Boiled Moong Sprouts", "Side", 130, 7.5m),
                        ("Tea / Coffee / Milk", "Beverage", 90, 2.8m)
                    }),
                    ("Roti, Plain Rice, Tindora Aloo / Dudhi Chana, Dal Tadka, Desi Chana, Butter Milk, Pickle, Lemon, Onion", new[]
                    {
                        ("Roti", "Breads", 110, 3.5m),
                        ("Plain Rice", "Main Course", 180, 3.8m),
                        ("Tindora Aloo / Dudhi Chana", "Main Course", 150, 4.0m),
                        ("Desi Chana Masala", "Main Course", 190, 8.0m),
                        ("Dal Tadka", "Main Course", 175, 8.5m),
                        ("Fresh Butter Milk", "Beverage", 55, 2.2m),
                        ("Pickle, Lemon & Onion", "Side", 30, 0.5m)
                    }),
                    ("Tea, Coffee, Milk, Misal Pav", new[]
                    {
                        ("Spicy Misal Pav with Farsan", "Snacks", 310, 8.5m),
                        ("Tea / Coffee / Milk", "Beverage", 90, 2.8m)
                    }),
                    ("Tawa Roti, Jeera Rice, Dal Fry, Special Paneer Sabzi, Shira (Sweet), Butter Milk, Pickle, Papad, Lemon, Onion", new[]
                    {
                        ("Special Paneer Sabzi", "Main Course", 290, 13.5m),
                        ("Dal Fry", "Main Course", 180, 8.2m),
                        ("Jeera Rice", "Main Course", 200, 4.0m),
                        ("Tawa Roti", "Breads", 110, 3.5m),
                        ("Shira / Halwa (Sweet)", "Dessert", 260, 3.5m),
                        ("Papad & Pickle", "Side", 45, 1.2m),
                        ("Butter Milk", "Beverage", 55, 2.2m)
                    })
                ),

                // WEDNESDAY
                [DayOfWeek.Wednesday] = (
                    ("Tea, Coffee, Milk, Tawa Thepla, Aloo Sukhi Bhaji, Poha", new[]
                    {
                        ("Gujarati Methi Thepla (Tawa)", "Breads", 160, 4.5m),
                        ("Aloo Sukhi Bhaji", "Main Course", 150, 2.5m),
                        ("Poha", "Main Course", 210, 4.0m),
                        ("Tea / Coffee / Milk", "Beverage", 90, 2.8m)
                    }),
                    ("Roti, Plain Rice, Cauliflower Sabzi, Mix Kathol (Pulses), Green Salad, Butter Milk, Pickle, Lemon, Onion", new[]
                    {
                        ("Roti", "Breads", 110, 3.5m),
                        ("Plain Rice", "Main Course", 180, 3.8m),
                        ("Cauliflower (Bhokli) Sabzi", "Main Course", 140, 3.2m),
                        ("Mix Kathol / Pulses Curry", "Main Course", 190, 8.8m),
                        ("Fresh Green Salad", "Side", 45, 1.5m),
                        ("Butter Milk", "Beverage", 55, 2.2m),
                        ("Pickle, Lemon & Onion", "Side", 30, 0.5m)
                    }),
                    ("Tea, Coffee, Milk, Pani Puri / Aloo Matar Sandwich", new[]
                    {
                        ("Pani Puri (Crispy Puris with Mint Water)", "Snacks", 180, 3.0m),
                        ("Aloo Matar Grilled Sandwich", "Snacks", 240, 5.5m),
                        ("Tea / Coffee / Milk", "Beverage", 90, 2.8m)
                    }),
                    ("Roti, Mexican Rice, Boondi Raita, Aloo Bhujia, Dal Tadka, Butter Milk, Lemon, Onion", new[]
                    {
                        ("Mexican Spiced Rice", "Main Course", 230, 5.0m),
                        ("Aloo Bhujia Sabzi", "Main Course", 170, 3.0m),
                        ("Dal Tadka", "Main Course", 175, 8.5m),
                        ("Boondi Raita", "Side", 110, 3.2m),
                        ("Hot Roti", "Breads", 110, 3.5m),
                        ("Butter Milk", "Beverage", 55, 2.2m)
                    })
                ),

                // THURSDAY
                [DayOfWeek.Thursday] = (
                    ("Tea, Coffee, Milk, Bread Butter Jam, Bread Toast, Poha, Seasonal Fruits", new[]
                    {
                        ("Bread Butter & Jam / Toast", "Main Course", 220, 5.0m),
                        ("Poha", "Main Course", 210, 4.0m),
                        ("Fresh Seasonal Fruits", "Side", 95, 1.1m),
                        ("Tea / Coffee / Milk", "Beverage", 90, 2.8m)
                    }),
                    ("Roti, Plain Rice, Lauki Chana, Guvar Sabzi, Aloo Palak, Butter Milk, Pickle, Lemon, Onion", new[]
                    {
                        ("Roti", "Breads", 110, 3.5m),
                        ("Plain Rice", "Main Course", 180, 3.8m),
                        ("Lauki Chana Dal", "Main Course", 160, 6.0m),
                        ("Aloo Palak", "Main Course", 150, 3.8m),
                        ("Guvar Phali Sabzi", "Main Course", 130, 3.2m),
                        ("Butter Milk", "Beverage", 55, 2.2m),
                        ("Pickle, Lemon & Onion", "Side", 30, 0.5m)
                    }),
                    ("Tea, Coffee, Milk, Chinese Frankie / Samosa with Chutney", new[]
                    {
                        ("Chinese Veg Frankie Roll", "Snacks", 240, 5.0m),
                        ("Crispy Samosa with Mint Chutney", "Snacks", 220, 4.0m),
                        ("Tea / Coffee / Milk", "Beverage", 90, 2.8m)
                    }),
                    ("Roti, Coriander Rice, Dal Tadka / Mixed Dal, Onion Pakoda Kadhi, Soya Vadi, Butter Milk, Lemon, Onion", new[]
                    {
                        ("Onion Pakoda Kadhi", "Main Course", 210, 6.5m),
                        ("Soya Vadi Masala", "Main Course", 220, 14.0m),
                        ("Dal Tadka / Mixed Dal", "Main Course", 175, 8.5m),
                        ("Coriander Rice", "Main Course", 195, 4.0m),
                        ("Roti", "Breads", 110, 3.5m),
                        ("Butter Milk", "Beverage", 55, 2.2m)
                    })
                ),

                // FRIDAY
                [DayOfWeek.Friday] = (
                    ("Tea, Coffee, Milk, Medu Vada, Sambhar, Coconut Chutney, Poha", new[]
                    {
                        ("Crispy Medu Vada (2 pcs)", "Main Course", 260, 7.0m),
                        ("Hot Vegetable Sambhar", "Side", 90, 3.5m),
                        ("Coconut Chutney", "Side", 70, 1.2m),
                        ("Poha", "Main Course", 210, 4.0m),
                        ("Tea / Coffee / Milk", "Beverage", 90, 2.8m)
                    }),
                    ("Roti, White Pulao, Gujarati Kadhi, Punjabi Dal, Chole-Puri, Butter Milk, Pickle, Lemon, Onion", new[]
                    {
                        ("Punjabi Chole Masala", "Main Course", 240, 9.5m),
                        ("Crispy Hot Puri", "Breads", 210, 3.8m),
                        ("Roti", "Breads", 110, 3.5m),
                        ("White Veg Pulao", "Main Course", 220, 4.5m),
                        ("Gujarati Sweet Kadhi", "Side", 120, 3.2m),
                        ("Butter Milk", "Beverage", 55, 2.2m),
                        ("Pickle, Lemon & Onion", "Side", 30, 0.5m)
                    }),
                    ("Tea, Coffee, Milk, Mysore Bonda", new[]
                    {
                        ("Hot Mysore Bonda with Chutney", "Snacks", 260, 5.5m),
                        ("Tea / Coffee / Milk", "Beverage", 90, 2.8m)
                    }),
                    ("Litti Chokha / Dal Baati, Aloo Chokha, Dal, Plain Rice, Churma, Roti, Butter Milk, Garlic Chutney, Puran Poli", new[]
                    {
                        ("Dal Baati / Litti with Ghee", "Main Course", 340, 9.0m),
                        ("Aloo Chokha", "Main Course", 160, 3.0m),
                        ("Baati Dal", "Main Course", 180, 8.5m),
                        ("Puran Poli / Churma (Sweet)", "Dessert", 290, 4.5m),
                        ("Roti & Rice", "Breads", 180, 4.0m),
                        ("Garlic Chutney & Butter Milk", "Side", 75, 2.5m)
                    })
                ),

                // SATURDAY
                [DayOfWeek.Saturday] = (
                    ("Tea, Coffee, Milk, Upma, Stuffed Parathas", new[]
                    {
                        ("Vegetable Upma", "Main Course", 210, 4.5m),
                        ("Stuffed Aloo/Gobi Paratha", "Breads", 260, 6.0m),
                        ("Curd / Pickle", "Side", 60, 2.5m),
                        ("Tea / Coffee / Milk", "Beverage", 90, 2.8m)
                    }),
                    ("Roti, Plain Rice, Dal Tadka, White Chawli (Chouri) Masala, Lauki Kathol, Green Salad, Butter Milk, Pickle, Lemon, Onion", new[]
                    {
                        ("Roti", "Breads", 110, 3.5m),
                        ("Plain Rice", "Main Course", 180, 3.8m),
                        ("White Chawli (Chouri) Masala", "Main Course", 190, 8.5m),
                        ("Lauki Kathol", "Main Course", 150, 4.0m),
                        ("Dal Tadka", "Main Course", 175, 8.5m),
                        ("Green Salad", "Side", 45, 1.5m),
                        ("Butter Milk", "Beverage", 55, 2.2m)
                    }),
                    ("Tea, Coffee, Milk, Khasta Kachori (Dhokla)", new[]
                    {
                        ("Khasta Kachori / Khaman Dhokla", "Snacks", 230, 5.0m),
                        ("Tea / Coffee / Milk", "Beverage", 90, 2.8m)
                    }),
                    ("Paneer Biryani, Baby Potato Dum, Dal Makhani, Masala Roti, Cold Butter Milk, Lemon, Onion", new[]
                    {
                        ("Hyderabadi Paneer Biryani", "Main Course", 330, 12.0m),
                        ("Dum Baby Potato Curry", "Main Course", 180, 3.5m),
                        ("Dal Makhani", "Main Course", 240, 9.2m),
                        ("Masala Roti", "Breads", 130, 3.8m),
                        ("Cold Butter Milk", "Beverage", 55, 2.2m)
                    })
                ),

                // SUNDAY
                [DayOfWeek.Sunday] = (
                    ("Tea, Coffee, Milk, Dal Pakwan, Poha", new[]
                    {
                        ("Sindhi Dal Pakwan (Crispy Pakwan with Chana Dal)", "Main Course", 350, 9.5m),
                        ("Poha with Sev", "Main Course", 210, 4.0m),
                        ("Tea / Coffee / Milk", "Beverage", 90, 2.8m)
                    }),
                    ("Roti, Rice, Cheese Paneer Butter Masala / Paneer Angara, Dal Tadka, Butter Milk, Pickle, Lemon, Onion", new[]
                    {
                        ("Cheese Paneer Butter Masala", "Main Course", 360, 15.5m),
                        ("Paneer Angara (Smoky Gravy)", "Main Course", 310, 13.0m),
                        ("Dal Tadka", "Main Course", 175, 8.5m),
                        ("Jeera Rice", "Main Course", 200, 4.0m),
                        ("Tandoori / Butter Roti", "Breads", 130, 3.8m),
                        ("Butter Milk", "Beverage", 55, 2.2m),
                        ("Pickle, Lemon & Onion", "Side", 30, 0.5m)
                    }),
                    ("Tea, Coffee, Milk, Masala Maggi, Red Sauce Pasta", new[]
                    {
                        ("Masala Maggi (Extra Masala, Less Oil)", "Snacks", 270, 5.0m),
                        ("Red Sauce Italian Pasta", "Snacks", 250, 6.5m),
                        ("Tea / Coffee / Milk", "Beverage", 90, 2.8m)
                    }),
                    ("Pav Bhaji / Aloo Paratha, Bhaji Rice / Veg Biryani, Roti, Dahi (Curd), Butter Milk, Lemon, Onion", new[]
                    {
                        ("Special Mumbai Pav Bhaji (Butter Pav)", "Main Course", 360, 8.0m),
                        ("Aloo Paratha with Butter", "Breads", 250, 5.5m),
                        ("Tawa Bhaji Rice / Veg Biryani", "Main Course", 240, 5.0m),
                        ("Fresh Dahi (Curd)", "Side", 85, 4.0m),
                        ("Butter Milk", "Beverage", 55, 2.2m)
                    })
                )
            };

            // Seed 14 Days (Current week + Next week)
            for (int dayOffset = 0; dayOffset < 14; dayOffset++)
            {
                var targetDate = currentMonday.AddDays(dayOffset);
                var dow = targetDate.DayOfWeek;

                if (!weekSchedule.ContainsKey(dow)) continue;
                var plan = weekSchedule[dow];

                AddOrUpdateSession(context, targetDate, "Breakfast", breakfastStart, breakfastEnd, plan.breakfast.desc, plan.breakfast.items);
                AddOrUpdateSession(context, targetDate, "Lunch", lunchStart, lunchEnd, plan.lunch.desc, plan.lunch.items);
                AddOrUpdateSession(context, targetDate, "Hi-Tea", hiTeaStart, hiTeaEnd, plan.hiTea.desc, plan.hiTea.items);
                AddOrUpdateSession(context, targetDate, "Dinner", dinnerStart, dinnerEnd, plan.dinner.desc, plan.dinner.items);
            }

            context.SaveChanges();
        }

        private static void AddOrUpdateSession(
            ApplicationDbContext context,
            DateTime date,
            string mealName,
            TimeSpan start,
            TimeSpan end,
            string desc,
            (string dish, string cat, int cal, decimal prot)[] items)
        {
            var existing = context.Meals.FirstOrDefault(m => m.MealDate.Date == date.Date && m.MealName.ToLower() == mealName.ToLower());
            int mealId;

            if (existing != null)
            {
                existing.StartTime = start;
                existing.EndTime = end;
                existing.MenuDescription = $"Marwadi University — {desc}";
                mealId = existing.MealID;

                // Refresh dishes
                var oldDishes = context.MenuItems.Where(i => i.MealID == mealId).ToList();
                context.MenuItems.RemoveRange(oldDishes);
            }
            else
            {
                var newMeal = new Meal
                {
                    MealName = mealName,
                    MealDate = date.Date,
                    StartTime = start,
                    EndTime = end,
                    MenuDescription = $"Marwadi University — {desc}",
                    CreatedAt = DateTime.Now
                };
                context.Meals.Add(newMeal);
                context.SaveChanges();
                mealId = newMeal.MealID;
            }

            foreach (var item in items)
            {
                context.MenuItems.Add(new MenuItem
                {
                    MealID = mealId,
                    DishName = item.dish,
                    Category = item.cat,
                    Calories = item.cal,
                    Protein = item.prot,
                    IsVegetarian = true
                });
            }
        }
    }
}
