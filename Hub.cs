using System;
using System.IO;
using System.Reflection;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;
partial class Toolbox {
    static string VersionText { get {return Application.ProductVersion;} }
    static string Manifest(){
        using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("raptor.json")))return reader.ReadToEnd();
    }
    static int Cli(string arg){
        try{
            Console.SetOut(new StreamWriter(Console.OpenStandardOutput(),new System.Text.UTF8Encoding(false)){AutoFlush=true});
            switch(arg){
                case "--version":Console.WriteLine(VersionText);break;
                case "--raptor-info":Console.WriteLine(Manifest());break;
                case "--check-health":
                    if(!Environment.Is64BitProcess || !Manifest().Contains("\"version\": \""+VersionText+"\"") ||
                        (File.Exists(library)&&File.ReadAllLines(library).Any(x=>!Valid(x))))return 1;
                    Console.WriteLine("OK");break;
                case "--open-data-folder":
                    Directory.CreateDirectory(Path.GetDirectoryName(library));
                    Process.Start(Path.GetDirectoryName(library));break;
                case "--help":Console.WriteLine("--version --raptor-info --check-health --open-data-folder --help");break;
                default:return 2;
            }
            return 0;
        }catch{return 1;}
    }
    static bool Valid(string path){
        try{return !String.IsNullOrWhiteSpace(path) && Path.IsPathRooted(path) && Path.GetFullPath(path)==path &&
            new[]{".exe",".cmd",".bat",".lnk"}.Contains(Path.GetExtension(path),StringComparer.OrdinalIgnoreCase);}
        catch{return false;}
    }
}


