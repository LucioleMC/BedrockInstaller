using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Windows;
using Microsoft.Win32;
using System.Xml.Linq;
using System.Threading.Tasks;
using System.Diagnostics;

namespace BedrockLauncher
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        /* ==============================
             Import Appx / MSIX
           ============================== */

        private async void BtnImportAppx_Click(object sender, RoutedEventArgs e)
        {
            var ofd = new OpenFileDialog();
            ofd.Filter = "Packages Appx/MSIX|*.appx;*.msix;*.appxbundle;*.msixbundle";

            if (ofd.ShowDialog() != true)
                return;

            string file = ofd.FileName;

            var meta = await Task.Run(() => ReadAppxMetadata(file));

            if (meta == null)
            {
                MessageBox.Show("Impossible to read the manifest of the package.");
                return;
            }

            // Affichage simple
            TxtVersionInfo.Text =
                $"Package : {Path.GetFileName(file)}\n" +
                $"Identity : {meta.IdentityName}\n" +
                $"Version : {meta.Version}\n" +
                $"Architecture : {meta.Arch}\n" +
                $"Publisher : {meta.Publisher}";

            // Demander l’installation
            var install = MessageBox.Show(
                "Install this version via PowerShell ?",
                "Installing",
                MessageBoxButton.YesNo
            );

            if (install == MessageBoxResult.Yes)
            {
                InstallAppxViaPowerShell(file);
            }
        }

        /* ==============================
         Lecture du manifest Appx/MSIX
           ============================== */

        private class AppxMetadata
        {
            public string IdentityName;
            public string Version;
            public string Arch;
            public string Publisher;
        }

        private AppxMetadata ReadAppxMetadata(string path)
        {
            try
            {
                string tmp = Path.Combine(Path.GetTempPath(), "BedrockAppx_" + Guid.NewGuid());
                Directory.CreateDirectory(tmp);

                string tmpfile = Path.Combine(tmp, Path.GetFileName(path));
                File.Copy(path, tmpfile, true);

                // Essayer d'extraire (les .appx et .msix sont des zip)
                try { ZipFile.ExtractToDirectory(tmpfile, tmp); } catch { }

                string manifest = Directory.GetFiles(tmp, "AppxManifest.xml", SearchOption.AllDirectories)
                                           .FirstOrDefault();

                if (manifest == null)
                    return null;

                var x = XDocument.Load(manifest);
                XNamespace ns = x.Root.Name.Namespace;

                var id = x.Descendants(ns + "Identity").FirstOrDefault();
                if (id == null)
                    return null;

                return new AppxMetadata()
                {
                    IdentityName = id.Attribute("Name")?.Value,
                    Version = id.Attribute("Version")?.Value,
                    Arch = id.Attribute("ProcessorArchitecture")?.Value,
                    Publisher = id.Attribute("Publisher")?.Value
                };
            }
            catch
            {
                return null;
            }
        }

        /* ==============================
                Installation PowerShell
           ============================== */

        private void InstallAppxViaPowerShell(string file)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = $"-NoExit -Command \"Add-AppxPackage -Path '{file}' -ForceUpdateFromAnyVersion\"",
                    UseShellExecute = true,
                };

                Process.Start(psi);
            }
            catch (Exception ex)
            {
                MessageBox.Show("PowerShell Error : " + ex.Message);
            }
        }
    }
}

