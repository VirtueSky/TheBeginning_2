using System;
using System.Collections.Generic;

namespace Base.ShopSystem
{
    /// <summary>
    /// Đọc shop_items.csv. Dòng lỗi bị bỏ qua và ghi vào errors, các dòng còn lại vẫn dùng được.
    /// </summary>
    public static class ShopCsvParser
    {
        private static readonly string[] Columns = { "id", "type", "name", "buy_type", "price" };

        public static List<ShopItem> Parse(string csv, List<string> errors)
        {
            var items = new List<ShopItem>();
            var ids = new HashSet<string>();
            string[] lines = csv.TrimStart('\uFEFF').Split('\n');

            // Excel ở một số ngôn ngữ (có tiếng Việt) lưu CSV bằng dấu ';'
            char separator = lines[0].Contains(";") ? ';' : ',';
            string[] header = Split(lines[0], separator);

            var indexes = new int[Columns.Length];
            for (int i = 0; i < Columns.Length; i++)
            {
                indexes[i] = Array.IndexOf(header, Columns[i]);
                if (indexes[i] < 0) errors.Add($"Thiếu cột '{Columns[i]}'");
            }

            if (errors.Count > 0) return items;

            for (int i = 1; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i])) continue;
                string[] cells = Split(lines[i], separator);
                string error = cells.Length != header.Length
                    ? $"có {cells.Length} cột, cần {header.Length} (tên không được chứa '{separator}')"
                    : ParseRow(cells, indexes, out ShopItem item) ?? AddItem(item, items, ids);
                if (error != null) errors.Add($"Dòng {i + 1}: {error}");
            }

            return items;
        }

        /// <summary>Trả về nội dung lỗi, null nếu hợp lệ.</summary>
        private static string ParseRow(string[] cells, int[] indexes, out ShopItem item)
        {
            item = new ShopItem { Id = cells[indexes[0]], Name = cells[indexes[2]] };
            string type = cells[indexes[1]], buyType = cells[indexes[3]], price = cells[indexes[4]];

            if (item.Id == "") return "id trống";
            if (!TryParseEnum(type, out item.Type)) return $"type '{type}' không có trong ItemType";
            if (!TryParseEnum(buyType, out item.BuyType)) return $"buy_type '{buyType}' không có trong BuyType";
            if (price != "" && (!int.TryParse(price, out item.Price) || item.Price < 0)) return $"price '{price}' không hợp lệ";
            if (item.BuyType == BuyType.Coin && item.Price == 0) return "mua bằng Coin thì price phải lớn hơn 0";
            return null;
        }

        private static string AddItem(ShopItem item, List<ShopItem> items, HashSet<string> ids)
        {
            if (!ids.Add(item.Id)) return $"trùng id '{item.Id}'";
            items.Add(item);
            return null;
        }

        // Enum.TryParse nhận cả số ("99"), nên phải so đúng tên
        private static bool TryParseEnum<T>(string text, out T value) where T : struct, Enum
        {
            return Enum.TryParse(text, out value) && Enum.IsDefined(typeof(T), text);
        }

        private static string[] Split(string line, char separator)
        {
            string[] cells = line.Split(separator);
            for (int i = 0; i < cells.Length; i++) cells[i] = cells[i].Trim();
            return cells;
        }
    }
}
