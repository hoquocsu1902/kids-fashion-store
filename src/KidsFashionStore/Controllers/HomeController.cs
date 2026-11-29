using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using KidsFashionStore.Models.ViewModels;

namespace KidsFashionStore.Controllers
{
    public class HomeController : BaseController
    {
        // GET / - trang chủ: sản phẩm đang khuyến mãi + sản phẩm mới (truyền qua ViewBag)
        public ActionResult Index()
        {
            var products = db.Products.Include(p => p.Promotions)
                             .Where(p => p.IsActive)
                             .ToList()
                             .Select(ProductCardViewModel.From)
                             .ToList();

            ViewBag.NewProducts = products.OrderByDescending(p => p.CreatedDate).Take(8).ToList();
            ViewBag.SaleProducts = products.Where(p => p.DiscountPercent > 0)
                                           .OrderByDescending(p => p.DiscountPercent)
                                           .Take(8).ToList();
            ViewBag.Title = "Trang chủ";
            return View();
        }

        // Menu 2 cấp: danh mục cha (ParentId = null) + danh mục con, lấy từ CSDL
        [ChildActionOnly]
        public ActionResult CategoryMenu()
        {
            var all = db.Categories.Where(c => c.IsActive)
                                   .OrderBy(c => c.CategoryName)
                                   .ToList();

            var model = all.Where(c => c.ParentId == null)
                .Select(p => new CategoryMenuItem
                {
                    CategoryId = p.CategoryId,
                    CategoryName = p.CategoryName,
                    Children = all.Where(c => c.ParentId == p.CategoryId)
                                  .Select(c => new CategoryMenuItem
                                  {
                                      CategoryId = c.CategoryId,
                                      CategoryName = c.CategoryName,
                                      Children = new List<CategoryMenuItem>()
                                  }).ToList()
                }).ToList();

            return PartialView("_CategoryMenu", model);
        }
    }
}
