using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System;
using Newtonsoft.Json;

namespace CoreKeepersWorkshop
{
    public class InventoryImageData
    {
        public Image Image { get; set; }
        public string Name { get; set; }
        public string EnglishName { get; set; }
        public string ChineseName { get; set; }
        public string DisplayName
        {
            get
            {
                string englishName = string.IsNullOrWhiteSpace(EnglishName) ? Name : EnglishName;

                if (string.IsNullOrWhiteSpace(ChineseName))
                    return englishName;

                if (string.IsNullOrWhiteSpace(englishName))
                    return ChineseName;

                return ChineseName + " (" + englishName + ")";
            }
        }
        public string Id { get; set; }
        public string Variation { get; set; }
        public string SkillSet { get; set; } // Optional, can be null or empty if not present.
    }

    class InventoryImageCache
    {
        private const string ItemNamesZhCnResourceName = "CoreKeepersWorkshop.Resources.ItemNamesZhCn.json";

        private sealed class ItemNameLocalizationRecord
        {
            public string EnglishName { get; set; } = "";
            public string ChineseName { get; set; } = "";
            public string Id          { get; set; } = "";
            public string Variation   { get; set; } = "";
            public string Skillset    { get; set; } = "";
        }

        private sealed class ItemNameLocalizationLookup
        {
            public Dictionary<string, ItemNameLocalizationRecord> ByItemKey     { get; } = new Dictionary<string, ItemNameLocalizationRecord>(StringComparer.OrdinalIgnoreCase);
            public Dictionary<string, ItemNameLocalizationRecord> ByEnglishName { get; } = new Dictionary<string, ItemNameLocalizationRecord>(StringComparer.OrdinalIgnoreCase);
        }

        private static readonly Lazy<ItemNameLocalizationLookup> LocalizedItemNames =
            new Lazy<ItemNameLocalizationLookup>(LoadItemNameLocalizationRecords);

        // Key: category index (int), Value: list of InventoryImageData objects.
        public static Dictionary<int, List<InventoryImageData>> CategoryImages = new();

        public static bool IsLoaded { get; private set; } = false;

        public static void LoadAllImages(IEnumerable<string> folderNames)
        {
            if (IsLoaded) return;
            CategoryImages.Clear();
            var localizedItemNames = LocalizedItemNames.Value;

            int i = 0;
            foreach (string folder in folderNames)
            {
                var imageDataList = new List<InventoryImageData>();
                string dirPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"assets\Inventory\", new DirectoryInfo(folder).Name);

                if (!Directory.Exists(dirPath)) { CategoryImages[i++] = imageDataList; continue; }

                foreach (var file in Directory.GetFiles(dirPath, "*.png"))
                {
                    var fi = new FileInfo(file);

                    // Expects format: "name,id,variation.png".
                    string[] filenameData = fi.Name.Split(',');

                    // Skip if not a valid image file.
                    if (filenameData[0] == "desktop.ini" || filenameData[0] == "Thumbs.db")
                        continue;

                    // Defensive: Ensure we have all fields.
                    if (filenameData.Length < 3)
                        continue;

                    try
                    {
                        // Remove ".png" extension from the last segment.
                        string lastPart = filenameData[filenameData.Length - 1];
                        string lastPartNoExt = lastPart.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                            ? lastPart.Substring(0, lastPart.Length - 4)
                            : lastPart;

                        // Determine which field is 'variation' and which (if any) is 'skillset'.
                        string variation;
                        string skillSet = null;

                        if (filenameData.Length == 3)
                        {
                            variation = lastPartNoExt;
                            // No skillSet
                        }
                        else if (filenameData.Length >= 4)
                        {
                            variation = filenameData[2];
                            skillSet = lastPartNoExt; // Last is always skillset if 4 segments.
                        }
                        else
                        {
                            variation = "";
                        }

                        string englishName = filenameData[0].Replace("_", " ");
                        string chineseName = GetChineseItemName(localizedItemNames, englishName, filenameData[1], variation, skillSet);

                        imageDataList.Add(new InventoryImageData
                        {
                            Image = ImageFast.FromFile(file),         // Load image.
                            Name = englishName,                       // Original English display name.
                            EnglishName = englishName,                // Keep an explicit English field for compatibility.
                            ChineseName = chineseName,                // Optional Chinese display name.
                            Id = filenameData[1],                     // Item ID.
                            Variation = variation,                    // Variation (w/o extension).
                            SkillSet = skillSet                       // SkillSet (optional).
                        });
                    }
                    catch (Exception) { } // Swallow safely.
                }

                CategoryImages[i++] = imageDataList;
            }

            IsLoaded = true;
        }

        public static string GetChineseItemName(string englishName, string id, string variation, string skillSet)
        {
            return GetChineseItemName(LocalizedItemNames.Value, englishName, id, variation, skillSet);
        }

        private static ItemNameLocalizationLookup LoadItemNameLocalizationRecords()
        {
            var localizedRecords = new ItemNameLocalizationLookup();

            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ItemNamesZhCnResourceName))
            {
                if (stream == null)
                    return localizedRecords;

                using (StreamReader reader = new StreamReader(stream))
                {
                    var jsonFileContent = reader.ReadToEnd();
                    var records = JsonConvert.DeserializeObject<List<ItemNameLocalizationRecord>>(jsonFileContent) ?? new List<ItemNameLocalizationRecord>();

                    foreach (var record in records)
                    {
                        if (record == null)
                            continue;

                        if (!string.IsNullOrWhiteSpace(record.Id) && !string.IsNullOrWhiteSpace(record.Variation))
                            localizedRecords.ByItemKey[GetItemLocalizationKey(record.Id, record.Variation, record.Skillset)] = record;

                        if (!string.IsNullOrWhiteSpace(record.EnglishName))
                            localizedRecords.ByEnglishName[record.EnglishName.Trim()] = record;
                    }
                }
            }

            return localizedRecords;
        }

        private static string GetChineseItemName(ItemNameLocalizationLookup localizedRecords, string englishName, string id, string variation, string skillSet)
        {
            ItemNameLocalizationRecord localizedRecord;

            if (localizedRecords.ByItemKey.TryGetValue(GetItemLocalizationKey(id, variation, skillSet), out localizedRecord)
                && !string.IsNullOrWhiteSpace(localizedRecord.ChineseName))
            {
                return localizedRecord.ChineseName;
            }

            if (!string.IsNullOrWhiteSpace(englishName)
                && localizedRecords.ByEnglishName.TryGetValue(englishName.Trim(), out localizedRecord)
                && !string.IsNullOrWhiteSpace(localizedRecord.ChineseName))
            {
                return localizedRecord.ChineseName;
            }

            return "";
        }

        private static string GetItemLocalizationKey(string id, string variation, string skillSet)
        {
            return (id ?? "").Trim() + "|" + (variation ?? "").Trim() + "|" + (skillSet ?? "").Trim();
        }
    }
}
