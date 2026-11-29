using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using KidsFashionStore.Models.ViewModels;

namespace KidsFashionStore.Controllers
{
    public class HomeController : BaseController
    {
        // GET / - trang chủ: danh mục nổi bật, sản phẩm khuyến mãi, sản phẩm mới (truyền qua ViewBag)
        public ActionResult Index()
        {
            var products = db.Products.Include(p => p.Promotions)
                             .Include(p => p.ProductVariants)
                             .Where(p => p.IsActive)
                             .ToList();
            var cards = products.Select(ProductCardViewModel.From).ToList();

            ViewBag.NewProducts = cards.OrderByDescending(p => p.CreatedDate).Take(8).ToList();
            ViewBag.SaleProducts = cards.Where(p => p.DiscountPercent > 0)
                                        .OrderByDescending(p => p.DiscountPercent)
                                        .Take(8).ToList();

            // Danh mục con kèm số sản phẩm và ảnh đại diện (ảnh của sản phẩm mới nhất trong danh mục)
            ViewBag.CategoryTiles = db.Categories.Where(c => c.IsActive && c.ParentId != null)
                .OrderBy(c => c.ParentId).ThenBy(c => c.CategoryName)
                .ToList()
                .Select(c => new CategoryTileViewModel
                {
                    CategoryId = c.CategoryId,
                    CategoryName = c.CategoryName,
                    ProductCount = products.Count(p => p.CategoryId == c.CategoryId),
                    Image = products.Where(p => p.CategoryId == c.CategoryId)
                                    .OrderByDescending(p => p.CreatedDate)
                                    .Select(p => p.MainImage)
                                    .FirstOrDefault()
                })
                .Where(t => t.ProductCount > 0)
                .ToList();

            // Số liệu và ảnh cho banner đầu trang
            ViewBag.ProductCount = cards.Count;
            ViewBag.CategoryCount = db.Categories.Count(c => c.IsActive && c.ParentId != null);
            ViewBag.HeroProducts = cards.Where(c => c.InStock && !string.IsNullOrEmpty(c.MainImage))
                                        .OrderByDescending(c => c.DiscountPercent)
                                        .ThenByDescending(c => c.CreatedDate)
                                        .Take(3).ToList();

            // Chương trình khuyến mãi đang chạy có mức giảm cao nhất (null nếu không có)
            var today = DateTime.Today;
            ViewBag.ActivePromotion = db.Promotions
                .Where(pr => pr.IsActive && pr.StartDate <= today && pr.EndDate >= today)
                .OrderByDescending(pr => pr.DiscountPercent)
                .FirstOrDefault();

            ViewBag.Title = "Trang chủ";
            return View();
        }

        // Trang 404 chung (Web.config chuyển các URL không tồn tại về đây)
        public ActionResult NotFound()
        {
            return NotFoundView();
        }

        // Menu 2 cấp: danh mục cha (ParentId = null) + danh mục con, lấy từ CSDL
        [ChildActionOnly]
        public ActionResult CategoryMenu()
        {
            var model = BuildCategoryTree();
            return PartialView("_CategoryMenu", model);
        }
    }
}
