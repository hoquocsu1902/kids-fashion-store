using System.Collections.Generic;

namespace KidsFashionStore.Models.ViewModels
{
    public class CategoryMenuItem
    {
        public int CategoryId { get; set; }
        public string CategoryName { get; set; }
        public List<CategoryMenuItem> Children { get; set; }
    }
}
