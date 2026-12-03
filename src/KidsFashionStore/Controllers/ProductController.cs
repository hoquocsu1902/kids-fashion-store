using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using KidsFashionStore.Helpers;
using KidsFashionStore.Models.ViewModels;

namespace KidsFashionStore.Controllers
{
    public class ProductController : BaseController
    {
        private const int PageSize = 12;

        // Khoảng giá cho bộ lọc: khóa trên URL -> (từ, đến). Tính theo giá SAU khuyến mãi.
        public static readonly Dictionary<string, Tuple<decimal?, decimal?, string>> PriceRanges =
            new Dictionary<string, Tuple<decimal?, decimal?, string>>
            {
                { "duoi150", Tuple.Create((decimal?)null, (decimal?)150000m, "Dưới 150.000 ₫") },
                { "150-200", Tuple.Create((decimal?)150000m, (decimal?)200000m, "150.000 – 200.000 ₫") },
                { "200-250", Tuple.Create((decimal?)200000m, (decimal?)250000m, "200.000 – 250.000 ₫") },
                { "tren250", Tuple.Create((decimal?)250000m, (decimal?)null, "Trên 250.000 ₫") }
            };

        // GET /Product?categoryId=3&keyword=vay&gender=Girl&price=150-200&sort=price_asc&page=1
        public ActionResult Index(int? categoryId, string keyword, string gender, string price, string sort, int page = 1, string size = null, bool saleOnly = false)
        {
            var query = db.Products.Include(p => p.Promotions)
                                   .Include(p => p.ProductVariants)
                                   .Where(p => p.IsActive);
            string title = "Tất cả sản phẩm";

            if (categoryId.HasValue)
            {
                var cat = db.Categories.Find(categoryId.Value);
                if (cat == null || !cat.IsActive) return NotFoundView();
                title = cat.CategoryName;

                // Danh mục cha: lấy cả sản phẩm của các danh mục con
                int catId = cat.CategoryId;
                var ids = db.Categories.Where(c => c.ParentId == catId)
                                       .Select(c => c.CategoryId)
                                       .ToList();
                ids.Add(catId);
                query = query.Where(p => ids.Contains(p.CategoryId));
            }

            if (gender == "Boy" || gender == "Girl" || gender == "Unisex")
                query = query.Where(p => p.Gender == gender);
            else
                gender = null;

            var availableSizes = query.SelectMany(p => p.ProductVariants)
                                      .Where(v => v.StockQuantity > 0)
                                      .Select(v => v.Size).Distinct().OrderBy(s => s).ToList();
            size = string.IsNullOrWhiteSpace(size) ? null : size.Trim();
            if (size != null)
                query = query.Where(p => p.ProductVariants.Any(v => v.Size == size && v.StockQuantity > 0));

            var products = query.ToList();

            // Tìm kiếm không phân biệt dấu và hoa/thường ("vay" -> "Váy", "do bo" -> "Đồ bộ")
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                keyword = keyword.Trim();
                var kw = TextHelper.Normalize(keyword);
                products = products.Where(p => TextHelper.Normalize(p.ProductName + " " + p.Description).Contains(kw))
                                   .ToList();
                title = "Kết quả tìm \"" + keyword + "\"";
            }

            IEnumerable<ProductCardViewModel> cards = products.Select(ProductCardViewModel.From);

            if (saleOnly)
                cards = cards.Where(c => c.DiscountPercent > 0);

            Tuple<decimal?, decimal?, string> range;
            if (!string.IsNullOrEmpty(price) && PriceRanges.TryGetValue(price, out range))
            {
                if (range.Item1.HasValue) cards = cards.Where(c => c.FinalPrice >= range.Item1.Value);
                if (range.Item2.HasValue) cards = cards.Where(c => c.FinalPrice < range.Item2.Value);
            }
            else
            {
                price = null;
            }

            switch (sort)
            {
                case "price_asc": cards = cards.OrderBy(c => c.FinalPrice); break;
                case "price_desc": cards = cards.OrderByDescending(c => c.FinalPrice); break;
                case "name_asc": cards = cards.OrderBy(c => c.ProductName); break;
                case "sale": cards = cards.OrderByDescending(c => c.DiscountPercent).ThenBy(c => c.FinalPrice); break;
                default: cards = cards.OrderByDescending(c => c.CreatedDate); sort = "newest"; break;
            }
            var all = cards.ToList();

            int totalPages = Math.Max(1, (int)Math.Ceiling(all.Count / (double)PageSize));
            page = Math.Min(Math.Max(page, 1), totalPages);

            var model = new ProductListViewModel
            {
                Products = all.Skip((page - 1) * PageSize).Take(PageSize).ToList(),
                CategoryId = categoryId,
                Title = title,
                Keyword = keyword,
                Gender = gender,
                Price = price,
                Size = size,
                AvailableSizes = availableSizes,
                SaleOnly = saleOnly,
                Sort = sort,
                Page = page,
                TotalPages = totalPages,
                TotalItems = all.Count,
                Categories = BuildCategoryTree()
            };
            foreach (var card in model.Products)
                card.SelectedSize = size;

            ViewBag.Title = title;
            return View(model);
        }

        // GET /Product/Detail/5
        public ActionResult Detail(int? id, string size = null)
        {
            if (!id.HasValue) return NotFoundView();
            int productId = id.Value;

            var p = db.Products.Include(x => x.Category.Category1)
                               .Include(x => x.ProductVariants)
                               .Include(x => x.ProductImages)
                               .Include(x => x.Promotions)
                               .FirstOrDefault(x => x.ProductId == productId && x.IsActive);
            if (p == null) return NotFoundView();

            var discount = PriceHelper.DiscountOf(p);

            // Ảnh chính trước, sau đó các ảnh phụ (không lặp ảnh chính)
            var images = new List<string>();
            if (!string.IsNullOrEmpty(p.MainImage)) images.Add(p.MainImage);
            images.AddRange(p.ProductImages.OrderBy(i => i.SortOrder)
                                           .Select(i => i.ImageUrl)
                                           .Where(u => u != p.MainImage));

            // Sản phẩm liên quan: cùng danh mục; thiếu thì bù sản phẩm giá gần (±30%)
            int currentId = p.ProductId, categoryId = p.CategoryId;
            var related = db.Products.Include(x => x.Promotions).Include(x => x.ProductVariants)
                .Where(x => x.IsActive && x.ProductId != currentId && x.CategoryId == categoryId)
                .OrderByDescending(x => x.CreatedDate)
                .Take(4)
                .ToList();
            if (related.Count < 4)
            {
                decimal min = p.Price * 0.7m, max = p.Price * 1.3m;
                var taken = related.Select(r => r.ProductId).ToList();
                int need = 4 - related.Count;
                related.AddRange(db.Products.Include(x => x.Promotions).Include(x => x.ProductVariants)
                    .Where(x => x.IsActive && x.ProductId != currentId && !taken.Contains(x.ProductId)
                             && x.Price >= min && x.Price <= max)
                    .OrderBy(x => x.Price)
                    .Take(need)
                    .ToList());
            }

            var model = new ProductDetailViewModel
            {
                ProductId = p.ProductId,
                ProductName = p.ProductName,
                CategoryId = p.CategoryId,
                CategoryName = p.Category.CategoryName,
                ParentCategoryId = p.Category.ParentId,
                ParentCategoryName = p.Category.Category1 != null ? p.Category.Category1.CategoryName : null,
                Description = p.Description,
                Gender = p.Gender,
                Price = p.Price,
                DiscountPercent = discount,
                FinalPrice = PriceHelper.FinalPrice(p.Price, discount),
                Images = images,
                Variants = p.ProductVariants.OrderBy(v => v.Size).ThenBy(v => v.Color)
                            .Select(v => new VariantOption
                            {
                                VariantId = v.VariantId,
                                Size = v.Size,
                                Color = v.Color,
                                StockQuantity = v.StockQuantity
                            }).ToList(),
                Related = related.Select(ProductCardViewModel.From).ToList()
            };
            var available = model.Variants.Where(v => v.StockQuantity > 0);
            var selected = available.FirstOrDefault(v => string.Equals(v.Size, size, StringComparison.OrdinalIgnoreCase))
                        ?? available.FirstOrDefault();
            model.SelectedVariantId = selected?.VariantId;
            model.TotalStock = model.Variants.Sum(v => v.StockQuantity);

            ViewBag.Title = p.ProductName;
            return View(model);
        }
    }
}
