using System.Collections.Generic;

namespace KidsFashionStore.Helpers
{
    /// <summary>
    /// Các tùy chọn khi đặt hàng: phương thức thanh toán và hình thức giao hàng (kèm phí).
    /// Giá trị lưu trong CSDL là mã tiếng Anh (Orders.PaymentMethod / Orders.ShippingMethod,
    /// có CHECK constraint), còn nhãn tiếng Việt chỉ dùng để hiển thị.
    /// </summary>
    public static class OrderOptions
    {
        // ----- Phương thức thanh toán -----
        public const string Cod = "COD";
        public const string BankTransfer = "BankTransfer";

        public static readonly Dictionary<string, string> PaymentMethods = new Dictionary<string, string>
        {
            { Cod, "Thanh toán khi nhận hàng (COD)" },
            { BankTransfer, "Chuyển khoản ngân hàng" }
        };

        // ----- Hình thức giao hàng -----
        public const string Standard = "Standard";
        public const string Express = "Express";

        public class ShippingOption
        {
            public string Label { get; set; }
            public string Time { get; set; }
            public decimal Fee { get; set; }
        }

        public static readonly Dictionary<string, ShippingOption> ShippingMethods = new Dictionary<string, ShippingOption>
        {
            { Standard, new ShippingOption { Label = "Giao hàng tiêu chuẩn", Time = "3 – 5 ngày", Fee = 0 } },
            { Express,  new ShippingOption { Label = "Giao hàng nhanh",      Time = "1 – 2 ngày", Fee = 30000 } }
        };

        // Tài khoản nhận chuyển khoản + mã VietQR (quét bằng app ngân hàng bất kỳ)
        public const string BankName = "MB Bank (Ngân hàng TMCP Quân đội)";
        public const string BankAccount = "028424822222";
        public const string BankOwner = "HO QUOC SU";
        public const string BankQrImage = "~/Content/images/payment/vietqr-mb.png";

        public static bool IsValidPayment(string code) { return code != null && PaymentMethods.ContainsKey(code); }
        public static bool IsValidShipping(string code) { return code != null && ShippingMethods.ContainsKey(code); }

        public static decimal ShippingFee(string code)
        {
            return IsValidShipping(code) ? ShippingMethods[code].Fee : 0;
        }

        public static string PaymentLabel(string code)
        {
            return IsValidPayment(code) ? PaymentMethods[code] : "-";
        }

        public static string ShippingLabel(string code)
        {
            return IsValidShipping(code) ? ShippingMethods[code].Label + " (" + ShippingMethods[code].Time + ")" : "-";
        }

        /// <summary>Nội dung chuyển khoản để cửa hàng đối chiếu: KF + mã đơn.</summary>
        public static string TransferContent(int orderId)
        {
            return "KF" + orderId;
        }
    }
}
