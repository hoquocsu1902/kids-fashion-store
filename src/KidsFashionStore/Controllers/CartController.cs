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
        // GET /Cart
        public ActionResult Index()
        {
            var cart = CartSession.Get(Session);
            ViewBag.Title = "Giỏ hàng";
            ViewBag.TotalQuantity = cart.Sum(i => i.Quantity);
            ViewBag.TotalAmount = cart.Sum(i => i.Total);
            return View(cart);
        }

        // POST /Cart/Add - form ở trang chi tiết gửi variantId + quantity
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Add(int variantId, int quantity = 1)
        {
            var variant = db.ProductVariants.Include(v => v.Product.Promotions)
                            .FirstOrDefault(v => v.VariantId == variantId);
            if (variant == null || !variant.Product.IsActive) return HttpNotFound();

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
