using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using TienLuxury.Models;
using TienLuxury.Services;

namespace TienLuxury.Controllers
{
    public class ReviewsController : Controller
    {
        private readonly DBContext _context;

        public ReviewsController(DBContext context)
        {
            _context = context;
        }

        [HttpPost]
        public async Task<IActionResult> SubmitReview(string productId, string orderId, int rating, string comment)
        {
            var userId = User.FindFirst("UserId")?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            if (string.IsNullOrEmpty(productId) || !ObjectId.TryParse(productId, out ObjectId pId))
            {
                return BadRequest("Thiếu mã sản phẩm.");
            }

            ObjectId oId;
            if (string.IsNullOrEmpty(orderId) || !ObjectId.TryParse(orderId, out oId))
            {
                oId = ObjectId.Empty; 
            }

            var review = new ProductReview
            {
                Id = ObjectId.GenerateNewId(),
                ProductId = pId,
                UserId = ObjectId.Parse(userId),
                OrderId = oId, 
                UserName = User.Identity?.Name ?? "Khách hàng",
                Avatar = "/image/user-image/default-avatar.png", 
                Rating = rating,
                Comment = comment,
                CreatedAt = DateTime.Now,
                IsApproved = true
            };

            _context.Set<ProductReview>().Add(review);
            await _context.SaveChangesAsync();

            return RedirectToAction("ProductDetail", "Product", new { id = productId });
        }
    }
}