using System;
using System.Drawing;

namespace DVLDPresentationLayer
{
    internal class clsGlobalSettings
    {
        public static readonly string EncryptionKeyName = "DVLD_EncryptionKey";

        public static readonly string EventLogSourceName = "DVLD";
        public static readonly string EventLogName = "Application";

        public static readonly string RegistryValueNameForFirstRun = "Application First Time Run";        

        public static string ImagesFolderPath = @"C:\DVLD-People-Images\";

        public static int CurrentUserID = -1;
        public static string CurrentUsername = "";
        public static byte[] EncryptionKey;
        public static sbyte CurrentUserPermissions;

        public static bool LoginInfoChanged = false;

        public static byte WantedNumOfRowsFromDB = 10;

        public static Color ComboBoxBackColor = Color.FromArgb(228, 228, 228);
        public static Color ComboBoxItemsBackColor = Color.FromArgb(245, 245, 245);
        public static Color ComboBoxHighlightedBackColor = Color.FromArgb(221, 232, 240);
    }
}