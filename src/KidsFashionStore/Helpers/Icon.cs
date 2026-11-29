using System.Collections.Generic;
using System.Web.Mvc;

namespace KidsFashionStore.Helpers
{
    /// <summary>
    /// Bộ icon SVG dạng nét (24x24) nhúng thẳng vào HTML, không cần thư viện ngoài.
    /// Dùng trong view: @Icon.Get("cart")
    /// </summary>
    public static class Icon
    {
        private static readonly Dictionary<string, string> Paths = new Dictionary<string, string>
        {
            { "search", "<circle cx='11' cy='11' r='7'/><path d='m20 20-3.5-3.5'/>" },
            { "cart", "<circle cx='9' cy='20' r='1.5'/><circle cx='18' cy='20' r='1.5'/><path d='M2.5 3h2.6l2.2 11.2a2 2 0 0 0 2 1.6h8.1a2 2 0 0 0 2-1.5L21 7H6.2'/>" },
            { "user", "<circle cx='12' cy='8' r='4'/><path d='M4 21a8 8 0 0 1 16 0'/>" },
            { "truck", "<path d='M3 6h11v10H3z'/><path d='M14 10h4l3 3v3h-7'/><circle cx='7' cy='18' r='2'/><circle cx='17' cy='18' r='2'/>" },
            { "refresh", "<path d='M20 11a8 8 0 0 0-14.6-4.6L3 9'/><path d='M3 4v5h5'/><path d='M4 13a8 8 0 0 0 14.6 4.6L21 15'/><path d='M21 20v-5h-5'/>" },
            { "shield", "<path d='M12 3 4 6v6c0 4.5 3.4 8.3 8 9 4.6-.7 8-4.5 8-9V6z'/><path d='m9 12 2 2 4-4'/>" },
            { "phone", "<path d='M5 3h3l2 5-2.5 1.5a11 11 0 0 0 7 7L16 14l5 2v3a2 2 0 0 1-2 2A17 17 0 0 1 3 5a2 2 0 0 1 2-2'/>" },
            { "chevron", "<path d='m6 9 6 6 6-6'/>" },
            { "check", "<path d='m5 12.5 4.5 4.5L19 7.5'/>" },
            { "package", "<path d='m12 3 8.5 4.5v9L12 21l-8.5-4.5v-9z'/><path d='M12 12 3.5 7.5M12 12l8.5-4.5M12 12v9'/>" },
            { "logout", "<path d='M15 4h3a2 2 0 0 1 2 2v12a2 2 0 0 1-2 2h-3'/><path d='M10 17l-5-5 5-5'/><path d='M5 12h11'/>" },
            { "settings", "<circle cx='12' cy='12' r='3'/><path d='M12 2v3M12 19v3M4.9 4.9 7 7M17 17l2.1 2.1M2 12h3M19 12h3M4.9 19.1 7 17M17 7l2.1-2.1'/>" },
            { "lock", "<rect x='4' y='10' width='16' height='11' rx='2'/><path d='M8 10V7a4 4 0 0 1 8 0v3'/>" },
            { "gift", "<rect x='3' y='8' width='18' height='4' rx='1'/><path d='M5 12v9h14v-9M12 8v13'/><path d='M12 8S10.5 3 8 3a2.5 2.5 0 0 0 0 5M12 8s1.5-5 4-5a2.5 2.5 0 0 1 0 5'/>" },
            { "arrow", "<path d='M5 12h14'/><path d='m13 6 6 6-6 6'/>" },
            { "pin", "<path d='M12 21s-7-6.2-7-11.5a7 7 0 0 1 14 0C19 14.8 12 21 12 21z'/><circle cx='12' cy='9.5' r='2.5'/>" },
            { "mail", "<rect x='3' y='5' width='18' height='14' rx='2'/><path d='m3 7 9 6 9-6'/>" },
            { "clock", "<circle cx='12' cy='12' r='9'/><path d='M12 7v5l3 2'/>" },
            { "cash", "<rect x='2.5' y='6' width='19' height='12' rx='2'/><circle cx='12' cy='12' r='2.5'/><path d='M6 9v.01M18 15v.01'/>" },
            { "sparkle", "<path d='M12 3v4M12 17v4M3 12h4M17 12h4M6 6l2.5 2.5M15.5 15.5 18 18M6 18l2.5-2.5M15.5 8.5 18 6'/>" },
            { "shirt", "<path d='M8 3 3 6l2 5 2-1v11h10V10l2 1 2-5-5-3a4 4 0 0 1-8 0z'/>" },
            { "filter", "<path d='M3 5h18l-7 8v6l-4 2v-8z'/>" }
        };

        public static MvcHtmlString Get(string name, string css = "icon")
        {
            string body;
            if (!Paths.TryGetValue(name, out body)) body = "";
            return MvcHtmlString.Create(
                "<svg class='" + css + "' viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='2' " +
                "stroke-linecap='round' stroke-linejoin='round' aria-hidden='true'>" + body + "</svg>");
        }
    }
}
