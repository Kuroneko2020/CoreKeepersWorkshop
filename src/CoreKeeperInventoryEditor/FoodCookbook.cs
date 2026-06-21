using CoreKeepersWorkshop.Properties;
using System.Collections.Generic;
using CoreKeeperInventoryEditor;
using System.Windows.Forms;
using System.Reflection;
using Newtonsoft.Json;
using System.IO;
using System;

namespace CoreKeepersWorkshop
{
    public partial class FoodCookbook : Form
    {
        private const string CookbookResourceName = "CoreKeepersWorkshop.Resources.Cookbook.json";
        private const string CookbookZhCnResourceName = "CoreKeepersWorkshop.Resources.CookbookZhCn.json";

        private sealed class FoodLocalizationRecord
        {
            public string Name      { get; set; } = "";
            public string ZhName    { get; set; } = "";
            public string ZhStats   { get; set; } = "";
            public int    Id        { get; set; }
            public int    Variation { get; set; }
            public int?   Skillset  { get; set; }
        }

        // Form initialization.
        private CustomFormStyler _formThemeStyler;
        public FoodCookbook()
        {
            InitializeComponent();
            Load += (_, __) => _formThemeStyler = this.ApplyTheme(); // Load the forms theme.
        }

        #region Closing Varibles

        // Form closing saving.
        int selectedItemType      = 0;
        int selectedItemAmount    = 0;
        int selectedItemVariation = 0;
        int selectedItemSkillset  = 0;
        bool userCanceldTask      = false;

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
        #endregion

        #region Form Load And Closing Events

        // Do loading events for the form.
        private void FoodCookbook_Load(object sender, EventArgs e)
        {
            #region Set Custom Cusror

            // Set the applications cursor.
            Cursor = new Cursor(CoreKeepersWorkshop.Properties.Resources.UICursor.GetHicon());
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
            toolTip.SetToolTip(ItemSearch_TextBox,       "按中文名、英文名、ID、变体或 skillset 搜索物品。完成后按 Enter。");
            toolTip.SetToolTip(SearchForItem_Button,     "在料理列表中搜索目标物品。");

            toolTip.SetToolTip(ItemAmount_NumericUpDown, "输入要添加的物品数量。");
            #endregion

            #region Populate Datagridview

            var records = LoadFoodRecords();
            var localizedRecords = LoadFoodLocalizationRecords();

            foreach (var r in records)
            {
                int skillset = r.Skillset ?? 0;
                FoodLocalizationRecord localizedRecord;
                localizedRecords.TryGetValue(GetFoodLocalizationKey(r.Name, r.Id, r.Variation, skillset), out localizedRecord);

                string displayName = GetLocalizedDisplayText(r.Name, localizedRecord?.ZhName);
                string displayStats = GetLocalizedDisplayText(r.Stats, localizedRecord?.ZhStats);

                int rowIndex = FoodCookbook_DataGridView.Rows.Add(
                    displayName,
                    displayStats,
                    r.Id,
                    r.Variation,
                    skillset
                );

                FoodCookbook_DataGridView.Rows[rowIndex].Tag = BuildFoodSearchText(r, localizedRecord, skillset);
            }

            // Sort datagridview by ascending.
            FoodCookbook_DataGridView.Sort(FoodCookbook_DataGridView.Columns[0], System.ComponentModel.ListSortDirection.Ascending);
            #endregion

            #region Set Form Locations

            // Set the forms active location based on previous save.
            if (ActiveForm != null) this.Location = Settings.Default.CookbookLocation;
            #endregion
        }

        #region Form Closing

        // Do form closing events.
        private void FoodCookbook_FormClosing(object sender, FormClosingEventArgs e)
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
                Settings.Default.CookbookLocation = this.Location;
            }
            catch (Exception)
            { } // Do nothing.
        }
        #endregion

        #endregion

        #region Form Controls - Search For Items

        #region Search

        // Search the datagridview.
        private void SearchForItem_Button_Click(object sender, EventArgs e)
        {
            SearchFoodCookbook();
        }
        #endregion

        #region Enter Down

        // Do enter down events.        
        private void ItemSearch_TextBox_KeyDown(object sender, KeyEventArgs e)
        {
            // Filter only the enter key.
            if (e.KeyCode == Keys.Enter)
            {
                SearchFoodCookbook();
            }
        }
        #endregion

        #endregion

        #region Keydown Events

        // Select the row.
        private void FoodCookbook_DataGridView_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            try
            {
                // Get values from selected row.
                int itemAmount        = (int)ItemAmount_NumericUpDown.Value;
                int itemID            = int.Parse(FoodCookbook_DataGridView.Rows[e.RowIndex].Cells[2].Value.ToString());
                int itemVariation     = int.Parse(FoodCookbook_DataGridView.Rows[e.RowIndex].Cells[3].Value.ToString());
                int itemSkillset      = int.Parse(FoodCookbook_DataGridView.Rows[e.RowIndex].Cells[4].Value.ToString());

                // Set values for closing.
                selectedItemAmount    = itemAmount;
                selectedItemType      = itemID;
                selectedItemVariation = itemVariation;
                selectedItemSkillset  = itemSkillset;
                this.Close();
            }
            catch (Exception) { }
        }
        #endregion

        #region Helpers

        private static List<FoodRecord> LoadFoodRecords()
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(CookbookResourceName))
            using (StreamReader reader = new StreamReader(stream))
            {
                var jsonFileContent = reader.ReadToEnd();
                return JsonConvert.DeserializeObject<List<FoodRecord>>(jsonFileContent) ?? new List<FoodRecord>();
            }
        }

        private static Dictionary<string, FoodLocalizationRecord> LoadFoodLocalizationRecords()
        {
            var localizedRecords = new Dictionary<string, FoodLocalizationRecord>();

            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(CookbookZhCnResourceName))
            {
                if (stream == null)
                    return localizedRecords;

                using (StreamReader reader = new StreamReader(stream))
                {
                    var jsonFileContent = reader.ReadToEnd();
                    var records = JsonConvert.DeserializeObject<List<FoodLocalizationRecord>>(jsonFileContent) ?? new List<FoodLocalizationRecord>();

                    foreach (var record in records)
                    {
                        if (record == null || string.IsNullOrWhiteSpace(record.Name))
                            continue;

                        int skillset = record.Skillset ?? 0;
                        localizedRecords[GetFoodLocalizationKey(record.Name, record.Id, record.Variation, skillset)] = record;
                    }
                }
            }

            return localizedRecords;
        }

        private static string GetFoodLocalizationKey(string name, int id, int variation, int skillset)
        {
            return id + "|" + variation + "|" + skillset + "|" + (name ?? "").Trim();
        }

        private static string GetLocalizedDisplayText(string englishText, string chineseText)
        {
            if (string.IsNullOrWhiteSpace(chineseText))
                return englishText;

            if (string.IsNullOrWhiteSpace(englishText))
                return chineseText;

            return chineseText + " (" + englishText + ")";
        }

        private static string BuildFoodSearchText(FoodRecord record, FoodLocalizationRecord localizedRecord, int skillset)
        {
            var searchParts = new List<string>
            {
                record.Name,
                record.Stats,
                record.Id.ToString(),
                record.Variation.ToString(),
                skillset.ToString()
            };

            if (localizedRecord != null)
            {
                searchParts.Add(localizedRecord.ZhName);
                searchParts.Add(localizedRecord.ZhStats);
            }

            return string.Join(" ", searchParts);
        }

        private void SearchFoodCookbook()
        {
            string searchValue = ItemSearch_TextBox.Text.Trim();
            FoodCookbook_DataGridView.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

            try
            {
                bool valueFound = false;
                int selectedIndex = FoodCookbook_DataGridView.SelectedRows.Count > 0
                    ? FoodCookbook_DataGridView.SelectedRows[0].Index
                    : -1;

                foreach (DataGridViewRow row in FoodCookbook_DataGridView.Rows)
                {
                    if (selectedIndex >= 0 && row.Index <= selectedIndex)
                        continue;

                    if (!RowContainsSearchValue(row, searchValue))
                        continue;

                    SelectFoodCookbookRow(row.Index);
                    valueFound = true;
                    break;
                }

                if (!valueFound)
                {
                    if (selectedIndex >= 0)
                    {
                        MessageBox.Show("没有更多匹配 \"" + ItemSearch_TextBox.Text + "\" 的搜索结果。", "料理搜索", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    else
                    {
                        MessageBox.Show("没有找到匹配 \"" + ItemSearch_TextBox.Text + "\" 的搜索结果。", "料理搜索", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }

                    if (FoodCookbook_DataGridView.Rows.Count > 0)
                    {
                        FoodCookbook_DataGridView.CurrentCell = FoodCookbook_DataGridView.Rows[0].Cells[0];
                        FoodCookbook_DataGridView.Rows[0].Selected = false;
                    }
                }
            }
            catch (Exception exc)
            {
                MessageBox.Show(exc.Message);
            }
        }

        private bool RowContainsSearchValue(DataGridViewRow row, string searchValue)
        {
            foreach (DataGridViewCell cell in row.Cells)
            {
                if (TextContainsSearchValue(cell.Value?.ToString(), searchValue))
                    return true;
            }

            return TextContainsSearchValue(row.Tag?.ToString(), searchValue);
        }

        private static bool TextContainsSearchValue(string text, string searchValue)
        {
            if (text == null)
                return false;

            return text.IndexOf(searchValue, StringComparison.CurrentCultureIgnoreCase) >= 0;
        }

        private void SelectFoodCookbookRow(int rowIndex)
        {
            FoodCookbook_DataGridView.ClearSelection();
            FoodCookbook_DataGridView.Rows[rowIndex].Selected = true;
            FoodCookbook_DataGridView.CurrentCell = FoodCookbook_DataGridView.Rows[rowIndex].Cells[0];
        }

        #endregion
    }
}
