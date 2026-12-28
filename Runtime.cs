using System;
using System.IO;
using System.Linq;
using System.Management;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class Toolbox {
    class Instance {
        public int pid;
        public long born;

        public Process Open(){
            Process p=null;
            try{
                p=Process.GetProcessById(pid);
                var handle=p.Handle;
                if(p.StartTime.Ticks==born && !p.HasExited)return p;
            }catch{}
            if(p!=null)p.Dispose();
            return null;
        }
    }
    class Tool {
        public string file,dir,id,name,script;
        public bool page,manual;
        public int port;
        public Label state;
        public Button open,stop,restart;
        public string Url {get{return "http://127.0.0.1:"+port+"/";}}
        public string Profile {get{return Path.Combine(Path.GetDirectoryName(library),"Windows",id);}}
        public string Index {get{return Path.Combine(dir,"index.html");}}
        public bool Supported {get{return page||script!=null||port!=0||(!manual&&id=="Raptor-Bot")||file.EndsWith(".exe",StringComparison.OrdinalIgnoreCase);}}
        public List<Instance> active=new List<Instance>();
        public bool external;
    }
    readonly List<Tool> rows=new List<Tool>();
    readonly HashSet<string> busy=new HashSet<string>();
    readonly Timer timer=new Timer{Interval=3000};
    bool scanning;
    static readonly string edge=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),@"Microsoft\Edge\Application\msedge.exe");
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr hwnd,int cmd);
    [DllImport("iphlpapi.dll")] static extern uint GetExtendedTcpTable(IntPtr buf,ref int length,bool sort,int family,int type,int reserved);
    static int Listener(int port){
        int n=0;
        GetExtendedTcpTable(IntPtr.Zero,ref n,false,2,3,0);
        if(n<4)return 0;
        var ptr=Marshal.AllocHGlobal(n);
        try{
            if(GetExtendedTcpTable(ptr,ref n,false,2,3,0)!=0)return 0;
            for(int i=0;i<Marshal.ReadInt32(ptr);i++){
                int pos=4+i*24;
                if(Marshal.ReadInt32(ptr,pos+4)==0x0100007f && Marshal.ReadByte(ptr,pos+8)*256+Marshal.ReadByte(ptr,pos+9)==port)
                    return Marshal.ReadInt32(ptr,pos+20);
            }
            return 0;
        }finally{Marshal.FreeHGlobal(ptr);}
    }
    static bool Has(string text,string value){return text.IndexOf(value,StringComparison.OrdinalIgnoreCase)>=0;}
    static Dictionary<string,List<Instance>> Scan(Tool[] tools){
        var result=tools.ToDictionary(t=>t.file,t=>new List<Instance>());
        int session,self;
        using(var current=Process.GetCurrentProcess()){session=current.SessionId;self=current.Id;}
        string filter="Name='powershell.exe' OR Name='node.exe' OR Name='msedge.exe'";
        if(tools.Any(t=>t.manual))filter="ExecutablePath IS NOT NULL";
        using(var query=new ManagementObjectSearcher("SELECT ProcessId,ParentProcessId,Name,CommandLine,ExecutablePath,CreationDate FROM Win32_Process WHERE SessionId="+session+" AND ("+filter+")"))
        using(var data=query.Get()){
            foreach(ManagementObject obj in data)using(obj){
                string args=(string)obj["CommandLine"]??"",exe=(string)obj["Name"],path=(string)obj["ExecutablePath"];
                int pid=Convert.ToInt32(obj["ProcessId"]);
                foreach(var t in tools){
                    bool match=false;
                    if(t.manual)match=pid!=self && string.Equals(t.file,path,StringComparison.OrdinalIgnoreCase);
                    else if(t.page)match=exe=="msedge.exe" && (Has(args,t.Profile+"\"") || Has(args,t.Profile+" ")) && Has(args,"--app=") && !Has(args,"--type=");
                    else if(t.script!=null)match=exe=="powershell.exe" && Has(args,"-File ") && Has(args,"\""+Path.Combine(t.dir,t.script)+"\"");
                    else if(t.port!=0)match=exe=="node.exe" && Has(args,"server.mjs") && Listener(t.port)==pid;
                    else if(t.id=="Raptor-Bot" && exe=="node.exe"){
                        match=Has(args,"\""+Path.Combine(t.dir,@"src\cli.js")+"\"") && !Has(args,"--check-health");
                        if(args.TrimEnd().EndsWith(@" src\cli.js",StringComparison.OrdinalIgnoreCase)){
                            try{
                                using(var parent=new ManagementObject("Win32_Process.Handle='"+obj["ParentProcessId"]+"'")){
                                    match=string.Equals((string)parent["Name"],"cmd.exe",StringComparison.OrdinalIgnoreCase) && Has((string)parent["CommandLine"]??"",t.file) &&
                                        ManagementDateTimeConverter.ToDateTime((string)parent["CreationDate"])<=ManagementDateTimeConverter.ToDateTime((string)obj["CreationDate"]);
                                }
                            }catch(ManagementException){}
                        }
                    }
                    if(!match)continue;
                    try{
                        using(var p=Process.GetProcessById(pid)){
                            var born=p.StartTime;
                            if(Math.Abs((born-ManagementDateTimeConverter.ToDateTime((string)obj["CreationDate"])).TotalMilliseconds)>2)continue;
                            if(t.page && p.MainWindowHandle==IntPtr.Zero)continue;
                            result[t.file].Add(new Instance{pid=pid,born=born.Ticks});
                        }
                    }catch(ArgumentException){}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
                }
            }
        }
        return result;
    }
    static async Task Inspect(Tool[] tools,HashSet<string> skip=null){
        var found=await Task.Run(()=>Scan(tools));
        foreach(var t in tools){
            var hits=found[t.file];
            bool external=false;
            if(t.port!=0){
                int owner=Listener(t.port);
                hits.RemoveAll(p=>p.pid!=owner);
                if(owner!=0){
                    try{
                        if(!await Ready(t.Url,t.name)||Listener(t.port)!=owner)hits.Clear();
                    }catch{hits.Clear();}
                    external=hits.Count==0;
                }
            }
            if(skip==null || !skip.Contains(t.file)){t.active=hits;t.external=external;}
        }
    }
    void PaintState(Tool t,string error=null){
        if(t.state.IsDisposed)return;
        bool wait=busy.Contains(t.file),live=t.active.Count>0;
        string label=wait?"En cours…":error!=null?error:t.external?"Port occupé":!t.Supported?"Non suivi":live?"En exécution"+(t.active.Count>1?" × "+t.active.Count:""):t.page?"Fenêtre fermée":"Arrêté";
        t.state.Text="●  "+label;
        t.state.ForeColor=C(wait||error!=null||t.external?"FFC879":live?"56E5CA":"AABAD0");
        t.open.Enabled=!wait&&!t.external&&(error==null||!t.Supported);
        t.open.Text=live && t.port==0?"Afficher":"Ouvrir";
        t.stop.Enabled=t.restart.Enabled=live&&!wait&&error==null;
    }
    async void UpdateStates(){
        if(scanning||IsDisposed)return;
        scanning=true;
        var snapshot=rows.Where(t=>!busy.Contains(t.file)).ToArray();
        try{await Inspect(snapshot,busy);foreach(var t in snapshot)PaintState(t);}
        catch(Exception){foreach(var t in snapshot)PaintState(t,"État inconnu");}
        finally{scanning=false;}
    }
    static void Launch(Tool t){
        if(t.page){
            if(!File.Exists(edge))throw new IOException("Edge est requis pour la fenêtre dédiée. Utilise Navigateur pour ouvrir la page habituelle.");
            if(!File.Exists(t.Index))throw new IOException("Page introuvable.");
            Process.Start(edge,"--no-first-run --disable-background-mode --user-data-dir=\""+t.Profile+"\" --app=\""+new Uri(t.Index).AbsoluteUri+"\"");
        }else if(t.port!=0){
            var info=new ProcessStartInfo("node.exe","\""+Path.Combine(t.dir,"server.mjs")+"\""){WorkingDirectory=t.dir,UseShellExecute=false,CreateNoWindow=true};
            info.EnvironmentVariables["PORT"]=t.port.ToString();
            Process.Start(info);
        }else StartFile(t.file);
    }
    static async Task StopInstances(Tool t){
        foreach(var hit in t.active){
            using(var p=hit.Open()){
                if(p==null)continue;
                if(t.port!=0 || t.id=="Raptor-Bot"&&!t.manual){
                    if(t.port!=0 && (Listener(t.port)!=p.Id || !await Ready(t.Url,t.name)))throw new IOException("Le service a changé. Actualise la liste.");
                    if(!p.HasExited)p.Kill();
                }else{
                    if(t.page && !Has(p.MainWindowTitle,t.id=="DevNotes"?"DevNotes":"RAPTOR"))throw new IOException("Fenêtre non reconnue. Ferme-la manuellement.");
                    for(int i=0;i<40 && p.MainWindowHandle==IntPtr.Zero;i++){await Task.Delay(200);p.Refresh();if(p.HasExited)break;}
                    if(p.HasExited)continue;
                    if(!p.CloseMainWindow())throw new IOException("Fermeture refusée. Vérifie la fenêtre de l’outil.");
                }
                if(!await Task.Run(()=>p.WaitForExit(5500)))throw new IOException("Fermeture en attente. Vérifie les documents ouverts avant de relancer.");
            }
        }
    }
    async Task Execute(Tool t,string action){
        if(!busy.Add(t.file))return;
        PaintState(t);
        try{
            if(!t.Supported){StartFile(t.file);return;}
            await Inspect(new[]{t});
            if(t.external)throw new IOException("Port déjà occupé. Aucune action effectuée.");
            if(action!="open"){
                if(t.active.Count==0)return;
                if(t.active.Count>1 && MessageBox.Show(this,"Fermer les "+t.active.Count+" fenêtres de "+t.name+" ?",Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
                if(t.port==8787 && Listener(8788)!=0 && MessageBox.Show(this,"Status dépend de Monitor. Les mesures seront interrompues. Continuer ?",Text,MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
                await StopInstances(t);
                if(action=="stop")return;
                await Inspect(new[]{t});
                if(t.active.Count>0||t.external)throw new IOException("Une instance est encore active.");
            }
            if(t.active.Count>0){
                if(t.port!=0)Process.Start(t.Url);
                else using(var p=t.active[0].Open()){
                    if(p!=null){ShowWindowAsync(p.MainWindowHandle,9);SetForegroundWindow(p.MainWindowHandle);}
                }
                return;
            }
            if(action=="open" && t.port==8788 && !await Ready("http://127.0.0.1:8787/","Raptor Monitor"))throw new IOException("Ouvre Monitor avant Status.");
            Launch(t);
            if(t.port!=0){
                for(int i=0;i<35;i++){
                    await Task.Delay(300);
                    if(Listener(t.port)!=0 && await Ready(t.Url,t.name)){if(action=="open")Process.Start(t.Url);return;}
                }
                throw new IOException("Le service ne répond pas. Vérifie Node.js et le lanceur.");
            }
            if(t.script!=null || t.page){
                for(int i=0;i<15;i++){
                    await Task.Delay(450);
                    await Inspect(new[]{t});
                    if(t.active.Count>0)using(var p=t.active[0].Open()){
                        if(p!=null && p.MainWindowHandle!=IntPtr.Zero)return;
                    }
                }
            }else await Task.Delay(1400);
        }catch(Exception e){MessageBox.Show(this,e.Message,Text);}
        finally{busy.Remove(t.file);UpdateStates();}
    }
}



