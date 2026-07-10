namespace SaaSPlatform.Core.Entities
{
    public class Account
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string AccountType { get; set; } = "Asset";
        public decimal CurrentBalance { get; set; }
    }
}