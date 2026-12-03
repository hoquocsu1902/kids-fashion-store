using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace KidsFashionStore.Helpers
{
    public static class SessionKeys
    {
        public const string UserId = "UserId";
        public const string Username = "Username";
        public const string FullName = "FullName";
        public const string Role = "Role";      // "Admin" | "Customer" - AdminBaseController đọc khóa này
        public const string Cart = "Cart";
        public const string PendingCheckout = "PendingCheckout";   // thông tin đặt hàng đang chờ khách xác nhận
    }
}
