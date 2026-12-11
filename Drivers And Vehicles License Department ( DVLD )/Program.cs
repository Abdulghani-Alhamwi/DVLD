using System;
using System.Windows.Forms;
using Utility_Library;
using System.Configuration;
using System.Diagnostics;
using System.Text;

namespace DVLDPresentationLayer
{
    internal static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (!clsLogManager.CreateEventLogSourceForTheSystem(clsGlobalSettings.EventLogSourceName, clsGlobalSettings.EventLogName))
            {
                return;
            }

            else
                clsLogManager.EventLogSourceName = clsGlobalSettings.EventLogSourceName;

            clsCryptography.AddEncryptionKeyForTheSystem(clsGlobalSettings.EncryptionKeyName, out clsGlobalSettings.EncryptionKey);

            if (!clsConfigurationManager.EncryptSectionInAppConfigFile(ConfigurationUserLevel.None, "connectionStrings", clsConfigurationManager.enProtectionProvider.DPAPI_DataProtectionConfigurationProvider))
            {
                MessageBox.Show("Failed To Encrypt Configuration Data!", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                EventLog.WriteEntry(clsLogManager.EventLogSourceName, "Failed To Encrypt Configuration Data!" , EventLogEntryType.Error);
            }

            Application.Run(new frmLoginScreen());  
        }
    }
}