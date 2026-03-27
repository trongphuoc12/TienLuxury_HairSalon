using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace TienLuxury.Models
{
    public class ProductReview
    {
        [BsonId]
        public ObjectId Id { get; set; }

        public ObjectId ProductId { get; set; } 
        public ObjectId UserId { get; set; }   
        public string UserName { get; set; }    
        public string Avatar { get; set; }     

        public int Rating { get; set; }        
        public string Comment { get; set; }    
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public ObjectId OrderId { get; set; }   
        public bool? IsApproved { get; set; } = false; 
    }
}