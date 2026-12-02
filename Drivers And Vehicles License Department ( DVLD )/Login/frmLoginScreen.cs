using System;
using System.Windows.Forms;
using DVLDBusinessLayer;
using Utility_Library;
using Microsoft.Win32;

namespace DVLDPresentationLayer
{
    public partial class frmLoginScreen : Form
    {
        private static readonly string _RegistryEntrySubKey = "DVLD";
        private static readonly string _UsernameRegistryValueName = "Username";
        private static readonly string _UsernameIVRegistryValueName = "Username IV";
        private static readonly string _PasswordRegistryValueName = "Password";

        private string _SavedUsername;
        private string _SavedUsernameIV;
        private string _SavedPassword;

        private bool _HasSavedInfo = false;
        string _OldUserName;

        public frmLoginScreen()
        {
            InitializeComponent();
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private bool _ValidateTextBoxes()
        {
            if (txtUserName.Text.Trim() == "" && txtPassword.Text.Trim() == "")
            {
                MessageBox.Show("UserName And Password cannot be empty!", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            if (txtUserName.Text.Trim() == "")
            {
                MessageBox.Show("UserName cannot be empty!", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            if (txtPassword.Text.Trim() == "")
            {
                MessageBox.Show("Password cannot be empty!", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            return true;
        }

        private bool _ValidateLoginPassword(string UserPassword, string InsertedPassword, byte[] Salt)
        {
            if (_SavedUsername != null)
                if (InsertedPassword == UserPassword)
                    return true;

            return (clsCryptography.HashWithSaltPassword(InsertedPassword, ref Salt) == UserPassword);
        }

        private bool _SaveLoginInfoToRegistry(string Username, string UsernameIV, string Password)
        {
            if (chbRememberMe.Checked && _SavedUsername != null)
                return true;

            else if (chbRememberMe.Checked)
            {
                if (_SavedUsername == null)
                    _SavedUsername = txtUserName.Text;

                return (clsLogManager.SaveValueInWindowsRegistry(clsLogManager.enRegistryKey.Current_User, _RegistryEntrySubKey, _UsernameRegistryValueName, Username, RegistryValueKind.String)
                     && clsLogManager.SaveValueInWindowsRegistry(clsLogManager.enRegistryKey.Current_User, _RegistryEntrySubKey, _UsernameIVRegistryValueName, UsernameIV, RegistryValueKind.String)
                     && clsLogManager.SaveValueInWindowsRegistry(clsLogManager.enRegistryKey.Current_User, _RegistryEntrySubKey, _PasswordRegistryValueName, Password, RegistryValueKind.String));
            }

            else
                return _DeleteSavedLoginCredentials();
        }

        private bool LoadLoginDataFromRegistry()
        {
            _SavedUsername = clsLogManager.GetValueFromWindowsRegistry(clsLogManager.enRegistryKey.Current_User, _RegistryEntrySubKey, _UsernameRegistryValueName, null) as string;

            if (_SavedUsername != null)
            {
                _SavedPassword = clsLogManager.GetValueFromWindowsRegistry(clsLogManager.enRegistryKey.Current_User, _RegistryEntrySubKey, _PasswordRegistryValueName, null) as string;
                _SavedUsernameIV = clsLogManager.GetValueFromWindowsRegistry(clsLogManager.enRegistryKey.Current_User, _RegistryEntrySubKey, _UsernameIVRegistryValueName, null) as string;
                _SavedUsername = clsCryptography.DecryptString(clsGlobalSettings.EncryptionKey, _SavedUsername, _SavedUsernameIV);

                return true;
            }

            else
                return false;
        }

        private bool _DeleteSavedLoginCredentials()
        {
            return (clsLogManager.DeleteSubKeyFromWindowsRegistry(RegistryHive.CurrentUser, _RegistryEntrySubKey));
        }

        internal void UpdateSavedUserInfo()
        {
            if (_HasSavedInfo)
            {
                if (clsUser.GetLoginInfo(clsGlobalSettings.CurrentUserID, ref _SavedUsername, ref _SavedUsernameIV, ref _SavedPassword))
                {
                    _SaveLoginInfoToRegistry(_SavedUsername, _SavedPassword, _SavedUsernameIV);

                    txtUserName.Text = clsCryptography.DecryptString(clsGlobalSettings.EncryptionKey, _SavedUsername, _SavedUsernameIV);
                    txtPassword.Text = _SavedPassword;
                    _OldUserName = txtUserName.Text;
                }
            }
        }

        private void _Login(int UserID, string Username, string UsernameIV, string UserPassword, sbyte UserPermissions)
        {
            _SaveLoginInfoToRegistry(Username, UsernameIV, UserPassword);

            frmMainScreen frmMain = new frmMainScreen(this);
            clsGlobalSettings.CurrentUserID = UserID;
            clsGlobalSettings.CurrentUsername = clsCryptography.DecryptString(clsGlobalSettings.EncryptionKey, Username, UsernameIV);
            clsGlobalSettings.CurrentUserPermissions = UserPermissions;
            _OldUserName = clsGlobalSettings.CurrentUsername;

            frmMain.Show();
            this.Hide();

            if (!chbRememberMe.Checked)
            {
                txtUserName.Text = "";
                txtPassword.Text = "";
            }
            else
            {
                txtPassword.Text = UserPassword;
                _HasSavedInfo = true;
            }
        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
            if (!_ValidateTextBoxes())
                return;

            int UserID = -1;
            string Username = "";
            string UsernameIV = "";
            string UserPassword = "";
            bool IsActive = false;
            byte[] Salt = null;
            sbyte UserPermissions = 0;

            if (clsUser.GetLoginInfo(clsCryptography.HashUsernameForLookUp(txtUserName.Text.Trim()), ref UserID, ref Username, ref UsernameIV, ref UserPassword, ref Salt, ref IsActive, ref UserPermissions))
            {
                if (_ValidateLoginPassword(UserPassword, txtPassword.Text.Trim(), Salt))
                {
                    if (IsActive)
                    {
                        _Login(UserID, Username, UsernameIV, UserPassword, UserPermissions);
                    }

                    else
                        MessageBox.Show("User is not active! , contact your admin.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                else
                    MessageBox.Show("Invalid Password!", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            else
                MessageBox.Show("Invalid UserName!", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private void frmLoginScreen_Load(object sender, EventArgs e)
        {
            if (LoadLoginDataFromRegistry())
            {
                txtUserName.Text = _SavedUsername;
                txtPassword.Text = _SavedPassword;
                _OldUserName = _SavedUsername;

                chbRememberMe.Checked = true;
            }
        }

        private void chbRememberMe_CheckedChanged(object sender, EventArgs e)
        {
            _HasSavedInfo = chbRememberMe.Checked;
        }

        private void frmLoginScreen_Shown(object sender, EventArgs e)
        {
            if (!_HasSavedInfo)
                txtUserName.Focus();
        }
    }
}
