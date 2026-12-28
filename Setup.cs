using System;
using System.IO;
using System.Windows.Forms;
using System.Diagnostics;
using System.Reflection;
using System.Linq;
class Setup {
    static bool Owned(string file){
        var info=FileVersionInfo.GetVersionInfo(file);
        return info.ProductName=="Raptor ToolBox" && info.CompanyName=="RaptorZenith";
    }
    static int Run(string action,string dir){
        string target=Path.Combine(dir,"Raptor-ToolBox.exe"),backup=target+".previous";
        if(File.Exists(target)&&!Owned(target))return 3;
        if(File.Exists(target))using(var check=new FileStream(target,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){}
        if(File.Exists(backup)&&!Owned(backup))return 3;
        if(action=="--uninstall"){
            File.Delete(target);File.Delete(backup);return 0;
        }
        if(action=="--rollback"){
            if(!File.Exists(backup))return 3;
            if(File.Exists(target))File.Replace(backup,target,null);else File.Move(backup,target);
            return 0;
        }
        if(action!="--install"&&action!="--repair")return 2;
        Directory.CreateDirectory(dir);
        string temp=Path.Combine(dir,Guid.NewGuid()+".tmp");
        try{
            using(var src=Assembly.GetExecutingAssembly().GetManifestResourceStream("payload"))
            using(var dst=new FileStream(temp,FileMode.CreateNew,FileAccess.Write))src.CopyTo(dst);
            if(!Owned(temp))return 3;
            if(File.Exists(target))File.Replace(temp,target,action=="--repair"?null:backup);
            else File.Move(temp,target);
            return 0;
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }
    [STAThread]static int Main(string[] args){
        bool gui=args.Length==0;
        string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Raptor-ToolBox");
        try{
            if(gui){
                using(var dialog=new FolderBrowserDialog{Description="Choisis le dossier parent. ToolBox sera installé dans Raptor-ToolBox.",SelectedPath=Path.GetDirectoryName(folder)}){
                    if(dialog.ShowDialog()!=DialogResult.OK)return 2;
                    folder=Path.Combine(dialog.SelectedPath,"Raptor-ToolBox");
                }
            }else if(args.Length>2)return 2;
            else if(args.Length==2)folder=Path.GetFullPath(args[1]);
            int code=Run(gui?"--install":args[0],folder);
            if(gui)MessageBox.Show(code==0?"Installation terminée dans "+folder:"Fichier existant non reconnu.","Raptor ToolBox");
            return code;
        }catch(Exception){
            if(gui)MessageBox.Show("Ferme ToolBox et vérifie les droits du dossier.","Raptor ToolBox");
            return 1;
        }
    }
}

