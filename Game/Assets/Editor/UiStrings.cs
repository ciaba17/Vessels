using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Localization;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using static Vessels.Editor.PrototypeAssetUtility;

namespace Vessels.Editor
{
    /// <summary>
    /// Sets up the Localization package for the prototype: settings, the English locale and the "UI"
    /// string table. Entries are only added when missing, with their English source text, so text edited
    /// in the table (and any translation) is never overwritten by a rebuild.
    /// </summary>
    internal static class UiStrings
    {
        public const string Table = "UI";

        public const string MenuTitle = "menu.title";
        public const string MenuAddress = "menu.address";
        public const string MenuPort = "menu.port";
        public const string MenuHost = "menu.host";
        public const string MenuJoin = "menu.join";
        public const string StatusConnecting = "status.connecting";
        public const string StatusConnectionFailed = "status.connection_failed";
        public const string StatusServerFull = "status.server_full";
        public const string StatusDisconnected = "status.disconnected";
        public const string StatusInvalidPort = "status.invalid_port";

        private const string LocalizationFolder = "Assets/Localization";
        private const string SettingsPath = LocalizationFolder + "/LocalizationSettings.asset";
        private const string LocalesFolder = LocalizationFolder + "/Locales";
        private const string TablesFolder = LocalizationFolder + "/Tables";
        private const string SourceLocaleCode = "en";

        // English source text, used only to seed missing entries.
        private static readonly Dictionary<string, string> SourceText = new Dictionary<string, string>
        {
            { MenuTitle, "Vessels" },
            { MenuAddress, "Server address" },
            { MenuPort, "Port" },
            { MenuHost, "Host game" },
            { MenuJoin, "Join game" },
            { StatusConnecting, "Connecting…" },
            { StatusConnectionFailed, "Could not connect to the server." },
            { StatusServerFull, "The server is full." },
            { StatusDisconnected, "Disconnected from the server." },
            { StatusInvalidPort, "Enter a port between 1 and 65535." },
        };

        public static LocalizedString Get(string key) => new LocalizedString(Table, key);

        public static void EnsureTable()
        {
            EnsureSettings();
            var locale = EnsureLocale();

            var collection = LocalizationEditorSettings.GetStringTableCollection(Table) ??
                             LocalizationEditorSettings.CreateStringTableCollection(Table, TablesFolder);
            var table = (StringTable)(collection.GetTable(locale.Identifier) ?? collection.AddNewTable(locale.Identifier));

            foreach (var pair in SourceText.Where(pair => collection.SharedData.GetEntry(pair.Key) == null ||
                                                          table.GetEntry(pair.Key) == null))
            {
                table.AddEntry(pair.Key, pair.Value);
            }

            // String tables load through Addressables: build their content with every player build, whatever
            // the local Editor preference says.
            var addressables = AddressableAssetSettingsDefaultObject.Settings;
            addressables.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer;
            EditorUtility.SetDirty(addressables);

            EditorUtility.SetDirty(table);
            EditorUtility.SetDirty(collection);
            EditorUtility.SetDirty(collection.SharedData);
            LocalizationEditorSettings.EditorEvents.RaiseCollectionModified(null, collection);
            AssetDatabase.SaveAssets();
        }

        private static void EnsureSettings()
        {
            if (LocalizationEditorSettings.ActiveLocalizationSettings != null)
            {
                return;
            }

            var guid = AssetDatabase.FindAssets("t:LocalizationSettings", new[] { "Assets" }).FirstOrDefault();
            var settings = guid != null
                ? AssetDatabase.LoadAssetAtPath<LocalizationSettings>(AssetDatabase.GUIDToAssetPath(guid))
                : LoadOrCreate<LocalizationSettings>(SettingsPath);
            LocalizationEditorSettings.ActiveLocalizationSettings = settings;
        }

        private static Locale EnsureLocale()
        {
            var locale = LocalizationEditorSettings.GetLocale(SourceLocaleCode);
            if (locale != null)
            {
                return locale;
            }

            EnsureFolder(LocalesFolder);
            locale = Locale.CreateLocale(SourceLocaleCode);
            AssetDatabase.CreateAsset(locale, $"{LocalesFolder}/{locale.name} ({SourceLocaleCode}).asset");
            LocalizationEditorSettings.AddLocale(locale);
            return locale;
        }
    }
}
