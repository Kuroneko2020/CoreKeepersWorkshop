using CoreKeepersWorkshop.Properties;
using System.Collections.Generic;
using System.Windows.Forms;
using CoreKeepersWorkshop;
using System.Drawing;
using System.Linq;
using System.IO;
using System;

namespace CoreKeeperInventoryEditor
{
    public partial class ItemSelectionMenu : Form
    {
        // Form closing saving.
        int selectedItemType      = 0;
        int selectedItemAmount    = 0;
        int selectedItemVariation = 0;
        int selectedItemSkillset  = 0;
        bool selectedOverwrite    = false;
        bool userCanceldTask      = false;

        // Define texture data.
        private static string InventoryDir => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", "Inventory");
        public IEnumerable<string> ImageFiles =>
            Directory.Exists(InventoryDir)
                ? Directory.EnumerateFiles(InventoryDir, "*.png", SearchOption.AllDirectories)
                    .DefaultIfEmpty(string.Empty)
                : new[] { string.Empty };

        // Define folder names.
        public static IEnumerable<string> FolderNames =>
            Directory.Exists(InventoryDir)
                ? Directory.EnumerateDirectories(InventoryDir)
                : Enumerable.Repeat("Null", 17);

        private static readonly Dictionary<string, string> FolderDisplayNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Tools", "工具" },
            { "PlaceableItems", "可放置物品" },
            { "Nature", "自然" },
            { "Materials", "材料" },
            { "Special", "特殊" },
            { "MobItems", "怪物物品" },
            { "BaseBuilding", "基地建造" },
            { "Treasures", "宝藏" },
            { "ElectroMechanics", "电路机械" },
            { "PlantsSeeds", "植物/种子" },
            { "Armors", "护甲" },
            { "Accessories", "饰品" },
            { "Weapons", "武器" },
            { "Consumables", "消耗品" },
            { "Seasonal", "季节限定" },
            { "Unobtainable", "不可获得" },
            { "Unused", "未使用" }
        };

        private static string GetFolderDisplayName(string folderPath)
        {
            string folderName = new DirectoryInfo(folderPath).Name;

            return FolderDisplayNames.TryGetValue(folderName, out string displayName)
                ? displayName
                : folderName;
        }

        // Define imagelist.
        private ListView[]  TabListViews;
        private ImageList[] Imagelists;
        private ImageList[] ImagelistsLarge;
        readonly ImageList ImagelistTools               = new ImageList();
        readonly ImageList ImagelistLargeTools          = new ImageList();
        readonly ImageList ImagelistPlaceableItems      = new ImageList();
        readonly ImageList ImagelistLargePlaceableItems = new ImageList();
        readonly ImageList ImagelistNature              = new ImageList();
        readonly ImageList ImagelistLargeNature         = new ImageList();
        readonly ImageList ImagelistMaterials           = new ImageList();
        readonly ImageList ImagelistLargeMaterials      = new ImageList();
        readonly ImageList ImagelistSpecial             = new ImageList();
        readonly ImageList ImagelistLargeSpecial        = new ImageList();
        readonly ImageList ImagelistMobItems            = new ImageList();
        readonly ImageList ImagelistLargeMobItems       = new ImageList();
        readonly ImageList ImagelistBaseBuilding        = new ImageList();
        readonly ImageList ImagelistLargeBaseBuilding   = new ImageList();
        readonly ImageList ImagelistTreasures           = new ImageList();
        readonly ImageList ImagelistLargeTreasures      = new ImageList();
        readonly ImageList ImagelistWiring              = new ImageList();
        readonly ImageList ImagelistLargeWiring         = new ImageList();
        readonly ImageList ImagelistPlants              = new ImageList();
        readonly ImageList ImagelistLargePlants         = new ImageList();
        readonly ImageList ImagelistArmors              = new ImageList();
        readonly ImageList ImagelistLargeArmors         = new ImageList();
        readonly ImageList ImagelistAccessories         = new ImageList();
        readonly ImageList ImagelistLargeAccessories    = new ImageList();
        readonly ImageList ImagelistWeapons             = new ImageList();
        readonly ImageList ImagelistLargeWeapons        = new ImageList();
        readonly ImageList ImagelistConsumables         = new ImageList();
        readonly ImageList ImagelistLargeConsumables    = new ImageList();
        readonly ImageList ImagelistSeasonal            = new ImageList();
        readonly ImageList ImagelistLargeSeasonal       = new ImageList();
        readonly ImageList ImagelistUnobtainable        = new ImageList();
        readonly ImageList ImagelistLargeUnobtainable   = new ImageList();
        readonly ImageList ImagelistUnused              = new ImageList();
        readonly ImageList ImagelistLargeUnused         = new ImageList();
        readonly ImageList ImagelistSearch              = new ImageList();
        readonly ImageList ImagelistLargeSearch         = new ImageList();

        // Form initialization.
        private CustomFormStyler _formThemeStyler;
        private readonly int     _tabControlWidthOffset  = 8; // BorderlessTabControl custom parent offsets.
        private readonly int     _tabControlHeightOffset = 0;
        public ItemSelectionMenu()
        {
            InitializeComponent();
            Size = new Size(Width - _tabControlWidthOffset, Height - _tabControlHeightOffset); // Offset the form by the pixel amount 'WndProc' stole.
            Load += (_, __) => _formThemeStyler = this.ApplyTheme();                           // Load the forms theme.
        }

        #region Form Controls

        // Do form closing events.
        private void InventoryEditor_FormClosing(object sender, FormClosingEventArgs e)
        {
            // Check if the "X" button was pressed to close form.
            // if (!new StackTrace().GetFrames().Any(x => x.GetMethod().Name == "Close"))
            if (_formThemeStyler.CloseButtonPressed) // Now capture the custom titlebar.
            {
                // User pressed the "X" button cancel task.
                userCanceldTask = true;
                // this.Close();
            }

            // Ensure we catch all closing exceptions. // Fix v1.3.3.
            try
            {
                // Save some form settings.
                Settings.Default.ItemAmount              = (int)CustomAmount_NumericUpDown.Value;
                Settings.Default.ItemID                  = (int)CustomID_NumericUpDown.Value;
                Settings.Default.ItemVariation           = (int)ItemVariant_NumericUpDown.Value;
                Settings.Default.ItemSkillset            = (int)SkillType_NumericUpDown.Value;
                Settings.Default.InventoryEditorLocation = this.Location;

                // Ensure current tab is not search, if so, reset.
                if (Main_TabControl.SelectedTab == Search)
                {
                    // Set value to tools.
                    Settings.Default.CurrentItemTab = "Tab1_TabPage";
                }
                else
                {
                    // Save current tab.
                    Settings.Default.CurrentItemTab = Main_TabControl.SelectedTab.Name;
                }
            }
            catch (Exception)
            { } // Do nothing.
        }

        // Launch about skillset message.
        private void SkillTypeInfo_Button_Click(object sender, EventArgs e)
        {
            MessageBox.Show("如何查找宠物的 skillset ID?\r\n    - 每只宠物通常只有 4 个 skillset，ID 通常位于当前宠物 skillset 的 +4/-4 范围内。例如，如果宠物当前分配的 skillset 是 150，那么 4 个 skillset ID 通常会落在 146-154 范围内。新宠物需要先命名，游戏才会为它分配 skillset ID。\r\n\r\n为什么会这样?\r\n    - 游戏会逐步生成 \"skill tables\"，而不是为宠物技能使用固定 ID。这个系统比较别扭，但工具无法改变游戏本身的规则。\r\n", "使用说明 --> 获取 skillset ID", MessageBoxButtons.OK, MessageBoxIcon.Question);
            return;
        }
        #endregion

        #region Closing Varibles

        // Define closing variables.
        public int GetItemTypeFromList()
        {
            return selectedItemType;
        }
        public int GetItemAmountFromList()
        {
            return selectedItemAmount;
        }
        public int GetItemVeriationFromList()
        {
            return selectedItemVariation;
        }
        public int GetItemSkillsetFromList()
        {
            return selectedItemSkillset;
        }
        public bool GetUserCanceldTask()
        {
            return userCanceldTask;
        }
        public bool GetSelectedOverwriteTask()
        {
            return selectedOverwrite;
        }
        #endregion

        // Do loading events.
        private void InventoryEditor_Load(object sender, EventArgs e)
        {
            #region Asset Validation

            // Check if 'ImageFiles' contains actual .png files.
            if (!ImageFiles.Any(f => !string.IsNullOrWhiteSpace(f)))
                MessageBox.Show(
                    "未在 Inventory 文件夹中找到图片文件。",
                    MainForm.normalTitle,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
            // Don't close. Allow the form to be launched as this error is handled.
            #endregion

            #region Set Custom Cusror

            // Set the applications cursor.
            Cursor = new Cursor(CoreKeepersWorkshop.Properties.Resources.UICursor.GetHicon());
            #endregion

            #region Set Form Theme

            // Change the tab-control color settings based on the theme.
            if (Settings.Default.UITheme == ThemeMode.Dark)
                Main_TabControl.RecolorAllTabs(BorderlessTabControlExtensions.ThemeMode.Dark);
            else
                Main_TabControl.RecolorAllTabs(BorderlessTabControlExtensions.ThemeMode.Light);
            MainContentPanel1_Panel.BackColor = Color.FromArgb(12, 12, 12); // Near black.
            #endregion

            #region Set Form Opacity

            // Set form opacity based on trackbars value saved setting (1 to 100 -> 0.01 to 1.0).
            this.Opacity = Settings.Default.FormOpacity / 100.0;
            #endregion

            #region Tooltips

            // Create a new tooltip.
            ToolTip toolTip = new ToolTip()
            {
                AutoPopDelay = 5000,
                InitialDelay = 750
            };

            // Set tool texts.
            toolTip.SetToolTip(CustomAmount_NumericUpDown, "输入要添加的物品数量。");
            toolTip.SetToolTip(CustomID_NumericUpDown,     "输入自定义 ID。完成后按 Enter，或点击按钮应用。");
            toolTip.SetToolTip(ItemVariant_NumericUpDown,  "输入自定义 variation。完成后按 Enter，或点击按钮应用。");
            toolTip.SetToolTip(SkillType_NumericUpDown,    "输入自定义 skillset ID。完成后按 Enter，或点击按钮应用。");

            toolTip.SetToolTip(CustomAmount_Button,        "从当前物品栏槽位移除物品。");
            toolTip.SetToolTip(CustomID_Button,            "按当前数量和 ID 生成自定义物品。");
            toolTip.SetToolTip(Search_Button,              "按输入名称搜索物品。");
            toolTip.SetToolTip(ItemVariant_Button,         "使用当前 ID、数量和 variation 生成自定义物品。");
            toolTip.SetToolTip(OpenCookedFoodList_Button,  "打开料理列表，便于搜索料理物品。");
            toolTip.SetToolTip(SkillTypeInfo_Button,       "打开 skillset ID 查找说明。");

            toolTip.SetToolTip(Search_TextBox,             "输入物品名称进行搜索。");

            #endregion

            #region Setup Image Lists

            TabListViews = new ListView[] {
                Tab1_ListView, Tab2_ListView, Tab3_ListView, Tab4_ListView, Tab5_ListView, Tab6_ListView, Tab7_ListView,
                Tab8_ListView, Tab9_ListView, Tab10_ListView, Tab11_ListView, Tab12_ListView, Tab13_ListView, Tab14_ListView,
                Tab15_ListView, Tab16_ListView, Tab17_ListView
            };

            Imagelists = new ImageList[] {
                ImagelistTools, ImagelistPlaceableItems, ImagelistNature, ImagelistMaterials, ImagelistSpecial,
                ImagelistMobItems, ImagelistBaseBuilding, ImagelistTreasures, ImagelistWiring, ImagelistPlants,
                ImagelistArmors, ImagelistAccessories, ImagelistWeapons, ImagelistConsumables, ImagelistSeasonal,
                ImagelistUnobtainable, ImagelistUnused
            };

            ImagelistsLarge = new ImageList[] {
                ImagelistLargeTools, ImagelistLargePlaceableItems, ImagelistLargeNature, ImagelistLargeMaterials, ImagelistLargeSpecial,
                ImagelistLargeMobItems, ImagelistLargeBaseBuilding, ImagelistLargeTreasures, ImagelistLargeWiring, ImagelistLargePlants,
                ImagelistLargeArmors, ImagelistLargeAccessories, ImagelistLargeWeapons, ImagelistLargeConsumables, ImagelistLargeSeasonal,
                ImagelistLargeUnobtainable, ImagelistLargeUnused
            };

            #endregion

            #region Do Loading Events

            // Set tab text based on the folder names.
            for (int i = 0; i < TabListViews.Length; i++)
                Main_TabControl.TabPages[i].Text = GetFolderDisplayName(FolderNames.ElementAt(i));

            // Set image sizes.
            foreach (var imgList in ImagelistsLarge)
                imgList.ImageSize = new Size(50, 60);

            // Set the small and large ImageList properties of listview.
            for (int i = 0; i < TabListViews.Length; i++)
            {
                TabListViews[i].LargeImageList = ImagelistsLarge[i];
                TabListViews[i].View = View.LargeIcon;
            }

            // Ensure the skillset is more then -1.
            if (Settings.Default.ItemSkillset < 0)
            {
                Settings.Default.ItemSkillset = 0;
            }

            // Load some settings.
            CustomAmount_NumericUpDown.Value = Settings.Default.ItemAmount;
            CustomID_NumericUpDown.Value     = Settings.Default.ItemID;
            ItemVariant_NumericUpDown.Value  = Settings.Default.ItemVariation;
            SkillType_NumericUpDown.Value    = Settings.Default.ItemSkillset;
            Main_TabControl.SelectedTab      = Main_TabControl.TabPages[Settings.Default.CurrentItemTab];

            // Assign images/items.
            // Loop through all folders/categories (each tab/category of items).
            for (int i = 0; i < FolderNames.Count(); i++)
            {
                // --- Get the cached images for this category ---
                // If there are no cached images for this category, just skip (empty list).
                var cachedItems = InventoryImageCache.CategoryImages.ContainsKey(i)
                    ? InventoryImageCache.CategoryImages[i]
                    : new List<InventoryImageData>();

                // Clear any previous images in the imagelists for this category.
                Imagelists[i].Images.Clear();
                ImagelistsLarge[i].Images.Clear();
                TabListViews[i].Items.Clear();

                // --- Loop over each cached image for this category ---
                int count = 0;
                foreach (var item in cachedItems)
                {
                    // Add the image to the imagelists (small/large).
                    Imagelists[i].Images.Add(item.Image);
                    ImagelistsLarge[i].Images.Add(item.Image);

                    // Store id, variation, (optional) skillset in the Tag for use on click/select
                    string tag = BuildItemTag(item);

                    TabListViews[i].Items.Add(new ListViewItem // Add item to the ListView with appropriate image and tag (id, variation).
                    {
                        ImageIndex = count,                    // Index of image just added.
                        Text = item.DisplayName,               // Localized display name when a mapping exists.
                        Tag = tag                              // Store ID and variation in Tag.
                    });
                    count++;
                }

                // --- Assign the large imagelist and set view mode ---
                TabListViews[i].LargeImageList = ImagelistsLarge[i];
                TabListViews[i].View = View.LargeIcon;
            }

            #endregion

            #region Set Form Locations

            // Set the forms active location based on previous save.
            if (ActiveForm != null) this.Location = Settings.Default.InventoryEditorLocation;
            #endregion
        }

        #region Main Form Controls

        // Add custom ID.
        private void CustomID_Button_Click(object sender, EventArgs e)
        {
            selectedItemType      = (int)CustomID_NumericUpDown.Value;
            selectedItemAmount    = (int)CustomAmount_NumericUpDown.Value;
            selectedItemVariation = (int)ItemVariant_NumericUpDown.Value;
            selectedItemSkillset  = (int)SkillType_NumericUpDown.Value;
            selectedOverwrite     = true;
            this.Close();
        }

        // Add custom variation.
        private void ItemVariant_Button_Click(object sender, EventArgs e)
        {
            selectedItemType      = (int)CustomID_NumericUpDown.Value;
            selectedItemAmount    = (int)CustomAmount_NumericUpDown.Value;
            selectedItemVariation = (int)ItemVariant_NumericUpDown.Value;
            selectedItemSkillset  = (int)SkillType_NumericUpDown.Value;
            selectedOverwrite     = true;
            this.Close();
        }

        // Add custom skillset.
        private void SkillType_Button_Click(object sender, EventArgs e)
        {
            selectedItemType      = (int)CustomID_NumericUpDown.Value;
            selectedItemAmount    = (int)CustomAmount_NumericUpDown.Value;
            selectedItemVariation = (int)ItemVariant_NumericUpDown.Value;
            selectedItemSkillset  = (int)SkillType_NumericUpDown.Value;
            selectedOverwrite     = true;
            this.Close();
        }

        // Add custom variation - Enter shortcut.
        private void ItemVariant_NumericUpDown_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                selectedItemType      = (int)CustomID_NumericUpDown.Value;
                selectedItemAmount    = (int)CustomAmount_NumericUpDown.Value;
                selectedItemVariation = (int)ItemVariant_NumericUpDown.Value;
                selectedItemSkillset  = (int)SkillType_NumericUpDown.Value;
                selectedOverwrite     = true;
                this.Close();
            }
        }

        // Add custom ID - Enter shortcut.
        private void CustomID_NumericUpDown_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                selectedItemType      = (int)CustomID_NumericUpDown.Value;
                selectedItemAmount    = (int)CustomAmount_NumericUpDown.Value;
                selectedItemVariation = (int)ItemVariant_NumericUpDown.Value;
                selectedItemSkillset  = (int)SkillType_NumericUpDown.Value;
                selectedOverwrite     = true;
                this.Close();
            }
        }

        // Add custom skillset - Enter shortcut.
        private void SkillType_NumericUpDown_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                selectedItemType      = (int)CustomID_NumericUpDown.Value;
                selectedItemAmount    = (int)CustomAmount_NumericUpDown.Value;
                selectedItemVariation = (int)ItemVariant_NumericUpDown.Value;
                selectedItemSkillset  = (int)SkillType_NumericUpDown.Value;
                selectedOverwrite     = true;
                this.Close();
            }
        }

        // Remove item.
        private void RemoveItem_Button_Click(object sender, EventArgs e)
        {
            selectedItemType      = 0;
            selectedItemAmount    = 1;
            selectedItemVariation = 0;
            selectedItemSkillset  = 0;
            this.Close();
        }

        // Search for item.
        private void Search_Button_Click(object sender, EventArgs e)
        {
            PopulateSearchResults();
        }

        private void PopulateSearchResults()
        {
            // Clear previous results.
            listViewSearch.Clear();
            listViewSearch.Items.Clear();
            listViewSearch.Refresh();

            // Clear previous image data.
            ImagelistSearch.Images.Clear();
            ImagelistLargeSearch.Images.Clear();

            // Tab over to search.
            Main_TabControl.SelectedTab = Search;

            // Set Image Size
            ImagelistLargeSearch.ImageSize = new Size(50, 60);
            ImagelistSearch.ImageSize      = new Size(50, 60);

            // Define separate counts.
            int countSearch = 0;

            foreach (var item in GetCachedInventoryItems())
            {
                if (!MatchesItemSearch(item, Search_TextBox.Text))
                    continue;

                // Add images to Imagelist.
                ImagelistSearch.Images.Add(item.Image);
                ImagelistLargeSearch.Images.Add(item.Image);

                // Save item information.
                listViewSearch.Items.Add(new ListViewItem { ImageIndex = countSearch, Text = item.DisplayName, Tag = BuildItemTag(item) });
                countSearch++; // Add one to index count.
            }

            //set the small and large ImageList properties of listview
            listViewSearch.LargeImageList = ImagelistLargeSearch;
            listViewSearch.View = View.LargeIcon;
        }

        private static IEnumerable<InventoryImageData> GetCachedInventoryItems()
        {
            for (int i = 0; i < FolderNames.Count(); i++)
            {
                if (!InventoryImageCache.CategoryImages.ContainsKey(i))
                    continue;

                foreach (var item in InventoryImageCache.CategoryImages[i])
                    yield return item;
            }
        }

        private static bool MatchesItemSearch(InventoryImageData item, string searchText)
        {
            if (item == null)
                return false;

            if (string.IsNullOrWhiteSpace(searchText))
                return true;

            string englishName = string.IsNullOrWhiteSpace(item.EnglishName) ? item.Name : item.EnglishName;

            return ContainsSearchText(englishName, searchText)
                || ContainsSearchText((englishName ?? "").Replace(" ", "_"), searchText)
                || ContainsSearchText(item.ChineseName, searchText)
                || ContainsSearchText(item.DisplayName, searchText)
                || ContainsSearchText(item.Id, searchText)
                || ContainsSearchText(item.Variation, searchText)
                || ContainsSearchText(item.SkillSet, searchText);
        }

        private static bool ContainsSearchText(string value, string searchText)
        {
            return !string.IsNullOrWhiteSpace(value)
                && value.IndexOf(searchText.Trim(), StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string BuildItemTag(InventoryImageData item)
        {
            return item.SkillSet == null
                ? $"{item.Id},{item.Variation}"
                : $"{item.Id},{item.Variation},{item.SkillSet}";
        }

        // Search for item via enter support.
        private void Search_TextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                PopulateSearchResults();
            }
        }

        // Launch the food cookbook.
        private void OpenCookedFoodList_Button_Click(object sender, EventArgs e)
        {
            // Spawn food cookbook window.
            FoodCookbook foodCookbook = new FoodCookbook();
            DialogResult dr = foodCookbook.ShowDialog(this);

            // Get returned item from picker.
            int itemType      = foodCookbook.GetItemTypeFromList();
            int itemAmount    = foodCookbook.GetItemAmountFromList();
            int itemVariation = foodCookbook.GetItemVeriationFromList() == 0 ? 0 : (foodCookbook.GetItemVeriationFromList()); // If variation is not zero, add offset.
            int itemSkillset  = foodCookbook.GetItemSkillsetFromList()  == 0 ? 0 : (foodCookbook.GetItemSkillsetFromList());  // If skillset is not zero, add offset.
            bool wasAborted   = foodCookbook.GetUserCanceldTask();
            // bool itemOverwrite = foodCookbook.GetSelectedOverwriteTask();
            foodCookbook.Close();

            // Check if user closed the form
            if (wasAborted) { return; };

            // Set the values from returning form.
            selectedItemType        = itemType;
            selectedItemAmount      = itemAmount;
            selectedItemVariation   = itemVariation;
            selectedItemSkillset    = itemSkillset;
            this.Close();
        }
        #endregion

        #region Selection Indexes

        // This method will be called for every ListView selection change event.
        private void TabListView_SelectedIndexChanged(object sender, EventArgs e)
        {
            var listView = sender as ListView;     // Get which ListView triggered this event.
            if (listView?.SelectedItems.Count > 0) // Make sure there’s actually a selected item.
            {
                // Get the first selected item's Tag and split it.
                // Tag can be "id,variation" or "id,variation,skillset".
                string[] tagParts = listView.SelectedItems[0].Tag.ToString().Split(',');

                // Set your variables to what the user selected.
                selectedItemType      = int.Parse(tagParts[0]);
                selectedItemVariation = int.Parse(tagParts[1]);

                // Skillset is optional; if present, parse it, else set to 0.
                if (tagParts.Length > 2)
                    selectedItemSkillset = int.Parse(tagParts[2]);
                else
                    selectedItemSkillset = 0;

                // Close the editor, returning the selection.
                this.Close();
            }
        }

        // This method is called whenever the mouse is pressed on any ListView.
        private void TabListView_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)       // If left-click, set the item amount to 1.
                selectedItemAmount = 1;
            else if (e.Button == MouseButtons.Right) // If right-click, set the item amount to what's in the custom amount box.
                selectedItemAmount = (int)CustomAmount_NumericUpDown.Value;
        }
        #endregion
    }
}
