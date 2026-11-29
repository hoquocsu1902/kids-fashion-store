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
        private const int PageSize = 8;

        // GET /Product?categoryId=3&keyword=ao&gender=Boy&sort=price_asc&page=1
        public ActionResult Index(int? categoryId, string keyword, string gender, string sort, int page = 1)
        {
            var query = db.Products.Include(p => p.Promotions).Where(p => p.IsActive);
            string title = "Tất cả sản phẩm";

            if (categoryId.HasValue)
            {
                var cat = db.Categories.Find(categoryId.Value);
                if (cat == null) return HttpNotFound();
                title = cat.CategoryName;

                // Danh mục cha: lấy cả sản phẩm của các danh mục con
                int catId = cat.CategoryId;
                var ids = db.Categories.Where(c => c.ParentId == catId)
                                       .Select(c => c.CategoryId)
                                       .ToList();
                ids.Add(catId);
                query = query.Where(p => ids.Contains(p.CategoryId));
            }

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var kw = keyword.Trim();
                query = query.Where(p => p.ProductName.Contains(kw) || p.Description.Contains(kw));
                title = "Kết quả tìm \"" + kw + "\"";
            }

            if (gender == "Boy" || gender == "Girl" || gender == "Unisex")
                query = query.Where(p => p.Gender == gender);
            else
                gender = null;

            // Tính giá sau khuyến mãi trong bộ nhớ (dữ liệu nhỏ) rồi sắp xếp theo giá thật
            IEnumerable<ProductCardViewModel> cards = query.ToList().Select(ProductCardViewModel.From);
            switch (sort)
            {
                case "price_asc": cards = cards.OrderBy(c => c.FinalPrice); break;
                case "price_desc": cards = cards.OrderByDescending(c => c.FinalPrice); break;
                case "name_asc": cards = cards.OrderBy(c => c.ProductName); break;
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
                Sort = sort,
                Page = page,
                TotalPages = totalPages,
                TotalItems = all.Count
            };
            ViewBag.Title = title;
            return View(model);
        }

        // GET /Product/Detail/5
        public ActionResult Detail(int? id)
        {
            if (!id.HasValue) return HttpNotFound();
            int productId = id.Value;

            var p = db.Products.Include(x => x.Category)
                               .Include(x => x.ProductVariants)
                               .Include(x => x.ProductImages)
                               .Include(x => x.Promotions)
                               .FirstOrDefault(x => x.ProductId == productId && x.IsActive);
            if (p == null) return HttpNotFound();

            var discount = PriceHelper.DiscountOf(p);

            // Ảnh chính trước, sau đó các ảnh phụ (không lặp ảnh chính)
            var images = new List<string>();
            if (!string.IsNullOrEmpty(p.MainImage)) images.Add(p.MainImage);
            images.AddRange(p.ProductImages.OrderBy(i => i.SortOrder)
                                           .Select(i => i.ImageUrl)
                                           .Where(u => u != p.MainImage));

            // Sản phẩm liên quan: cùng danh mục; thiếu thì bù sản phẩm giá gần (±30%)
            int currentId = p.ProductId, categoryId = p.CategoryId;
            var related = db.Products.Include(x => x.Promotions)
                .Where(x => x.IsActive && x.ProductId != currentId && x.CategoryId == categoryId)
                .OrderByDescending(x => x.CreatedDate)
                .Take(4)
                .ToList();
            if (related.Count < 4)
            {
                decimal min = p.Price * 0.7m, max = p.Price * 1.3m;
                var taken = related.Select(r => r.ProductId).ToList();
                int need = 4 - related.Count;
                related.AddRange(db.Products.Include(x => x.Promotions)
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
            model.TotalStock = model.Variants.Sum(v => v.StockQuantity);

            ViewBag.Title = p.ProductName;
            return View(model);
        }
    }
}
