    namespace Lab03.Models
{
    public class CartItem
    {
        public int ProductId { get; set; }
        public string Name { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public bool IsSelected { get; set; } = true; // Mặc định là true để tương thích với code cũ
        public int? ProductSizeId { get; set; } // Thêm thuộc tính này để lưu size đã chọn
        public string Size { get; set; } = ""; // Thêm để lưu tên size (tùy chọn)
    }
}
