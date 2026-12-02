using System;
using System.Windows.Forms;
using System.Diagnostics;
using Utility_Library;
using Microsoft.Win32;
using System.Security.Principal;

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
                return;

            else
                clsLogManager.EventLogSourceName = clsGlobalSettings.EventLogSourceName;

            clsCryptography.AddEncryptionKeyForTheSystem(clsGlobalSettings.EncryptionKeyName, out clsGlobalSettings.EncryptionKey);

            Application.Run(new frmLoginScreen());  
        }
    }
}
