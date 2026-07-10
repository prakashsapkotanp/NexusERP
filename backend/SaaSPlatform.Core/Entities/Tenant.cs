using System;

namespace SaaSPlatform.Core.Entities
{
    public class Tenant
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Domain { get; set; } = string.Empty;
        public string CalendarSystem { get; set; } = "AD"; // "AD" or "BS"
        public string FiscalYearStartMonth { get; set; } = "January"; // "January" or "Mid-July"
        public string Region { get; set; } = "Default";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}