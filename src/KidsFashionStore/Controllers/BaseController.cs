using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using KidsFashionStore.Helpers;
using KidsFashionStore.Models;
using KidsFashionStore.Models.ViewModels;

namespace KidsFashionStore.Controllers
{
    public abstract class BaseController : Controller
    {
        protected readonly QL_ThoiTrangTreEmEntities db = new QL_ThoiTrangTreEmEntities();

        protected int? CurrentUserId
        {
            get { return Session[SessionKeys.UserId] as int?; }
        }

        /// <summary>Trang 404 thân thiện (dùng layout của website) thay cho trang lỗi mặc định của IIS.</summary>
        protected ActionResult NotFoundView()
        {
            Response.StatusCode = 404;
            Response.TrySkipIisCustomErrors = true;
            ViewBag.Title = "Không tìm thấy trang";
            return View("NotFound");
        }

        /// <summary>Chuyển tới trang đăng nhập, sau khi đăng nhập quay lại đúng trang đang xem.</summary>
        protected ActionResult RedirectToLogin()
        {
            return RedirectToAction("Login", "Account", new { returnUrl = Request.RawUrl });
        }

        /// <summary>Cây danh mục 2 cấp (cha -> con) đang hoạt động, dùng cho menu và bộ lọc.</summary>
        protected List<CategoryMenuItem> BuildCategoryTree()
        {
            var all = db.Categories.Where(c => c.IsActive)
                                   .OrderBy(c => c.CategoryName)
                                   .ToList();

            return all.Where(c => c.ParentId == null)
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
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
