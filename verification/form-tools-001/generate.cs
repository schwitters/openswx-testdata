// SPDX-License-Identifier: MIT
// Copyright (c) 2026 openswx contributors
using System; using System.IO; using System.Linq; using System.Collections.Generic; using System.Diagnostics; using System.Runtime.InteropServices; using System.Runtime.InteropServices.ComTypes; using System.Threading;
using SolidWorks.Interop.sldworks; using SolidWorks.Interop.swconst;
class P{
 [DllImport("ole32.dll")] static extern int CreateBindCtx(int r,out IBindCtx c);
 static string R=@"C:\work\scratchpad\openswx-form\"; static SldWorks sw; static StreamWriter o,j; static ModelDoc2 d;
 static object Running(string name){IBindCtx c;CreateBindCtx(0,out c);IRunningObjectTable t;c.GetRunningObjectTable(out t);IEnumMoniker e;t.EnumRunning(out e);var a=new IMoniker[1];
  while(e.Next(1,a,IntPtr.Zero)==0){string n;a[0].GetDisplayName(c,null,out n);if(n==name){object x;t.GetObject(a[0],out x);return x;}}return null;}
 static Stopwatch W=Stopwatch.StartNew(); static void L(string s){o.WriteLine(((int)W.Elapsed.TotalSeconds)+" "+s);o.Flush();}

 static IEnumerable<Body2> Bodies(){var b=(object[])((PartDoc)d).GetBodies2(-1,false);return b==null?new Body2[0]:b.Cast<Body2>();}
 static double Dist(object p,double x,double y,double z){var q=(double[])p;return Math.Sqrt((q[0]-x)*(q[0]-x)+(q[1]-y)*(q[1]-y)+(q[2]-z)*(q[2]-z));}
 static void A(double x,double y,double z,bool app,int mark){foreach(var b in Bodies())foreach(Face2 e in ((object[])b.GetFaces()).Cast<Face2>().Reverse())if(Dist(e.GetClosestPointOn(x,y,z),x,y,z)<1e-6){if(!((Entity)e).Select2(app,mark))throw new Exception("select face");return;}throw new Exception("no face "+x+" "+y+" "+z);}
 static Feature Plane(int n){for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())if(f.GetTypeName2()=="RefPlane"&&n--==0)return f;throw new Exception("plane");}
 static Feature N(object x,string n){var f=x as Feature;if(f==null)throw new Exception("no feature "+n);f.Name=n;L("  "+n+" "+f.GetTypeName2()+" "+f.GetID());return f;}
 static void Sk(Action a){d.SketchManager.InsertSketch(true);d.SketchManager.AddToDB=true;a();d.SketchManager.AddToDB=false;}
 static Feature Boss(string n,double h){return N(d.FeatureManager.FeatureExtrusion3(true,false,false,0,0,h,0,false,false,false,false,0,0,false,false,false,false,true,false,true,0,0,false),n);}
 static void Rect(double a,double b,double c,double e){d.SketchManager.CreateCornerRectangle(a,b,0,c,e,0);}
 static string V(double q){return Math.Round(q,7).ToString("R",System.Globalization.CultureInfo.InvariantCulture);}
 // A face as its feature and its surface, which later features do not change.
 static string Label(Face2 f){var ow=f.GetFeature() as Feature;var u=(Surface)f.GetSurface();double[] p=u.IsPlane()?(double[])u.PlaneParams:u.IsCylinder()?(double[])u.CylinderParams:u.IsTorus()?(double[])u.TorusParams:u.IsSphere()?(double[])u.SphereParams:(double[])f.GetBox();
  return "\""+(ow==null?"":ow.Name)+"|"+u.Identity()+"|"+string.Join(" ",p.Select(V))+"\"";}
 static string S(Func<object> f){try{var o=f();if(o is double)return ((double)o).ToString("R",System.Globalization.CultureInfo.InvariantCulture);var a=o as Array;if(a!=null)return string.Join(" ",a.Cast<object>().Select(x=>S(()=>x is Feature?((Feature)x).Name:x)));return ""+o;}catch(Exception x){return "!"+x.GetType().Name;}}
 static string N3(double[] a){return string.Join(" ",a.Select(V));}
 static void Try(string n,Action a){try{a();}catch(Exception x){L("  error "+n+" "+x.GetType().Name+" "+x.Message);}}
 static void Do(string v,Action a){try{L(v);if(d!=null)sw.CloseDoc(d.GetTitle());d=(ModelDoc2)sw.NewDocument(sw.GetUserPreferenceStringValue(8),0,0,0);a();}catch(Exception x){L("error "+v+" "+x);}Save(v);}
 static double Deg(double a){return a*Math.PI/180;}
 const double T=.002;
 static CustomBendAllowance Cba(int type,double v){var c=(CustomBendAllowance)d.FeatureManager.CreateCustomBendAllowance();c.Type=type;if(type==2)c.KFactor=v;if(type==3)c.BendAllowance=v;if(type==4)c.BendDeduction=v;return c;}
 static void BaseOf(double depth,bool thicken,CustomBendAllowance c,int relief,double ratio,double rw,double rd){d.SketchManager.InsertSketch(true);var s=Last();L("  sketch "+s.Name+" "+s.GetTypeName2());Feature f=null;
  for(int k=0;k<3&&f==null;k++){d.ClearSelection2(true);s.Select2(false,0);if(k==0)f=d.FeatureManager.InsertSheetMetalBaseFlange2(T,thicken,.0015,depth,0,false,0,0,1,c,false,relief,rw,rd,ratio,rw==0,true,false,true) as Feature;
   else{var g=(BaseFlangeFeatureData)d.FeatureManager.CreateDefinition((int)swFeatureNameID_e.swFmBaseFlange);if(k==2)g.OverrideDefaultSheetMetalParameters=true;g.Thickness=T;g.BendRadius=.0015;g.ReverseThickness=thicken;g.D1EndConditionType=0;g.D1EndConditionDistance=depth;g.OffsetDirections=1;g.Initialize(false,false,c,false,relief,rw==0,ratio,rw,rd);f=d.FeatureManager.CreateFeature(g) as Feature;}
   L("  base "+k+" "+(f!=null)+" "+Bodies().Count());if(f==null&&Bodies().Any())f=Newest("SMBaseFlange");}
  N(f,"Base");}
 static Feature F(string n){for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())if(f.Name==n)return f;throw new Exception("no feature "+n);}
 static Feature Newest(string type){Feature r=null;for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())if(f.GetTypeName2()==type)r=f;return r;}
 // relief: 1 rectangular, 2 tear, 3 obround. A flat sheet from z = 0 to 2 mm.
 static void Sheet(double w,double h,CustomBendAllowance c,int relief=1,double ratio=.5,double rw=0,double rd=0){d.ClearSelection2(true);Plane(0).Select2(false,0);Sk(()=>Rect(0,0,w,h));
BaseOf(.01,false,c,relief,ratio,rw,rd);var b=(double[])Bodies().First().GetBodyBox();L("  box "+N3(b));} static double zTop=T;
 static Feature Last(){return (Feature)d.FeatureByPositionReverse(0);}
 static double Wd=.1,Ht=.06;
 static void Size(double w,double h){Wd=w;Ht=h;}
 static void Std(){Size(.1,.06);Sheet(Wd,Ht,Cba(2,.44));var b=(double[])Bodies().First().GetBodyBox();zTop=b[5];}
 static void Save(string v){d.ForceRebuild3(false);int e=0,w=0;bool ok=d.Extension.SaveAs(R+v+".SLDPRT",0,3,null,ref e,ref w);L("save "+v+" "+ok+" "+e+" "+w);Truth(v);}
 static void Truth(string v){j.WriteLine("FILE\t"+v);for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature()){var g=f;Try("props "+f.Name,()=>Props(g));}j.Flush();}
 static string At(object x){var e=x as Edge;if(e==null)return x==null?"null":"other";var q=(CurveParamData)e.GetCurveParams3();return "edge "+N3((double[])q.StartPoint)+" "+N3((double[])q.EndPoint);}

 // What the API tells about form tools.
 static string Ents(object x){var a=x as object[];if(a==null)return At2(x);return string.Join(" ; ",a.Select(At2));}
 static string At2(object x){if(x is Face2)return "face "+Label((Face2)x);if(x is Edge)return At(x);if(x is Feature)return "feature "+((Feature)x).Name;if(x is Sketch)return "sketch "+((Feature)x).Name;return x==null?"null":"other";}
 static void Props(Feature f){var data=f.GetDefinition();string h="P\t"+f.GetID()+"\t"+f.Name+"\t"+f.GetTypeName2()+"\t";Action<string,Func<object>> w=(n,g)=>j.WriteLine(h+n+"\t"+S(g));
  var t=data as ILibraryFormToolFeatureData;if(t!=null){w("Configuration",()=>t.FormToolConfiguration);w("File",()=>Path.GetFileName(t.FormToolPath));w("Link",()=>t.LinkToFormTool);w("Angle",()=>t.RotationAngle);w("Override",()=>t.OverrideSettings);w("ShowPunch",()=>t.ShowPunch);w("ShowProfile",()=>t.ShowProfile);w("ShowCenter",()=>t.ShowCenter);w("PunchId",()=>t.GetPunchID());
   t.AccessSelections(d,null);w("PlacementFace",()=>Ents(t.PlacementFace));w("PickPoint",()=>{var q=t.PickPoint;var m=q as MathPoint;return N3((double[])(m!=null?m.ArrayData:q));});t.ReleaseSelectionAccess();}
  j.WriteLine(h+"Seen\t"+(data==null?"null":"data"));}
 static Feature Made(string n,int before){Feature made=null;for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())if(f.GetID()>before)made=f;return N(made,n);}
 static int LastId(){int r=0;for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())r=Math.Max(r,f.GetID());return r;}
 static void Top(double x,double y){A(x,y,zTop,false,0);}
 // A block on a plate. It is not symmetric, so that each rotation can be seen. The plate is the stopping face.
 // Changes the sketch with the points.
 static void Edit(string n,Action change){Try("edit",()=>{var s=(Feature)F("Form"+n).GetFirstSubFeature();L("  sub "+s.Name);d.ClearSelection2(true);s.Select2(false,0);d.EditSketch();change();d.SketchManager.InsertSketch(true);});}
 static void Tool(bool open,bool small=false){d.ClearSelection2(true);Plane(0).Select2(false,0);Sk(()=>Rect(-.02,-.02,.02,.02));Boss("Plate",.005);
  d.ClearSelection2(true);A(.015,.015,.005,false,0);Sk(()=>Rect(-.006,-.004,.01,.004));Boss("Block",.003);
  Try("tool",()=>{d.ClearSelection2(true);A(.015,.015,.005,true,1);if(open)A(.01,0,.0065,true,2);object f=d.FeatureManager.CreateFormTool2(0,0);L("  form tool "+(f!=null));if(f!=null)N(f,"FormTool");});
  if(!open)Try("configuration",()=>{string first=d.ConfigurationManager.ActiveConfiguration.Name;L("  second "+d.AddConfiguration3("Small","","",0));d.ShowConfiguration2("Small");var p=(Dimension)d.Parameter("D1@Block");L("  size "+p.SetSystemValue3(.002,1,null));d.ForceRebuild3(false);if(!small)d.ShowConfiguration2(first);L("  first "+first);});}
 static void Form(string n,string tool,Action select,bool flip,double angle,string config,bool over,bool punch,bool profile,bool center,bool link){Std();Try(n,()=>{d.ClearSelection2(true);select();int before=LastId();
  object f=d.FeatureManager.InsertFormToolFeature(R+"tool-"+tool+".SLDPRT",flip,angle,config,over,punch,profile,center,link);L("  form "+(f!=null));var m=f as Feature;if(m==null)m=Made("Form"+n,before);else m.Name="Form"+n;L("  "+m.GetTypeName2()+" "+m.GetID());});}
 [STAThread] static void Main(string[] args){o=new StreamWriter(R+"out.txt");j=new StreamWriter(R+"truth.tsv");
  try{int id=int.Parse(File.ReadAllText(R+"process.txt").Trim());
   sw=(SldWorks)Running("SolidWorks_PID_"+id);if(sw==null)throw new Exception("SolidWorks is not running");
   if(sw.GetProcessID()!=id)throw new Exception("foreign process");
   if(sw.GetDocumentCount()!=0){int n=sw.GetDocumentCount();sw=null;throw new Exception("documents are open: "+n);}
   L("revision "+sw.RevisionNumber());
   var all=new Dictionary<string,Action>{
    {"tool-block",()=>Tool(false)},{"tool-open",()=>Tool(true)},{"tool-small",()=>Tool(false,true)},
    {"form-plain",()=>Form("Plain","block",()=>Top(.03,.02),false,0,"",false,true,true,true,false)},
    {"form-turned",()=>Form("Turned","block",()=>Top(.03,.02),false,Deg(30),"",true,true,false,true,false)},
    {"form-flipped",()=>Form("Flipped","block",()=>Top(.03,.02),true,0,"",true,false,true,false,false)},
    {"form-bottom",()=>Form("Bottom","block",()=>A(.06,.035,zTop-T,false,0),false,Deg(20),"",true,false,false,true,false)},
    {"form-linked",()=>Form("Linked","block",()=>Top(.03,.02),false,0,"",false,true,true,true,true)},
    {"form-small",()=>Form("Small","block",()=>Top(.03,.02),false,0,"Small",false,true,true,true,false)},
    {"form-data",()=>{Std();Try("data",()=>{d.ClearSelection2(true);Top(.03,.02);int before=LastId();var g=(ILibraryFormToolFeatureData)d.FeatureManager.CreateDefinition((int)swFeatureNameID_e.swFmFormToolInstance);g.FormToolPath=R+"tool-block.SLDPRT";g.FormToolConfiguration="Small";g.LinkToFormTool=false;g.OverrideDocumentSettings(true,false,true,true);g.RotationAngle=Deg(25);object f=d.FeatureManager.CreateFeature(g);L("  data "+(f!=null));Made("FormData",before);});}},
    {"form-moved",()=>{Form("Moved","block",()=>Top(.03,.02),false,Deg(15),"",false,true,true,true,false);Edit("Moved",()=>((SketchPoint)((object[])((Sketch)d.GetActiveSketch2()).GetSketchPoints2())[0]).SetCoords(-.02,.01,0));}},
    {"form-points",()=>{Form("Points","block",()=>Top(.03,.02),false,Deg(10),"",true,true,true,false,false);Edit("Points",()=>{d.SketchManager.CreatePoint(-.03,-.01,0);d.SketchManager.CreatePoint(.03,.015,0);});}},
    {"form-flipturn",()=>Form("FlipTurn","block",()=>Top(.03,.02),true,Deg(20),"",true,true,true,true,false)},
    {"form-second",()=>Form("Second","small",()=>Top(.03,.02),false,0,"Small",false,true,true,true,false)},
    {"form-placed",()=>{Form("Placed","block",()=>Top(.03,.02),false,0,"",false,true,true,true,false);Try("place",()=>{var f=F("FormPlaced");var g=(ILibraryFormToolFeatureData)f.GetDefinition();g.AccessSelections(d,null);var q=(MathPoint)((MathUtility)sw.GetMathUtility()).CreatePoint(new double[]{.03,.02,zTop});g.SetPlacementFace(g.PlacementFace,q);g.RotationAngle=Deg(35);g.FormToolConfiguration="Small";L("  placed "+f.ModifyDefinition(g,d,null));});}},
    {"form-open",()=>Form("Open","open",()=>Top(.03,.02),false,Deg(45),"",false,true,true,true,false)}};
   var only=File.ReadAllText(R+"only.txt").Split(new[]{' ','\r','\n'},StringSplitOptions.RemoveEmptyEntries);foreach(var x in all)if(only.Length==0||only.Contains(x.Key))Do(x.Key,x.Value);
  }catch(Exception x){L("fatal "+x);}
  try{if(sw!=null&&d!=null)sw.CloseDoc(d.GetTitle());}catch(Exception){}o.Close();j.Close();File.WriteAllText(R+"done.txt","ok");}}
