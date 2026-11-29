using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using KidsFashionStore.Helpers;
using KidsFashionStore.Models.Cart;

namespace KidsFashionStore.Controllers
{
    /// <summary>Giỏ hàng lưu trong Session["Cart"] (List&lt;CartItem&gt;), mỗi dòng là một biến thể size - màu.</summary>
    public class CartController : BaseController
    {
        // GET /Cart - đồng bộ giỏ với CSDL trước khi hiển thị (giá khuyến mãi, tồn kho, sản phẩm ngừng bán)
        public ActionResult Index()
        {
            var cart = CartSession.Get(Session);
            var notes = new List<string>();
            if (cart.Any())
            {
                var ids = cart.Select(i => i.VariantId).ToList();
                var variants = db.ProductVariants.Include(v => v.Product.Promotions)
                                 .Where(v => ids.Contains(v.VariantId))
                                 .ToList();
                foreach (var item in cart.ToList())
                {
                    var v = variants.FirstOrDefault(x => x.VariantId == item.VariantId);
                    var label = item.ProductName + " (size " + item.Size + " - " + item.Color + ")";
                    if (v == null || !v.Product.IsActive || v.StockQuantity == 0)
                    {
                        cart.Remove(item);
                        notes.Add(label + " đã hết hàng hoặc ngừng bán nên được bỏ khỏi giỏ.");
                        continue;
                    }
                    if (item.Quantity > v.StockQuantity)
                    {
                        item.Quantity = v.StockQuantity;
                        notes.Add(label + " chỉ còn " + v.StockQuantity + " sản phẩm, đã giảm số lượng.");
                    }
                    var price = PriceHelper.FinalPrice(v.Product);
                    if (price != item.UnitPrice)
                    {
                        item.UnitPrice = price;
                        notes.Add("Giá " + label + " đã cập nhật theo khuyến mãi hiện tại.");
                    }
                }
            }

            ViewBag.Title = "Giỏ hàng";
            ViewBag.Notes = notes;
            ViewBag.TotalQuantity = cart.Sum(i => i.Quantity);
            ViewBag.TotalAmount = cart.Sum(i => i.Total);
            return View(cart);
        }

        // POST /Cart/Add - form ở trang chi tiết gửi variantId + quantity
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Add(int variantId, int quantity = 1, bool buyNow = false)
        {
            var variant = db.ProductVariants.Include(v => v.Product.Promotions)
                            .FirstOrDefault(v => v.VariantId == variantId);
            if (variant == null || !variant.Product.IsActive) return NotFoundView();

            if (quantity < 1)
            {
                TempData["Error"] = "Số lượng phải lớn hơn 0.";
                return RedirectToAction("Detail", "Product", new { id = variant.ProductId });
            }

            var cart = CartSession.Get(Session);
            var item = cart.FirstOrDefault(i => i.VariantId == variantId);
            int newQty = (item == null ? 0 : item.Quantity) + quantity;
            if (newQty > variant.StockQuantity)
            {
                TempData["Error"] = "Size " + variant.Size + " - " + variant.Color
                                  + " chỉ còn " + variant.StockQuantity + " sản phẩm"
                                  + (item == null ? "." : " (giỏ đã có " + item.Quantity + ").");
                return RedirectToAction("Detail", "Product", new { id = variant.ProductId });
            }

            if (item == null)
            {
                cart.Add(new CartItem
                {
                    VariantId = variant.VariantId,
                    ProductId = variant.ProductId,
                    ProductName = variant.Product.ProductName,
                    Image = variant.Product.MainImage,
                    Size = variant.Size,
                    Color = variant.Color,
                    UnitPrice = PriceHelper.FinalPrice(variant.Product),
                    Quantity = quantity
                });
            }
            else
            {
                item.Quantity = newQty;   // trùng biến thể -> cộng dồn
            }

            if (buyNow) return RedirectToAction("Checkout", "Order");

            TempData["Success"] = "Đã thêm " + quantity + " × " + variant.Product.ProductName
                                + " (size " + variant.Size + " - " + variant.Color + ") vào giỏ.";
            return RedirectToAction("Index");
        }

        // POST /Cart/Update
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Update(int variantId, int? quantity)
        {
            var item = CartSession.Get(Session).FirstOrDefault(i => i.VariantId == variantId);
            if (item == null) return RedirectToAction("Index");

            if (!quantity.HasValue || quantity.Value < 1)
            {
                TempData["Error"] = "Số lượng phải lớn hơn 0. Muốn bỏ sản phẩm hãy bấm Xóa.";
                return RedirectToAction("Index");
            }

            var stock = db.ProductVariants.Where(v => v.VariantId == variantId)
                                          .Select(v => v.StockQuantity)
                                          .FirstOrDefault();
            if (quantity.Value > stock)
            {
                TempData["Error"] = "Size " + item.Size + " - " + item.Color + " chỉ còn " + stock + " sản phẩm.";
                return RedirectToAction("Index");
            }

            item.Quantity = quantity.Value;
            TempData["Success"] = "Đã cập nhật số lượng.";
            return RedirectToAction("Index");
        }

        // POST /Cart/Remove
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Remove(int variantId)
        {
            CartSession.Get(Session).RemoveAll(i => i.VariantId == variantId);
            TempData["Success"] = "Đã xóa sản phẩm khỏi giỏ.";
            return RedirectToAction("Index");
        }

        // POST /Cart/Clear
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Clear()
        {
            CartSession.Clear(Session);
            TempData["Success"] = "Đã xóa toàn bộ giỏ hàng.";
            return RedirectToAction("Index");
        }
    }
}
