using Microsoft.AspNetCore.Mvc;
using WebApplication1.Services;

namespace WebApplication1.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CartApiController : ControllerBase
    {
        private readonly CartService _cartService;

        public CartApiController(CartService cartService)
        {
            _cartService = cartService;
        }

        [HttpGet]
        public async Task<IActionResult> GetCart([FromQuery] string userId)
        {
            var cart = await _cartService.GetCartAsync(userId);
            var itemCount = await _cartService.GetCartItemCountAsync(userId);
            var total = await _cartService.GetCartTotalAsync(userId);

            return Ok(new
            {
                items = cart,
                itemCount = itemCount,
                total = total
            });
        }

        [HttpPost("add")]
        public async Task<IActionResult> AddToCart([FromBody] AddToCartRequest request)
        {
            await _cartService.AddToCartAsync(request.UserId, request.Item);
            return Ok();
        }

        [HttpDelete("remove")]
        public async Task<IActionResult> RemoveFromCart([FromQuery] string userId, [FromQuery] int productId)
        {
            await _cartService.RemoveFromCartAsync(userId, productId);
            return Ok();
        }

        [HttpPut("update")]
        public async Task<IActionResult> UpdateQuantity([FromBody] UpdateQuantityRequest request)
        {
            await _cartService.UpdateCartItemQuantityAsync(request.UserId, request.ProductId, request.Quantity);
            return Ok();
        }

        [HttpDelete("clear")]
        public async Task<IActionResult> ClearCart([FromQuery] string userId)
        {
            await _cartService.ClearCartAsync(userId);
            return Ok();
        }
    }

    public class AddToCartRequest
    {
        public string UserId { get; set; } = string.Empty;
        public CartItem Item { get; set; } = new CartItem();
    }

    public class UpdateQuantityRequest
    {
        public string UserId { get; set; } = string.Empty;
        public int ProductId { get; set; }
        public int Quantity { get; set; }
    }
}