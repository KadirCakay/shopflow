using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ShopFlow.Domain.Catalog;
using ShopFlow.Domain.Common;

namespace ShopFlow.Infrastructure.Persistence.Seed;

/// <summary>
/// Demo catalog: 6 top-level categories, 8 sub-categories and 40 products with real photos
/// (public-domain / CC0 images in <c>web/public/images/products</c>, see docs/IMAGE_CREDITS.md).
/// Brands are fictional; book publishers are real.
/// </summary>
internal sealed partial class CatalogSeeder(AppDbContext db, ILogger<CatalogSeeder> logger) : ISeeder
{
    /// <summary>Images of the first version of the demo data; products still using one are upgraded.</summary>
    private const string PlaceholderImagePrefix = "https://picsum.photos/";

    public int Order => 1;

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        if (await db.Categories.AnyAsync(cancellationToken))
        {
            await UpgradeDemoProductsAsync(cancellationToken);
            return;
        }

        var categories = new Dictionary<string, Category>();
        Category Add(string name, string? parent = null)
        {
            var category = new Category(name, Slug.FromText(name), parent is null ? null : categories[parent].Id);
            categories[name] = category;
            db.Categories.Add(category);
            return category;
        }

        Add("Electronics");
        Add("Laptops", "Electronics");
        Add("Phones", "Electronics");
        Add("Accessories", "Electronics");
        Add("Home & Living");
        Add("Kitchen", "Home & Living");
        Add("Decoration", "Home & Living");
        Add("Sports & Outdoor");
        Add("Camping", "Sports & Outdoor");
        Add("Fitness", "Sports & Outdoor");
        Add("Books");
        Add("Fashion");
        Add("Shoes", "Fashion");
        Add("Toys & Games");

        foreach (var item in Products)
        {
            db.Products.Add(new Product(
                item.Name,
                item.Slug,
                item.Description,
                item.Price,
                item.Stock,
                categories[item.Category].Id,
                ImagePath(item.Slug),
                item.Brand,
                item.ListPrice));
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Databases created by the first version of the demo data have placeholder images and no brands or
    /// discounts. Untouched demo products (still on a placeholder image) get the current data; anything an
    /// admin changed is left alone. Stock is never touched.
    /// </summary>
    private async Task UpgradeDemoProductsAsync(CancellationToken cancellationToken)
    {
        var placeholders = await db.Products
            .Where(p => p.ImageUrl != null && p.ImageUrl.StartsWith(PlaceholderImagePrefix))
            .ToDictionaryAsync(p => p.Slug, cancellationToken);
        if (placeholders.Count == 0)
        {
            return;
        }

        foreach (var item in Products)
        {
            var product = placeholders.GetValueOrDefault(item.Slug)
                ?? (item.PreviousSlug is null ? null : placeholders.GetValueOrDefault(item.PreviousSlug));
            if (product is null)
            {
                continue;
            }

            product.UpdateDetails(item.Name, item.Slug, item.Description, product.CategoryId, ImagePath(item.Slug), item.Brand);
            product.ChangePrice(item.Price, item.ListPrice);
        }

        await db.SaveChangesAsync(cancellationToken);
        LogUpgraded(logger, placeholders.Count);
    }

    private static string ImagePath(string slug) => $"/images/products/{slug}.jpg";

    [LoggerMessage(Level = LogLevel.Information, Message = "Upgraded {Count} demo products to the current catalog data")]
    private static partial void LogUpgraded(ILogger logger, int count);

    private sealed record SeedProduct(
        string Name,
        string Category,
        string Brand,
        decimal Price,
        decimal? ListPrice,
        int Stock,
        string Description,
        string? PreviousSlug = null)
    {
        public string Slug => Domain.Common.Slug.FromText(Name);
    }

    private static readonly SeedProduct[] Products =
    [
        new("UltraBook Pro 14", "Laptops", "Nordbyte", 42999.00m, 47999.00m, 12,
            "A 14-inch aluminium laptop that weighs just 1.3 kg. 16 GB RAM, 1 TB SSD and an all-day battery make it ideal for work and travel. The 2.8K display covers 100% of the sRGB colour space."),
        new("WorkMate 15 Business Laptop", "Laptops", "Nordbyte", 31499.90m, null, 8,
            "A durable 15.6-inch business laptop with a full-size keyboard, fingerprint reader and up to 14 hours of battery life. Comes with a 3-year warranty."),
        new("GamerX 17 RTX", "Laptops", "Voltix", 64999.00m, 69999.00m, 4,
            "A 17-inch gaming laptop with a 165 Hz display, RTX graphics and a vapour-chamber cooling system that stays quiet under load."),
        new("StudyBook 13", "Laptops", "Lumio", 18999.00m, null, 20,
            "A light and affordable 13-inch laptop for students. 8 GB RAM, 512 GB SSD and a comfortable backlit keyboard."),
        new("Pixelon 9 Smartphone", "Phones", "Pixelon", 28999.00m, 32999.00m, 15,
            "A 6.3-inch OLED phone with a triple camera, 5G and 128 GB of storage. Water resistant (IP68) and charges to 50% in 20 minutes."),
        new("Nova Lite 5G", "Phones", "Lumio", 12499.00m, null, 30,
            "A budget 5G phone with a 6.5-inch 90 Hz screen and a 5000 mAh battery that easily lasts two days."),
        new("FoldMax Z", "Phones", "Pixelon", 74999.00m, null, 3,
            "A foldable smartphone that opens into a 7.6-inch tablet. Multitask with three apps side by side."),
        new("Wireless Mouse M2", "Accessories", "Voltix", 449.90m, 599.90m, 120,
            "An ergonomic silent-click wireless mouse with USB-C charging. One charge lasts up to 70 days."),
        new("Mechanical Keyboard K87", "Accessories", "Voltix", 1899.00m, null, 45,
            "A tenkeyless mechanical keyboard with tactile brown switches and per-key RGB backlighting."),
        new("Noise Cancelling Headphones", "Accessories", "Sonora", 5499.00m, 6499.00m, 25,
            "Over-ear headphones with adaptive active noise cancelling, 30 hours of battery and a foldable design with a travel case."),
        new("65W USB-C GaN Charger", "Accessories", "Nordbyte", 899.00m, null, 60,
            "A compact 65 W GaN charger that powers a laptop, tablet or phone from one USB-C port. Includes a 1.8 m cable.",
            PreviousSlug: "usb-c-hub-7-in-1"),
        new("27-inch 4K Monitor", "Electronics", "Lumio", 11999.00m, 13499.00m, 10,
            "A 27-inch 4K IPS monitor with USB-C power delivery and a height-adjustable stand. Factory colour calibrated."),
        new("Smart Watch Active", "Electronics", "Pixelon", 3999.00m, null, 35,
            "Track workouts, heart rate, sleep and GPS routes. Swim-proof, with up to 7 days of battery life."),
        new("Bluetooth Speaker Mini", "Electronics", "Sonora", 1299.00m, null, 1,
            "A waterproof pocket speaker with surprisingly deep bass and 12 hours of playback. Last unit in stock!"),
        new("Espresso Machine Barista", "Kitchen", "Brava", 8999.00m, 10499.00m, 9,
            "A 15-bar espresso machine with a steam wand for silky milk foam. Brews one or two cups at a time."),
        new("Cast Iron Skillet 28 cm", "Kitchen", "Ironleaf", 1149.00m, null, 40,
            "A pre-seasoned cast iron pan that works on every cooktop, in the oven and over a campfire. Lasts for generations."),
        new("Chef's Knife 20 cm", "Kitchen", "Ironleaf", 1499.00m, null, 25,
            "A forged stainless-steel chef's knife with a full tang and an ergonomic handle. Hand-sharpened to 15 degrees."),
        new("2-Slice Toaster", "Kitchen", "Brava", 1299.00m, 1599.00m, 18,
            "A brushed-steel toaster with extra-wide slots, 7 browning levels and defrost and reheat functions.",
            PreviousSlug: "air-fryer-xl"),
        new("Ceramic Dinner Set (24 pcs)", "Kitchen", "Terra Home", 2899.00m, null, 0,
            "Hand-glazed ceramic dinnerware for six people: dinner plates, side plates, bowls and mugs. Dishwasher safe."),
        new("Linen Throw Pillow", "Decoration", "Terra Home", 349.00m, null, 80,
            "A washed linen pillow cover with a feather-soft insert. 45 × 45 cm with a hidden zip."),
        new("Scandinavian Floor Lamp", "Decoration", "Nordhem", 2499.00m, 2999.00m, 14,
            "A minimal floor lamp with an adjustable metal shade. Gives a warm reading light next to a sofa or armchair."),
        new("Wall Clock Minimal", "Decoration", "Nordhem", 599.00m, null, 33,
            "A silent 30 cm wall clock with a sweep movement: no ticking. Clean, easy-to-read dial."),
        new("Indoor Plant Pot Set", "Decoration", "Terra Home", 449.00m, null, 50,
            "A set of three terracotta pots with drainage holes and saucers, in three sizes."),
        new("2-Person Dome Tent", "Camping", "Trailpeak", 2799.00m, 3299.00m, 11,
            "A waterproof dome tent for two that sets up in five minutes. Two doors, two vestibules, 2.1 kg."),
        new("Insulated Steel Thermos 1 L", "Camping", "Trailpeak", 749.00m, null, 16,
            "A double-wall vacuum flask that keeps drinks hot for 24 hours or cold for 48. The lid doubles as a cup.",
            PreviousSlug: "sleeping-bag-5-c"),
        new("Camping Stove Compact", "Camping", "Trailpeak", 899.00m, null, 22,
            "A foldable gas stove with piezo ignition. Boils a litre of water in under four minutes."),
        new("Adjustable Dumbbells 2x20 kg", "Fitness", "FitCore", 4299.00m, null, 7,
            "A pair of quick-change adjustable dumbbells from 2.5 to 20 kg each. Replaces 16 pairs of weights."),
        new("Yoga Mat Pro 6 mm", "Fitness", "FitCore", 749.00m, 899.00m, 55,
            "A 6 mm non-slip yoga mat made of eco-friendly TPE. Light, washable and comes with a carry strap."),
        new("Cast Iron Kettlebell 20 kg", "Fitness", "FitCore", 1299.00m, null, 15,
            "A single-cast iron kettlebell with a wide, textured handle for swings, cleans and goblet squats.",
            PreviousSlug: "resistance-band-set"),
        new("Running Shoes Air Flow", "Shoes", "Strideon", 3299.00m, 3899.00m, 27,
            "Breathable running shoes with a responsive cushioned sole and a reflective heel for evening runs."),
        new("Leather Oxford Shoes", "Shoes", "Oakhide", 4199.00m, null, 9,
            "Classic oxford shoes in full-grain leather with a Goodyear-welted sole that can be resoled.",
            PreviousSlug: "leather-chelsea-boots"),
        new("Classic White Sneakers", "Shoes", "Strideon", 2199.00m, null, 40,
            "Everyday leather sneakers with a cushioned insole. Goes with everything."),
        new("Denim Jacket", "Fashion", "Bluewell", 1799.00m, 2299.00m, 19,
            "A classic fit jacket in stone-washed denim with metal buttons and two chest pockets."),
        new("Merino Wool Sweater", "Fashion", "Bluewell", 2399.00m, null, 13,
            "A soft striped merino wool sweater with a crew neck. Warm, breathable and does not itch."),
        new("Clean Code", "Books", "Prentice Hall", 649.00m, null, 30,
            "Robert C. Martin's handbook of agile software craftsmanship: how to write code that others can read and change."),
        new("Designing Data-Intensive Applications", "Books", "O'Reilly Media", 899.00m, 999.00m, 21,
            "Martin Kleppmann explains the big ideas behind reliable, scalable and maintainable data systems."),
        new("The Pragmatic Programmer", "Books", "Addison-Wesley", 699.00m, null, 26,
            "Your journey to mastery, 20th anniversary edition, by David Thomas and Andrew Hunt."),
        new("Domain-Driven Design Distilled", "Books", "Addison-Wesley", 549.00m, null, 17,
            "Vaughn Vernon's concise introduction to strategic and tactical domain-driven design."),
        new("Wooden Chess Set", "Toys & Games", "Playwise", 1199.00m, 1399.00m, 12,
            "A hand-finished wooden chess set with weighted pieces and a folding board that doubles as a storage box.",
            PreviousSlug: "strategy-board-game-islands"),
        new("1000-Piece Puzzle: Istanbul", "Toys & Games", "Playwise", 379.00m, null, 44,
            "A panoramic 1000-piece puzzle of the Bosphorus at sunset. Finished size 68 × 48 cm."),
    ];
}
