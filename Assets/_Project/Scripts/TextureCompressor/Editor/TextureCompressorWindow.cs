using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace VirtueSky.TextureCompressor.Editor
{
    public class TextureCompressorWindow : EditorWindow
    {
        private const string Keep = "Giữ nguyên";
        private static readonly Color PendingColor = new Color(1f, 0.75f, 0.2f, 0.18f);

        private static readonly List<string> FormatChoices = new[] { Keep }
            .Concat(TextureCompressionService.Formats.Select(TextureCompressionService.FormatLabel)).ToList();

        private static readonly List<string> MaxSizeChoices = new[] { Keep }
            .Concat(TextureCompressionService.MaxSizes.Select(size => size.ToString())).ToList();

        private static readonly List<string> SortChoices =
            new List<string> { "Tên", "Ngày add (mới nhất)", "Size lớn → nhỏ", "Size nhỏ → lớn" };

        private static readonly List<string> SizeSourceChoices = new List<string> { "Trong build", "File gốc" };
        private static readonly List<string> PlatformChoices = new List<string> { "Android + iOS", "Android", "iOS" };

        [SerializeField] private string folder = "Assets/_Project";
        [SerializeField] private string search = "";
        [SerializeField] private TextureSortMode sortMode = TextureSortMode.SizeDescending;
        [SerializeField] private SizeSource sizeSource = SizeSource.Build;
        [SerializeField] private PlatformScope scope = PlatformScope.AndroidAndIOS;

        private List<TextureEntry> _all = new List<TextureEntry>();
        private readonly List<TextureEntry> _visible = new List<TextureEntry>();

        private MultiColumnListView _list;
        private Label _summary;
        private Button _compressButton;
        private Button _undoButton;
        private Button _tickHighlightedButton;
        private Button _untickHighlightedButton;

        [MenuItem("TheBeginning_2/Texture Compressor", priority = 2)]
        public static void Open()
        {
            var window = GetWindow<TextureCompressorWindow>("Texture Compressor");
            window.minSize = new Vector2(900, 400);
            window.Show();
        }

        private void CreateGUI()
        {
            rootVisualElement.Add(BuildScanBar());
            rootVisualElement.Add(BuildBulkBar());
            rootVisualElement.Add(_list = BuildList());
            rootVisualElement.Add(BuildFooter());
            RefreshView();
        }

        #region Layout

        private VisualElement BuildScanBar()
        {
            VisualElement bar = Row();

            var folderField = new ObjectField("Folder")
            {
                objectType = typeof(DefaultAsset),
                allowSceneObjects = false,
                value = AssetDatabase.LoadAssetAtPath<DefaultAsset>(folder)
            };
            folderField.labelElement.style.minWidth = 45;
            folderField.style.width = 230;
            folderField.RegisterValueChangedCallback(evt =>
            {
                string path = evt.newValue == null ? "Assets" : AssetDatabase.GetAssetPath(evt.newValue);
                if (AssetDatabase.IsValidFolder(path)) folder = path;
                else folderField.SetValueWithoutNotify(evt.previousValue);
            });
            bar.Add(folderField);
            bar.Add(new Button(Scan) { text = "Scan" });

            var searchField = new ToolbarSearchField { value = search };
            searchField.style.width = 180;
            searchField.RegisterValueChangedCallback(evt =>
            {
                search = evt.newValue ?? "";
                RefreshView();
            });
            bar.Add(searchField);

            bar.Add(Dropdown("Sort", SortChoices, (int)sortMode, 190, index =>
            {
                sortMode = (TextureSortMode)index;
                RefreshView();
            }));
            bar.Add(Dropdown("Size theo", SizeSourceChoices, (int)sizeSource, 160, index =>
            {
                sizeSource = (SizeSource)index;
                RefreshView();
            }));
            bar.Add(Dropdown("Platform", PlatformChoices, (int)scope, 175, index =>
            {
                scope = (PlatformScope)index;
                RefreshView();
            }));
            return bar;
        }

        private VisualElement BuildBulkBar()
        {
            VisualElement bar = Row();
            bar.Add(new Button(() => SelectVisible(true)) { text = "Chọn tất cả" });
            bar.Add(new Button(() => SelectVisible(false)) { text = "Bỏ chọn" });
            _tickHighlightedButton = new Button(() => TickHighlighted(true))
            {
                tooltip = "Bôi đen nhiều dòng bằng Shift+click hoặc Ctrl+click, rồi bấm để tick tất cả."
            };
            _untickHighlightedButton = new Button(() => TickHighlighted(false)) { text = "Bỏ tick dòng bôi đen" };
            bar.Add(_tickHighlightedButton);
            bar.Add(_untickHighlightedButton);

            int formatIndex = 0;
            int maxSizeIndex = 0;
            bar.Add(Dropdown("Format chung", FormatChoices, 0, 210, index => formatIndex = index));
            bar.Add(Dropdown("Max size", MaxSizeChoices, 0, 170, index => maxSizeIndex = index));
            bar.Add(new Button(() =>
            {
                foreach (TextureEntry entry in _visible.Where(entry => entry.Selected))
                {
                    entry.NewFormat = ToFormat(formatIndex);
                    entry.SuggestionReason = null;
                    entry.NewMaxSize = ToMaxSize(maxSizeIndex);
                }

                RefreshRows();
            }) { text = "Áp cho ảnh đã chọn" });
            bar.Add(new Button(SuggestFormats)
            {
                text = "Đề xuất format",
                tooltip = "Đề xuất cho các ảnh đang tick và đang hiển thị; nếu không tick ảnh nào thì áp dụng cho " +
                          "mọi ảnh đang hiển thị. Không ghi đè format bạn đã chọn."
            });
            return bar;
        }

        private MultiColumnListView BuildList()
        {
            var columns = new Columns
            {
                Column("select", "", 28, MakeSelectToggle, (cell, entry) =>
                    ((Toggle)cell).SetValueWithoutNotify(entry.Selected)),
                Column("icon", "", 34, () => new Image { scaleMode = ScaleMode.ScaleToFit }, (cell, entry) =>
                    ((Image)cell).image = AssetDatabase.GetCachedIcon(entry.Path)),
                Column("name", "Tên", 210, MakeLabel, (cell, entry) =>
                {
                    string warning = TextureCompressionService.GetWarning(entry, scope);
                    var label = (Label)cell;
                    label.text = warning.Length > 0 ? "⚠ " + entry.Name : entry.Name;
                    label.tooltip = warning.Length > 0 ? entry.Path + "\n" + warning : entry.Path;
                }),
                Column("date", "Ngày add", 85, MakeLabel, (cell, entry) =>
                    ((Label)cell).text = entry.DateAdded.ToString("yyyy-MM-dd")),
                Column("dimension", "Kích thước", 85, MakeLabel, (cell, entry) =>
                    ((Label)cell).text = $"{entry.SourceWidth}x{entry.SourceHeight}"),
                Column("file", "File gốc", 75, MakeLabel, (cell, entry) =>
                    ((Label)cell).text = EditorUtility.FormatBytes(entry.FileSize)),
                Column("build", "Trong build", 140, MakeLabel, (cell, entry) =>
                {
                    string text = EditorUtility.FormatBytes(BuildSize(entry, false));
                    if (HasChange(entry)) text += " → " + EditorUtility.FormatBytes(BuildSize(entry, true));
                    ((Label)cell).text = text;
                }),
                Column("current", "Hiện tại", 150, MakeLabel, (cell, entry) =>
                {
                    var label = (Label)cell;
                    label.text = CurrentFormat(entry);
                    label.tooltip = label.text;
                }),
                Column("format", "Format mới", 120, () => MakeDropdown(FormatChoices, (entry, index) =>
                {
                    entry.NewFormat = ToFormat(index);
                    entry.SuggestionReason = null;
                }), (cell, entry) =>
                {
                    cell.tooltip = entry.SuggestionReason == null ? "" : "Đề xuất: " + entry.SuggestionReason;
                    int index = entry.NewFormat.HasValue
                        ? Array.IndexOf(TextureCompressionService.Formats, entry.NewFormat.Value) + 1
                        : 0;
                    ((DropdownField)cell).SetValueWithoutNotify(FormatChoices[index]);
                }),
                Column("maxSize", "Max size mới", 105, () => MakeDropdown(MaxSizeChoices, (entry, index) =>
                    entry.NewMaxSize = ToMaxSize(index)), (cell, entry) =>
                    ((DropdownField)cell).SetValueWithoutNotify(
                        entry.NewMaxSize > 0 ? entry.NewMaxSize.ToString() : Keep))
            };

            var list = new MultiColumnListView(columns)
            {
                itemsSource = _visible,
                fixedItemHeight = 28,
                selectionType = SelectionType.Multiple,
                showAlternatingRowBackgrounds = AlternatingRowBackground.ContentOnly
            };
            list.style.flexGrow = 1;
            list.selectionChanged += _ => RefreshHighlightButtons();
            list.itemsChosen += items =>
            {
                if (items.FirstOrDefault() is TextureEntry entry)
                {
                    EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<Texture>(entry.Path));
                }
            };
            return list;
        }

        private VisualElement BuildFooter()
        {
            VisualElement bar = Row();
            _summary = new Label();
            _summary.style.flexGrow = 1;
            _undoButton = new Button(UndoLastRun) { text = "Hoàn tác lần cuối" };
            _compressButton = new Button(Compress);
            bar.Add(_summary);
            bar.Add(_undoButton);
            bar.Add(_compressButton);
            return bar;
        }

        private static VisualElement Row()
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.flexWrap = Wrap.Wrap;
            row.style.flexShrink = 0;
            row.style.alignItems = Align.Center;
            row.style.paddingTop = row.style.paddingBottom = 3;
            row.style.paddingLeft = row.style.paddingRight = 4;
            return row;
        }

        private static DropdownField Dropdown(string label, List<string> choices, int index, float width,
            Action<int> onChanged)
        {
            var field = new DropdownField(label, choices, index);
            field.labelElement.style.minWidth = 0;
            field.labelElement.style.marginRight = 4;
            field.style.width = width;
            field.RegisterValueChangedCallback(evt => onChanged(choices.IndexOf(evt.newValue)));
            return field;
        }

        private Column Column(string id, string title, float width, Func<VisualElement> make,
            Action<VisualElement, TextureEntry> bind)
        {
            return new Column
            {
                name = id,
                title = title,
                width = width,
                makeCell = make,
                bindCell = (cell, index) =>
                {
                    TextureEntry entry = _visible[index];
                    cell.userData = entry;
                    bind(cell, entry);
                    // Cells are recycled, so the highlight has to be cleared as well as set.
                    if (cell.parent != null)
                    {
                        cell.parent.style.backgroundColor = HasChange(entry)
                            ? new StyleColor(PendingColor)
                            : new StyleColor(StyleKeyword.Null);
                    }
                }
            };
        }

        private static VisualElement MakeLabel()
        {
            var label = new Label();
            label.style.flexGrow = 1;
            label.style.unityTextAlign = TextAnchor.MiddleLeft;
            label.style.overflow = Overflow.Hidden;
            label.style.textOverflow = TextOverflow.Ellipsis;
            label.style.paddingLeft = 4;
            return label;
        }

        private VisualElement MakeSelectToggle()
        {
            var toggle = new Toggle();
            toggle.RegisterValueChangedCallback(evt =>
            {
                if (!(toggle.userData is TextureEntry entry)) return;
                foreach (TextureEntry target in RowsAffectedBy(entry)) target.Selected = evt.newValue;
                RefreshRows();
            });
            return toggle;
        }

        private VisualElement MakeDropdown(List<string> choices, Action<TextureEntry, int> onChanged)
        {
            var field = new DropdownField { choices = choices };
            field.RegisterValueChangedCallback(evt =>
            {
                if (!(field.userData is TextureEntry entry)) return;
                onChanged(entry, choices.IndexOf(evt.newValue));
                RefreshRows();
            });
            return field;
        }

        /// <summary>Ticking one of several highlighted rows ticks all of them.</summary>
        private List<TextureEntry> RowsAffectedBy(TextureEntry entry)
        {
            List<TextureEntry> highlighted = _list.selectedItems.OfType<TextureEntry>().ToList();
            return highlighted.Contains(entry) ? highlighted : new List<TextureEntry> { entry };
        }

        #endregion

        #region Data

        private void Scan()
        {
            if (!AssetDatabase.IsValidFolder(folder))
            {
                EditorUtility.DisplayDialog("Texture Compressor", $"Folder không tồn tại: {folder}", "OK");
                return;
            }

            List<TextureEntry> scanned = TextureScanner.Scan(folder);
            if (scanned == null) return;

            // Keep choices the user already made for textures that are still in the list.
            Dictionary<string, TextureEntry> previous = _all.ToDictionary(entry => entry.Guid);
            foreach (TextureEntry entry in scanned)
            {
                if (!previous.TryGetValue(entry.Guid, out TextureEntry old)) continue;
                entry.Selected = old.Selected;
                entry.NewFormat = old.NewFormat;
                entry.SuggestionReason = old.SuggestionReason;
                entry.NewMaxSize = old.NewMaxSize;
            }

            _all = scanned;
            RefreshView();
        }

        private void RefreshView()
        {
            IEnumerable<TextureEntry> query = _all;
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(entry =>
                    entry.Path.IndexOf(search.Trim(), StringComparison.OrdinalIgnoreCase) >= 0);
            }

            switch (sortMode)
            {
                case TextureSortMode.DateAdded:
                    query = query.OrderByDescending(entry => entry.DateAdded).ThenBy(entry => entry.Path);
                    break;
                case TextureSortMode.SizeDescending:
                    query = query.OrderByDescending(SortSize).ThenBy(entry => entry.Path);
                    break;
                case TextureSortMode.SizeAscending:
                    query = query.OrderBy(SortSize).ThenBy(entry => entry.Path);
                    break;
                default:
                    query = query.OrderBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
                        .ThenBy(entry => entry.Path);
                    break;
            }

            List<TextureEntry> result = query.ToList();
            _visible.Clear();
            _visible.AddRange(result);
            // Highlighted rows are tracked by index, which no longer matches after sorting.
            _list.ClearSelection();
            RefreshRows();
        }

        private void RefreshHighlightButtons()
        {
            int count = _list.selectedItems.OfType<TextureEntry>().Count();
            _tickHighlightedButton.text = $"Tick dòng bôi đen ({count})";
            _tickHighlightedButton.SetEnabled(count > 0);
            _untickHighlightedButton.SetEnabled(count > 0);
        }

        private void RefreshRows()
        {
            _list.RefreshItems();
            RefreshHighlightButtons();

            List<TextureEntry> pending = PendingEntries();
            long before = pending.Sum(entry => BuildSize(entry, false));
            long after = pending.Sum(entry => BuildSize(entry, true));
            string sizes = pending.Count > 0
                ? $" | Ước tính {EditorUtility.FormatBytes(before)} → {EditorUtility.FormatBytes(after)}" +
                  (scope == PlatformScope.AndroidAndIOS ? " (Android)" : "")
                : "";
            _summary.text = _all.Count == 0
                ? "Bấm Scan để bắt đầu."
                : $"Hiển thị {_visible.Count}/{_all.Count} | Chọn {_all.Count(entry => entry.Selected)}" +
                  $" | Thay đổi {pending.Count}{sizes}";
            _compressButton.text = $"Compress ({pending.Count})";
            _compressButton.SetEnabled(pending.Count > 0);
            _undoButton.SetEnabled(TextureCompressionService.CanUndo);
        }

        private void SelectVisible(bool selected)
        {
            // Unticking also covers rows hidden by the search box.
            foreach (TextureEntry entry in selected ? _visible : _all) entry.Selected = selected;
            RefreshRows();
        }

        private void TickHighlighted(bool selected)
        {
            foreach (TextureEntry entry in _list.selectedItems.OfType<TextureEntry>()) entry.Selected = selected;
            RefreshRows();
        }

        private void SuggestFormats()
        {
            // Hidden ticked rows are left out so that nothing changes out of sight.
            List<TextureEntry> targets = _all.Any(entry => entry.Selected)
                ? _visible.Where(entry => entry.Selected).ToList()
                : _visible;

            int suggested = 0;
            int manual = 0;
            foreach (TextureEntry entry in targets)
            {
                if (entry.NewFormat.HasValue && entry.SuggestionReason == null)
                {
                    manual++;
                    continue;
                }

                TextureImporterFormat? format = TextureFormatAdvisor.Suggest(entry, scope, out string reason);
                entry.NewFormat = format;
                entry.SuggestionReason = format.HasValue ? reason : null;
                if (format.HasValue) suggested++;
            }

            RefreshRows();
            string message = $"Đề xuất {suggested}/{targets.Count} ảnh";
            if (targets.Count - suggested - manual > 0)
            {
                message += $"\nKhông cần đổi hoặc không hỗ trợ: {targets.Count - suggested - manual}";
            }

            if (manual > 0) message += $"\nGiữ lựa chọn của bạn: {manual}";
            ShowNotification(new GUIContent(message), 3);
        }

        private void Compress()
        {
            List<TextureEntry> pending = PendingEntries();
            if (!EditorUtility.DisplayDialog("Texture Compressor",
                    $"Đổi import setting và reimport {pending.Count} ảnh cho {PlatformChoices[(int)scope]}?\n" +
                    "File ảnh gốc không bị thay đổi.", "Compress", "Hủy"))
            {
                return;
            }

            Dictionary<TextureEntry, long> before = pending.ToDictionary(entry => entry, entry => BuildSize(entry, false));
            CompressionReport report = TextureCompressionService.Apply(pending, scope);
            RefreshView();

            long oldSize = report.Succeeded.Sum(entry => before[entry]);
            long newSize = report.Succeeded.Sum(entry => BuildSize(entry, false));
            string message = $"Thành công: {report.Succeeded.Count}/{pending.Count}\n" +
                             $"Size ước tính: {EditorUtility.FormatBytes(oldSize)} → {EditorUtility.FormatBytes(newSize)}";
            if (report.Cancelled) message += "\nĐã hủy giữa chừng, các ảnh còn lại chưa bị đổi.";
            ShowResult(message, report.Errors);
        }

        private void UndoLastRun()
        {
            if (!EditorUtility.DisplayDialog("Texture Compressor",
                    "Khôi phục import setting trước lần compress gần nhất?", "Hoàn tác", "Hủy"))
            {
                return;
            }

            var skipped = new List<string>();
            int restored = TextureCompressionService.UndoLastRun(skipped);
            foreach (TextureEntry entry in _all) TextureScanner.Refresh(entry);
            RefreshView();
            ShowResult($"Đã khôi phục {restored} ảnh.", skipped);
        }

        private static void ShowResult(string message, List<string> problems)
        {
            if (problems.Count > 0)
            {
                Debug.LogWarning("[TextureCompressor] Ảnh lỗi hoặc bị bỏ qua:\n" + string.Join("\n", problems));
                message += $"\nLỗi / bỏ qua: {problems.Count} (xem Console)";
            }

            EditorUtility.DisplayDialog("Texture Compressor", message, "OK");
        }

        private List<TextureEntry> PendingEntries() => _all.Where(HasChange).ToList();

        private bool HasChange(TextureEntry entry) => TextureCompressionService.HasChange(entry, scope);

        private long SortSize(TextureEntry entry) =>
            sizeSource == SizeSource.File ? entry.FileSize : BuildSize(entry, false);

        /// <summary>With both platforms in scope, sizes are shown for Android.</summary>
        private long BuildSize(TextureEntry entry, bool pending) =>
            TextureCompressionService.EstimateSize(entry, TextureCompressionService.Targets(scope)[0], pending);

        private string CurrentFormat(TextureEntry entry)
        {
            List<string> labels = TextureCompressionService.Targets(scope).Select(target =>
            {
                PlatformState state = entry.States[target];
                string label = TextureCompressionService.FormatLabel(state.Format);
                return state.Overridden ? label : $"Auto ({label})";
            }).ToList();
            return labels.Distinct().Count() == 1 ? labels[0] : string.Join(" / ", labels);
        }

        private static TextureImporterFormat? ToFormat(int index) =>
            index > 0 ? TextureCompressionService.Formats[index - 1] : (TextureImporterFormat?)null;

        private static int ToMaxSize(int index) => index > 0 ? TextureCompressionService.MaxSizes[index - 1] : 0;

        #endregion
    }
}
