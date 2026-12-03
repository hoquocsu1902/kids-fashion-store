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

        // GET /Account/Profile - xem và sửa thông tin cá nhân
        [HttpGet]
        [ActionName("Profile")]   // tên method khác vì Controller đã có thuộc tính Profile
        public ActionResult MyProfile()
        {
            if (!CurrentUserId.HasValue) return RedirectToLogin();
            var user = db.Users.Find(CurrentUserId.Value);
            if (user == null) return RedirectToLogin();

            ViewBag.Title = "Tài khoản của tôi";
            return View(new ProfileViewModel
            {
                Username = user.Username,
                FullName = user.FullName,
                Email = user.Email,
                Phone = user.Phone,
                Address = user.Address
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("Profile")]
        public ActionResult MyProfile(ProfileViewModel model)
        {
            if (!CurrentUserId.HasValue) return RedirectToLogin();
            int userId = CurrentUserId.Value;
            var user = db.Users.Find(userId);
            if (user == null) return RedirectToLogin();

            ViewBag.Title = "Tài khoản của tôi";
            model.Username = user.Username;
            var email = (model.Email ?? "").Trim();
            if (email.Length > 0 && db.Users.Any(u => u.Email == email && u.UserId != userId))
                ModelState.AddModelError("Email", "Email đã được tài khoản khác sử dụng");
            if (!ModelState.IsValid) return View(model);

            user.FullName = model.FullName.Trim();
            user.Email = email;
            user.Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim();
            user.Address = string.IsNullOrWhiteSpace(model.Address) ? null : model.Address.Trim();
            db.SaveChanges();

            Session[SessionKeys.FullName] = user.FullName;
            TempData["Success"] = "Đã cập nhật thông tin tài khoản.";
            return RedirectToAction("Profile");
        }

        // GET /Account/ChangePassword
        [HttpGet]
        public ActionResult ChangePassword()
        {
            if (!CurrentUserId.HasValue) return RedirectToLogin();
            ViewBag.Title = "Đổi mật khẩu";
            return View(new ChangePasswordViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ChangePassword(ChangePasswordViewModel model)
        {
            if (!CurrentUserId.HasValue) return RedirectToLogin();
            var user = db.Users.Find(CurrentUserId.Value);
            if (user == null) return RedirectToLogin();

            ViewBag.Title = "Đổi mật khẩu";
            if (ModelState.IsValid && user.PasswordHash != PasswordHelper.Sha256(model.CurrentPassword))
                ModelState.AddModelError("CurrentPassword", "Mật khẩu hiện tại không đúng");
            if (!ModelState.IsValid) return View(model);

            user.PasswordHash = PasswordHelper.Sha256(model.NewPassword);
            db.SaveChanges();
            TempData["Success"] = "Đổi mật khẩu thành công.";
            return RedirectToAction("Profile");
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
