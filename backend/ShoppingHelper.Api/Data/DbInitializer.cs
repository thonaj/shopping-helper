using ShoppingHelper.Api.Models;

namespace ShoppingHelper.Api.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(AppDbContext context)
    {
        if (context.Stores.Any() || context.Categories.Any())
            return;

        // --- Categories ---
        var categories = new List<Category>
        {
            new() { Name = "Dairy & Eggs", IsEnabled = true },
            new() { Name = "Bakery & Bread", IsEnabled = true },
            new() { Name = "Meat & Seafood", IsEnabled = true },
            new() { Name = "Fruits & Vegetables", IsEnabled = true },
            new() { Name = "Beverages", IsEnabled = true },
            new() { Name = "Pet Food", IsEnabled = true },
            new() { Name = "Paper Products", IsEnabled = true },
            new() { Name = "Medication & Health", IsEnabled = true },
            new() { Name = "Non-Food Items", IsEnabled = true },
            new() { Name = "Snacks & Pantry", IsEnabled = true },
        };

        context.Categories.AddRange(categories);
        await context.SaveChangesAsync();

        // --- Stores ---
        var stores = new List<Store>
        {
            new() { Name = "Walmart", WebsiteUrl = "https://www.walmart.com" },
            new() { Name = "Target", WebsiteUrl = "https://www.target.com" },
            new() { Name = "Kroger", WebsiteUrl = "https://www.kroger.com" },
            new() { Name = "Costco", WebsiteUrl = "https://www.costco.com" },
            new() { Name = "Aldi", WebsiteUrl = "https://www.aldi.us" },
            new() { Name = "Publix", WebsiteUrl = "https://www.publix.com" },
        };

        context.Stores.AddRange(stores);
        await context.SaveChangesAsync();

        // --- Products ---
        var dairyCat = categories[0];
        var bakeryCat = categories[1];
        var meatCat = categories[2];
        var produceCat = categories[3];
        var bevCat = categories[4];
        var petCat = categories[5];
        var paperCat = categories[6];
        var medCat = categories[7];
        var nonFoodCat = categories[8];
        var snackCat = categories[9];

        var products = new List<Product>
        {
            // Dairy & Eggs
            new() { Name = "Whole Milk (1 gal)", CategoryId = dairyCat.Id },
            new() { Name = "Large Eggs (12 ct)", CategoryId = dairyCat.Id },
            new() { Name = "Cheddar Cheese (8 oz)", CategoryId = dairyCat.Id },
            new() { Name = "Greek Yogurt (32 oz)", CategoryId = dairyCat.Id },
            new() { Name = "Butter (16 oz)", CategoryId = dairyCat.Id },

            // Bakery & Bread
            new() { Name = "White Bread (20 oz)", CategoryId = bakeryCat.Id },
            new() { Name = "Whole Wheat Bread (20 oz)", CategoryId = bakeryCat.Id },
            new() { Name = "Bagels (6 ct)", CategoryId = bakeryCat.Id },

            // Meat & Seafood
            new() { Name = "Chicken Breast (1 lb)", CategoryId = meatCat.Id },
            new() { Name = "Ground Beef 80/20 (1 lb)", CategoryId = meatCat.Id },
            new() { Name = "Salmon Fillet (1 lb)", CategoryId = meatCat.Id },
            new() { Name = "Bacon (16 oz)", CategoryId = meatCat.Id },

            // Fruits & Vegetables
            new() { Name = "Bananas (1 lb)", CategoryId = produceCat.Id },
            new() { Name = "Avocados (1 ct)", CategoryId = produceCat.Id },
            new() { Name = "Baby Spinach (5 oz)", CategoryId = produceCat.Id },
            new() { Name = "Tomatoes (1 lb)", CategoryId = produceCat.Id },
            new() { Name = "Potatoes (5 lb bag)", CategoryId = produceCat.Id },

            // Beverages
            new() { Name = "Orange Juice (64 oz)", CategoryId = bevCat.Id },
            new() { Name = "Coca-Cola (12 pk cans)", CategoryId = bevCat.Id },
            new() { Name = "Coffee (12 oz ground)", CategoryId = bevCat.Id },

            // Pet Food
            new() { Name = "Dry Dog Food (30 lb)", CategoryId = petCat.Id },
            new() { Name = "Wet Cat Food (24 ct)", CategoryId = petCat.Id },
            new() { Name = "Dog Treats (16 oz)", CategoryId = petCat.Id },

            // Paper Products
            new() { Name = "Toilet Paper (12 ct)", CategoryId = paperCat.Id },
            new() { Name = "Paper Towels (6 ct)", CategoryId = paperCat.Id },
            new() { Name = "Napkins (200 ct)", CategoryId = paperCat.Id },

            // Medication & Health
            new() { Name = "Ibuprofen (100 ct)", CategoryId = medCat.Id },
            new() { Name = "Allergy Relief (30 ct)", CategoryId = medCat.Id },
            new() { Name = "Multivitamins (60 ct)", CategoryId = medCat.Id },

            // Non-Food Items
            new() { Name = "Dish Soap (24 oz)", CategoryId = nonFoodCat.Id },
            new() { Name = "Laundry Detergent (50 oz)", CategoryId = nonFoodCat.Id },
            new() { Name = "Trash Bags (40 ct)", CategoryId = nonFoodCat.Id },
            new() { Name = "All-Purpose Cleaner (32 oz)", CategoryId = nonFoodCat.Id },

            // Snacks & Pantry
            new() { Name = "Peanut Butter (16 oz)", CategoryId = snackCat.Id },
            new() { Name = "Pasta (16 oz)", CategoryId = snackCat.Id },
            new() { Name = "Canned Tuna (5 oz)", CategoryId = snackCat.Id },
            new() { Name = "Potato Chips (8 oz)", CategoryId = snackCat.Id },
            new() { Name = "Granola Bars (12 ct)", CategoryId = snackCat.Id },
        };

        context.Products.AddRange(products);
        await context.SaveChangesAsync();

        // --- Prices (realistic per-store pricing) ---
        var walmart = stores[0];
        var target = stores[1];
        var kroger = stores[2];
        var costco = stores[3];
        var aldi = stores[4];
        var publix = stores[5];

        var prices = new List<Price>
        {
            // Walmart
            new() { StoreId = walmart.Id, ProductId = products[0].Id, Amount = 3.48m },
            new() { StoreId = walmart.Id, ProductId = products[1].Id, Amount = 2.97m },
            new() { StoreId = walmart.Id, ProductId = products[2].Id, Amount = 2.48m },
            new() { StoreId = walmart.Id, ProductId = products[3].Id, Amount = 4.98m },
            new() { StoreId = walmart.Id, ProductId = products[4].Id, Amount = 3.48m },
            new() { StoreId = walmart.Id, ProductId = products[5].Id, Amount = 1.48m },
            new() { StoreId = walmart.Id, ProductId = products[6].Id, Amount = 1.98m },
            new() { StoreId = walmart.Id, ProductId = products[7].Id, Amount = 2.98m },
            new() { StoreId = walmart.Id, ProductId = products[8].Id, Amount = 3.97m },
            new() { StoreId = walmart.Id, ProductId = products[9].Id, Amount = 4.97m },
            new() { StoreId = walmart.Id, ProductId = products[10].Id, Amount = 11.48m },
            new() { StoreId = walmart.Id, ProductId = products[11].Id, Amount = 4.97m },
            new() { StoreId = walmart.Id, ProductId = products[12].Id, Amount = 0.58m },
            new() { StoreId = walmart.Id, ProductId = products[13].Id, Amount = 0.98m },
            new() { StoreId = walmart.Id, ProductId = products[14].Id, Amount = 3.98m },
            new() { StoreId = walmart.Id, ProductId = products[15].Id, Amount = 1.98m },
            new() { StoreId = walmart.Id, ProductId = products[16].Id, Amount = 3.97m },
            new() { StoreId = walmart.Id, ProductId = products[17].Id, Amount = 3.48m },
            new() { StoreId = walmart.Id, ProductId = products[18].Id, Amount = 7.98m },
            new() { StoreId = walmart.Id, ProductId = products[19].Id, Amount = 5.98m },
            new() { StoreId = walmart.Id, ProductId = products[20].Id, Amount = 34.98m },
            new() { StoreId = walmart.Id, ProductId = products[21].Id, Amount = 18.48m },
            new() { StoreId = walmart.Id, ProductId = products[22].Id, Amount = 4.98m },
            new() { StoreId = walmart.Id, ProductId = products[23].Id, Amount = 8.97m },
            new() { StoreId = walmart.Id, ProductId = products[24].Id, Amount = 6.97m },
            new() { StoreId = walmart.Id, ProductId = products[25].Id, Amount = 2.48m },
            new() { StoreId = walmart.Id, ProductId = products[26].Id, Amount = 7.48m },
            new() { StoreId = walmart.Id, ProductId = products[27].Id, Amount = 12.97m },
            new() { StoreId = walmart.Id, ProductId = products[28].Id, Amount = 9.97m },
            new() { StoreId = walmart.Id, ProductId = products[29].Id, Amount = 2.48m },
            new() { StoreId = walmart.Id, ProductId = products[30].Id, Amount = 7.97m },
            new() { StoreId = walmart.Id, ProductId = products[31].Id, Amount = 6.97m },
            new() { StoreId = walmart.Id, ProductId = products[32].Id, Amount = 3.48m },
            new() { StoreId = walmart.Id, ProductId = products[33].Id, Amount = 1.48m },
            new() { StoreId = walmart.Id, ProductId = products[34].Id, Amount = 1.18m },
            new() { StoreId = walmart.Id, ProductId = products[35].Id, Amount = 3.48m },
            new() { StoreId = walmart.Id, ProductId = products[36].Id, Amount = 3.98m },

            // Target
            new() { StoreId = target.Id, ProductId = products[0].Id, Amount = 3.79m },
            new() { StoreId = target.Id, ProductId = products[1].Id, Amount = 2.79m },
            new() { StoreId = target.Id, ProductId = products[2].Id, Amount = 2.99m },
            new() { StoreId = target.Id, ProductId = products[3].Id, Amount = 5.49m },
            new() { StoreId = target.Id, ProductId = products[4].Id, Amount = 3.79m },
            new() { StoreId = target.Id, ProductId = products[5].Id, Amount = 1.79m },
            new() { StoreId = target.Id, ProductId = products[6].Id, Amount = 2.29m },
            new() { StoreId = target.Id, ProductId = products[7].Id, Amount = 3.29m },
            new() { StoreId = target.Id, ProductId = products[8].Id, Amount = 4.49m },
            new() { StoreId = target.Id, ProductId = products[9].Id, Amount = 5.49m },
            new() { StoreId = target.Id, ProductId = products[10].Id, Amount = 12.99m },
            new() { StoreId = target.Id, ProductId = products[11].Id, Amount = 5.49m },
            new() { StoreId = target.Id, ProductId = products[12].Id, Amount = 0.65m },
            new() { StoreId = target.Id, ProductId = products[13].Id, Amount = 1.29m },
            new() { StoreId = target.Id, ProductId = products[14].Id, Amount = 4.49m },
            new() { StoreId = target.Id, ProductId = products[15].Id, Amount = 2.49m },
            new() { StoreId = target.Id, ProductId = products[16].Id, Amount = 4.49m },
            new() { StoreId = target.Id, ProductId = products[17].Id, Amount = 3.79m },
            new() { StoreId = target.Id, ProductId = products[18].Id, Amount = 8.49m },
            new() { StoreId = target.Id, ProductId = products[19].Id, Amount = 6.49m },
            new() { StoreId = target.Id, ProductId = products[20].Id, Amount = 39.99m },
            new() { StoreId = target.Id, ProductId = products[21].Id, Amount = 19.99m },
            new() { StoreId = target.Id, ProductId = products[22].Id, Amount = 5.49m },
            new() { StoreId = target.Id, ProductId = products[23].Id, Amount = 9.99m },
            new() { StoreId = target.Id, ProductId = products[24].Id, Amount = 7.99m },
            new() { StoreId = target.Id, ProductId = products[25].Id, Amount = 2.99m },
            new() { StoreId = target.Id, ProductId = products[26].Id, Amount = 8.49m },
            new() { StoreId = target.Id, ProductId = products[27].Id, Amount = 14.99m },
            new() { StoreId = target.Id, ProductId = products[28].Id, Amount = 11.99m },
            new() { StoreId = target.Id, ProductId = products[29].Id, Amount = 2.99m },
            new() { StoreId = target.Id, ProductId = products[30].Id, Amount = 8.49m },
            new() { StoreId = target.Id, ProductId = products[31].Id, Amount = 7.99m },
            new() { StoreId = target.Id, ProductId = products[32].Id, Amount = 3.79m },
            new() { StoreId = target.Id, ProductId = products[33].Id, Amount = 1.79m },
            new() { StoreId = target.Id, ProductId = products[34].Id, Amount = 1.39m },
            new() { StoreId = target.Id, ProductId = products[35].Id, Amount = 3.79m },
            new() { StoreId = target.Id, ProductId = products[36].Id, Amount = 4.49m },

            // Kroger
            new() { StoreId = kroger.Id, ProductId = products[0].Id, Amount = 3.29m },
            new() { StoreId = kroger.Id, ProductId = products[1].Id, Amount = 3.19m },
            new() { StoreId = kroger.Id, ProductId = products[2].Id, Amount = 2.29m },
            new() { StoreId = kroger.Id, ProductId = products[3].Id, Amount = 4.79m },
            new() { StoreId = kroger.Id, ProductId = products[4].Id, Amount = 3.29m },
            new() { StoreId = kroger.Id, ProductId = products[5].Id, Amount = 1.69m },
            new() { StoreId = kroger.Id, ProductId = products[6].Id, Amount = 2.19m },
            new() { StoreId = kroger.Id, ProductId = products[7].Id, Amount = 3.19m },
            new() { StoreId = kroger.Id, ProductId = products[8].Id, Amount = 3.99m },
            new() { StoreId = kroger.Id, ProductId = products[9].Id, Amount = 4.99m },
            new() { StoreId = kroger.Id, ProductId = products[10].Id, Amount = 10.99m },
            new() { StoreId = kroger.Id, ProductId = products[11].Id, Amount = 4.99m },
            new() { StoreId = kroger.Id, ProductId = products[12].Id, Amount = 0.55m },
            new() { StoreId = kroger.Id, ProductId = products[13].Id, Amount = 1.19m },
            new() { StoreId = kroger.Id, ProductId = products[14].Id, Amount = 3.99m },
            new() { StoreId = kroger.Id, ProductId = products[15].Id, Amount = 2.29m },
            new() { StoreId = kroger.Id, ProductId = products[16].Id, Amount = 3.99m },
            new() { StoreId = kroger.Id, ProductId = products[17].Id, Amount = 3.29m },
            new() { StoreId = kroger.Id, ProductId = products[18].Id, Amount = 7.99m },
            new() { StoreId = kroger.Id, ProductId = products[19].Id, Amount = 5.99m },
            new() { StoreId = kroger.Id, ProductId = products[20].Id, Amount = 36.99m },
            new() { StoreId = kroger.Id, ProductId = products[21].Id, Amount = 17.99m },
            new() { StoreId = kroger.Id, ProductId = products[22].Id, Amount = 4.99m },
            new() { StoreId = kroger.Id, ProductId = products[23].Id, Amount = 8.99m },
            new() { StoreId = kroger.Id, ProductId = products[24].Id, Amount = 6.99m },
            new() { StoreId = kroger.Id, ProductId = products[25].Id, Amount = 2.29m },
            new() { StoreId = kroger.Id, ProductId = products[26].Id, Amount = 7.99m },
            new() { StoreId = kroger.Id, ProductId = products[27].Id, Amount = 13.99m },
            new() { StoreId = kroger.Id, ProductId = products[28].Id, Amount = 10.99m },
            new() { StoreId = kroger.Id, ProductId = products[29].Id, Amount = 2.29m },
            new() { StoreId = kroger.Id, ProductId = products[30].Id, Amount = 7.99m },
            new() { StoreId = kroger.Id, ProductId = products[31].Id, Amount = 6.99m },
            new() { StoreId = kroger.Id, ProductId = products[32].Id, Amount = 3.29m },
            new() { StoreId = kroger.Id, ProductId = products[33].Id, Amount = 1.29m },
            new() { StoreId = kroger.Id, ProductId = products[34].Id, Amount = 1.09m },
            new() { StoreId = kroger.Id, ProductId = products[35].Id, Amount = 3.29m },
            new() { StoreId = kroger.Id, ProductId = products[36].Id, Amount = 3.99m },

            // Costco
            new() { StoreId = costco.Id, ProductId = products[0].Id, Amount = 3.99m },
            new() { StoreId = costco.Id, ProductId = products[1].Id, Amount = 3.49m },
            new() { StoreId = costco.Id, ProductId = products[2].Id, Amount = 3.99m },
            new() { StoreId = costco.Id, ProductId = products[3].Id, Amount = 5.99m },
            new() { StoreId = costco.Id, ProductId = products[4].Id, Amount = 4.49m },
            new() { StoreId = costco.Id, ProductId = products[5].Id, Amount = 2.49m },
            new() { StoreId = costco.Id, ProductId = products[6].Id, Amount = 2.99m },
            new() { StoreId = costco.Id, ProductId = products[7].Id, Amount = 4.49m },
            new() { StoreId = costco.Id, ProductId = products[8].Id, Amount = 2.99m },
            new() { StoreId = costco.Id, ProductId = products[9].Id, Amount = 3.99m },
            new() { StoreId = costco.Id, ProductId = products[10].Id, Amount = 9.99m },
            new() { StoreId = costco.Id, ProductId = products[11].Id, Amount = 5.99m },
            new() { StoreId = costco.Id, ProductId = products[12].Id, Amount = 0.49m },
            new() { StoreId = costco.Id, ProductId = products[13].Id, Amount = 1.49m },
            new() { StoreId = costco.Id, ProductId = products[14].Id, Amount = 4.99m },
            new() { StoreId = costco.Id, ProductId = products[15].Id, Amount = 2.99m },
            new() { StoreId = costco.Id, ProductId = products[16].Id, Amount = 5.99m },
            new() { StoreId = costco.Id, ProductId = products[17].Id, Amount = 4.49m },
            new() { StoreId = costco.Id, ProductId = products[18].Id, Amount = 9.99m },
            new() { StoreId = costco.Id, ProductId = products[19].Id, Amount = 7.99m },
            new() { StoreId = costco.Id, ProductId = products[20].Id, Amount = 29.99m },
            new() { StoreId = costco.Id, ProductId = products[21].Id, Amount = 15.99m },
            new() { StoreId = costco.Id, ProductId = products[22].Id, Amount = 6.99m },
            new() { StoreId = costco.Id, ProductId = products[23].Id, Amount = 12.99m },
            new() { StoreId = costco.Id, ProductId = products[24].Id, Amount = 9.99m },
            new() { StoreId = costco.Id, ProductId = products[25].Id, Amount = 3.99m },
            new() { StoreId = costco.Id, ProductId = products[26].Id, Amount = 9.99m },
            new() { StoreId = costco.Id, ProductId = products[27].Id, Amount = 16.99m },
            new() { StoreId = costco.Id, ProductId = products[28].Id, Amount = 14.99m },
            new() { StoreId = costco.Id, ProductId = products[29].Id, Amount = 3.99m },
            new() { StoreId = costco.Id, ProductId = products[30].Id, Amount = 9.99m },
            new() { StoreId = costco.Id, ProductId = products[31].Id, Amount = 8.99m },
            new() { StoreId = costco.Id, ProductId = products[32].Id, Amount = 4.49m },
            new() { StoreId = costco.Id, ProductId = products[33].Id, Amount = 1.99m },
            new() { StoreId = costco.Id, ProductId = products[34].Id, Amount = 1.49m },
            new() { StoreId = costco.Id, ProductId = products[35].Id, Amount = 4.49m },
            new() { StoreId = costco.Id, ProductId = products[36].Id, Amount = 5.99m },

            // Aldi
            new() { StoreId = aldi.Id, ProductId = products[0].Id, Amount = 2.99m },
            new() { StoreId = aldi.Id, ProductId = products[1].Id, Amount = 2.49m },
            new() { StoreId = aldi.Id, ProductId = products[2].Id, Amount = 1.99m },
            new() { StoreId = aldi.Id, ProductId = products[3].Id, Amount = 3.99m },
            new() { StoreId = aldi.Id, ProductId = products[4].Id, Amount = 2.99m },
            new() { StoreId = aldi.Id, ProductId = products[5].Id, Amount = 1.19m },
            new() { StoreId = aldi.Id, ProductId = products[6].Id, Amount = 1.49m },
            new() { StoreId = aldi.Id, ProductId = products[7].Id, Amount = 2.49m },
            new() { StoreId = aldi.Id, ProductId = products[8].Id, Amount = 3.49m },
            new() { StoreId = aldi.Id, ProductId = products[9].Id, Amount = 3.99m },
            new() { StoreId = aldi.Id, ProductId = products[10].Id, Amount = 9.49m },
            new() { StoreId = aldi.Id, ProductId = products[11].Id, Amount = 3.99m },
            new() { StoreId = aldi.Id, ProductId = products[12].Id, Amount = 0.45m },
            new() { StoreId = aldi.Id, ProductId = products[13].Id, Amount = 0.79m },
            new() { StoreId = aldi.Id, ProductId = products[14].Id, Amount = 2.99m },
            new() { StoreId = aldi.Id, ProductId = products[15].Id, Amount = 1.69m },
            new() { StoreId = aldi.Id, ProductId = products[16].Id, Amount = 2.99m },
            new() { StoreId = aldi.Id, ProductId = products[17].Id, Amount = 2.49m },
            new() { StoreId = aldi.Id, ProductId = products[18].Id, Amount = 6.99m },
            new() { StoreId = aldi.Id, ProductId = products[19].Id, Amount = 4.99m },
            new() { StoreId = aldi.Id, ProductId = products[20].Id, Amount = 29.99m },
            new() { StoreId = aldi.Id, ProductId = products[21].Id, Amount = 14.99m },
            new() { StoreId = aldi.Id, ProductId = products[22].Id, Amount = 3.99m },
            new() { StoreId = aldi.Id, ProductId = products[23].Id, Amount = 7.49m },
            new() { StoreId = aldi.Id, ProductId = products[24].Id, Amount = 5.49m },
            new() { StoreId = aldi.Id, ProductId = products[25].Id, Amount = 1.99m },
            new() { StoreId = aldi.Id, ProductId = products[26].Id, Amount = 6.49m },
            new() { StoreId = aldi.Id, ProductId = products[27].Id, Amount = 10.99m },
            new() { StoreId = aldi.Id, ProductId = products[28].Id, Amount = 8.49m },
            new() { StoreId = aldi.Id, ProductId = products[29].Id, Amount = 1.99m },
            new() { StoreId = aldi.Id, ProductId = products[30].Id, Amount = 6.49m },
            new() { StoreId = aldi.Id, ProductId = products[31].Id, Amount = 5.49m },
            new() { StoreId = aldi.Id, ProductId = products[32].Id, Amount = 2.49m },
            new() { StoreId = aldi.Id, ProductId = products[33].Id, Amount = 0.99m },
            new() { StoreId = aldi.Id, ProductId = products[34].Id, Amount = 0.89m },
            new() { StoreId = aldi.Id, ProductId = products[35].Id, Amount = 2.49m },
            new() { StoreId = aldi.Id, ProductId = products[36].Id, Amount = 3.49m },

            // Publix
            new() { StoreId = publix.Id, ProductId = products[0].Id, Amount = 4.29m },
            new() { StoreId = publix.Id, ProductId = products[1].Id, Amount = 3.49m },
            new() { StoreId = publix.Id, ProductId = products[2].Id, Amount = 3.29m },
            new() { StoreId = publix.Id, ProductId = products[3].Id, Amount = 5.99m },
            new() { StoreId = publix.Id, ProductId = products[4].Id, Amount = 4.29m },
            new() { StoreId = publix.Id, ProductId = products[5].Id, Amount = 2.29m },
            new() { StoreId = publix.Id, ProductId = products[6].Id, Amount = 2.79m },
            new() { StoreId = publix.Id, ProductId = products[7].Id, Amount = 3.79m },
            new() { StoreId = publix.Id, ProductId = products[8].Id, Amount = 4.99m },
            new() { StoreId = publix.Id, ProductId = products[9].Id, Amount = 5.99m },
            new() { StoreId = publix.Id, ProductId = products[10].Id, Amount = 13.99m },
            new() { StoreId = publix.Id, ProductId = products[11].Id, Amount = 5.99m },
            new() { StoreId = publix.Id, ProductId = products[12].Id, Amount = 0.69m },
            new() { StoreId = publix.Id, ProductId = products[13].Id, Amount = 1.49m },
            new() { StoreId = publix.Id, ProductId = products[14].Id, Amount = 4.99m },
            new() { StoreId = publix.Id, ProductId = products[15].Id, Amount = 2.99m },
            new() { StoreId = publix.Id, ProductId = products[16].Id, Amount = 4.99m },
            new() { StoreId = publix.Id, ProductId = products[17].Id, Amount = 4.29m },
            new() { StoreId = publix.Id, ProductId = products[18].Id, Amount = 9.49m },
            new() { StoreId = publix.Id, ProductId = products[19].Id, Amount = 7.49m },
            new() { StoreId = publix.Id, ProductId = products[20].Id, Amount = 44.99m },
            new() { StoreId = publix.Id, ProductId = products[21].Id, Amount = 22.99m },
            new() { StoreId = publix.Id, ProductId = products[22].Id, Amount = 5.99m },
            new() { StoreId = publix.Id, ProductId = products[23].Id, Amount = 11.49m },
            new() { StoreId = publix.Id, ProductId = products[24].Id, Amount = 8.99m },
            new() { StoreId = publix.Id, ProductId = products[25].Id, Amount = 3.29m },
            new() { StoreId = publix.Id, ProductId = products[26].Id, Amount = 9.49m },
            new() { StoreId = publix.Id, ProductId = products[27].Id, Amount = 16.99m },
            new() { StoreId = publix.Id, ProductId = products[28].Id, Amount = 13.99m },
            new() { StoreId = publix.Id, ProductId = products[29].Id, Amount = 3.29m },
            new() { StoreId = publix.Id, ProductId = products[30].Id, Amount = 9.49m },
            new() { StoreId = publix.Id, ProductId = products[31].Id, Amount = 8.49m },
            new() { StoreId = publix.Id, ProductId = products[32].Id, Amount = 4.29m },
            new() { StoreId = publix.Id, ProductId = products[33].Id, Amount = 1.79m },
            new() { StoreId = publix.Id, ProductId = products[34].Id, Amount = 1.49m },
            new() { StoreId = publix.Id, ProductId = products[35].Id, Amount = 4.29m },
            new() { StoreId = publix.Id, ProductId = products[36].Id, Amount = 4.99m },
        };

        context.Prices.AddRange(prices);
        await context.SaveChangesAsync();
    }
}
