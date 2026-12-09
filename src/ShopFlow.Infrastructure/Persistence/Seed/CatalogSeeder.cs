using Microsoft.EntityFrameworkCore;
using ShopFlow.Domain.Catalog;
using ShopFlow.Domain.Common;

namespace ShopFlow.Infrastructure.Persistence.Seed;

/// <summary>Demo catalog: 6 top-level categories, 8 sub-categories and 40 products.</summary>
internal sealed class CatalogSeeder(AppDbContext db) : ISeeder
{
    public int Order => 1;

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        if (await db.Categories.AnyAsync(cancellationToken))
        {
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

        foreach (var (name, category, price, stock, description) in Products)
        {
            var slug = Slug.FromText(name);
            db.Products.Add(new Product(
                name,
                slug,
                description,
                price,
                stock,
                categories[category].Id,
                $"https://picsum.photos/seed/{slug}/600/600"));
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static readonly (string Name, string Category, decimal Price, int Stock, string Description)[] Products =
    [
        ("UltraBook Pro 14", "Laptops", 42999.00m, 12, "14-inch aluminium laptop with 16 GB RAM and 1 TB SSD."),
        ("WorkMate 15 Business Laptop", "Laptops", 31499.90m, 8, "Durable business laptop with a full keyboard and long battery life."),
        ("GamerX 17 RTX", "Laptops", 64999.00m, 4, "17-inch gaming laptop with a 165 Hz display."),
        ("StudyBook 13", "Laptops", 18999.00m, 20, "Light and affordable laptop for students."),
        ("Pixelon 9 Smartphone", "Phones", 28999.00m, 15, "6.3-inch OLED phone with a triple camera."),
        ("Nova Lite 5G", "Phones", 12499.00m, 30, "Budget 5G phone with a 5000 mAh battery."),
        ("FoldMax Z", "Phones", 74999.00m, 3, "Foldable smartphone with a 7.6-inch inner screen."),
        ("Wireless Mouse M2", "Accessories", 449.90m, 120, "Silent-click wireless mouse with USB-C charging."),
        ("Mechanical Keyboard K87", "Accessories", 1899.00m, 45, "Tenkeyless mechanical keyboard with brown switches."),
        ("Noise Cancelling Headphones", "Accessories", 5499.00m, 25, "Over-ear headphones with active noise cancelling."),
        ("USB-C Hub 7-in-1", "Accessories", 899.00m, 60, "HDMI, card reader and 100 W pass-through charging."),
        ("27-inch 4K Monitor", "Electronics", 11999.00m, 10, "IPS monitor with USB-C and height-adjustable stand."),
        ("Smart Watch Active", "Electronics", 3999.00m, 35, "Fitness tracking, GPS and 7-day battery."),
        ("Bluetooth Speaker Mini", "Electronics", 1299.00m, 1, "Waterproof pocket speaker. Last unit in stock!"),
        ("Espresso Machine Barista", "Kitchen", 8999.00m, 9, "15-bar espresso machine with a milk frother."),
        ("Cast Iron Skillet 28 cm", "Kitchen", 1149.00m, 40, "Pre-seasoned cast iron pan for every cooktop."),
        ("Chef's Knife 20 cm", "Kitchen", 1499.00m, 25, "Forged stainless-steel chef's knife."),
        ("Air Fryer XL", "Kitchen", 3799.00m, 18, "5.5 L air fryer with 8 presets."),
        ("Ceramic Dinner Set (24 pcs)", "Kitchen", 2899.00m, 0, "Hand-glazed ceramic dinnerware for six people."),
        ("Linen Throw Pillow", "Decoration", 349.00m, 80, "Washed linen pillow cover with insert."),
        ("Scandinavian Floor Lamp", "Decoration", 2499.00m, 14, "Oak floor lamp with a fabric shade."),
        ("Wall Clock Minimal", "Decoration", 599.00m, 33, "Silent 30 cm wall clock."),
        ("Indoor Plant Pot Set", "Decoration", 449.00m, 50, "Set of three matte ceramic pots."),
        ("2-Person Dome Tent", "Camping", 2799.00m, 11, "Waterproof tent that sets up in five minutes."),
        ("Sleeping Bag -5°C", "Camping", 1699.00m, 16, "Mummy sleeping bag rated to -5°C."),
        ("Camping Stove Compact", "Camping", 899.00m, 22, "Foldable gas stove with piezo ignition."),
        ("Adjustable Dumbbells 2x20 kg", "Fitness", 4299.00m, 7, "Quick-change adjustable dumbbell pair."),
        ("Yoga Mat Pro 6 mm", "Fitness", 749.00m, 55, "Non-slip, eco-friendly yoga mat."),
        ("Resistance Band Set", "Fitness", 399.00m, 70, "Five bands with different resistance levels."),
        ("Running Shoes Air Flow", "Shoes", 3299.00m, 27, "Breathable running shoes with a cushioned sole."),
        ("Leather Chelsea Boots", "Shoes", 4199.00m, 9, "Genuine leather boots with an elastic side panel."),
        ("Classic White Sneakers", "Shoes", 2199.00m, 40, "Everyday leather sneakers."),
        ("Denim Jacket", "Fashion", 1799.00m, 19, "Classic fit jacket in stone-washed denim."),
        ("Merino Wool Sweater", "Fashion", 2399.00m, 13, "Soft merino sweater with a crew neck."),
        ("Clean Code", "Books", 649.00m, 30, "A handbook of agile software craftsmanship."),
        ("Designing Data-Intensive Applications", "Books", 899.00m, 21, "The big ideas behind reliable, scalable systems."),
        ("The Pragmatic Programmer", "Books", 699.00m, 26, "Your journey to mastery, 20th anniversary edition."),
        ("Domain-Driven Design Distilled", "Books", 549.00m, 17, "A concise introduction to DDD."),
        ("Strategy Board Game: Islands", "Toys & Games", 1199.00m, 12, "Trade and build on a modular island map."),
        ("1000-Piece Puzzle: Istanbul", "Toys & Games", 379.00m, 44, "Panoramic puzzle of the Bosphorus at sunset."),
    ];
}
