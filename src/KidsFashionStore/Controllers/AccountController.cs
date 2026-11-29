using System;
using System.Linq;
using System.Web.Mvc;
using KidsFashionStore.Helpers;
using KidsFashionStore.Models.ViewModels;

namespace KidsFashionStore.Controllers
{
    public class AccountController : BaseController
    {
        // GET /Account/Login?returnUrl=...
        [HttpGet]
        public ActionResult Login(string returnUrl)
        {
            ViewBag.Title = "Đăng nhập";
            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(LoginViewModel model)
        {
            ViewBag.Title = "Đăng nhập";
            if (!ModelState.IsValid) return View(model);

            var username = model.Username.Trim();
            var hash = PasswordHelper.Sha256(model.Password);
            var user = db.Users.FirstOrDefault(u => u.Username == username && u.PasswordHash == hash);
            if (user == null)
            {
                ModelState.AddModelError("", "Sai tên đăng nhập hoặc mật khẩu");
                return View(model);
            }
            if (!user.IsActive)
            {
                ModelState.AddModelError("", "Tài khoản đã bị khóa");
                return View(model);
            }

            Session[SessionKeys.UserId] = user.UserId;
            Session[SessionKeys.Username] = user.Username;
            Session[SessionKeys.FullName] = user.FullName;
            Session[SessionKeys.Role] = user.Role;

            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                return Redirect(model.ReturnUrl);
            if (user.Role == "Admin")
                return RedirectToAction("Index", "Admin");
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public ActionResult Register()
        {
            ViewBag.Title = "Đăng ký";
            return View(new RegisterViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register(RegisterViewModel model)
        {
            ViewBag.Title = "Đăng ký";
            var username = (model.Username ?? "").Trim();
            var email = (model.Email ?? "").Trim();

            if (username.Length > 0 && db.Users.Any(u => u.Username == username))
                ModelState.AddModelError("Username", "Tên đăng nhập đã tồn tại");
            if (email.Length > 0 && db.Users.Any(u => u.Email == email))
                ModelState.AddModelError("Email", "Email đã được dùng");
            if (!ModelState.IsValid) return View(model);

            var user = new Models.User
            {
                Username = username,
                PasswordHash = PasswordHelper.Sha256(model.Password),
                FullName = model.FullName.Trim(),
                Email = email,
                Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim(),
                Address = string.IsNullOrWhiteSpace(model.Address) ? null : model.Address.Trim(),
                Role = "Customer",
                IsActive = true,
                CreatedDate = DateTime.Now
            };
            db.Users.Add(user);
            db.SaveChanges();

            TempData["Success"] = "Đăng ký thành công, mời bạn đăng nhập.";
            return RedirectToAction("Login");
        }

        // Giữ lại giỏ hàng, chỉ xóa thông tin đăng nhập
        public ActionResult Logout()
        {
            Session.Remove(SessionKeys.UserId);
            Session.Remove(SessionKeys.Username);
            Session.Remove(SessionKeys.FullName);
            Session.Remove(SessionKeys.Role);
            TempData["Success"] = "Bạn đã đăng xuất.";
            return RedirectToAction("Index", "Home");
        }
    }
}
