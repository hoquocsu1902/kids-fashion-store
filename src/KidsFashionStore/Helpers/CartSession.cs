using System.Collections.Generic;
using System.Linq;
using System.Web;
using KidsFashionStore.Models.Cart;

namespace KidsFashionStore.Helpers
{
    public static class CartSession
    {
        public static List<CartItem> Get(HttpSessionStateBase session)
        {
            var cart = session[SessionKeys.Cart] as List<CartItem>;
            if (cart == null)
            {
                cart = new List<CartItem>();
                session[SessionKeys.Cart] = cart;
            }
            return cart;
        }

        public static int TotalQuantity(HttpSessionStateBase session)
        {
            var cart = session[SessionKeys.Cart] as List<CartItem>;
            return cart == null ? 0 : cart.Sum(i => i.Quantity);
        }

        public static decimal TotalAmount(HttpSessionStateBase session)
        {
            return Get(session).Sum(i => i.Total);
        }

        public static void Clear(HttpSessionStateBase session)
        {
            session.Remove(SessionKeys.Cart);
        }
    }
}
