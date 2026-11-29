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
        // GET /Order/Checkout - chưa đăng nhập thì sang Login, xong quay lại đây
        public ActionResult Checkout()
        {
            if (!CurrentUserId.HasValue)
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Checkout", "Order") });

            var cart = CartSession.Get(Session);
            if (!cart.Any())
            {
                TempData["Error"] = "Giỏ hàng đang trống.";
                return RedirectToAction("Index", "Cart");
            }

            var user = db.Users.Find(CurrentUserId.Value);
            if (user == null)
            {
                Session.Remove(SessionKeys.UserId);
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Checkout", "Order") });
            }

            ViewBag.Title = "Đặt hàng";
            ViewBag.Cart = cart;
            ViewBag.Total = cart.Sum(i => i.Total);
            return View(new CheckoutViewModel
            {
                ReceiverName = user.FullName,
                Phone = user.Phone,
                ShippingAddress = user.Address
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Checkout(CheckoutViewModel model)
        {
            if (!CurrentUserId.HasValue)
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Checkout", "Order") });

            var cart = CartSession.Get(Session);
            if (!cart.Any()) return RedirectToAction("Index", "Cart");

            if (!ModelState.IsValid)
            {
                ViewBag.Title = "Đặt hàng";
                ViewBag.Cart = cart;
                ViewBag.Total = cart.Sum(i => i.Total);
                return View(model);
            }

            Order order;
            using (var tx = db.Database.BeginTransaction())
            {
                try
                {
                    order = new Order
                    {
                        UserId = CurrentUserId.Value,
                        OrderDate = DateTime.Now,
                        ReceiverName = model.ReceiverName.Trim(),
                        Phone = model.Phone.Trim(),
                        ShippingAddress = model.ShippingAddress.Trim(),
                        Note = string.IsNullOrWhiteSpace(model.Note) ? null : model.Note.Trim(),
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
            return RedirectToAction("Success", new { id = order.OrderId });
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
