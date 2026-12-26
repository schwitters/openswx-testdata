// SPDX-License-Identifier: MIT
// Copyright (c) 2026 openswx contributors
// Creates the files of this folder in a SolidWorks 2025 process of its own.
// Build with csc and SolidWorks.Interop.sldworks.dll; the folder must exist.
using System; using System.IO; using System.Linq; using System.Collections.Generic; using System.Diagnostics; using System.Globalization;
using System.Runtime.InteropServices; using System.Runtime.InteropServices.ComTypes; using System.Threading;
using SolidWorks.Interop.sldworks;
class P{
 [DllImport("ole32.dll")] static extern int CreateBindCtx(int r,out IBindCtx c);
 static string R=@"C:\work\scratchpad\mates\"; static SldWorks sw; static ModelDoc2 m; static List<string> planes; static StreamWriter o,j; static int slot;
 static object Running(string name){IBindCtx c;CreateBindCtx(0,out c);IRunningObjectTable t;c.GetRunningObjectTable(out t);IEnumMoniker e;t.EnumRunning(out e);var a=new IMoniker[1];
  while(e.Next(1,a,IntPtr.Zero)==0){string n;a[0].GetDisplayName(c,null,out n);if(n==name){object x;t.GetObject(a[0],out x);return x;}}return null;}
 static void L(string s){o.WriteLine(s);o.Flush();}
 static string N(double d){return d.ToString("R",CultureInfo.InvariantCulture);}
 static string A(object v){var d=v as double[];return d==null?"null":"["+string.Join(",",d.Select(N))+"]";}
 static string Q(string s){return "\""+s.Replace("\\","\\\\").Replace("\"","\\\"")+"\"";}
 static void New(int template){m=(ModelDoc2)sw.NewDocument(sw.GetUserPreferenceStringValue(template),0,0,0);planes=new List<string>();for(var f=(Feature)m.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())if(f.GetTypeName2()=="RefPlane")planes.Add(f.Name);}
 static void Sk(){m.ClearSelection2(true);m.Extension.SelectByID2(planes[0],"PLANE",0,0,0,false,0,null,0);m.SketchManager.InsertSketch(true);m.SketchManager.AddToDB=true;}
 static void Boss(double d){if(m.FeatureManager.FeatureExtrusion2(true,false,false,0,0,d,0,false,false,false,false,0,0,false,false,false,false,true,true,true,0,0,false)==null)throw new Exception("boss");}
 static void Save(string n){m.ForceRebuild3(false);if(m.SaveAs3(R+n,0,1)!=0)throw new Exception("save "+n);L("saved "+n);}
 static void Open(params string[] names){foreach(var f in names){int e=0,w=0;sw.OpenDoc6(R+f,f.EndsWith("PRT")?1:2,1,"",ref e,ref w);}}
 static Component2 Add(string file,double x,double y,double z){var a=(AssemblyDoc)m;var c=(Component2)a.AddComponent5(R+file,0,"",false,"",0,0,0);if(c==null)throw new Exception("add "+file);
  m.ClearSelection2(true);c.Select4(false,null,false);a.UnfixComponent();var u=(MathUtility)sw.GetMathUtility();c.Transform2=(MathTransform)u.CreateTransform(new[]{1.0,0,0,0,1,0,0,0,1,x,y,z,1,0,0,0});return c;}
 // face of a component: a direction, or the cylinder
 static Entity F(Component2 c,int axis,double sign){object info;var bs=(object[])c.GetBodies3(0,out info);foreach(Body2 b in bs)foreach(Face2 f in (object[])b.GetFaces()){var s=(Surface)f.GetSurface();if(axis<0){if(s.IsCylinder())return (Entity)f;continue;}
   if(s.IsPlane()){var n=(double[])f.Normal;if(n[axis]*sign>.99)return (Entity)f;}}throw new Exception("face");}
 static Feature Mate(string name,int type,Entity a,Entity b,int align=2,bool flip=false,double d=0,double max=0,double min=0,double ang=0,double amax=0,double amin=0,bool lockRotation=false){
  m.ClearSelection2(true);var sm=(SelectionMgr)m.SelectionManager;var sd=sm.CreateSelectData();sd.Mark=1;a.Select4(false,sd);b.Select4(true,sd);int e;
  var r=(object)((AssemblyDoc)m).AddMate5(type,align,flip,d,max,min,1,1,ang,amax,amin,false,lockRotation,0,out e);
  if(r==null){L("mate "+name+" failed "+e);return null;}var f=(Feature)r;f.Name=name;L("mate "+name+" "+e);return f;}
 static Component2 Block(){slot++;return Add("block.SLDPRT",.1*slot,.05,.03);}
 static void Suppress(Feature f){m.ClearSelection2(true);f.Select2(false,0);m.EditSuppress2();}
 static void Try(string n,Action a){try{a();}catch(Exception x){L("error "+n+" "+x.Message);}}
 static void Dump(string file,string configuration){
  for(var g=(Feature)m.FirstFeature();g!=null;g=(Feature)g.GetNextFeature()){if(g.GetTypeName2()!="MateGroup")continue;
   for(var f=(Feature)g.GetFirstSubFeature();f!=null;f=(Feature)f.GetNextSubFeature()){var s=f.GetSpecificFeature2() as Mate2;if(s==null)continue;
    var sup=(bool[])f.IsSuppressed2(1,null);var es=new List<string>();
    for(int i=0;i<s.GetMateEntityCount();i++){var e=(MateEntity2)s.MateEntity(i);if(e==null){es.Add("null");continue;}var rc=(Component2)e.ReferenceComponent;es.Add("{\"component\":"+Q(rc==null?"":rc.Name2)+",\"type\":"+e.ReferenceType2+",\"params\":"+A(e.EntityParams)+"}");}
    string val="null";try{var dd=(DisplayDimension)s.DisplayDimension2[0];if(dd!=null)val=N(((Dimension)dd.GetDimension2(0)).SystemValue);}catch(Exception){}
    j.WriteLine("{\"file\":"+Q(file)+",\"configuration\":"+Q(configuration)+",\"name\":"+Q(f.Name)+",\"id\":"+f.GetID()+",\"feature\":"+Q(f.GetTypeName2())+",\"type\":"+s.Type+",\"alignment\":"+s.Alignment+",\"flipped\":"+(s.Flipped?1:0)+",\"suppressed\":"+(sup!=null&&sup.Length>0&&sup[0]?1:0)+",\"value\":"+val+",\"min\":"+N(s.MinimumVariation)+",\"max\":"+N(s.MaximumVariation)+",\"error\":"+f.GetErrorCode()+",\"entities\":["+string.Join(",",es)+"]}");j.Flush();}}}
 static void Parts(){
  New(8);Sk();m.SketchManager.CreateCornerRectangle(0,0,0,.04,.03,0);Boss(.02);Save("block.SLDPRT");sw.CloseDoc(m.GetTitle());
  New(8);Sk();m.SketchManager.CreateCircleByRadius(0,0,0,.004);Boss(.05);Save("pin.SLDPRT");sw.CloseDoc(m.GetTitle());
  New(8);Sk();m.SketchManager.CreateCornerRectangle(-.02,-.02,0,.02,.02,0);m.SketchManager.CreateCircleByRadius(0,0,0,.005);Boss(.01);Save("ring.SLDPRT");sw.CloseDoc(m.GetTitle());
  Open("block.SLDPRT");New(9);Add("block.SLDPRT",0,0,0);Add("block.SLDPRT",.06,0,0);Save("sub.SLDASM");sw.CloseDoc(m.GetTitle());}
 static void Mates(){Open("block.SLDPRT","pin.SLDPRT","ring.SLDPRT","sub.SLDASM");New(9);
  var b=Add("block.SLDPRT",0,0,0);m.ClearSelection2(true);b.Select4(false,null,false);((AssemblyDoc)m).FixComponent();
  var ring=Add("ring.SLDPRT",0,-.1,0);m.ClearSelection2(true);ring.Select4(false,null,false);((AssemblyDoc)m).FixComponent();
  Func<int,double,Entity> B=(ax,s)=>F(b,ax,s);Component2 c;var later=new List<Feature>();
  Try("1",()=>{Mate("coincident-aligned",0,B(2,1),F(Block(),2,1),0);});
  Try("2",()=>{Mate("coincident-opposed",0,B(2,1),F(Block(),2,-1),1);});
  Try("3",()=>{Suppress(Mate("coincident-suppressed",0,B(2,1),F(Block(),2,1),0));});
  Try("4",()=>{Mate("distance-aligned",5,B(2,1),F(Block(),2,1),0,false,.0125);});
  Try("5",()=>{Mate("distance-opposed",5,B(2,1),F(Block(),2,-1),1,false,.0225);});
  Try("6",()=>{Mate("distance-flipped",5,B(2,1),F(Block(),2,1),0,true,.0325);});
  Try("7",()=>{Suppress(Mate("distance-suppressed",5,B(2,1),F(Block(),2,1),0,false,.0425));});
  Try("8",()=>{Mate("distance-limit",5,B(2,1),F(Block(),2,1),0,false,.0125,.05,.01);});
  Try("9",()=>{Mate("angle",6,B(2,1),F(Block(),2,1),0,false,0,0,0,Math.PI/6);});
  Try("10",()=>{Mate("angle-flipped",6,B(2,1),F(Block(),2,1),0,true,0,0,0,Math.PI/4);});
  Try("11",()=>{Mate("angle-limit",6,B(2,1),F(Block(),2,1),0,false,0,0,0,Math.PI/6,Math.PI/3,Math.PI/9);});
  Try("12",()=>{Mate("parallel-aligned",3,B(2,1),F(Block(),2,1),0);});
  Try("13",()=>{Mate("parallel-opposed",3,B(2,1),F(Block(),2,-1),1);});
  Try("14",()=>{Mate("perpendicular",2,B(2,1),F(Block(),0,1));});
  Try("15",()=>{Mate("concentric-aligned",1,F(ring,-1,0),F(Add("pin.SLDPRT",0,-.1,.05),-1,0),0);});
  Try("16",()=>{Mate("concentric-opposed",1,F(ring,-1,0),F(Add("pin.SLDPRT",0,-.1,.15),-1,0),1);});
  Try("17",()=>{Mate("concentric-locked",1,F(ring,-1,0),F(Add("pin.SLDPRT",0,-.1,.25),-1,0),0,false,0,0,0,0,0,0,true);});
  Try("18",()=>{Mate("tangent",4,B(2,1),F(Add("pin.SLDPRT",.02,.1,.1),-1,0));});
  Try("19",()=>{var k=Block();m.ClearSelection2(true);var sd=((SelectionMgr)m.SelectionManager).CreateSelectData();sd.Mark=1;b.Select4(false,sd,false);k.Select4(true,sd,false);int e;var r=(object)((AssemblyDoc)m).AddMate5(16,2,false,0,0,0,1,1,0,0,0,false,false,0,out e);if(r==null)L("lock failed "+e);else{((Feature)r).Name="lock";L("lock "+e);}});
  Try("20",()=>{var k=Block();m.ClearSelection2(true);var sm=(SelectionMgr)m.SelectionManager;var w=sm.CreateSelectData();w.Mark=1;var t=sm.CreateSelectData();t.Mark=16;F(b,0,1).Select4(false,w);F(b,0,-1).Select4(true,w);F(k,0,1).Select4(true,t);F(k,0,-1).Select4(true,t);int e;var r=(object)((AssemblyDoc)m).AddMate5(11,2,false,0,0,0,1,1,0,0,0,false,false,0,out e);if(r==null)L("width failed "+e);else{((Feature)r).Name="width";L("width "+e);}});
  Try("21",()=>{var s=Add("sub.SLDASM",0,.3,0);var kids=((object[])s.GetChildren()).Cast<Component2>().ToArray();Mate("nested",0,B(2,1),F(kids[1],2,1),0);});
  Try("22",()=>{c=Block();m.ClearSelection2(true);var sd=((SelectionMgr)m.SelectionManager).CreateSelectData();sd.Mark=1;m.Extension.SelectByID2(planes[0],"PLANE",0,0,0,false,1,null,0);F(c,2,1).Select4(true,sd);int e;var r=(object)((AssemblyDoc)m).AddMate5(0,0,false,0,0,0,1,1,0,0,0,false,false,0,out e);if(r==null)L("plane failed "+e);else{((Feature)r).Name="assembly-plane";L("plane "+e);}});
  Feature var1=null;Try("23",()=>{var1=Mate("varies",5,B(2,1),F(Block(),2,1),0,false,.0525);});
  m.ForceRebuild3(false);Save("mates.SLDASM");
  // another configuration: other suppression and another value
  var first=((Configuration)m.GetActiveConfiguration()).Name;m.ConfigurationManager.AddConfiguration2("other","","",0,"","",false);m.ShowConfiguration2("other");
  Try("s",()=>{Suppress((Feature)((AssemblyDoc)m).FeatureByName("coincident-aligned"));var f=(Feature)((AssemblyDoc)m).FeatureByName("coincident-suppressed");m.ClearSelection2(true);f.Select2(false,0);m.EditUnsuppress2();});
  Try("v",()=>{var dd=(DisplayDimension)((Mate2)var1.GetSpecificFeature2()).DisplayDimension2[0];((Dimension)dd.GetDimension2(0)).SetSystemValue3(.0625,1,null);});
  m.ForceRebuild3(false);Dump("mates","other");m.ShowConfiguration2(first);m.ForceRebuild3(false);Save("mates.SLDASM");Dump("mates",first);
  sw.CloseAllDocuments(true);}
 [STAThread] static void Main(){o=new StreamWriter(R+"out.txt");j=new StreamWriter(R+"mates.jsonl");Process own=null;bool? inference=null;
  try{own=Process.Start(@"C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS 2025\SOLIDWORKS\SLDWORKS.exe");File.WriteAllText(R+"pid.txt",own.Id.ToString());
   for(int i=0;i<90&&sw==null&&!own.HasExited;i++){Thread.Sleep(2000);sw=(SldWorks)Running("SolidWorks_PID_"+own.Id);}
   if(sw==null)throw new Exception("no own SolidWorks process");
   for(int i=0;i<60&&!sw.StartupProcessCompleted;i++)Thread.Sleep(1000);
   if(sw.GetProcessID()!=own.Id)throw new Exception("foreign process");
   inference=sw.GetUserPreferenceToggle(97);sw.SetUserPreferenceToggle(97,false);L("revision "+sw.RevisionNumber());
   Parts();Mates();
  }catch(Exception x){L("fatal "+x);}
  try{if(sw!=null){if(inference!=null)sw.SetUserPreferenceToggle(97,inference.Value);sw.ExitApp();}}catch(Exception){}o.Close();j.Close();File.WriteAllText(R+"done.txt","ok");}}
