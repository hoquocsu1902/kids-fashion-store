using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using KidsFashionStore.Helpers;
using KidsFashionStore.Models;
using KidsFashionStore.Models.ViewModels;

namespace KidsFashionStore.Controllers
{
    public class OrderController : BaseController
    {
        // =====================================================================
        // ĐẶT HÀNG 3 BƯỚC:
        //   (1) GET  Checkout : nhập người nhận + chọn thanh toán + chọn giao hàng
        //   (2) POST Checkout : kiểm tra dữ liệu -> lưu tạm vào Session -> sang Confirm
        //   (3) GET  Confirm  : hiện lại toàn bộ thông tin để khách xác nhận
        //       POST Confirm  : khách bấm "Xác nhận đặt hàng" -> lưu đơn (transaction)
        // =====================================================================

        // GET /Order/Checkout - chưa đăng nhập thì sang Login, xong quay lại đây
        public ActionResult Checkout()
        {
            var guard = CheckoutGuard();
            if (guard != null) return guard;

            // Quay lại từ trang xác nhận (bấm "Sửa thông tin") -> giữ nguyên những gì đã nhập
            var model = Session[SessionKeys.PendingCheckout] as CheckoutViewModel;
            if (model == null)
            {
                var user = db.Users.Find(CurrentUserId.Value);
                model = new CheckoutViewModel
                {
                    ReceiverName = user.FullName,
                    Phone = user.Phone,
                    ShippingAddress = user.Address,
                    PaymentMethod = OrderOptions.Cod,          // mặc định
                    ShippingMethod = OrderOptions.Standard
                };
            }

            FillSummary(model.ShippingMethod);
            ViewBag.Title = "Đặt hàng";
            return View(model);
        }

        // POST /Order/Checkout - kiểm tra thông tin rồi chuyển sang bước xác nhận (CHƯA lưu đơn)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Checkout(CheckoutViewModel model)
        {
            var guard = CheckoutGuard();
            if (guard != null) return guard;

            if (!OrderOptions.IsValidPayment(model.PaymentMethod))
                ModelState.AddModelError("PaymentMethod", "Phương thức thanh toán không hợp lệ.");
            if (!OrderOptions.IsValidShipping(model.ShippingMethod))
                ModelState.AddModelError("ShippingMethod", "Hình thức giao hàng không hợp lệ.");

            if (!ModelState.IsValid)
            {
                FillSummary(model.ShippingMethod);
                ViewBag.Title = "Đặt hàng";
                return View(model);
            }

            model.ReceiverName = model.ReceiverName.Trim();
            model.Phone = model.Phone.Trim();
            model.ShippingAddress = model.ShippingAddress.Trim();
            model.Note = string.IsNullOrWhiteSpace(model.Note) ? null : model.Note.Trim();
            Session[SessionKeys.PendingCheckout] = model;      // lưu tạm, chờ khách xác nhận

            return RedirectToAction("Confirm");
        }

        // GET /Order/Confirm - hiện lại toàn bộ thông tin đơn trước khi lưu
        public ActionResult Confirm()
        {
            var guard = CheckoutGuard();
            if (guard != null) return guard;

            var model = Session[SessionKeys.PendingCheckout] as CheckoutViewModel;
            if (model == null) return RedirectToAction("Checkout");

            FillSummary(model.ShippingMethod);
            ViewBag.Title = "Xác nhận đơn hàng";
            return View(model);
        }

        // POST /Order/Confirm - khách bấm "Xác nhận đặt hàng": lưu đơn + trừ tồn kho trong 1 transaction
        [HttpPost, ActionName("Confirm")]
        [ValidateAntiForgeryToken]
        public ActionResult PlaceOrder()
        {
            var guard = CheckoutGuard();
            if (guard != null) return guard;

            // Lấy thông tin đã kiểm tra ở bước 2 từ Session (không tin dữ liệu ẩn gửi lên từ form)
            var model = Session[SessionKeys.PendingCheckout] as CheckoutViewModel;
            if (model == null) return RedirectToAction("Checkout");

            var cart = CartSession.Get(Session);
            var shippingFee = OrderOptions.ShippingFee(model.ShippingMethod);

            Order order;
            using (var tx = db.Database.BeginTransaction())
            {
                try
                {
                    order = new Order
                    {
                        UserId = CurrentUserId.Value,
                        OrderDate = DateTime.Now,
                        ReceiverName = model.ReceiverName,
                        Phone = model.Phone,
                        ShippingAddress = model.ShippingAddress,
                        Note = model.Note,
                        PaymentMethod = model.PaymentMethod,
                        ShippingMethod = model.ShippingMethod,
                        ShippingFee = shippingFee,
                        Status = OrderStatus.Pending,
                        TotalAmount = 0
                    };

                    foreach (var item in cart)
                    {
                        int variantId = item.VariantId;
                        var variant = db.ProductVariants.Include(v => v.Product.Promotions)
                                        .FirstOrDefault(v => v.VariantId == variantId);
                        if (variant == null || !variant.Product.IsActive || variant.StockQuantity < item.Quantity)
                        {
                            tx.Rollback();
                            TempData["Error"] = item.ProductName + " (size " + item.Size + " - " + item.Color + ") "
                                + (variant == null || !variant.Product.IsActive
                                    ? "không còn bán."
                                    : "chỉ còn " + variant.StockQuantity + " sản phẩm.")
                                + " Vui lòng sửa giỏ hàng.";
                            return RedirectToAction("Index", "Cart");
                        }

                        var unitPrice = PriceHelper.FinalPrice(variant.Product); // giá tại thời điểm đặt
                        variant.StockQuantity -= item.Quantity;                  // trừ tồn kho
                        order.OrderDetails.Add(new OrderDetail
                        {
                            VariantId = variant.VariantId,
                            Quantity = item.Quantity,
                            UnitPrice = unitPrice
                        });
                        order.TotalAmount += unitPrice * item.Quantity;
                    }
                    order.TotalAmount += shippingFee;                            // tổng = tiền hàng + phí giao

                    db.Orders.Add(order);
                    db.SaveChanges();
                    tx.Commit();
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }

            CartSession.Clear(Session);
            Session.Remove(SessionKeys.PendingCheckout);
            return RedirectToAction("Success", new { id = order.OrderId });
        }

        // Điều kiện chung của 3 bước: phải đăng nhập và giỏ phải có hàng
        private ActionResult CheckoutGuard()
        {
            if (!CurrentUserId.HasValue)
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Checkout", "Order") });

            if (db.Users.Find(CurrentUserId.Value) == null)
            {
                Session.Remove(SessionKeys.UserId);
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Checkout", "Order") });
            }

            if (!CartSession.Get(Session).Any())
            {
                TempData["Error"] = "Giỏ hàng đang trống.";
                return RedirectToAction("Index", "Cart");
            }
            return null;
        }

        // Dữ liệu cho khung tóm tắt đơn: giỏ, tạm tính, phí giao, tổng cộng
        private void FillSummary(string shippingMethod)
        {
            var cart = CartSession.Get(Session);
            var subtotal = cart.Sum(i => i.Total);
            var fee = OrderOptions.ShippingFee(shippingMethod);
            ViewBag.Cart = cart;
            ViewBag.Subtotal = subtotal;
            ViewBag.ShippingFee = fee;
            ViewBag.Total = subtotal + fee;
        }

        // GET /Order/Success/5
        public ActionResult Success(int? id)
        {
            var uid = CurrentUserId;
            if (!id.HasValue || !uid.HasValue) return NotFoundView();
            int orderId = id.Value, userId = uid.Value;

            var order = db.Orders.FirstOrDefault(o => o.OrderId == orderId && o.UserId == userId);
            if (order == null) return NotFoundView();

            ViewBag.Title = "Đặt hàng thành công";
            return View(order);
        }

        // GET /Order/History - chỉ đơn của người đang đăng nhập
        public ActionResult History()
        {
            if (!CurrentUserId.HasValue)
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("History", "Order") });

            int userId = CurrentUserId.Value;
            var orders = db.Orders.Include(o => o.OrderDetails.Select(d => d.ProductVariant.Product))
                                  .Where(o => o.UserId == userId)
                                  .OrderByDescending(o => o.OrderDate)
                                  .ToList();
            ViewBag.Title = "Đơn hàng của tôi";
            return View(orders);
        }

        // GET /Order/Detail/5 - không xem được đơn của người khác
        public ActionResult Detail(int? id)
        {
            if (!CurrentUserId.HasValue)
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("History", "Order") });
            if (!id.HasValue) return NotFoundView();

            int orderId = id.Value, userId = CurrentUserId.Value;
            var order = db.Orders.Include(o => o.OrderDetails.Select(d => d.ProductVariant.Product))
                          .FirstOrDefault(o => o.OrderId == orderId && o.UserId == userId);
            if (order == null) return NotFoundView();

            ViewBag.Title = "Đơn hàng #" + order.OrderId;
            return View(order);
        }

        // POST /Order/Cancel/5 - khách tự hủy khi đơn còn Pending, hoàn lại tồn kho
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Cancel(int id)
        {
            if (!CurrentUserId.HasValue) return RedirectToAction("Login", "Account");

            int userId = CurrentUserId.Value;
            var order = db.Orders.Include(o => o.OrderDetails.Select(d => d.ProductVariant))
                          .FirstOrDefault(o => o.OrderId == id && o.UserId == userId);
            if (order == null) return NotFoundView();

            if (order.Status != OrderStatus.Pending)
            {
                TempData["Error"] = "Chỉ hủy được đơn đang chờ xác nhận.";
                return RedirectToAction("Detail", new { id });
            }

            foreach (var d in order.OrderDetails)
                d.ProductVariant.StockQuantity += d.Quantity;
            order.Status = OrderStatus.Cancelled;
            db.SaveChanges();

            TempData["Success"] = "Đã hủy đơn #" + order.OrderId + ".";
            return RedirectToAction("Detail", new { id });
        }
    }
}
