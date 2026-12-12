using Microsoft.EntityFrameworkCore;
using prjMeteoStyle.Common;
using prjMeteoStyle.Data;
using prjMeteoStyle.DTOs.Carts;
using prjMeteoStyle.Models;


namespace prjMeteoStyle.Services.Carts
{
    public class CartService : ICartService
    {
        private readonly MeteoStyleContext _context;

        public CartService(MeteoStyleContext context)
        {
            _context = context;
        }

        public async Task<ServiceResponse<CartItemResultDto>> AddItemAsync(long userId, CartItemAddDto dto)
        {
            var userExists = await _context.Users.AnyAsync(u => u.UserId == userId);
            if (!userExists)
            {
                return new ServiceResponse<CartItemResultDto>
                {
                    Result = ServiceResult.NotFound,
                    Message = "會員不存在"
                };
            }

            var variant = await _context.ProductVariants
            .Where(v => v.VariantId == dto.VariantId)
            .Select(v => new
            {
                v.IsActive,
                ProductStatus = v.Product.Status,
                Stock = v.Inventories.Sum(i => i.StockQuantity)
            })
            .FirstOrDefaultAsync();

            if (variant == null) return new ServiceResponse<CartItemResultDto>
            {
                Result = ServiceResult.NotFound,
                Message = "規格不存在"
            };
            if (variant.IsActive == false || variant.ProductStatus != "ON_SALE") return new ServiceResponse<CartItemResultDto>
            {
                Result = ServiceResult.BadRequest,
                Message = "此商品目前無法購買"
            };


            var cart = await _context.Carts
                .Include(c => c.CartItems)
                .FirstOrDefaultAsync(c => c.UserId == userId);

            var item = cart?.CartItems.FirstOrDefault(ci => ci.VariantId == dto.VariantId);
            var inCart = item?.Quantity ?? 0;


            if (variant.Stock == 0)
            {
                return new ServiceResponse<CartItemResultDto>
                {
                    Result = ServiceResult.Conflict,
                    Message = "此規格已售完"
                };
            }

            var canAdd = variant.Stock - inCart;
            if (canAdd <= 0)
            {
                return new ServiceResponse<CartItemResultDto>
                {
                    Result = ServiceResult.Conflict,
                    Message = "購物車數量已達庫存上限"
                };
            }

            var addQty = Math.Min(dto.Quantity, canAdd);

            if (cart == null)
            {
                cart = new Cart { UserId = userId };
                _context.Carts.Add(cart);
            }


            if (item != null)
            {
                item.Quantity += addQty;
                item.UpdatedAt = DateTime.UtcNow;
            }
            else
            {
                cart.CartItems.Add(new CartItem
                {
                    VariantId = dto.VariantId,
                    Quantity = addQty
                });
            }
            cart.UpdatedAt = DateTime.UtcNow;


            await _context.SaveChangesAsync();


            return new ServiceResponse<CartItemResultDto>
            {
                Result = ServiceResult.Success,
                Message = $"已加入 {addQty} 件",
                Data = new CartItemResultDto
                {
                    RequestedQuantity = dto.Quantity,
                    ActualQuantity = addQty,
                    Cart = await GetCartAsync(userId) ?? new CartDto()
                }
            };
        }

        public async Task<CartDto?> GetCartAsync(long userId)
        {
            var userExists = await _context.Users.AnyAsync(u => u.UserId == userId);
            if (!userExists) return null;

            var items = await _context.CartItems
        .Where(ci => ci.Cart.UserId == userId)
        .Select(ci => new CartItemDto
        {
            VariantId = ci.VariantId,
            ProductId = ci.Variant.ProductId,
            ProductName = ci.Variant.Product.ProductName,
            BrandName = ci.Variant.Product.Brand.BrandName,
            Color = ci.Variant.Color,
            Size = ci.Variant.Size,
            UnitPrice = ci.Variant.Product.SalePrice ?? ci.Variant.Product.BasePrice,
            Quantity = ci.Quantity,
            StockQuantity = ci.Variant.Inventories.Sum(i => i.StockQuantity),
            ProductImageUrl = _context.ProductImages
            .Where(i => i.ProductId == ci.Variant.ProductId && i.IsPrimary && i.VariantId == null)
            .Select(i => i.ImageUrl)
            .FirstOrDefault(),
            IsAvailable = ci.Variant.IsActive && ci.Variant.Product.Status == "ON_SALE"
        })
            .ToListAsync();

            var available = items.Where(i => i.IsAvailable);

            return new CartDto
            {
                Items = items,
                TotalQuantity = available.Sum(i => i.Quantity),
                Subtotal = available.Sum(i => i.UnitPrice * i.Quantity)
            };
        }

        public async Task<ServiceResponse<CartItemResultDto>> UpdateItemAsync(long userId, long variantId, CartItemUpdateDto dto)
        {
            var userExists = await _context.Users.AnyAsync(u => u.UserId == userId);
            if (!userExists)
            {
                return new ServiceResponse<CartItemResultDto>
                {
                    Result = ServiceResult.NotFound,
                    Message = "會員不存在"
                };
            }

            var item = await _context.CartItems
                .FirstOrDefaultAsync(ci => ci.Cart.UserId == userId && ci.VariantId == variantId);
            if (item == null)
            {
                return new ServiceResponse<CartItemResultDto>
                {
                    Result = ServiceResult.NotFound,
                    Message = "購物車裡沒有這個規格"
                };
            }

            
            var variant = await _context.ProductVariants
           .Where(v => v.VariantId == variantId)
           .Select(v => new
           {
               v.IsActive,
               ProductStatus = v.Product.Status,
               Stock = v.Inventories.Sum(i => i.StockQuantity)
           }).FirstOrDefaultAsync();

            if (variant == null || variant.IsActive == false || variant.ProductStatus != "ON_SALE") return new ServiceResponse<CartItemResultDto>
            {
                Result = ServiceResult.BadRequest,
                Message = "此商品目前無法購買"
            };
            if (variant.Stock == 0)
            {
                return new ServiceResponse<CartItemResultDto>
                {
                    Result = ServiceResult.Conflict,
                    Message = "此規格已售完"
                };
            }
            
            var actualQty = Math.Min(dto.Quantity, variant.Stock);

           
            item.Quantity = actualQty;                 
            item.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return new ServiceResponse<CartItemResultDto>
            {
                Result = ServiceResult.Success,
                Message = $"數量已改為 {actualQty} 件",
                Data = new CartItemResultDto
                {
                    RequestedQuantity = dto.Quantity,
                    ActualQuantity = actualQty,
                    Cart = await GetCartAsync(userId) ?? new CartDto()
                }
            };
        }
        public async Task<ServiceResponse<CartDto>> RemoveItemAsync(long userId, long variantId)
        {
            var userExists = 
               await _context.Users.AnyAsync(u => u.UserId == userId);
            if (!userExists) return new ServiceResponse<CartDto>
            {
                Result = ServiceResult.NotFound,
                Message = "會員不存在"
            };

            var item = await _context.CartItems
                .FirstOrDefaultAsync(ci => ci.Cart.UserId == userId && ci.VariantId == variantId);
            if (item == null)
            {
                return new ServiceResponse<CartDto>
                {
                    Result = ServiceResult.NotFound,
                    Message = "購物車裡沒有這個規格"
                };
            }
            _context.CartItems.Remove(item);
            await _context.SaveChangesAsync();
            return new ServiceResponse<CartDto>
            {
                Result = ServiceResult.Success,
                Message = "已從購物車移除",
                Data = await GetCartAsync(userId) ?? new CartDto()
            };

        }
    }
}
