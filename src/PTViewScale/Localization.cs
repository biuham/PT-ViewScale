static class Localization
{
    internal const string DefaultLanguage = "vi";
    internal const string EnglishLanguage = "en";

    internal static string CurrentLanguage { get; private set; } = DefaultLanguage;
    internal static bool IsEnglish => CurrentLanguage == EnglishLanguage;

    internal static string NormalizeLanguage(string? language) =>
        string.Equals(language?.Trim(), EnglishLanguage, StringComparison.OrdinalIgnoreCase)
            ? EnglishLanguage
            : DefaultLanguage;

    internal static void SetLanguage(string? language) =>
        CurrentLanguage = NormalizeLanguage(language);

    internal static string T(string vi, string en) => IsEnglish ? en : vi;

    internal static string? TranslateKnownMessage(string? message)
    {
        if (!IsEnglish || string.IsNullOrWhiteSpace(message)) return message;

        if (message.StartsWith("Hết thời gian xác nhận 15 giây", StringComparison.Ordinal))
            return "15-second confirmation timed out; display reverted to original mode.";

        return message switch
        {
            "Chưa tìm thấy cửa sổ Play Together." => "Play Together window not found.",
            "Tìm thấy nhiều cửa sổ Play Together. Hãy chỉ mở một cửa sổ." => "Multiple Play Together windows found. Keep only one window open.",
            "Chiều rộng phải lớn hơn hoặc bằng chiều cao." => "Width must be greater than or equal to height.",
            "Kích thước vượt quá giới hạn hỗ trợ." => "Size exceeds supported limits.",
            "Một phiên khung rộng đang chạy hoặc đang khôi phục." => "Another wide-view session is running or restoring.",
            "Hãy mở game ở chế độ cửa sổ bình thường rồi thử lại." => "Open the game in normal windowed mode and try again.",
            "Cửa sổ hoặc màn hình đã thay đổi; hãy thử lại." => "Window or display changed; please try again.",
            "Cửa sổ game không phản hồi; hãy thử lại khi game hoạt động." => "Game window is not responding; try again when the game is active.",
            "Không tìm thấy màn hình đang hoạt động." => "No active display found.",
            "Không tìm thấy màn hình ngang (0°) có chế độ hợp lệ." => "No landscape (0°) display with valid modes found.",
            "Không hỗ trợ đổi chế độ màn hình qua phiên điều khiển từ xa." => "Display mode switching is not supported over a remote session.",
            "Một phiên màn hình khác đang chạy." => "Another display session is already running.",
            "Chế độ được chọn không được màn hình hỗ trợ." => "Selected mode is not supported by the display.",
            "Màn hình đã thay đổi; từ chối áp dụng." => "Display changed; apply refused.",
            "Màn hình hoặc bố cục đa màn hình đã thay đổi; không thể khôi phục tự động an toàn." => "Display or multi-monitor layout changed; cannot auto-restore safely.",
            "Chưa khôi phục được màn hình gốc." => "Original display mode has not been restored yet.",
            "Tiến trình khôi phục màn hình đã dừng bất ngờ." => "Display restore watchdog stopped unexpectedly.",
            "Tiến trình khôi phục đã dừng bất ngờ. Hãy kiểm tra cửa sổ game." => "Viewport restore watchdog stopped unexpectedly. Check the game window.",
            _ => TranslatePatternMessage(message)
        };
    }

    static string TranslatePatternMessage(string message)
    {
        if (message.StartsWith("Kích thước tối thiểu là ", StringComparison.Ordinal))
            return message.Replace("Kích thước tối thiểu là ", "Minimum size is ", StringComparison.Ordinal);
        if (message.StartsWith("Không thể quét màn hình: ", StringComparison.Ordinal))
            return "Unable to scan displays: " + TranslateKnownMessage(message["Không thể quét màn hình: ".Length..]);
        if (message.StartsWith("Màn hình hiện tại (", StringComparison.Ordinal))
            return message
                .Replace("Màn hình hiện tại (", "Current display (", StringComparison.Ordinal)
                .Replace(") nhỏ hơn khung ", ") is smaller than ", StringComparison.Ordinal);
        if (message.StartsWith("Game hoặc màn hình không giữ được khung ", StringComparison.Ordinal))
            return message.Replace("Game hoặc màn hình không giữ được khung ", "Game or display did not keep ", StringComparison.Ordinal);
        return message;
    }
}
