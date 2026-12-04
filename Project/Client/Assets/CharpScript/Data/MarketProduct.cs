public sealed class MarketProduct
{
    public string Id { get; }
    public string Name { get; }
    public string Description { get; }
    public decimal Price { get; }
    public string SpriteName { get; }
    public bool IsPurchased { get; internal set; }

    public int? PhoneCapacity { get; }
    public float? SpeedMultiplier { get; }

    public MarketProduct(string id, string name, string description, decimal price, string spriteName, int? phoneCapacity = null, float? speedMultiplier = null)
    {
        Id = id;
        Name = name;
        Description = description;
        Price = price;
        SpriteName = spriteName;
        PhoneCapacity = phoneCapacity;
        SpeedMultiplier = speedMultiplier;
    }
}
