using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media.Imaging;
using UndertaleModLib.Models;
using UndertaleModLib;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using static UndertaleModLib.Models.UndertaleRoom;

namespace UndertaleModTool
{
    /// <summary>
    /// Stores various information about a tab in the object editor.
    /// </summary>
    public class Tab : INotifyPropertyChanged
    {
        /// <summary>The default icon for the close button.</summary>
        public static readonly BitmapImage ClosedIcon = new(new Uri(@"/Resources/X.png", UriKind.RelativeOrAbsolute));

        /// <summary>The icon for the hovered close button.</summary>
        public static readonly BitmapImage ClosedHoverIcon = new(new Uri(@"/Resources/X_Down.png", UriKind.RelativeOrAbsolute));

        private static readonly MainWindow mainWindow = Application.Current.MainWindow as MainWindow;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler PropertyChanged;

        private object _currentObject;

        /// <summary>The currently opened object in this tab.</summary>
        [PropertyChanged.DoNotNotify] // Prevents "PropertyChanged.Invoke()" injection on compile
        public object CurrentObject
        {
            get => _currentObject;
            set
            {
                object prevObj = _currentObject;
                _currentObject = value;

                SetTabTitleBinding(value, prevObj);

                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentObject)));
                mainWindow.RaiseOnSelectedChanged();
            }
        }

        /// <summary>选项卡标题。</summary>
        /// <value>默认为"无标题"。</value>
        public string TabTitle { get; set; } = "无标题";

        /// <summary>此选项卡的标题是否为自动生成。</summary>
        public bool IsCustomTitle { get; set; }

        /// <summary>此选项卡的索引。</summary>
        public int TabIndex { get; set; }

        /// <summary>此选项卡是否应自动关闭。</summary>
        public bool AutoClose { get; set; } = false;


        /// <summary>此选项卡中打开过的对象历史记录。</summary>
        public ObservableCollection<object> History { get; } = new();

        /// <summary>在打开的对象历史记录中的当前位置。</summary>
        public int HistoryPosition { get; set; }

        /// <summary>打开的编辑器的最后状态。</summary>
        public TabContentState LastContentState { get; set; }

        /// <summary>初始化 <see cref="Tab"/> 的新实例。</summary>
        /// <param name="obj">应该打开的对象。</param>
        /// <param name="tabIndex">选项卡索引。</param>
        /// <param name="tabTitle">选项卡标题。</param>
        public Tab(object obj, int tabIndex, string tabTitle = null)
        {
            CurrentObject = obj;
            TabIndex = tabIndex;
            AutoClose = obj is DescriptionView;

            IsCustomTitle = tabTitle is not null;
            if (IsCustomTitle)
            {
                if (tabTitle.Length > 64)
                    TabTitle = tabTitle[..64] + "...";
                else
                    TabTitle = tabTitle;
            }
        }

        /// <summary>根据对象的类型生成选项卡标题。</summary>
        public static string GetTitleForObject(object obj)
        {
            if (obj is null)
                return null;

            string title = null;

            if (obj is DescriptionView view)
            {
                if (view.Heading.Contains("欢迎"))
                {
                    title = "欢迎！";
                }
                else
                {
                    title = view.Heading;
                }
            }
            else if (obj is UndertaleNamedResource namedRes)
            {
                string content = namedRes.Name?.Content;

                string header = obj switch
                {
                    UndertaleAudioGroup => "音频组",
                    UndertaleSound => "声音",
                    UndertaleSprite => "精灵",
                    UndertaleBackground => "背景",
                    UndertalePath => "路径",
                    UndertaleScript => "脚本",
                    UndertaleShader => "着色器",
                    UndertaleFont => "字体",
                    UndertaleTimeline => "时间轴",
                    UndertaleGameObject => "游戏对象",
                    UndertaleRoom => "房间",
                    UndertaleExtension => "扩展",
                    UndertaleTexturePageItem => "纹理页项",
                    UndertaleCode => "代码",
                    UndertaleVariable => "变量",
                    UndertaleFunction => "函数",
                    UndertaleCodeLocals => "代码局部变量",
                    UndertaleEmbeddedTexture => "嵌入纹理",
                    UndertaleEmbeddedAudio => "嵌入音频",
                    UndertaleTextureGroupInfo => "纹理组信息",
                    UndertaleEmbeddedImage => "嵌入图像",
                    UndertaleSequence => "序列",
                    UndertaleAnimationCurve => "动画曲线",
                    UndertaleParticleSystem => "粒子系统",
                    UndertaleParticleSystemEmitter => "粒子系统发射器",
                    _ => null
                };

                if (header is not null)
                    title = header + " - " + content;
                else
                    Debug.WriteLine($"无法处理类型 {obj.GetType()}");
            }
            else if (obj is UndertaleString str)
            {
                string stringFirstLine = str.Content;
                if (stringFirstLine is not null)
                {
                    if (stringFirstLine.Length == 0)
                        stringFirstLine = "(空字符串)";
                    else
                    {
                        int stringLength = StringTitleConverter.NewLineRegex.Match(stringFirstLine).Index;
                        if (stringLength != 0)
                            stringFirstLine = stringFirstLine[..stringLength] + " ...";
                    }
                }

                title = "字符串 - " + stringFirstLine;
            }
            else if (obj is UndertaleExtensionFile file)
            {
                title = $"扩展文件 - {file.Filename}";
            }
            else if (obj is UndertaleExtensionFunction func)
            {
                title = $"扩展函数 - {func.Name}";
            }
            else if (obj is UndertaleChunkVARI)
            {
                title = "变量概览";
            }
            else if (obj is GeneralInfoEditor)
            {
                title = "常规信息";
            }
            else if (obj is GlobalInitEditor)
            {
                title = "全局初始化";
            }
            else if (obj is GameEndEditor)
            {
                title = "游戏结束";
            }
            else
            {
                Debug.WriteLine($"无法处理类型 {obj.GetType()}");
            }

            if (title is not null)
            {
                // "\t" 显示为 8 个空格。
                // 因此，将所有 "\t" 替换为空格，
                // 以便正确缩短标题。
                title = title.Replace("\t", "        ");

                if (title.Length > 64)
                    title = title[..64] + "...";
            }

            return title;
        }

        /// <summary>更改标题的数据绑定。</summary>
        /// <param name="obj">当前对象。</param>
        /// <param name="prevObj">上一个对象。</param>
        /// <param name="textBlock">对显示标题的 <see cref="TextBlock"/> 的引用。</param>
        public static void SetTabTitleBinding(object obj, object prevObj, TextBlock textBlock = null)
        {
            if (textBlock is null)
            {
                var cont = mainWindow.TabController.ItemContainerGenerator.ContainerFromIndex(mainWindow.CurrentTabIndex);
                textBlock = MainWindow.FindVisualChild<TextBlock>(cont);
            }
            else
                obj = (textBlock.DataContext as Tab)?.CurrentObject;

            if (obj is null || textBlock is null)
                return;

            bool objNamed = obj is UndertaleNamedResource;
            bool objString = obj is UndertaleString;

            if (prevObj is not null)
            {
                bool pObjNamed = prevObj is UndertaleNamedResource;
                bool pObjString = prevObj is UndertaleString;

                // 如果两个对象具有相同的类型（上述之一）
                // 或者两个对象都不是 "UndertaleNamedResource"，
                // 则无需更改绑定
                if (pObjNamed && objNamed || pObjString && objString || !(pObjNamed || objNamed))
                    return;
            }

            MultiBinding binding = new()
            {
                Converter = TabTitleConverter.Instance,
                Mode = BindingMode.OneWay
            };
            binding.Bindings.Add(new Binding() { Mode = BindingMode.OneTime });

            // 这些绑定仅用于通知
            binding.Bindings.Add(new Binding("CurrentObject") { Mode = BindingMode.OneWay });
            if (objNamed)
                binding.Bindings.Add(new Binding("CurrentObject.Name.Content") { Mode = BindingMode.OneWay });
            else if (objString)
                binding.Bindings.Add(new Binding("CurrentObject.Content") { Mode = BindingMode.OneWay });

            textBlock.SetBinding(TextBlock.TextProperty, binding);
        }

        /// <summary>保存当前选项卡内容状态。</summary>
        /// <param name="overwrite">
        /// 是否覆盖已设置的当前选项卡内容状态。
        /// 默认为 <see langword="false"/>。
        /// </param>
        public void SaveTabContentState(bool overwrite = false)
        {
            if (!overwrite && LastContentState is not null)
                return;

            ContentControl dataEditor = mainWindow.DataEditor;
            if (dataEditor is null
                || dataEditor.Content is null
                || dataEditor.Content is DescriptionView)
                return;

            UserControl editor;
            try
            {
                var contPres = VisualTreeHelper.GetChild(dataEditor, 0);
                editor = (UserControl)VisualTreeHelper.GetChild(contPres, 0);
            }
            catch
            {
                mainWindow.ShowWarning("无法保存最后一个选项卡内容状态 - 未找到 \"UserControl\"。");
                return;
            }

            double mainScrollPos = MainWindow.GetNearestParent<ScrollViewer>(dataEditor)?.VerticalOffset ?? 0;

            switch (editor)
            {
                case UndertaleCodeEditor codeEditor:
#pragma warning disable CA1416
                    bool isDecompiledOpen = codeEditor.CodeModeTabs.SelectedIndex == 0;

                    if (UndertaleCodeEditor.OverriddenZoomFontSize != 0)
                    {
                        codeEditor.DecompiledEditor.FontSize = UndertaleCodeEditor.OverriddenZoomFontSize;
                        codeEditor.DisassemblyEditor.FontSize = UndertaleCodeEditor.OverriddenZoomFontSize;
                        UndertaleCodeEditor.OverriddenZoomFontSize = 0;
                    }

                    var textEditor = codeEditor.DecompiledEditor;
                    (int, int, double) decompCodePos;
                    int linePos, columnPos;
                    double codeScrollPos;
                    // 如果覆盖的位置未被读取
                    if (UndertaleCodeEditor.OverriddenDecompPos != default)
                    {
                        decompCodePos = UndertaleCodeEditor.OverriddenDecompPos;
                        UndertaleCodeEditor.OverriddenDecompPos = default;
                    }
                    else
                    {
                        var caret = textEditor.TextArea.Caret;
                        linePos = caret.Line;
                        columnPos = caret.Column;
                        codeScrollPos = textEditor.VerticalOffset;

                        int lineLen = textEditor.Document.GetLineByNumber(linePos).Length;
                        // 如果插入符位于行尾
                        if (lineLen == columnPos - 1)
                            columnPos = -1;

                        decompCodePos = (linePos, columnPos, codeScrollPos);
                    }

                    textEditor = codeEditor.DisassemblyEditor;
                    (int, int, double) disasmCodePos;
                    if (UndertaleCodeEditor.OverriddenDisasmPos != default)
                    {
                        disasmCodePos = UndertaleCodeEditor.OverriddenDisasmPos;
                        UndertaleCodeEditor.OverriddenDisasmPos = default;
                    }
                    else
                    {
                        var caret = textEditor.TextArea.Caret;
                        linePos = caret.Line;
                        columnPos = caret.Column;
                        codeScrollPos = textEditor.VerticalOffset;

                        int lineLen = textEditor.Document.GetLineByNumber(linePos).Length;
                        // 如果插入符位于行尾
                        if (lineLen == columnPos - 1)
                            columnPos = -1;

                        disasmCodePos = (linePos, columnPos, codeScrollPos);
                    }

                    LastContentState = new CodeTabState()
                    {
                        MainScrollPosition = mainScrollPos,
                        DecompiledCodePosition = decompCodePos,
                        DisassemblyCodePosition = disasmCodePos,
                        DecompiledScrollPos = codeEditor.DecompiledEditor.VerticalOffset,
                        DisassemblyScrollPos = codeEditor.DisassemblyEditor.VerticalOffset,
                        IsDecompiledOpen = isDecompiledOpen,
                        ZoomFontSize = codeEditor.ZoomFontSize
                    };
#pragma warning restore CA1416
                    break;

                case UndertaleRoomEditor roomEditor:
                    ScrollViewer roomPreviewViewer = roomEditor.RoomGraphicsScroll;
                    (double Left, double Top) previewScrollPos = (roomPreviewViewer.HorizontalOffset, roomPreviewViewer.VerticalOffset);

                    bool[] objTreeItemsStates = new bool[5]
                    {
                        roomEditor.BGItems.IsExpanded,
                        roomEditor.ViewItems.IsExpanded,
                        roomEditor.GameObjItems.IsExpanded,
                        roomEditor.TileItems.IsExpanded,
                        roomEditor.LayerItems.IsExpanded
                    };
                    ScrollViewer treeObjViewer = MainWindow.FindVisualChild<ScrollViewer>(roomEditor.RoomObjectsTree);
                    (double Left, double Top) treeScrollPos = (treeObjViewer.HorizontalOffset, treeObjViewer.VerticalOffset);
                    object selectedObj = roomEditor.RoomObjectsTree.SelectedItem;
                    if (selectedObj is TreeViewItem item)
                        selectedObj = item.DataContext;

                    LastContentState = new RoomTabState()
                    {
                        RoomPreviewScrollPosition = previewScrollPos,
                        RoomPreviewTransform = roomEditor.RoomGraphics.LayoutTransform,
                        ObjectTreeItemsStates = objTreeItemsStates,
                        ObjectsTreeScrollPosition = treeScrollPos,
                        SelectedObject = selectedObj
                    };
                    break;

                case UndertaleFontEditor fontEditor:
                    UndertaleFont.Glyph glyph = null;
                    if (fontEditor.GlyphsGrid.SelectedItem is not null)
                    {
                        glyph = fontEditor.GlyphsGrid.SelectedItem as UndertaleFont.Glyph;
                        if (glyph is null)
                        {
                            Debug.WriteLine("无法保存字体编辑器的选中字形 - \"SelectedItem\" 不是字形。");
                            return;
                        }
                    }

                    ScrollViewer glyphsViewer = MainWindow.FindVisualChild<ScrollViewer>(fontEditor.GlyphsGrid);
                    if (glyphsViewer is null)
                    {
                        Debug.WriteLine("无法保存字体编辑器字形的滚动位置 - 未找到 \"ScrollViewer\"。");
                        return;
                    }

                    LastContentState = new FontTabState()
                    {
                        MainScrollPosition = mainScrollPos,
                        SelectedGlyph = glyph,
                        GlyphsScrollPosition = glyphsViewer.VerticalOffset
                    };
                    break;

                case UndertaleGeneralInfoEditor genInfoEditor:
                    object room = null;
                    double roomListPos = 0;
                    if (genInfoEditor.RoomListExpander.IsExpanded)
                    {
                        room = genInfoEditor.RoomListGrid.SelectedItem;

                        ScrollViewer roomListViewer = MainWindow.FindVisualChild<ScrollViewer>(genInfoEditor.RoomListGrid);
                        if (roomListViewer is null)
                        {
                            Debug.WriteLine("无法保存全局信息编辑器房间列表的滚动位置 - 未找到 \"ScrollViewer\"。");
                            return;
                        }

                        roomListPos = roomListViewer.VerticalOffset;
                    }

                    LastContentState = new GeneralInfoTabState()
                    {
                        MainScrollPosition = mainScrollPos,
                        SelectedRoom = room,
                        RoomListScrollPosition = roomListPos,
                        IsRoomListExpanded = genInfoEditor.RoomListExpander.IsExpanded
                    };
                    break;

                case UndertaleGlobalInitEditor globalInitEditor:
                    object script = globalInitEditor.ScriptsGrid.SelectedItem;

                    ScrollViewer scriptsViewer = MainWindow.FindVisualChild<ScrollViewer>(globalInitEditor.ScriptsGrid);
                    if (scriptsViewer is null)
                    {
                        Debug.WriteLine("无法保存全局初始化编辑器脚本的滚动位置 - 未找到 \"ScrollViewer\"。");
                        return;
                    }

                    LastContentState = new GlobalInitTabState()
                    {
                        MainScrollPosition = mainScrollPos,
                        SelectedScript = script,
                        ScriptListScrollPosition = scriptsViewer.VerticalOffset
                    };
                    break;

                case UndertaleSpriteEditor spriteEditor:
                    object texture = spriteEditor.TextureList.SelectedItem;

                    ScrollViewer texturesViewer = MainWindow.FindVisualChild<ScrollViewer>(spriteEditor.TextureList);
                    if (texturesViewer is null)
                    {
                        Debug.WriteLine("无法保存精灵编辑器纹理的滚动位置 - 未找到 \"ScrollViewer\"。");
                        return;
                    }

                    object mask = spriteEditor.MaskList.SelectedItem;

                    ScrollViewer masksViewer = MainWindow.FindVisualChild<ScrollViewer>(spriteEditor.MaskList);
                    if (masksViewer is null)
                    {
                        Debug.WriteLine("无法保存精灵编辑器遮罩的滚动位置 - 未找到 \"ScrollViewer\"。");
                        return;
                    }

                    LastContentState = new SpriteTabState()
                    {
                        MainScrollPosition = mainScrollPos,
                        SelectedTexture = texture,
                        TextureListScrollPosition = texturesViewer.VerticalOffset,
                        SelectedMask = mask,
                        MaskListScrollPosition = masksViewer.VerticalOffset
                    };
                    break;

                case UndertaleBackgroundEditor backgroundEditor:
                    object tile = null;
                    double scrollPos = -1;

                    if (mainWindow.IsGMS2 == Visibility.Visible)
                    {
                        tile = backgroundEditor.TileIdList.SelectedItem;

                        ScrollViewer tilesViewer = MainWindow.FindVisualChild<ScrollViewer>(backgroundEditor.TileIdList);
                        if (tilesViewer is null)
                        {
                            Debug.WriteLine("无法保存图块集编辑器图块的滚动位置 - 未找到 \"ScrollViewer\"。");
                            return;
                        }

                        scrollPos = tilesViewer.VerticalOffset;
                    }

                    LastContentState = new TileSetTabState()
                    {
                        MainScrollPosition = mainScrollPos,
                        SelectedTile = tile,
                        TileListScrollPosition = scrollPos
                    };
                    break;

                case UndertaleTextureGroupInfoEditor textureGroupEditor:
                    var lists = new (Expander, DataGrid)[5]
                    {
                        (textureGroupEditor.TextureListExpander, textureGroupEditor.TextureListGrid),
                        (textureGroupEditor.SpriteListExpander, textureGroupEditor.SpriteListGrid),
                        (textureGroupEditor.SpineSprListExpander, textureGroupEditor.SpineSprListGrid),
                        (textureGroupEditor.FontListExpander, textureGroupEditor.FontListGrid),
                        (textureGroupEditor.TilesetListExpander, textureGroupEditor.TilesetListGrid)
                    };
                    var stateList = new (bool IsExpanded, double ScrollPos, object SelectedItem)[5];
                    for (int i = 0; i < stateList.Length; i++)
                    {
                        var list = lists[i];
                        if (list.Item1.IsExpanded)
                        {
                            stateList[i].IsExpanded = list.Item1.IsExpanded;
                            stateList[i].SelectedItem = list.Item2.SelectedItem;

                            ScrollViewer viewer = MainWindow.FindVisualChild<ScrollViewer>(list.Item2);
                            if (viewer is null)
                            {
                                Debug.WriteLine("无法保存纹理组信息编辑器房间列表的滚动位置 - 未找到 \"ScrollViewer\"。");
                                return;
                            }

                            stateList[i].ScrollPos = viewer.VerticalOffset;
                        }
                    }

                    LastContentState = new TextureGroupTabState()
                    {
                        MainScrollPosition = mainScrollPos,
                        GroupListsStates = stateList
                    };
                    break;

                case UndertaleEmbeddedTextureEditor textureEditor:
                    ScrollViewer texturePreviewViewer = textureEditor.TextureScroll;
                    (double Left, double Top) texturePrevScrollPos = (texturePreviewViewer.HorizontalOffset, texturePreviewViewer.VerticalOffset);

                    LastContentState = new TexturePageTabState()
                    {
                        MainScrollPosition = mainScrollPos,
                        TexturePreviewScrollPosition = texturePrevScrollPos,
                        TexturePreviewTransform = textureEditor.TextureViewbox.LayoutTransform
                    };
                    break;

                default:
                    LastContentState = new()
                    {
                        MainScrollPosition = mainScrollPos
                    };
                    break;
            }
        }

        /// <summary>Restores the last tab content state.</summary>
        public void RestoreTabContentState()
        {
            ContentControl dataEditor = mainWindow.DataEditor;

            if (dataEditor is null
                || dataEditor.Content is null
                || dataEditor.Content is DescriptionView
                || LastContentState is null)
                return;

            UserControl editor;
            try
            {
                // Wait until the new editor layout will be loaded
                dataEditor.UpdateLayout();

                var contPres = VisualTreeHelper.GetChild(dataEditor, 0);
                editor = (UserControl)VisualTreeHelper.GetChild(contPres, 0);
            }
            catch
            {
                mainWindow.ShowWarning("无法恢复最后一个选项卡内容状态 - 未找到 \"UserControl\"。");
                return;
            }

            ScrollViewer mainScrollViewer = MainWindow.GetNearestParent<ScrollViewer>(dataEditor);
            if (mainScrollViewer is null)
            {
                mainWindow.ShowWarning("无法恢复最后一个选项卡内容状态 - 未找到 \"ScrollViewer\"。");
                return;
            }
            mainScrollViewer.ScrollToVerticalOffset(LastContentState.MainScrollPosition);

            // if "LastContentState" is an instance of "TabContentState" (e.g. not "CodeTabState")
            if (!LastContentState.GetType().IsSubclassOf(typeof(TabContentState)))
            {
                LastContentState = null;
                return;
            }

            switch (LastContentState)
            {
                case CodeTabState codeTabState:
                    // Is executed only if it's the same code entry (between new and old tabs)
                    #pragma warning disable CA1416
                    if (!codeTabState.IsStateRestored)
                        (editor as UndertaleCodeEditor).RestoreState(codeTabState);
                    #pragma warning restore CA1416
                    break;

                case RoomTabState roomTabState:
                    var roomEditor = editor as UndertaleRoomEditor;

                    bool fromReferencesResults = true;
                    if (roomTabState.ObjectTreeItemsStates is not null)
                    {
                        fromReferencesResults = false;

                        roomEditor.RoomGraphics.LayoutTransform = roomTabState.RoomPreviewTransform;
                        roomEditor.RoomGraphics.UpdateLayout();
                    }  

                    ScrollViewer roomPreviewViewer = roomEditor.RoomGraphicsScroll;
                    roomPreviewViewer.ScrollToHorizontalOffset(roomTabState.RoomPreviewScrollPosition.Left);
                    roomPreviewViewer.ScrollToVerticalOffset(roomTabState.RoomPreviewScrollPosition.Top);

                    
                    // (Sadly, arrays don't support destructuring like tuples)
                    if (roomTabState.ObjectTreeItemsStates is not null)
                    {
                        roomEditor.BGItems.IsExpanded = roomTabState.ObjectTreeItemsStates[0];
                        roomEditor.ViewItems.IsExpanded = roomTabState.ObjectTreeItemsStates[1];
                        roomEditor.GameObjItems.IsExpanded = roomTabState.ObjectTreeItemsStates[2];
                        roomEditor.TileItems.IsExpanded = roomTabState.ObjectTreeItemsStates[3];
                        roomEditor.LayerItems.IsExpanded = roomTabState.ObjectTreeItemsStates[4];
                        roomEditor.RoomRootItem.UpdateLayout();
                    }

                    // Select the object
                    if (roomTabState.SelectedObject is not UndertaleRoom)
                    {
                        TreeViewItem objList = null;
                        Layer layer = null;
                        switch (roomTabState.SelectedObject)
                        {
                            case Background:
                                objList = roomEditor.BGItems;
                                break;

                            case View:
                                objList = roomEditor.ViewItems;
                                break;

                            case GameObject gameObj:
                                var room = roomEditor.DataContext as UndertaleRoom;
                                if (room.Flags.HasFlag(RoomEntryFlags.IsGMS2) || room.Flags.HasFlag(RoomEntryFlags.IsGM2024_13))
                                {
                                    if (fromReferencesResults)
                                    {
                                        roomEditor.LayerItems.IsExpanded = true;
                                        roomEditor.RoomRootItem.UpdateLayout();
                                    }

                                    layer = room.Layers
                                                .FirstOrDefault(l => l.LayerType is LayerType.Instances
                                                    && (l.InstancesData.Instances?.Any(x => x.InstanceID == gameObj.InstanceID) ?? false));
                                    objList = roomEditor.LayerItems.ItemContainerGenerator.ContainerFromItem(layer) as TreeViewItem;
                                }
                                else
                                    objList = roomEditor.GameObjItems;
                                break;

                            case Tile tile:
                                room = roomEditor.DataContext as UndertaleRoom;
                                if (room.Flags.HasFlag(RoomEntryFlags.IsGMS2) || room.Flags.HasFlag(RoomEntryFlags.IsGM2024_13))
                                {
                                    if (fromReferencesResults)
                                    {
                                        roomEditor.LayerItems.IsExpanded = true;
                                        roomEditor.RoomRootItem.UpdateLayout();
                                    }

                                    layer = room.Layers
                                                .FirstOrDefault(l => l.LayerType is LayerType.Assets
                                                    && (l.AssetsData.LegacyTiles?.Any(x => x.InstanceID == tile.InstanceID) ?? false));
                                    objList = roomEditor.LayerItems.ItemContainerGenerator.ContainerFromItem(layer) as TreeViewItem;
                                }
                                else
                                    objList = roomEditor.TileItems;
                                break;

                            case Layer:
                                objList = roomEditor.LayerItems;
                                break;

                            case SpriteInstance spr:
                                if (fromReferencesResults)
                                {
                                    roomEditor.LayerItems.IsExpanded = true;
                                    roomEditor.RoomRootItem.UpdateLayout();
                                }

                                room = roomEditor.DataContext as UndertaleRoom;
                                layer = room.Layers
                                            .FirstOrDefault(l => l.LayerType is LayerType.Assets
                                                && (l.AssetsData.Sprites?.Any(x => x.Name == spr.Name) ?? false));
                                objList = roomEditor.LayerItems.ItemContainerGenerator.ContainerFromItem(layer) as TreeViewItem;
                                break;

                            case ParticleSystemInstance partSys:
                                if (fromReferencesResults)
                                {
                                    roomEditor.LayerItems.IsExpanded = true;
                                    roomEditor.RoomRootItem.UpdateLayout();
                                }

                                room = roomEditor.DataContext as UndertaleRoom;
                                layer = room.Layers
                                            .FirstOrDefault(l => l.LayerType is LayerType.Assets
                                                && (l.AssetsData.ParticleSystems?.Any(x => x.Name == partSys.Name) ?? false));
                                objList = roomEditor.LayerItems.ItemContainerGenerator.ContainerFromItem(layer) as TreeViewItem;
                                break;
                        }
                        if (objList is null)
                            return;

                        objList.IsExpanded = true;
                        objList.BringIntoView();
                        objList.UpdateLayout();

                        TreeViewItem objItem = objList?.ItemContainerGenerator.ContainerFromItem(roomTabState.SelectedObject) as TreeViewItem;
                        if (objItem is null)
                            return;
                        objItem.IsSelected = true;
                        objItem.Focus();
                        if (fromReferencesResults)
                            objItem.BringIntoView();

                        roomEditor.RoomRootItem.UpdateLayout();
                    }

                    if (!fromReferencesResults)
                    {
                        ScrollViewer treeObjViewer = MainWindow.FindVisualChild<ScrollViewer>(roomEditor.RoomObjectsTree);
                        treeObjViewer.ScrollToHorizontalOffset(roomTabState.ObjectsTreeScrollPosition.Left);
                        treeObjViewer.ScrollToVerticalOffset(roomTabState.ObjectsTreeScrollPosition.Top);
                        treeObjViewer.UpdateLayout();
                    }
                    break;

                case FontTabState fontTabState:
                    var fontEditor = editor as UndertaleFontEditor;

                    ScrollViewer glyphsViewer = MainWindow.FindVisualChild<ScrollViewer>(fontEditor.GlyphsGrid);
                    if (glyphsViewer is null)
                    {
                        Debug.WriteLine("无法恢复字体编辑器字形的滚动位置 - 未找到 \"ScrollViewer\"。");
                        return;
                    }
                    glyphsViewer.ScrollToVerticalOffset(fontTabState.GlyphsScrollPosition);

                    fontEditor.GlyphsGrid.SelectedItem = fontTabState.SelectedGlyph;
                    break;

                case GeneralInfoTabState genInfoTabState:
                    var genInfoEditor = editor as UndertaleGeneralInfoEditor;

                    genInfoEditor.RoomListExpander.IsExpanded = genInfoTabState.IsRoomListExpanded;
                    genInfoEditor.UpdateLayout();
                    if (genInfoTabState.IsRoomListExpanded)
                    {
                        ScrollViewer roomListViewer = MainWindow.FindVisualChild<ScrollViewer>(genInfoEditor.RoomListGrid);
                        if (roomListViewer is null)
                        {
                            Debug.WriteLine("无法恢复全局信息编辑器房间列表的滚动位置 - 未找到 \"ScrollViewer\"。");
                            return;
                        }
                        roomListViewer.ScrollToVerticalOffset(genInfoTabState.RoomListScrollPosition);

                        genInfoEditor.RoomListGrid.SelectedItem = genInfoTabState.SelectedRoom;
                    }
                    break;

                case GlobalInitTabState globalInitTabState:
                    var globalInitEditor = editor as UndertaleGlobalInitEditor;

                    ScrollViewer scriptsViewer = MainWindow.FindVisualChild<ScrollViewer>(globalInitEditor.ScriptsGrid);
                    if (scriptsViewer is null)
                    {
                        Debug.WriteLine("无法恢复全局初始化编辑器脚本的滚动位置 - 未找到 \"ScrollViewer\"。");
                        return;
                    }
                    scriptsViewer.ScrollToVerticalOffset(globalInitTabState.ScriptListScrollPosition);

                    globalInitEditor.ScriptsGrid.SelectedItem = globalInitTabState.SelectedScript;
                    break;

                case SpriteTabState spriteTabState:
                    var spriteEditor = editor as UndertaleSpriteEditor;

                    ScrollViewer texturesViewer = MainWindow.FindVisualChild<ScrollViewer>(spriteEditor.TextureList);
                    if (texturesViewer is null)
                    {
                        Debug.WriteLine("无法恢复精灵编辑器纹理的滚动位置 - 未找到 \"ScrollViewer\"。");
                        return;
                    }
                    texturesViewer.ScrollToVerticalOffset(spriteTabState.TextureListScrollPosition);

                    spriteEditor.TextureList.SelectedItem = spriteTabState.SelectedTexture;

                    ScrollViewer masksViewer = MainWindow.FindVisualChild<ScrollViewer>(spriteEditor.MaskList);
                    if (masksViewer is null)
                    {
                        Debug.WriteLine("无法恢复精灵编辑器遮罩的滚动位置 - 未找到 \"ScrollViewer\"。");
                        return;
                    }

                    masksViewer.ScrollToVerticalOffset(spriteTabState.MaskListScrollPosition);

                    spriteEditor.MaskList.SelectedItem = spriteTabState.SelectedMask;
                    break;

                case TileSetTabState tileSetTabState:
                    var backgroundEditor = editor as UndertaleBackgroundEditor;

                    if (tileSetTabState.TileListScrollPosition != -1)
                    {
                        ScrollViewer tilesViewer = MainWindow.FindVisualChild<ScrollViewer>(backgroundEditor.TileIdList);
                        if (tilesViewer is null)
                        {
                            Debug.WriteLine("Can't restore the scroll position of the tile set editor tiles - \"ScrollViewer\" is not found.");
                            return;
                        }
                        tilesViewer.ScrollToVerticalOffset(tileSetTabState.TileListScrollPosition);

                        backgroundEditor.TileIdList.SelectedItem = tileSetTabState.SelectedTile;
                    }
                    
                    break;

                case TextureGroupTabState textureGroupTabState:
                    var textureGroupEditor = editor as UndertaleTextureGroupInfoEditor;

                    var lists = new (Expander, DataGrid)[5]
                    {
                        (textureGroupEditor.TextureListExpander, textureGroupEditor.TextureListGrid),
                        (textureGroupEditor.SpriteListExpander, textureGroupEditor.SpriteListGrid),
                        (textureGroupEditor.SpineSprListExpander, textureGroupEditor.SpineSprListGrid),
                        (textureGroupEditor.FontListExpander, textureGroupEditor.FontListGrid),
                        (textureGroupEditor.TilesetListExpander, textureGroupEditor.TilesetListGrid)
                    };

                    for (int i = 0; i < lists.Length; i++)
                    {
                        var list = lists[i];
                        var (isExpanded, scrollPos, selectedItem) = textureGroupTabState.GroupListsStates[i]; 

                        list.Item1.IsExpanded = isExpanded;
                        list.Item1.UpdateLayout();
                        if (isExpanded)
                        {
                            ScrollViewer viewer = MainWindow.FindVisualChild<ScrollViewer>(list.Item2);
                            if (viewer is null)
                            {
                                Debug.WriteLine("无法恢复图块集编辑器图块的滚动位置 - 未找到 \"ScrollViewer\"。");
                                return;
                            }
                            viewer.ScrollToVerticalOffset(scrollPos);

                            list.Item2.SelectedItem = selectedItem;
                        }
                    }
                    break;

                case TexturePageTabState texturePageTabState:
                    UndertaleEmbeddedTextureEditor.OverriddenPreviewState = (texturePageTabState.TexturePreviewTransform,
                                                                             texturePageTabState.TexturePreviewScrollPosition.Left,
                                                                             texturePageTabState.TexturePreviewScrollPosition.Top);
                    break;

                default:
                    Debug.WriteLine($"选项卡 \"{this}\" 的内容状态未知？");
                    break;
            }

            LastContentState = null;
        }


        /// <summary>
        /// Prepares the code editor before opening the code entry
        /// by setting a corresponding mode ("Decompiled" or "Disassembly") and restoring the code positions.
        /// </summary>
        /// <remarks>Does nothing if it's not a code tab.</remarks>
        public void PrepareCodeEditor()
        {
            if (LastContentState is CodeTabState codeTabState)
            {
                #pragma warning disable CA1416
                if (codeTabState.IsDecompiledOpen)
                    UndertaleCodeEditor.EditorTab = UndertaleCodeEditor.CodeEditorTab.Decompiled;
                else
                    UndertaleCodeEditor.EditorTab = UndertaleCodeEditor.CodeEditorTab.Disassembly;

                UndertaleCodeEditor.OverriddenDecompPos = codeTabState.DecompiledCodePosition;
                UndertaleCodeEditor.OverriddenDisasmPos = codeTabState.DisassemblyCodePosition;
                UndertaleCodeEditor.OverriddenZoomFontSize = codeTabState.ZoomFontSize;

                codeTabState.IsStateRestored = true;
                #pragma warning restore CA1416
            }
        }

        /// <inheritdoc/>
        public override string ToString()
        {
            // for ease of debugging
            return GetType().FullName + " - {" + CurrentObject?.ToString() + '}';
        }
    }


    /// <summary>A base class for the information of a tab content state.</summary>
    public class TabContentState
    {
        /// <summary>The scroll position of the object editor.</summary>
        public double MainScrollPosition;
    }

    /// <summary>Stores the information about the tab with a code.</summary>
    public class CodeTabState : TabContentState
    {
        /// <summary>The decompiled code position.</summary>
        public (int Line, int Column, double ScrollPos) DecompiledCodePosition;

        /// <summary>The disassembly code position.</summary>
        public (int Line, int Column, double ScrollPos) DisassemblyCodePosition;

        /// <summary>The scroll position of decompiled code.</summary>
        public double DecompiledScrollPos;

        /// <summary>The scroll position of disassembly code.</summary>
        public double DisassemblyScrollPos;

        /// <summary>Whether the "Decompiled" tab is open.</summary>
        public bool IsDecompiledOpen;

        /// <summary>Whether this state was already restored (applied to the code editor).</summary>
        public bool IsStateRestored;

        /// <summary>The zoom font size of decompiled and disassembled code.</summary>
        public double ZoomFontSize;
    }

    /// <summary>Stores the information about the tab with a room.</summary>
    public class RoomTabState : TabContentState
    {
        /// <summary>The scroll position of the room editor preview.</summary>
        public (double Left, double Top) RoomPreviewScrollPosition;

        /// <summary>The scale of the room editor preview.</summary>
        public Transform RoomPreviewTransform;

        /// <summary>The scroll position of the room objects tree.</summary>
        public (double Left, double Top) ObjectsTreeScrollPosition;

        /// <summary>The states of the room objects tree items.</summary>
        /// <remarks>
        /// An order of the states is following:
        /// Backgrounds, views, game objects, tiles, layers.
        /// </remarks>
        public bool[] ObjectTreeItemsStates;

        /// <summary>The selected room object.</summary>
        public object SelectedObject;
    }

    /// <summary>Stores the information about the tab with a font.</summary>
    public class FontTabState : TabContentState
    {
        /// <summary>The selected font glyph.</summary>
        public UndertaleFont.Glyph SelectedGlyph;

        /// <summary>The scroll position of the glyphs grid.</summary>
        public double GlyphsScrollPosition;
    }

    /// <summary>Stores the information about the tab with a general info.</summary>
    public class GeneralInfoTabState : TabContentState
    {
        /// <summary>The selected room.</summary>
        public object SelectedRoom;

        /// <summary>The scroll position of the room list grid.</summary>
        public double RoomListScrollPosition;

        /// <summary>Whether the room list is expanded.</summary>
        public bool IsRoomListExpanded;
    }

    /// <summary>Stores the information about the tab with global init scripts.</summary>
    public class GlobalInitTabState : TabContentState
    {
        /// <summary>The selected script.</summary>
        public object SelectedScript;

        /// <summary>The scroll position of the script list grid.</summary>
        public double ScriptListScrollPosition;
    }

    /// <summary>Stores the information about the tab with a sprite.</summary>
    public class SpriteTabState : TabContentState
    {
        /// <summary>The selected sprite texture.</summary>
        public object SelectedTexture;

        /// <summary>The scroll position of the textures grid.</summary>
        public double TextureListScrollPosition;

        /// <summary>The selected sprite mask.</summary>
        public object SelectedMask;

        /// <summary>The scroll position of the masks grid.</summary>
        public double MaskListScrollPosition;
    }

    /// <summary>Stores the information about the tab with a tile set (or a background).</summary>
    public class TileSetTabState : TabContentState
    {
        /// <summary>The selected tile.</summary>
        public object SelectedTile;

        /// <summary>The scroll position of the tile list grid.</summary>
        public double TileListScrollPosition;
    }

    /// <summary>Stores the information about the tab with a texture group.</summary>
    public class TextureGroupTabState : TabContentState
    {
        /// <summary>The states of the texture group lists.</summary>
        /// <remarks>
        /// An order of the states is following:
        /// Texture pages, sprites, spine sprites, fonts, tilesets.
        /// </remarks>
        public (bool IsExpanded, double ScrollPos, object SelectedItem)[] GroupListsStates;
    }

    /// <summary>Stores the information about the tab with a texture page.</summary>
    public class TexturePageTabState : TabContentState
    {
        /// <summary>The scroll position of the embedded texture editor preview.</summary>
        public (double Left, double Top) TexturePreviewScrollPosition;

        /// <summary>The scale of the embedded texture editor preview.</summary>
        public Transform TexturePreviewTransform;
    }


    /// <summary>A converter that generates the tab title from the tab reference.</summary>
    public class TabTitleConverter : IMultiValueConverter
    {
        /// <summary>A static instance of <see cref="TabTitleConverter"/>.</summary>
        public static TabTitleConverter Instance { get; } = new();

        /// <inheritdoc/>
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values[0] is not Tab tab)
                return null;

            if (!tab.IsCustomTitle)
                tab.TabTitle = Tab.GetTitleForObject(tab.CurrentObject);

            return tab.TabTitle;
        }

        /// <inheritdoc/>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
