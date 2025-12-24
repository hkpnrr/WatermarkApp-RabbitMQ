using System.ComponentModel.DataAnnotations;

namespace WatermarkApp.Models
{
    public class Product
    {
        [Key]
        public int Id { get; set; }
        public string Name { get; set; }
        public decimal Price { get; set; }
        public string Description { get; set; }
        public decimal Amount { get; set; }
        public string ImageName { get; set; }
    }
}
