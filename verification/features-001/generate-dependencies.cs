using System; using System.IO; using System.Linq; using System.Collections.Generic; using System.Diagnostics; using System.Runtime.InteropServices; using System.Runtime.InteropServices.ComTypes; using System.Threading;
using SolidWorks.Interop.sldworks;
class P{
 [DllImport("ole32.dll")] static extern int CreateBindCtx(int r,out IBindCtx c);
 static string R=@"C:\work\scratchpad\openswx-feat\"; static SldWorks sw; static StreamWriter o,j; static ModelDoc2 d;
 static object Running(string name){IBindCtx c;CreateBindCtx(0,out c);IRunningObjectTable t;c.GetRunningObjectTable(out t);IEnumMoniker e;t.EnumRunning(out e);var a=new IMoniker[1];
  while(e.Next(1,a,IntPtr.Zero)==0){string n;a[0].GetDisplayName(c,null,out n);if(n==name){object x;t.GetObject(a[0],out x);return x;}}return null;}
 static void L(string s){o.WriteLine(s);o.Flush();}
 static Feature F(string n){var f=(Feature)d.FirstFeature();while(f!=null){if(f.Name==n)return f;f=(Feature)f.GetNextFeature();}throw new Exception("no feature "+n);}
 static Feature Box(string n,int i){d.ClearSelection2(true);
  var f=(Feature)d.FirstFeature();while(f.GetTypeName2()!="RefPlane")f=(Feature)f.GetNextFeature();
  f.Select2(false,0);d.SketchManager.InsertSketch(true);d.SketchManager.AddToDB=true;d.SketchManager.CreateCornerRectangle(i*.03,0,0,i*.03+.01+i*.001,.012,0);d.SketchManager.AddToDB=false;
  var x=(Feature)d.FeatureManager.FeatureExtrusion3(true,false,false,0,0,.005+i*.001,0,false,false,false,false,0,0,false,false,false,false,true,false,true,0,0,false);
  if(x==null)throw new Exception("extrusion "+n);x.Name=n;var s=(Feature)x.GetFirstSubFeature();if(s!=null)s.Name="Skizze_"+n;return x;}
 static void Sup(string n,bool s,params string[] c){bool r=c.Length==0?F(n).SetSuppression2(s?0:1,1,null):F(n).SetSuppression2(s?0:1,3,c);L("  suppress "+n+" "+s+" "+string.Join("+",c)+" -> "+r);}
 static void Save(string v){d.ForceRebuild3(false);int e=0,w=0;string p=R+v+".SLDPRT";bool ok=d.Extension.SaveAs(p,0,3,null,ref e,ref w);
  L("save "+v+" "+ok+" "+e+" "+w);var cs=(string[])d.GetConfigurationNames();var act=((Configuration)d.GetActiveConfiguration()).Name;
  j.WriteLine("FILE\t"+v+"\t"+act+"\t"+string.Join("|",cs));
  for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature()){W(f,cs,0);var s=(Feature)f.GetFirstSubFeature();while(s!=null){W(s,cs,1);s=(Feature)s.GetNextSubFeature();}}j.Flush();}
 static void W(Feature f,string[] cs,int l){string q="";foreach(var c in cs){var r=f.IsSuppressed2(3,new[]{c}) as bool[];q+=r==null?"?":r[0]?"1":"0";}
  j.WriteLine("F\t"+l+"\t"+f.GetID()+"\t"+f.Name+"\t"+f.GetTypeName2()+"\t"+q+"\t"+(f.IsRolledBack()?1:0));}
 static void Fresh(){if(d!=null)sw.CloseDoc(d.GetTitle());d=(ModelDoc2)sw.NewDocument(sw.GetUserPreferenceStringValue(8),0,0,0);if(d==null)throw new Exception("no part");int i=0;foreach(var n in "ABCDE")Box("F_"+n,i++);}
 static void Conf(string n){var c=d.AddConfiguration3(n,"","",0);L("  config "+n+" "+(c!=null));}
 static void Do(string v,Action a){try{L(v);Fresh();a();Save(v);}catch(Exception x){L("error "+v+" "+x);}}
 [STAThread] static void Main(){o=new StreamWriter(R+"out.txt");j=new StreamWriter(R+"truth.tsv");Process own=null;
  try{own=Process.Start(@"C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS 2025\SOLIDWORKS\SLDWORKS.exe");File.WriteAllText(R+"pid.txt",own.Id.ToString());
   for(int i=0;i<90&&sw==null&&!own.HasExited;i++){Thread.Sleep(2000);sw=(SldWorks)Running("SolidWorks_PID_"+own.Id);}
   if(sw==null)throw new Exception("no own SolidWorks process");
   for(int i=0;i<60&&!sw.StartupProcessCompleted;i++)Thread.Sleep(1000);
   if(sw.GetProcessID()!=own.Id)throw new Exception("foreign process");
   L("revision "+sw.RevisionNumber()+" template "+sw.GetUserPreferenceStringValue(8));
   Action child=()=>{d.ClearSelection2(true);L("  face "+d.Extension.SelectByID2("","FACE",.035,.006,.006,false,0,null,0));
     d.SketchManager.InsertSketch(true);d.SketchManager.AddToDB=true;d.SketchManager.CreateCircleByRadius(.005,.006,0,.002);d.SketchManager.AddToDB=false;
     var x=(Feature)d.FeatureManager.FeatureExtrusion3(true,false,false,0,0,.004,0,false,false,false,false,0,0,false,false,false,false,true,false,true,0,0,false);if(x==null)throw new Exception("child");x.Name="F_G";};
   Do("w0-child",()=>child());
   Do("w1-parent-suppressed",()=>{child();Sup("F_B",true);});
   Do("w2-folder-suppressed",()=>{d.ClearSelection2(true);F("F_B").Select2(false,0);F("F_C").Select2(true,0);var f=(Feature)d.FeatureManager.InsertFeatureTreeFolder2(2);f.Name="Ordner_BC";Sup("Ordner_BC",true);});
   Do("w3-inactive-parent",()=>{child();var c=((Configuration)d.GetActiveConfiguration()).Name;Conf("K2");d.ShowConfiguration2(c);Sup("F_B",true,"K2");});
   foreach(var v in new[]{"v5-rollback-after-c","v8-three-configs","w3-inactive-parent"}){try{sw.CloseAllDocuments(true);int e=0,w=0;d=sw.OpenDoc6(R+v+".SLDPRT",1,3,"",ref e,ref w);
     j.WriteLine("FILE\treopen "+v+"\t"+((Configuration)d.GetActiveConfiguration()).Name+"\t"+string.Join("|",(string[])d.GetConfigurationNames()));
     var cs=(string[])d.GetConfigurationNames();for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())W(f,cs,0);j.Flush();L("reopen "+v+" "+e+" "+w);d=null;}catch(Exception x){L("error reopen "+x);}}
  }catch(Exception x){L("fatal "+x);}
  try{if(sw!=null){sw.CloseAllDocuments(true);sw.ExitApp();}}catch(Exception){}o.Close();j.Close();File.WriteAllText(R+"done.txt","ok");}}
