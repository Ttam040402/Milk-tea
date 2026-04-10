// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.
// 
function updateCartCount(newCount) {
    document.getElementById('cart-count').textContent = newCount;
}

// HIện thị số lượng sản phẩm trong giỏ hàng trên đầu icon
function addToCart(productId, quantity) {
    // Ajax để thêm sản phẩm vào giỏ hàng
    $.ajax({
        url: '/ShoppingCart/AddToCart',
        type: 'POST',
        data: { productId: productId, quantity: quantity },
        success: function (response) {
            // Cập nhật số lượng hiển thị
            updateCartCount(response.cartItemCount);
            // Hiển thị thông báo thành công
            alert('Đã thêm sản phẩm vào giỏ hàng!');
        },
        error: function () {
            alert('Có lỗi xảy ra khi thêm sản phẩm vào giỏ hàng.');
        }
    });
}