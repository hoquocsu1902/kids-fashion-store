using System.Web.Mvc;
using KidsFashionStore.Helpers;
using KidsFashionStore.Models;

namespace KidsFashionStore.Controllers
{
    public abstract class BaseController : Controller
    {
        protected readonly QL_ThoiTrangTreEmEntities db = new QL_ThoiTrangTreEmEntities();

        protected int? CurrentUserId
        {
            get { return Session[SessionKeys.UserId] as int?; }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
