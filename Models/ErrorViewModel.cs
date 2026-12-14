namespace CareCurator.Models
{
    // Dữ liệu dùng để hiển thị trang lỗi và request ID phục vụ tra soát.
    public class ErrorViewModel
    {
        public string? RequestId { get; set; }

        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    }
}
