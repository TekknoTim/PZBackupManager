using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using Newtonsoft.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using static ZomboidBackupManager.DebugLog;
using static ZomboidBackupManager.Configuration;
using SharpCompress.Common;
using Newtonsoft.Json.Linq;
using System.Xml.Linq;

namespace ZomboidBackupManager
{
    public class Config
    {
        public float ConfigVersion { get; set; }
        public string? AbsoluteSavegamePATH { get; set; }
        public string? BaseBackupFolderPATH { get; set; }
        public bool ShowMessageWhenBackupProcessDone { get; set; }
        public bool SelectLastLoadedOnStart { get; set; }
        public bool SaveBackupsAsZip {  get; set; }
        public bool KeepBackupFolder { get; set; }
        public int LastLoadedSavegameIndex { get; set; }
        public int LastLoadedGamemodeIndex { get; set; }
        public string? LastLoadedSavegame { get; set; }
        public string? LastLoadedGamemode { get; set; }
        public int AutoDeleteKeepBackupsCount { get; set; }
        public bool AutoDeleteFeatureEnabled { get; set; }
        public int UsedZipArchiverID { get; set; }
        public string ZipArchiverExePath { get; set; }
        public  bool ExperimentalFeatures {  get; set; }
        public bool SmartBackupModeEn { get; set; }
        public bool SmartBackupAutoLoadEn { get; set; }
        public int DatabaseGridViewMode { get; set; }
        public bool EnableDebugLog { get; set; }
        public int LogFileMax { get; set; }
        public bool EnableBackupHistory { get; set; }
        public bool RemoveFromHistoryOnDelete { get; set; }

        public Config(float ver, string? absSgPATH, string? baseBkpPATH, bool showMsg,
                       bool selectLastLoadedOnStart, bool saveAsZip, bool keepBackupFolder,
                       int autoDelKeepBackupsCount, bool autoDeleteFeatureEnabled, int zipArchiver,
                       string archiverExe, bool expFeatures, bool smartBaModeEn, bool smartBaAutoloadEn,
                       bool enDebugLog, int logFileMaximum, bool enBackupHistory, bool removeFromHisOnDel)
        {
            ConfigVersion = ver;
            AbsoluteSavegamePATH = absSgPATH;
            BaseBackupFolderPATH = baseBkpPATH;
            ShowMessageWhenBackupProcessDone = showMsg;
            SelectLastLoadedOnStart = selectLastLoadedOnStart;
            SaveBackupsAsZip = saveAsZip;
            KeepBackupFolder = keepBackupFolder;
            if (currentLoadedSavegameIndex >= 0) { LastLoadedSavegameIndex = currentLoadedSavegameIndex; } else { LastLoadedSavegameIndex = -1; }
            if (currentLoadedGamemodeIndex >= 0) { LastLoadedGamemodeIndex = currentLoadedGamemodeIndex; } else {  LastLoadedGamemodeIndex = -1; }
            if (!string.IsNullOrWhiteSpace(currentLoadedSavegame)) { LastLoadedSavegame = currentLoadedSavegame; } else { LastLoadedSavegame = string.Empty; }
            if (!string.IsNullOrWhiteSpace(currentLoadedGamemode)) { LastLoadedGamemode = currentLoadedGamemode; } else { LastLoadedGamemode = string.Empty; }
            AutoDeleteKeepBackupsCount = autoDelKeepBackupsCount;
            AutoDeleteFeatureEnabled = autoDeleteFeatureEnabled;
            UsedZipArchiverID = zipArchiver;
            ZipArchiverExePath = archiverExe;
            ExperimentalFeatures = expFeatures;
            SmartBackupModeEn = smartBaModeEn;
            SmartBackupAutoLoadEn = smartBaAutoloadEn;
            EnableDebugLog = enDebugLog;
            LogFileMax = logFileMaximum;
            EnableBackupHistory = enBackupHistory;
            RemoveFromHistoryOnDelete = removeFromHisOnDel;
        }
    }

    public class Configuration
    {
        public static async Task GenerateEmptyConfigFile()
        {
            if (File.Exists(appConfig))
            {
                return;
            }

            FileStream stream = File.Create(appConfig);
            await Task.Run(stream.Close);
        }

        public static async Task WriteCfgToJson()
        {
            await GenerateEmptyConfigFile();
            Config cfg = new Config(version, absoluteSavegamePATH, currentBaseBackupFolderPATH, showMsgWhenBackupProcessDone, autoSelectSavegameOnStart, saveBackupsAsZipFile,
                                    keepBackupFolderAfterZip, autoDeleteKeepBackupsCount, autoDeleteEnabled, usedZipArchiver, zipArchiverExePath, expFeaturesEnabled, smartBackupModeEnabled,
                                    smartBackupAutoLoadEnabled, enableDebugLog, logFileMax, enableBackupHistory, removeBackupFromHistoryOnDelete);
            string? json = JsonConvert.SerializeObject(cfg, Formatting.Indented);
            File.WriteAllText(appConfig, json);
            PrintDebug("[Config] - [WriteConfigToJson] --> Done!");
        }

        public static async void LoadConfigurationFromJson()
        {
            await ReadCfgFromJson();
        }

        public static bool LoadLastLoadedSavegame()
        {
            if (smartBackupModeEnabled)
            {
                PrintDebug("LoadLastLoadedSavegame --> Smart Backup Mode is enabled! LoadLastLoadedSavegame is not supported yet!");
                return false;
            }

            if (!File.Exists(appConfig))
            {
                PrintDebug("LoadLastLoadedSavegame --> Config file not found!", 2);
                return false;
            }
            string? json = File.ReadAllText(appConfig);
            if (string.IsNullOrEmpty(json))
            {
                PrintDebug("LoadLastLoadedSavegame --> Config file is empty!", 2);
                return false;
            }
            Config? cfg = JsonConvert.DeserializeObject<Config>(json);
            if (cfg == null)
            {
                PrintDebug("LoadLastLoadedSavegame --> Deserialized Config is null!", 2);
                return false;
            }
            if (string.IsNullOrEmpty(cfg.LastLoadedSavegame) || string.IsNullOrEmpty(cfg.LastLoadedGamemode))
            {
                PrintDebug("LoadLastLoadedSavegame --> LastLoadedSavegame or LastLoadedGamemode is null!", 2);
                return false;
            }
            PrintDebug($"[LoadLastLoadedSavegame] --> Found: LastLoadedSavegame = [{cfg.LastLoadedSavegame}] - LastLoadedGamemode = [{cfg.LastLoadedGamemode}]");
            return LoadSavegame(cfg.LastLoadedSavegame, cfg.LastLoadedGamemode, cfg.LastLoadedSavegameIndex, cfg.LastLoadedGamemodeIndex);
        }

        public static async Task ReadCfgFromJson()
        {
            if (!File.Exists(appConfig))
            {
                PrintDebug("ReadCfgFromJson --> Config file not found! Creating a new one.");
                showUpdateInfoWindow = true;
                await WriteCfgToJson();
            }
            string? json = File.ReadAllText(appConfig);
            if (string.IsNullOrEmpty(json))
            {
                PrintDebug("ReadCfgFromJson --> Config file is empty! Writing values..");
                showUpdateInfoWindow = true;
                await WriteCfgToJson();
            }
            Config? cfg = JsonConvert.DeserializeObject<Config>(json);
            if (cfg == null)
            {
                PrintDebug("ReadCfgFromJson --> Deserialized Config is null! Writing values..");
                showUpdateInfoWindow = true;
                await WriteCfgToJson();
            }
            else
            {
                if (cfg.ConfigVersion < version)
                {
                    PrintDebug($"[Configuration] - [ReadCfgFromJson] - [Config file outdated!] - [cfg.ConfigVersion = {cfg.ConfigVersion}] - [version = {version}] Writing values..");
                    DoUpdate(cfg.ConfigVersion);

                    await WriteCfgToJson();

                }
                else if (string.IsNullOrEmpty(cfg.AbsoluteSavegamePATH) || string.IsNullOrEmpty(cfg.BaseBackupFolderPATH))
                {
                    PrintDebug("ReadCfgFromJson --> Deserialized Config has null values! Writing values..");
                    await WriteCfgToJson();
                }
                else
                {
                    absoluteSavegamePATH = cfg.AbsoluteSavegamePATH;
                    currentBaseBackupFolderPATH = cfg.BaseBackupFolderPATH;
                    showMsgWhenBackupProcessDone = cfg.ShowMessageWhenBackupProcessDone;
                    autoSelectSavegameOnStart = cfg.SelectLastLoadedOnStart;
                    saveBackupsAsZipFile = cfg.SaveBackupsAsZip;
                    keepBackupFolderAfterZip = cfg.KeepBackupFolder;
                    autoDeleteKeepBackupsCount = cfg.AutoDeleteKeepBackupsCount;
                    autoDeleteEnabled = cfg.AutoDeleteFeatureEnabled;
                    usedZipArchiver = cfg.UsedZipArchiverID;
                    zipArchiverExePath = cfg.ZipArchiverExePath;
                    expFeaturesEnabled = cfg.ExperimentalFeatures;
                    enableDebugLog = cfg.EnableDebugLog;
                    logFileMax = cfg.LogFileMax;
                    smartBackupModeEnabled = cfg.SmartBackupModeEn;
                    smartBackupAutoLoadEnabled = cfg.SmartBackupAutoLoadEn;
                    enableBackupHistory = cfg.EnableBackupHistory;
                    removeBackupFromHistoryOnDelete = cfg.RemoveFromHistoryOnDelete;
                }
            }
        }

        private static void DoUpdate(float oldVersion)
        {
            PrintDebug($"[Configuration] - [DoUpdate] - [Starting Update] - [Old Version = {oldVersion}] -> [New Version = {version}]");
            showUpdateInfoWindow = true;
            
            PrintDebug($"[Configuration] - [DoUpdate] - [Update done]");
        }

        // Reads the version of the last started Project Zomboid build from %USERPROFILE%\Zomboid\version.txt (e.g. "42.23.0 bda9fe80f6 ...").
        private static Version? GetLastStartedGameVersion()
        {
            try
            {
                string path = userProfilePATH + relativeGameVersionFilePATH;
                if (!File.Exists(path))
                {
                    return null;
                }
                string firstLine = File.ReadLines(path).FirstOrDefault() ?? string.Empty;
                string versionToken = firstLine.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty;
                string[] parts = versionToken.Split('.');
                if (parts.Length >= 2 && int.TryParse(parts[0], out int major) && int.TryParse(parts[1], out int minor))
                {
                    return new Version(major, minor);
                }
            }
            catch (Exception ex)
            {
                PrintDebug($"[Configuration] - [GetLastStartedGameVersion] - [Could not read game version] - [{ex.Message}]", 1);
            }
            return null;
        }

        private static bool GameUsesModStorage()
        {
            Version? gameVersion = GetLastStartedGameVersion();
            if (gameVersion != null)
            {
                return gameVersion >= firstModStorageGameVersion;
            }
            return Directory.Exists(userProfilePATH + relativeModStorageRootPATH);
        }

        // Copies files of the mod from the old Lua folder into mod_storage, if they don't exist there yet.
        // The game itself does the same when reading, so nothing gets lost (settings, Version.txt, Backup_History.csv, ...).
        private static void MigrateLegacyModData()
        {
            string legacyBase = userProfilePATH + relativeLegacyModDataPATH;
            try
            {
                string legacyHook = legacyBase + hookFileName;
                if (File.Exists(legacyHook) && !File.Exists(absoluteHookFilePATH))
                {
                    File.Copy(legacyHook, absoluteHookFilePATH);
                }

                string legacyModFolder = legacyBase + modFolderName;
                if (!Directory.Exists(legacyModFolder))
                {
                    return;
                }
                foreach (string source in Directory.GetFiles(legacyModFolder, "*", SearchOption.AllDirectories))
                {
                    string target = Path.Combine(modDataBasePATH + modFolderName, Path.GetRelativePath(legacyModFolder, source));
                    if (File.Exists(target))
                    {
                        continue;
                    }
                    string? targetDir = Path.GetDirectoryName(target);
                    if (!string.IsNullOrEmpty(targetDir))
                    {
                        Directory.CreateDirectory(targetDir);
                    }
                    File.Copy(source, target);
                }
            }
            catch (Exception ex)
            {
                PrintDebug($"[Configuration] - [MigrateLegacyModData] - [Copying old mod files failed] - [{ex.Message}]", 2);
            }
        }

        // Chooses the folder, the mod uses for its files, depending on the Project Zomboid build and sets all paths, that depend on it.
        public static void ResolveModDataPaths()
        {
            usesModStorage = GameUsesModStorage();
            modDataBasePATH = userProfilePATH + (usesModStorage ? relativeModStoragePATH : relativeLegacyModDataPATH);
            absoluteHookFilePATH = modDataBasePATH + hookFileName;
            absoluteModVersionFilePATH = modDataBasePATH + modFolderName + @"\Version.txt";
            absoluteBackupHistoryFilePATH = modDataBasePATH + modFolderName + @"\Backup_History.csv";
            try
            {
                Directory.CreateDirectory(modDataBasePATH);
            }
            catch (Exception ex)
            {
                PrintDebug($"[Configuration] - [ResolveModDataPaths] - [Could not create {modDataBasePATH}] - [{ex.Message}]", 2);
            }
            if (usesModStorage)
            {
                MigrateLegacyModData();
            }
            PrintDebug($"[Configuration] - [ResolveModDataPaths] - [usesModStorage = {usesModStorage}] - [modDataBasePATH = {modDataBasePATH}]");
        }

        private static void WriteModVersionFile()
        {
            string? dirPath = Path.GetDirectoryName(absoluteModVersionFilePATH);
            if (string.IsNullOrWhiteSpace(dirPath))
            {
                dirPath = modDataBasePATH + @"PZBackupManager\";
            }
            if (!System.IO.Directory.Exists(dirPath))
            {
                Directory.CreateDirectory(dirPath);

            }
            if (!File.Exists(absoluteModVersionFilePATH))
            {
                FileStream stream = System.IO.File.Create(absoluteModVersionFilePATH);
                stream.Close();
            }
            string[] data = new string[2];
            string[] lines = File.ReadAllLines(absoluteModVersionFilePATH);
            if (lines.Length < 1 || string.IsNullOrWhiteSpace(lines[0]))
            {
                data[0] = string.Empty;
            }
            else
            {
                data[0] = lines[0];
            }
            
            data[1] = @"app=" + version.ToString();
            File.WriteAllLines(absoluteModVersionFilePATH, data);
        }

        //General Properties:
        private static readonly float version = 2612.23f;
        public static readonly string appVersion = "v0.8.1";
        public static bool initRunning;


        private static readonly string appConfig = Application.StartupPath + @"\config.json";
        public static readonly string cleanUpHelperFile = Application.StartupPath + @"\AutoCleanupHelp.txt";
        public static readonly string placeholderThumbnail = Application.StartupPath + @"\placeholder.png";
        public static readonly string smartBackupBaseFolder = @"\SmartBackups";
        public static readonly string databaseDataListFile = Application.StartupPath + @"databasedata.json";

        //Debug Properties:

        private static readonly string debugInfoLabel = @"[Zomboid Savegame Manager] - [INFO] - ";
        private static readonly string debugWarningLabel = @"[Zomboid Savegame Manager] - [WARNING] - ";
        private static readonly string debugErrorLabel = @"[Zomboid Savegame Manager] - [ERROR] - ";


        //Private Path Properties:
        // Folder the mod reads & writes its files in (hook file, Version.txt, Backup_History.csv, ...).
        // Up to Build 42.22 (and in Build 41) this is %USERPROFILE%\Zomboid\Lua\.
        // Since Build 42.23 the game keeps every file a mod writes in %USERPROFILE%\Zomboid\mod_storage\<modid in lower case>\
        // and only falls back to the old Lua folder for reading files, that don't exist there yet.
        private static readonly string relativeLegacyModDataPATH = @"\Zomboid\Lua\";
        private static readonly string relativeModStorageRootPATH = @"\Zomboid\mod_storage\";
        private static readonly string relativeModStoragePATH = @"\Zomboid\mod_storage\pzbackupmanager\";
        private static readonly string relativeGameVersionFilePATH = @"\Zomboid\version.txt";
        private const string hookFileName = @"PZBaManagerHook.ini";
        private const string modFolderName = @"PZBackupManager";
        private static readonly Version firstModStorageGameVersion = new Version(42, 23);
        private static readonly string relativeSavegamePATH = @"\Zomboid\Saves\";
        private static readonly string baseBackupFolderPATH = Application.StartupPath + @"Backups";

        public static readonly string hookCommand_Backup = @"b";    // Sent by the game, to create a new backup
        public static readonly string hookCommand_Test = @"t";      // Sent by the game, to show the user, the hook connection is established. Will be sent, when ModOption Menu "Test" button was pressed.
        public static readonly string hookCommand_Done = @"d";      // Sent by this program to confirm, backup process is done
        public static readonly string hookCommand_Confirm = @"c";

        //Public Path Properties:

        public static string userProfilePATH = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        public static string absoluteSavegamePATH = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + relativeSavegamePATH;
        public static string modDataBasePATH = userProfilePATH + relativeLegacyModDataPATH;
        public static bool usesModStorage = false;
        public static string absoluteHookFilePATH = modDataBasePATH + hookFileName;
        public static string absoluteModVersionFilePATH = modDataBasePATH + modFolderName + @"\Version.txt";
        public static string absoluteBackupHistoryFilePATH = modDataBasePATH + modFolderName + @"\Backup_History.csv";
        public static string currentBaseBackupFolderPATH = Application.StartupPath + @"Backups";

        public static string currentLoadedSavegame = string.Empty;
        public static string currentLoadedGamemode = string.Empty;
        public static string currentLoadedBackupFolderPATH = currentBaseBackupFolderPATH + @"\None";      // eg. G:\Visual Studio Projects\ZomboidBackupManager\bin\Debug\net9.0-windows\Backups\<SavegameName>
        public static int currentLoadedSavegameIndex = -1;
        public static int currentLoadedGamemodeIndex = -1;
        public static LoadedElements loadedElements = new LoadedElements("[Init]",currentLoadedGamemode, currentLoadedGamemodeIndex, currentLoadedSavegame, currentLoadedSavegameIndex, currentLoadedBackupFolderPATH);
        public static bool showMsgWhenBackupProcessDone = true;
        public static bool autoSelectSavegameOnStart = false;
        public static bool saveBackupsAsZipFile = false;
        public static bool keepBackupFolderAfterZip = true;
        public static bool autoDeleteEnabled = false;
        public static bool expFeaturesEnabled = false;
        public static bool smartBackupModeEnabled = false;
        public static bool smartBackupAutoLoadEnabled = false;
        public static bool enableDebugLog = false;
        public static int logFileMax = 4;

        public static int autoDeleteKeepBackupsCount = 5;
        public static int autoDelBackupCountUserSet = 5;
        public static readonly int autoDeleteKeepBackupsMax = 40;

        public static bool enableBackupHistory = true;
        public static bool removeBackupFromHistoryOnDelete = true; // If true, the backup is removed from the history, when it is deleted. If false, it will be kept in the history, but marked as deleted.
        public static int maxHistoryValuesPerLine = 7; // How many values are written in one line of the Backup_History.csv file

        public static int usedZipArchiver = 0; // 0 = intern (slowest) ; 1 = WinRar (faster) ; 1 = 7Zip (fastest)
        public static string zipArchiverExePath = string.Empty;

        public static bool indexChangeEventsSuspended = false;

        public static bool showUpdateInfoWindow = false;

        public static event EventHandler<string>? OnInitDone;

        //Debug Functions:
        private static DebugLog? debugLog;

        public static void PrintDebug(string msg, int lvl = 0)
        // msg = the debug message, which is printed in console.
        // lvl = the level of the message. 1 = Warning ; 2 = Error ; any other = info
        {
            string label = string.Empty;
            if (lvl == 2)
            {
                label = debugErrorLabel;
                if (enableDebugLog)
                {
                    DebugLog.LogError(msg);
                }
            }
            else if (lvl == 1)
            {
                label = debugWarningLabel;
            }
            else
            {
                label = debugInfoLabel;
                if (enableDebugLog)
                {

                    DebugLog.LogInfo(msg);
                }
            }
            string fullMessage = label + msg;            
            Debug.WriteLine(fullMessage);
        }

        //Initialization
        public static void Init()
        {
            initRunning = true;
            currentBaseBackupFolderPATH = baseBackupFolderPATH;
            absoluteSavegamePATH = userProfilePATH + relativeSavegamePATH;
            CreateDirStructures(currentBaseBackupFolderPATH);
            LoadConfigurationFromJson();
            if (enableDebugLog)
            {
                debugLog = new DebugLog();
            }
            PrintDebug("-------------======================================================-------------");
            PrintDebug("--------------------------[ Starting Initialization! ]--------------------------");
            PrintDebug("-------------======================================================-------------");
            ResolveModDataPaths();
            WriteModVersionFile();
            PrintDebug($"---------[userProfilePATH = {userProfilePATH}]---------");
            PrintDebug("-------------======================================================-------------");
            PrintDebug($"-------[absoluteSavegamePATH = {absoluteSavegamePATH}]-------");
            PrintDebug("-------------======================================================-------------");
            PrintDebug($"-----[currentBaseBackupFolderPATH = {currentBaseBackupFolderPATH}]-----");
            PrintDebug("-------------======================================================-------------");
            PrintDebug("[Initialization] --> Setting Properties Done! --> Loading last loaded savegame");
            if (autoSelectSavegameOnStart)
            {
                bool res = LoadLastLoadedSavegame();
                if (res)
                {
                    PrintDebug("[Initialization] --> Last loaded savegame loaded successfully!");
                }
                else
                {
                    PrintDebug("[Initialization] --> Last loaded savegame could not be loaded!", 2);
                }
            }
            else
            {
                PrintDebug("[Initialization] --> Load Last loaded savegame aborted! -> Feature disabled");
            }
            PrintDebug("-------------======================================================-------------");
            PrintDebug("----------------------------[ Initialization Done! ]----------------------------");
            PrintDebug("-------------======================================================-------------");
            OnInitDone?.Invoke(null, "Init Done");
            initRunning = false;
        }

        public static void CreateDirStructures(string backupFolderPATH)
        {
            PrintDebug("CreateDirStructures --> Creating directory @ = " + backupFolderPATH);
            if (!Directory.Exists(backupFolderPATH))
            {
                Directory.CreateDirectory(backupFolderPATH);
            }
            else
            {
                PrintDebug("CreateDirStructures --> backupsFolderPATH already existed @ = " + backupFolderPATH);
            }
            //CreateBaseBackupFolderJson(backupFolderPATH);
        }

        public static async void SaveConfig()
        {
            await WriteCfgToJson();
        }

        public static void SetSmartBackupMode(bool bSet = true)
        {
            if (bSet && !expFeaturesEnabled)
            {
                PrintDebug("[Configuration.cs] - [SetSmartBackupMode] - [Smart Backup Mode unable to start. experimental features are disabled!]");
                return;
            }
            if (smartBackupModeEnabled && bSet) { PrintDebug("[Configuration.cs] - [SetSmartBackupMode] - [Smart Backup Mode Already Enabled!]"); return; }
            if (!smartBackupModeEnabled && !bSet) { PrintDebug("[Configuration.cs] - [SetSmartBackupMode] - [Smart Backup Mode Already Disabled!]"); return; }
            if (bSet)
            {
                smartBackupModeEnabled = true;
                PrintDebug("[Configuration.cs] - [SetSmartBackupMode] - [Smart Backup Mode enabled!]");
                ChangeBackupFolderPath(currentBaseBackupFolderPATH);
                
            }
            else
            {
                smartBackupModeEnabled = false;
                PrintDebug("[Configuration.cs] - [SetSmartBackupMode] - [Smart Backup Mode disabled!]");
                ChangeBackupFolderPath(currentBaseBackupFolderPATH);
            }
        }

        public static bool IsAnySavegameLoadedCurrently()
        {
            if (string.IsNullOrWhiteSpace(currentLoadedSavegame) || currentLoadedSavegameIndex < 0)
            {
                return false;
            }
            return true;
        }

        public static void SetIndexChangeEventsSuspended(Object sender, bool isSuspended)
        {
            indexChangeEventsSuspended = isSuspended;
            PrintDebug($"[Configuration] - [SetIndexChangeEventsSuspended] - [indexEventsSuspended = {indexChangeEventsSuspended}] - [sender = [{sender.ToString()}]");
        }

        public static void UnloadCurrentLoadedSavegame()
        {
            PrintDebug($"[Configuration] - [UnloadSavegame] - Unloading savegame --> [Savegame = {loadedElements.Savegame}] - [SavegameIndex = {loadedElements.SavegameIndex}]");
            //currentLoadedSavegame = string.Empty;
            //currentLoadedSavegameIndex = -1;

        }

        public static bool LoadJustGamemode(string? gamemode, int gamemodeIndex)
        {
            if (string.IsNullOrWhiteSpace(gamemode))
            {
                PrintDebug($"[Configuration] - [LoadJustGamemode] - Failed to load gamemode because it was null, empty or whitspaced - [gamemode = {gamemode}]");
                return false;
            }
            loadedElements = new LoadedElements("[LoadJustGamemode]", gamemode, gamemodeIndex, string.Empty, -1, currentBaseBackupFolderPATH + @"\None");
            //currentLoadedSavegame = string.Empty;
            //currentLoadedGamemode = gamemode;
            //currentLoadedBackupFolderPATH = currentBaseBackupFolderPATH + @"\None";
            //currentLoadedGamemodeIndex = gamemodeIndex;
            //currentLoadedSavegameIndex = -1;
            SaveConfig();
            return true;
        }

        public static bool LoadSavegame(string name, string gamemode, int savegameIndex, int gamemodeIndex)
        {
            string path = currentBaseBackupFolderPATH + @"\" + name;
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }
            if ((name == currentLoadedSavegame) && (savegameIndex == currentLoadedSavegameIndex) && (gamemode == currentLoadedGamemode) && (gamemodeIndex == currentLoadedGamemodeIndex))
            {
                PrintDebug("[LoadSavegame] - Savegame already loaded!");
                return false;
            }
            loadedElements = new LoadedElements("[LoadSavegame]", gamemode, gamemodeIndex, name, savegameIndex, path);
            //currentLoadedSavegame = name;
            //currentLoadedGamemode = gamemode;
            //currentLoadedBackupFolderPATH = path;
            //currentLoadedGamemodeIndex = gamemodeIndex;
            //currentLoadedSavegameIndex = savegameIndex;
            SaveConfig();
            return true;
        }

        public static bool LoadDatabaseData(string name, string gamemode)
        {
            string path = currentBaseBackupFolderPATH + @"\" + name;
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }
            if ((name == currentLoadedSavegame) && (gamemode == currentLoadedGamemode))
            {
                PrintDebug($"[Configuration.cs] - [LoadDatabaseData] - [Savegame already loaded] - [Savegame = {currentLoadedSavegame}]");
                return false;
            }
            loadedElements = new LoadedElements("[LoadDatabaseData]", gamemode, 0, name, 0, path);
            //currentLoadedSavegame = name;
            //currentLoadedGamemode = gamemode;
            //currentLoadedBackupFolderPATH = path;
            //currentLoadedGamemodeIndex = gamemodeIndex;
            //currentLoadedSavegameIndex = savegameIndex;
            SaveConfig();
            return true;
        }

        public static void SetLoadedBackupFolder(string savegame)
        {
            string path = currentBaseBackupFolderPATH + @"\" + savegame;
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }
            currentLoadedBackupFolderPATH = path;
            PrintDebug($"[Configuration.cs] - [SetLoadedBackupFolder] - [LoadedBackupFolder Set To = {currentLoadedBackupFolderPATH}]");
        }

        public static async void ChangeBackupFolderPath(string newPATH)
        {
            currentBaseBackupFolderPATH = newPATH;
            if (smartBackupModeEnabled)
            {
                currentBaseBackupFolderPATH += smartBackupBaseFolder;
                if (!Directory.Exists(currentBaseBackupFolderPATH))
                {
                    Directory.CreateDirectory(currentBaseBackupFolderPATH);
                }
            }
            else
            {
                if (currentBaseBackupFolderPATH.Contains(smartBackupBaseFolder))
                {
                    currentBaseBackupFolderPATH = currentBaseBackupFolderPATH.Substring(0, currentBaseBackupFolderPATH.Length - smartBackupBaseFolder.Length);
                }
            }
            await WriteCfgToJson();
        }

        public static string GetFullSavegamesPath(string gamemode)
        {
            return @"" + absoluteSavegamePATH + gamemode;
        }

        public static string GetFullSavegameFolderPath(string gamemode, string savegame)
        {
            return absoluteSavegamePATH + gamemode + @"\" + savegame;
        }

        public static string GetFullLoadedSavegamePath()
        {
            if (string.IsNullOrEmpty(currentLoadedGamemode) || string.IsNullOrEmpty(currentLoadedSavegame))
            {
                PrintDebug("[GetFullLoadedSavegamePath] - a variable was 0 or an empty string!", 2);
                PrintDebug($"[currentLoadedGamemode = {currentLoadedGamemode}]", 2);
                PrintDebug($"[currentLoadedSavegame = {currentLoadedSavegame}]", 2);
                return string.Empty;
            }
            return absoluteSavegamePATH + currentLoadedGamemode + @"\" + currentLoadedSavegame;
        }

        public static string GetDatabasePath(string savegame)
        {
            if (string.IsNullOrEmpty(savegame)) { return string.Empty; }
            return currentBaseBackupFolderPATH + @"\" + savegame + @"\Database\Database.json";
        }

        public static string GetInitialBaseBackupPath(string savegame)
        {
            if (string.IsNullOrEmpty(savegame)) { return string.Empty; }
            return currentBaseBackupFolderPATH + @"\" + savegame + @"\Database";
        }

        public static string GetSmartBackupDirPath(int index, string savegame)
        {
            if (string.IsNullOrEmpty(savegame)) { return string.Empty; }
            return currentBaseBackupFolderPATH + @"\" + savegame + @"\" + FunctionLibrary.GetDefaultBackupFolderName(index);
        }

        public static string GetConfigINIFilePath()
        {
            return appConfig;
        }
    }

    public class LoadedElements
    {
        public string Gamemode { get {  return currentLoadedGamemode; } set { currentLoadedGamemode = value; } }
        public int GamemodeIndex { get { return currentLoadedGamemodeIndex; } set { currentLoadedGamemodeIndex = value; } }
        public string Savegame { get { return currentLoadedSavegame; } set { currentLoadedSavegame = value; } }
        public int SavegameIndex { get { return currentLoadedSavegameIndex; } set { currentLoadedSavegameIndex = value; } }
        public string BackupFolder { get { return currentLoadedBackupFolderPATH; } set { currentLoadedBackupFolderPATH = value; } }
        public bool SavegameLoaded { get { return !string.IsNullOrWhiteSpace(currentLoadedSavegame) && currentLoadedSavegameIndex >= 0; } }
        public bool GamemodeLoaded { get { return !string.IsNullOrWhiteSpace(currentLoadedGamemode) && currentLoadedGamemodeIndex >= 0; } }

        public LoadedElements(string infoMsg, string gamemode, int iGamemode, string savegame, int iSavegame, string backupFolder)
        {
            PrintDebug($"[Configuration.cs] - [LoadingElements] - [Loading {infoMsg}]");
            PrintDebug($"[LoadingElements] - [Loaded Gamemode] - [Index = {currentLoadedGamemodeIndex}] - [Gamemode = {currentLoadedGamemode}]");
            PrintDebug($"[LoadingElements] - [Loaded Savegame] - [Index = {currentLoadedSavegameIndex}] - [Savegame = {currentLoadedSavegame}]");
            PrintDebug($"[LoadingElements] - [Loaded Backup Dir] - [Backup Dir = {currentLoadedBackupFolderPATH}]");
            PrintDebug($"[LoadingElements] - [Gamemode Loaded = {GamemodeLoaded}] - [Savegame Loaded = {SavegameLoaded}]");

            Gamemode = gamemode;
            GamemodeIndex = iGamemode;
            Savegame = savegame;
            SavegameIndex = iSavegame;
            BackupFolder = backupFolder;
        }
    }
}
