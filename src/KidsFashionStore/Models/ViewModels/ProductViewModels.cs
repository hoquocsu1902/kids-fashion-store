using System;
using System.Collections.Generic;
using System.Linq;
using KidsFashionStore.Helpers;

namespace KidsFashionStore.Models.ViewModels
{
    /// <summary>Thẻ sản phẩm dùng chung: trang chủ, danh sách, sản phẩm liên quan.</summary>
    public class ProductCardViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public string MainImage { get; set; }
        public decimal Price { get; set; }
        public decimal FinalPrice { get; set; }
        public int DiscountPercent { get; set; }
        public DateTime CreatedDate { get; set; }
        public string SelectedSize { get; set; }
        public bool InStock { get; set; }

        public static ProductCardViewModel From(Product p)
        {
            var discount = PriceHelper.DiscountOf(p);
            return new ProductCardViewModel
            {
                ProductId = p.ProductId,
                ProductName = p.ProductName,
                MainImage = p.MainImage,
                Price = p.Price,
                DiscountPercent = discount,
                FinalPrice = PriceHelper.FinalPrice(p.Price, discount),
                CreatedDate = p.CreatedDate,
                InStock = p.ProductVariants.Any(v => v.StockQuantity > 0)
            };
        }
    }

    public class ProductListViewModel
    {
        public List<ProductCardViewModel> Products { get; set; }
        public int? CategoryId { get; set; }
        public string Title { get; set; }
        public string Keyword { get; set; }
        public string Gender { get; set; }
        public string Size { get; set; }
        public List<string> AvailableSizes { get; set; }
        public bool SaleOnly { get; set; }
        public string Sort { get; set; }
        public string Price { get; set; }
        public int Page { get; set; }
        public int TotalPages { get; set; }
        public int TotalItems { get; set; }
        public List<CategoryMenuItem> Categories { get; set; }
    }

    public class VariantOption
    {
        public int VariantId { get; set; }
        public string Size { get; set; }
        public string Color { get; set; }
        public int StockQuantity { get; set; }
    }

    public class ProductDetailViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; }
        public int? ParentCategoryId { get; set; }
        public string ParentCategoryName { get; set; }
        public string Description { get; set; }
        public string Gender { get; set; }
        public decimal Price { get; set; }
        public decimal FinalPrice { get; set; }
        public int DiscountPercent { get; set; }
        public List<string> Images { get; set; }
        public List<VariantOption> Variants { get; set; }
        public int? SelectedVariantId { get; set; }
        public int TotalStock { get; set; }
        public List<ProductCardViewModel> Related { get; set; }
    }

    /// <summary>Ô danh mục nổi bật ở trang chủ.</summary>
    public class CategoryTileViewModel
    {
        public int CategoryId { get; set; }
        public string CategoryName { get; set; }
        public int ProductCount { get; set; }
        public string Image { get; set; }
    }
}
