namespace SmartMessManagement.Models.ViewModels
{
    public class MealRatingViewModel
    {
        public int MealID { get; set; }
        public string MealName { get; set; } = string.Empty;
        public DateTime MealDate { get; set; }
        public List<MenuItemRating> Items { get; set; } = new();
    }

    public class MenuItemRating
    {
        public int MenuItemID { get; set; }
        public string DishName { get; set; } = string.Empty;
        public string? Category { get; set; }
        public bool IsVegetarian { get; set; }
        public int Rating { get; set; }
        public int? ExistingRating { get; set; }
    }
}
