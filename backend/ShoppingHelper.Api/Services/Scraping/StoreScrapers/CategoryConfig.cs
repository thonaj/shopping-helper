namespace ShoppingHelper.Api.Services.Scraping.StoreScrapers;

/// <summary>
/// Maps category names to search terms used for scraping.
/// </summary>
public static class CategoryConfig
{
    private static readonly Dictionary<string, List<string>> CategoryTerms = new()
    {
        ["Dairy & Eggs"] = new() { "milk", "eggs", "cheese", "yogurt", "butter", "cream", "sour cream" },
        ["Bakery & Bread"] = new() { "bread", "bagels", "tortillas", "croissants", "muffins", "buns" },
        ["Meat & Seafood"] = new() { "chicken breast", "ground beef", "pork chops", "salmon", "shrimp", "bacon" },
        ["Fruits & Vegetables"] = new() { "bananas", "apples", "oranges", "lettuce", "tomatoes", "potatoes", "onions" },
        ["Beverages"] = new() { "coffee", "tea", "orange juice", "soda", "water", "gatorade" },
        ["Pet Food"] = new() { "dog food", "cat food", "dog treats", "cat litter", "pet supplies" },
        ["Paper Products"] = new() { "paper towels", "toilet paper", "napkins", "paper plates", "paper cups" },
        ["Medication & Health"] = new() { "tylenol", "ibuprofen", "bandaids", "vitamins", "first aid" },
        ["Non-Food Items"] = new() { "trash bags", "laundry detergent", "dish soap", "bleach", "paper towels" },
        ["Snacks & Pantry"] = new() { "chips", "cookies", "crackers", "peanut butter", "pasta", "canned tuna", "rice" }
    };

    public static List<string> GetTermsForCategory(string categoryName)
    {
        return CategoryTerms.TryGetValue(categoryName, out var terms)
            ? terms
            : new List<string>();
    }
}
