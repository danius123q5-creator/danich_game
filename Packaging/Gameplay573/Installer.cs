using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Windows.Forms;

static class Installer
{
    const string Version="5.7.3.3";
    const string Prefix="Engineer Defense "+Version+"/";
    [STAThread]
    static int Main(string[] args)
    {
        bool test=args.Length==2 && args[0]=="--test-dir";
        if(args.Length!=0 && !test) return 2;
        try {
            string home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ZombieEngineer");
            string dest=Path.GetFullPath(test?args[1]:Path.Combine(home,Version));
            string root=dest.TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
            if(string.Equals(root,Path.GetPathRoot(root),StringComparison.OrdinalIgnoreCase)) throw new IOException("Invalid installation directory");
            Directory.CreateDirectory(dest);
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("game.zip"))
            using(var sha=SHA256.Create()) {
                string digest=BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");
                if(!digest.Equals("PACKAGE_SHA256",StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("ZIP checksum");
                stream.Position=0;
                using(var archive=new ZipArchive(stream,ZipArchiveMode.Read)) foreach(var entry in archive.Entries) {
                    string name=entry.FullName.Replace('\\','/');
                    if(!name.StartsWith(Prefix,StringComparison.Ordinal)) throw new InvalidDataException(name);
                    if(entry.Name=="") continue;
                    string path=Path.GetFullPath(Path.Combine(root,name.Substring(Prefix.Length)));
                    if(!path.StartsWith(root,StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException(name);
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
                    try {
                        entry.ExtractToFile(temp);
                        if(File.Exists(path)) File.Replace(temp,path,null);
                        else File.Move(temp,path);
                    } finally { if(File.Exists(temp)) File.Delete(temp); }
                }
            }
            if(test) return 0;
            string profileFile=Path.Combine(dest,"savepath.txt");
            if(!File.Exists(profileFile)) {
                string profile=Path.Combine(home,"UserData");
                var legacy=Path.Combine(Path.GetDirectoryName(home),"ZombieShooter");
                if(Directory.Exists(Path.Combine(legacy,"saves"))) profile=legacy;
                foreach(string dir in Directory.GetDirectories(home).OrderByDescending(Directory.GetLastWriteTimeUtc)) {
                    var file=Path.Combine(dir,"savepath.txt");
                    if(!File.Exists(file)) continue;
                    string saved=File.ReadAllText(file).Trim();
                    if(Path.IsPathRooted(saved) && Directory.Exists(saved)){profile=saved;break;}
                }
                Directory.CreateDirectory(profile);
                File.WriteAllText(profileFile,profile);
            }
            string exe=Path.Combine(dest,"Zombie Engineer.exe");
            var shellType=Type.GetTypeFromProgID("WScript.Shell");
            if(shellType!=null) {
                dynamic shell=Activator.CreateInstance(shellType);
                dynamic shortcut=shell.CreateShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"Engineer Defense.lnk"));
                shortcut.TargetPath=exe; shortcut.WorkingDirectory=dest; shortcut.Save();
            }
            Process.Start(new ProcessStartInfo(exe){WorkingDirectory=dest});
            return 0;
        } catch(Exception e) {
            if(!test) MessageBox.Show(e.Message,"Engineer Defense "+Version,MessageBoxButtons.OK,MessageBoxIcon.Error);
            return 1;
        }
    }
}
