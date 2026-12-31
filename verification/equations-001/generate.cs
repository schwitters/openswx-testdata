using System; using System.IO; using System.Linq; using System.Collections.Generic; using System.Diagnostics; using System.Runtime.InteropServices; using System.Runtime.InteropServices.ComTypes; using System.Threading;
using SolidWorks.Interop.sldworks; using SolidWorks.Interop.swconst;
class P{
 [DllImport("ole32.dll")] static extern int CreateBindCtx(int r,out IBindCtx c);
 static string R=@"C:\work\scratchpad\openswx-equations\"; static SldWorks sw; static StreamWriter o,j; static EquationMgr Q; static ModelDoc2 d;
 static object Running(string name){IBindCtx c;CreateBindCtx(0,out c);IRunningObjectTable t;c.GetRunningObjectTable(out t);IEnumMoniker e;t.EnumRunning(out e);var a=new IMoniker[1];
  while(e.Next(1,a,IntPtr.Zero)==0){string n;a[0].GetDisplayName(c,null,out n);if(n==name){object x;t.GetObject(a[0],out x);return x;}}return null;}
 static Stopwatch W=Stopwatch.StartNew(); static void L(string s){o.WriteLine(((int)W.Elapsed.TotalSeconds)+" "+s);o.Flush();}
 static Feature F(string n){for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())if(f.Name==n)return f;throw new Exception("no feature "+n);}

 static IEnumerable<Body2> Bodies(){var b=(object[])((PartDoc)d).GetBodies2(-1,false);return b==null?new Body2[0]:b.Cast<Body2>();}
 static double Dist(object p,double x,double y,double z){var q=(double[])p;return Math.Sqrt((q[0]-x)*(q[0]-x)+(q[1]-y)*(q[1]-y)+(q[2]-z)*(q[2]-z));}
 static void E(double x,double y,double z,bool app,int mark){foreach(var b in Bodies())foreach(Edge e in ((object[])b.GetEdges()).Cast<Edge>().Reverse())if(Dist(e.GetClosestPointOn(x,y,z),x,y,z)<1e-6){if(!((Entity)e).Select2(app,mark))throw new Exception("select edge");return;}throw new Exception("no edge "+x+" "+y+" "+z);}
 static Feature Plane(int n){for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())if(f.GetTypeName2()=="RefPlane"&&n--==0)return f;throw new Exception("plane");}
 static Feature N(object x,string n){var f=x as Feature;if(f==null)throw new Exception("no feature "+n);f.Name=n;L("  "+n+" "+f.GetTypeName2()+" "+f.GetID());return f;}
 static void Sk(Action a){d.SketchManager.InsertSketch(true);d.SketchManager.AddToDB=true;a();d.SketchManager.AddToDB=false;}
 static Feature Boss(string n,double h){return N(d.FeatureManager.FeatureExtrusion3(true,false,false,0,0,h,0,false,false,false,false,0,0,false,false,false,false,true,false,true,0,0,false),n);}
 static void Rect(double a,double b,double c,double e){d.SketchManager.CreateCornerRectangle(a,b,0,c,e,0);}
 static void Circ(double x,double y,double r){d.SketchManager.CreateCircleByRadius(x,y,0,r);}

 static void Try(string n,Action a){try{a();}catch(Exception x){L("  FAIL "+n+": "+x.Message.Replace("\r\n"," "));}}
 static string Cfg(){return ((Configuration)d.GetActiveConfiguration()).Name;}
 static string C(double q){return q.ToString("R",System.Globalization.CultureInfo.InvariantCulture);}
 static string T(string s){return s==null?"<null>":s.Replace("\\","\\\\").Replace("\t","\\t").Replace("\r","\\r").Replace("\n","\\n");}
 // Adds an equation. Options: 1 this configuration, 2 all, 3 the named ones.
 static int Eq(string s,int opt=2,string[] names=null){Q=d.GetEquationMgr();int i=d.GetConfigurationCount()==1?Q.Add2(-1,s,true):Q.Add3(-1,s,true,opt,names);L("  eq "+i+" status "+Q.Status+" ["+s.Replace("\n","|")+"]");return i;}
 static void Dims(){for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature()){DimsOf(f);for(var s=(Feature)f.GetFirstSubFeature();s!=null;s=(Feature)s.GetNextSubFeature())DimsOf(s);}}
 static HashSet<string> seen=new HashSet<string>();
 static void DimsOf(Feature f){for(var dd=(DisplayDimension)f.GetFirstDisplayDimension();dd!=null;dd=(DisplayDimension)f.GetNextDisplayDimension(dd)){var m=(Dimension)dd.GetDimension2(0);if(m==null||!seen.Add(m.FullName))continue;
   j.WriteLine("DIM\t"+m.FullName+"\t"+C(((double[])m.GetSystemValue3(1,null))[0])+"\t"+m.DrivenState+"\t"+m.GetType());}}
 static void Truth(string name){j.WriteLine("FILE\t"+name);j.WriteLine("ANGLE\t"+Q.AngularEquationUnits+"\t"+Q.LinkToFile+"\t"+(Q.LinkToFile?"linked":"")+"\t"+Q.AutomaticSolveOrder+"\t"+Q.AutomaticRebuild+"\t"+Q.GetDisabledEquationCount());
  var active=Cfg();foreach(string c in (string[])d.GetConfigurationNames()){d.ShowConfiguration2(c);d.EditRebuild3();Q=d.GetEquationMgr();j.WriteLine("CONFIG\t"+c);j.Flush();seen.Clear();
   for(int i=0;i<Q.GetCount();i++){var e=Q.get_Equation(i);j.WriteLine("EQ\t"+i+"\t"+Q.get_GlobalVariable(i)+"\t"+C(Q.get_Value(i))+"\t"+Q.Status+"\t"+Q.get_Disabled(i)+"\t"+Q.GetConfigurationOption(i)+"\t"+T(e));}
   Dims();for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())if(f.GetTypeName2()=="Extrusion"||f.GetTypeName2()=="ICE"||f.GetTypeName2()=="LPattern"||f.GetTypeName2()=="Boss"||f.GetTypeName2()=="Cut")j.WriteLine("FEATURE\t"+f.GetID()+"\t"+f.Name+"\t"+f.IsSuppressed());}
  d.ShowConfiguration2(active);d.EditRebuild3();}
 static void Do(string name,Action a){L(name);try{d=(ModelDoc2)sw.NewDocument(sw.GetUserPreferenceStringValue(8),0,0,0);Q=d.GetEquationMgr();a();d.EditRebuild3();Try("truth",()=>Truth(name));j.Flush();int e=0,w=0;bool ok=d.Extension.SaveAs(R+name+".SLDPRT",0,1,null,ref e,ref w);L("  saved "+ok+" "+e);}catch(Exception x){L("  FAIL "+x.Message);}sw.CloseAllDocuments(true);}
 static void Quiet(Action a){int k=(int)swUserPreferenceToggle_e.swInputDimValOnCreate;bool old=sw.GetUserPreferenceToggle(k);sw.SetUserPreferenceToggle(k,false);try{a();}finally{sw.SetUserPreferenceToggle(k,old);}}
 static void Dim(string name,double x,double y,double z,double tx,double ty,double tz){d.ClearSelection2(true);if(!d.Extension.SelectByID2("","SKETCHSEGMENT",x,y,z,false,0,null,0))throw new Exception("select "+name);
  var dd=d.AddDimension2(tx,ty,tz) as DisplayDimension;if(dd==null)throw new Exception("dimension "+name);((Dimension)dd.GetDimension2(0)).Name=name;}
 // A block with the dimensions Width and Depth of Outline and D1 of Block.
 static void Block(){Plane(0).Select2(false,0);d.SketchManager.InsertSketch(true);d.SketchManager.AddToDB=true;Rect(0,0,.08,.05);d.SketchManager.AddToDB=false;
  Quiet(()=>{Dim("Width",.04,0,0,.04,-.01,0);Dim("Depth",.08,.025,0,.09,.025,0);});N(d.SketchManager.ActiveSketch,"Outline");Boss("Block",.02);d.ClearSelection2(true);}
 static void Hole(){Plane(0).Select2(false,0);d.SketchManager.InsertSketch(true);d.SketchManager.AddToDB=true;Circ(.01,.01,.003);d.SketchManager.AddToDB=false;Quiet(()=>Dim("Bore",.013,.01,0,.02,.02,0));N(d.SketchManager.ActiveSketch,"Circle");
  var f=d.FeatureManager.FeatureCut4(false,false,false,1,1,0,0,false,false,false,false,0,0,false,false,false,false,false,false,true,false,false,false,0,0,false,false);N(f,"Hole");d.ClearSelection2(true);}
 static void Globals(){Block();Eq("\"Wide\" = 100");Eq("\"Half\" = \"Wide\" / 2");Eq("\"Negative\" = -12.5");Eq("\"Factor\"=2*(\"Half\"+3)-\"Negative\"'a comment");Eq("\"With Space\" = 7");Eq("\"Gr\u00f6\u00dfe\" = 8.25");Eq("\"Inch\" = 2in");Eq("\"Angle\" = 30deg");Eq("\"Chosen\" = iif(\"Wide\" > 50, 11, 12)");Eq("\"Trig\" = sin(\"Angle\") + sqr(16) + pi");}
 static void Dimensions(){Block();Hole();Eq("\"Wide\" = 90");Eq("\"Width@Outline\" = \"Wide\"");Eq("\"Depth@Outline\" = \"Width@Outline\" / 2 + 1");Eq("\"D1@Block\" = 15");Eq("\"Bore@Circle\" = \"D1@Block\" / 3 'half as wide");Eq("\"Copy\" = \"D1@Block\" * 2");}
 static void Counts(){Block();Hole();d.ClearSelection2(true);F("Hole").Select2(false,4);E(.04,0,.02,true,1);var p=d.FeatureManager.FeatureLinearPattern5(4,.012,1,.01,false,false,"NULL","NULL",false,false,false,false,false,false,true,true,false,false,0,0,false,false);N(p,"Row");Dims();Eq("\"Number\" = 5");Eq("\"D1@Row\" = \"Number\"");Eq("\"D3@Row\" = \"Width@Outline\" / (\"D1@Row\" + 2)");}
 static void States(){Block();Hole();Eq("\"Wide\" = 90");Eq("\"Hole\" = iif(\"Wide\" > 50, \"suppressed\", \"unsuppressed\")");}
 static void Disabled(){Block();Eq("\"First\" = 10");int i=Eq("\"D1@Block\" = 12");Eq("\"Last\" = 14");Try("disable",()=>{Q.set_Disabled(i,true);L("  count "+Q.GetCount()+" disabled "+Q.GetDisabledEquationCount());});}
 static void Many(){Block();d.AddConfiguration3("Second","","",0);d.AddConfiguration3("Third","","",0);d.ShowConfiguration2("Default");d.EditRebuild3();}
 static void Configs(){Many();Eq("\"All\" = 60",2);Eq("\"D1@Block\" = \"All\" / 4",2);Eq("\"Width@Outline\" = \"All\" + 10",3,new[]{"Default","Third"});}
 static void Alone(){Many();Eq("\"All\" = 60",2);Eq("\"OnlyThis\" = 20",1);}
 static void Broken(){Block();Eq("\"Wide\" = 90");Eq("\"D1@Block\" = \"Wide\" / 6");int i=Eq("\"Width@Outline\" = \"Wide\"");Try("delete",()=>{for(int k=0;k<Q.GetCount();k++)if(Q.get_Equation(k).StartsWith("\"Wide\"")){Q.Delete(k);break;}});L("  count "+Q.GetCount());}
 static void Inches(){Block();d.Extension.SetUserPreferenceInteger((int)swUserPreferenceIntegerValue_e.swUnitSystem,0,(int)swUnitSystem_e.swUnitSystem_IPS);Eq("\"Wide\" = 3");Eq("\"Width@Outline\" = \"Wide\"");Eq("\"D1@Block\" = 20mm");Eq("\"Copy\" = \"Width@Outline\"");}
 static void Mass(){Block();Eq("\"Heavy\" = \"SW-Mass\"");Eq("\"Big\" = \"SW-Volume\" / 2");}
 static void Linked(){Block();File.WriteAllText(R+"linked.txt","\"Wide\" = 70\r\n\"Width@Outline\" = \"Wide\"\r\n");Q.FilePath=R+"linked.txt";Q.LinkToFile=true;L("  linked "+Q.LinkToFile+" "+Q.GetCount());Q.UpdateValuesFromExternalEquationFile();}
 static void Renamed(){Block();Eq("\"Wide\" = 90");Eq("\"Width@Outline\" = \"Wide\"");F("Outline").Name="Contour";Eq("\"Depth@Contour\" = 33");}
 static void Values(){Block();Hole();Eq("\"Third\" = 10 / 3");Eq("\"Inch\" = 2in");Eq("\"Turn\" = 30deg");Eq("\"Large\" = 1234567.891");Eq("\"Small\" = 0.00001234");Eq("\"Width@Outline\" = \"Inch\" + \"Third\"");Eq("\"Depth@Outline\" = \"Turn\" + \"Third\"");Eq("\"Sum\" = \"Large\" + \"Small\"");Eq("\"Metres\" = 0.02m");Eq("\"D1@Block\" = \"Metres\"");Eq("\"Yes\" = 3 > 2");Eq("\"Plus\" = +5");Eq("\"Bracket\" = (5)");}
 static void Draft(){Block();var f=F("Block");var g=(ExtrudeFeatureData2)f.GetDefinition();g.AccessSelections(d,null);g.SetDraftWhileExtruding(true,true);g.SetDraftAngle(true,.05);f.ModifyDefinition(g,d,null);Eq("\"Tilt\" = 5");Eq("\"D3@Block\" = \"Tilt\" + 1");Eq("\"FromAngle\" = \"D3@Block\" * 2");}
 static void Others(){Block();d.Extension.get_CustomPropertyManager("").Add3("Weight class",30,"12",1);Eq("'only a comment");Eq("\"Class\" = \"Weight class\" + 1");Eq("\"Wide\" = 90 'first");Eq("\"Width@Outline@Part1.Part\" = \"Wide\"");Eq("\"width@OUTLINE\" = \"wide\" + 1");Eq("\"Outline\" = \"suppressed\"");Eq("\"Block\" = \"unsuppressed\"");}
 [STAThread] static void Main(string[] args){o=new StreamWriter(R+"out.txt");j=new StreamWriter(R+"truth.tsv");Process own=null;
  try{own=Process.Start(@"C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS 2025\SOLIDWORKS\SLDWORKS.exe");File.WriteAllText(R+"pid.txt",own.Id.ToString());
   for(int i=0;i<90&&sw==null&&!own.HasExited;i++){Thread.Sleep(1000);sw=(SldWorks)Running("SolidWorks_PID_"+own.Id);}
   if(sw==null)throw new Exception("no own SolidWorks process");
   for(int i=0;i<60&&!sw.StartupProcessCompleted;i++)Thread.Sleep(1000);
   if(sw.GetProcessID()!=own.Id)throw new Exception("foreign process");
   L("revision "+sw.RevisionNumber());
   var all=new Dictionary<string,Action>{{"globals",Globals},{"dimensions",Dimensions},{"counts",Counts},{"states",States},{"disabled",Disabled},{"broken",Broken},{"inches",Inches},{"mass",Mass},{"linked",Linked},{"renamed",Renamed},{"configs",Configs},{"alone",Alone},{"values",Values},{"draft",Draft},{"others",Others}};
   var only=File.ReadAllText(R+"only.txt").Split(new[]{' ','\r','\n'},StringSplitOptions.RemoveEmptyEntries);foreach(var x in all)if(only.Length==0||only.Contains(x.Key))Do(x.Key,x.Value);
  }catch(Exception x){L("fatal "+x);}
  try{if(sw!=null){sw.CloseAllDocuments(true);sw.ExitApp();}}catch(Exception){}o.Close();j.Close();File.WriteAllText(R+"done.txt","ok");}}
