using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace TienLuxury.Models
{
    [Collection("product")]
    public class Product
    {
        [BsonId] 
        public ObjectId ID { get; set; }

        [Required(ErrorMessage = "Nhập tên sản phẩm")]
        [Display(Name = "Tên sản phẩm")]
        [BsonElement("ProductName")] 
        public string? ProductName { get; set; }

        [Display(Name = "Giá")]
        [BsonElement("Price")]
        public Decimal Price { get; set; }

        [Required(ErrorMessage = "Nhập số lượng trong kho")]
        [Display(Name = "Số lượng trong kho")]
        [BsonElement("QuantityInStock")]
        public int? QuantityInStock { get; set; }

        [Display(Name = "Mô tả")]
        [BsonElement("Description")]
        public string? Description { get; set; }

        [BsonElement("ImagePath")]
        public string ImagePath { get; set; } = string.Empty;

        [BsonElement("IsSold")]
        public Boolean IsSold { get; set; }
        [BsonElement("ProductType")]
        public string? ProductType { get; set; }
        [Display(Name = "Danh mục")]
        [BsonElement("CategoryId")]
        public ObjectId? CategoryId { get; set; }
    }
}