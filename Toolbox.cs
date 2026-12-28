using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Net;
using System.Threading.Tasks;
using System.Collections.Generic;

partial class Toolbox : Form {
    static readonly string home=Application.StartupPath;
    static readonly string library=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RaptorToolBox","tools.txt");
    readonly List<string> custom=new List<string>();
    readonly Panel list=new Panel {AutoScroll=true};
    readonly TextBox search=new TextBox();
    
    static Color C(string hex){return ColorTranslator.FromHtml("#"+hex);}
    static Control Put(Control p,Control c,string title,int x,int y,int w,int h){
        c.SetBounds(x,y,w,h); c.Text=title; p.Controls.Add(c); return c;
    }
    static void LabelAt(Control p,string title,int x,int y,int w,int size,string color,bool bold=false){
        Put(p,new Label{AutoEllipsis=true,ForeColor=C(color),Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular)},title,x,y,w,size*2+10);
    }
    static Button ActionAt(Control p,string caption,int x,int y,int width,EventHandler click,bool primary=false){
        var b=new Button{FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,BackColor=C(primary?"56E5CA":"29374B"),ForeColor=C(primary?"10151F":"FFFFFF")};
        b.FlatAppearance.BorderSize=0;
        b.Click+=click;
        Put(p,b,caption,x,y,width,38);
        return b;
    }
    Toolbox(bool test){
        Text="Raptor ToolBox  ·  "+VersionText; Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath); Font=new Font("Segoe UI",10); BackColor=C("10151F"); ForeColor=Color.White;
        ClientSize=new Size(810,650); FormBorderStyle=FormBorderStyle.FixedSingle; MaximizeBox=false; StartPosition=FormStartPosition.CenterScreen;
        LabelAt(this,"RAPTOR    /    TOOLBOX",30,22,430,19,"56E5CA",true);
        ActionAt(this,"Actualiser",505,22,110,delegate{RefreshList();});
        ActionAt(this,"+  Ajouter un outil",625,22,155,AddTool,true);
        LabelAt(this,"Rechercher",30,87,105,11,"B2C1D8");
        search.BackColor=C("1B2433"); search.ForeColor=Color.White; search.Font=new Font("Segoe UI",12);
        Put(this,search,"",140,84,640,32);
        Put(this,list,"",30,135,762,490);
        if(!test && File.Exists(library))custom.AddRange(File.ReadAllLines(library).Where(Valid));
        search.TextChanged+=delegate{RefreshList();};
        if(!test){
            Shown+=delegate{timer.Tick+=delegate{UpdateStates();};timer.Start();UpdateStates();};
            FormClosed+=delegate{timer.Dispose();};
        }
        RefreshList();
    }
    void Save(){
        Directory.CreateDirectory(Path.GetDirectoryName(library));
        var tmp=library+"."+Guid.NewGuid()+".tmp";
        File.WriteAllLines(tmp,custom);
        if(File.Exists(library))File.Replace(tmp,library,library+".bak");else File.Move(tmp,library);
    }
    void AddTool(object sender,EventArgs args){
        using(var d=new OpenFileDialog{Filter="Applications Windows|*.exe;*.cmd;*.bat;*.lnk"}){
            if(d.ShowDialog()!=DialogResult.OK)return;
            if(!custom.Contains(d.FileName,StringComparer.OrdinalIgnoreCase) && d.FileName!=Application.ExecutablePath){
                custom.Add(d.FileName); Save();
            }
            search.Clear(); RefreshList();
        }
    }
    static IEnumerable<string> Discover(){
        var parent=Path.GetDirectoryName(home);
        if(parent==null)yield break;
        string[] dirs;
        try{dirs=Directory.GetDirectories(parent);}catch(UnauthorizedAccessException){yield break;}
        foreach(var dir in dirs.OrderBy(x=>x)){
            if(dir==home)continue;
            var file=Path.Combine(dir,"Demarrer.cmd");
            if(File.Exists(file)){yield return file;continue;}
            string id=Path.GetFileName(dir);
            if(id=="DevNotes" || id=="Raptor-Portfolio"){
                file=Path.Combine(dir,"index.html");
                if(File.Exists(file))yield return file;
            }else if(id=="Raptor-Bot")yield return dir;
        }
    }
    void RefreshList(){
        list.SuspendLayout();
        rows.Clear();
        while(list.Controls.Count>0)list.Controls[0].Dispose();
        int y=0;
        var auto=Discover().ToArray();
        foreach(var file in auto.Concat(custom).Distinct(StringComparer.OrdinalIgnoreCase)){
            bool manual=!auto.Contains(file,StringComparer.OrdinalIgnoreCase);
            bool pending=Directory.Exists(file);
            var dir=pending?file:Path.GetDirectoryName(file);
            var id=Path.GetFileName(dir);
            var name=manual?Path.GetFileNameWithoutExtension(file):id.Replace('-',' ');
            if(name.IndexOf(search.Text.Trim(),StringComparison.CurrentCultureIgnoreCase)<0)continue;
            int port=manual?0:id=="Raptor-Monitor"?8787:id=="Raptor-Status"?8788:0;
            string detail=id=="Raptor-Bot" && !pending?"Discord · Test hors ligne si non configuré":pending?"En attente du lanceur Demarrer.cmd":id=="Smart-Folder"?"Classement des fichiers":port==8787?"Surveillance des services et alertes Discord":port==8788?"État des services · Lance Monitor au préalable":id=="Raptor-Luncher"?"Bibliothèque de jeux et d’applications":file;
            var t=new Tool{file=file,dir=dir,id=id,manual=manual,name=name,port=port,
                page=!manual&&(id=="DevNotes"||id=="Raptor-Portfolio"),
                script=manual?null:id=="Raptor-Luncher"?"Luncher.ps1":id=="Smart-Folder"?"SmartFolder.ps1":null};
            var row=Put(list,new Panel{BackColor=C("1B2433")},"",0,y,735,110);
            LabelAt(row,name,16,10,290,13,"FFFFFF",true);
            t.state=(Label)Put(row,new Label{ForeColor=C("B2C1D8")},"●  Vérification…",18,42,270,24);
            LabelAt(row,t.page?"Suivi de la fenêtre Edge · Stockage séparé":detail,18,74,485,9,"B2C1D8");
            if(manual)ActionAt(row,"Retirer",514,62,92,delegate{custom.Remove(file);Save();RefreshList();});
            if(t.page)ActionAt(row,"Navigateur",475,62,131,delegate{StartFile(file);});
            ActionAt(row,"Dossier",615,62,105,delegate{Process.Start(dir);});
            if(!pending){
                rows.Add(t);
                t.stop=ActionAt(row,"Arrêter",350,12,100,async delegate{await Execute(t,"stop");});
                t.restart=ActionAt(row,"Redémarrer",459,12,146,async delegate{await Execute(t,"restart");});
                t.open=ActionAt(row,"Ouvrir",615,12,105,async delegate{await Execute(t,"open");},true);
                t.stop.Enabled=t.restart.Enabled=false;
                t.open.Enabled=!busy.Contains(file);
            }
            y+=120;
        }
        if(y==0)LabelAt(list,"Aucun outil trouvé.",10,15,500,12,"B2C1D8");
        list.ResumeLayout();
        if(timer.Enabled)UpdateStates();
    }
    static void StartFile(string file){
        var info=new ProcessStartInfo(file){WorkingDirectory=Path.GetDirectoryName(file),UseShellExecute=true};
        if(Path.GetFileName(file)=="Demarrer.cmd" && new[]{"Raptor-Luncher","Smart-Folder","DevNotes"}.Contains(Path.GetFileName(info.WorkingDirectory)))info.WindowStyle=ProcessWindowStyle.Minimized;
        Process.Start(info);
    }
    static async Task<bool> Ready(string url,string title){
        var req=(HttpWebRequest)WebRequest.Create(url);
        req.Proxy=null; req.AllowAutoRedirect=false;
        using(var timeout=new System.Threading.CancellationTokenSource(4000))
        using(timeout.Token.Register(req.Abort)){
            try{
                using(var response=await req.GetResponseAsync())
                using(var reader=new StreamReader(response.GetResponseStream())){
                    if(!(await reader.ReadToEndAsync()).Contains("<title>"+title))throw new IOException("Port déjà occupé par une autre application.");
                    return true;
                }
            }catch(WebException e){
                if(e.Status==WebExceptionStatus.ConnectFailure)return false;
                throw;
            }
        }
    }
    [STAThread] static int Main(string[] args){
        if(args.Length>0 && args[0]!="--test")return args.Length==1?Cli(args[0]):2;
        Application.EnableVisualStyles();
        Application.ThreadException+=(s,e)=>MessageBox.Show(e.Exception.Message,"Raptor ToolBox");
        bool test=args.Contains("--test");
        using(var app=new Toolbox(test)){
            if(!test)Application.Run(app);
            else{
                if(app.rows.Count!=Discover().Count(File.Exists))return 1;
                app.search.Text="Raptor Monitor";
                if(app.rows.Count!=Discover().Count(f=>Path.GetFileName(Path.GetDirectoryName(f)).Replace('-',' ').IndexOf("Raptor Monitor",StringComparison.OrdinalIgnoreCase)>=0))return 2;
            }
        }
        return 0;
    }
}






