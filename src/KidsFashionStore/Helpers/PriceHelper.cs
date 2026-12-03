using System;
using System.Linq;
using KidsFashionStore.Models;

namespace KidsFashionStore.Helpers
{
    public static class PriceHelper
    {
        public static int DiscountOf(Product p)
        {
            var today = DateTime.Today;
            return p.Promotions
                    .Where(pr => pr.IsActive && pr.StartDate <= today && pr.EndDate >= today)
                    .Select(pr => pr.DiscountPercent)
                    .DefaultIfEmpty(0)
                    .Max();
        }

        public static decimal FinalPrice(decimal price, int discountPercent)
        {
            return Math.Round(price * (100 - discountPercent) / 100m, 0);
        }

        public static decimal FinalPrice(Product p)
        {
            return FinalPrice(p.Price, DiscountOf(p));
        }
    }
}
