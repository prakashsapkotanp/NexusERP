using System;

namespace SaaSPlatform.Core.Entities
{
    public class Warehouse
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsMainStore { get; set; }
        public string Location { get; set; } = string.Empty;
    }
}