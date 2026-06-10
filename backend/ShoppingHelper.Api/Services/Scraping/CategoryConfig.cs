namespace ShoppingHelper.Api.Services.Scraping;

/// <summary>
/// Defines search terms for each product category.
/// Used by scrapers to know what to search for on store websites.
/// </summary>
public static class CategoryConfig
{
    public static Dictionary<string, List<string>> SearchTerms => new()
    {
        ["Dairy & Eggs"] = new()
        {
            "milk", "eggs", "cheese", "yogurt", "butter", "cream", "sour cream",
            "cottage cheese", "cream cheese", "half and half"
        },
        ["Bakery & Bread"] = new()
        {
            "bread", "bagels", "croissant", "muffins", "tortillas", "buns",
            "rolls", "english muffins", "pita bread"
        },
        ["Meat & Seafood"] = new()
        {
            "chicken", "beef", "pork", "salmon", "shrimp", "turkey", "bacon",
            "sausage", "ground beef", "steak", "tuna", "fish"
        },
        ["Fruits & Vegetables"] = new()
        {
            "bananas", "apples", "oranges", "grapes", "strawberries", "blueberries",
            "spinach", "lettuce", "tomatoes", "potatoes", "onions", "avocados",
            "broccoli", "carrots", "bell peppers", "cucumber"
        },
        ["Beverages"] = new()
        {
            "orange juice", "coca-cola", "pepsi", "coffee", "tea", "water",
            "soda", "sports drink", "energy drink", "apple juice"
        },
        ["Pet Food"] = new()
        {
            "dog food", "cat food", "pet treats", "dog treats", "cat treats",
            "cat litter", "pet supplies", "dog bones"
        },
        ["Paper Products"] = new()
        {
            "toilet paper", "paper towels", "napkins", "tissues", "paper plates",
            "paper cups", "paper napkins"
        },
        ["Medication & Health"] = new()
        {
            "ibuprofen", "tylenol", "allergy relief", "vitamins", "first aid",
            "pain reliever", "cold medicine", "antacid", "bandaids"
        },
        ["Non-Food Items"] = new()
        {
            "dish soap", "laundry detergent", "trash bags", "cleaner",
            "all-purpose cleaner", "sponges", "aluminum foil", "plastic wrap",
            "ziploc bags", "bleach"
        },
        ["Snacks & Pantry"] = new()
        {
            "peanut butter", "pasta", "canned tuna", "potato chips", "granola bars",
            "crackers", "cereal", "oatmeal", "rice", "canned beans",
            "pasta sauce", "popcorn", "nuts", "trail mix"
        }
    };

    /// <summary>
    /// Gets search terms for a specific category name.
    /// </summary>
    public static List<string> GetTermsForCategory(string categoryName)
    {
        return SearchTerms.TryGetValue(categoryName, out var terms)
            ? terms
            : new List<string>();
    }
}
