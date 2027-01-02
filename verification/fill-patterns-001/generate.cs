// SPDX-License-Identifier: MIT
// Copyright (c) 2026 openswx contributors
using System; using System.IO; using System.Linq; using System.Collections.Generic; using System.Diagnostics; using System.Runtime.InteropServices; using System.Runtime.InteropServices.ComTypes; using System.Threading;
using SolidWorks.Interop.sldworks; using SolidWorks.Interop.swconst;
class P{
 [DllImport("ole32.dll")] static extern int CreateBindCtx(int r,out IBindCtx c);
 static string R=@"C:\work\scratchpad\openswx-fill\"; static SldWorks sw; static StreamWriter o,j; static ModelDoc2 d;
 static object Running(string name){IBindCtx c;CreateBindCtx(0,out c);IRunningObjectTable t;c.GetRunningObjectTable(out t);IEnumMoniker e;t.EnumRunning(out e);var a=new IMoniker[1];
  while(e.Next(1,a,IntPtr.Zero)==0){string n;a[0].GetDisplayName(c,null,out n);if(n==name){object x;t.GetObject(a[0],out x);return x;}}return null;}
 static Stopwatch W=Stopwatch.StartNew(); static void L(string s){o.WriteLine(((int)W.Elapsed.TotalSeconds)+" "+s);o.Flush();}
 static Feature F(string n){for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())if(f.Name==n)return f;throw new Exception("no feature "+n);}

 static IEnumerable<Body2> Bodies(){var b=(object[])((PartDoc)d).GetBodies2(-1,false);return b==null?new Body2[0]:b.Cast<Body2>();}
 static double Dist(object p,double x,double y,double z){var q=(double[])p;return Math.Sqrt((q[0]-x)*(q[0]-x)+(q[1]-y)*(q[1]-y)+(q[2]-z)*(q[2]-z));}
 static void E(double x,double y,double z,bool app,int mark){foreach(var b in Bodies())foreach(Edge e in ((object[])b.GetEdges()).Cast<Edge>().Reverse())if(Dist(e.GetClosestPointOn(x,y,z),x,y,z)<1e-6){if(!((Entity)e).Select2(app,mark))throw new Exception("select edge");return;}throw new Exception("no edge "+x+" "+y+" "+z);}
 static void A(double x,double y,double z,bool app,int mark){foreach(var b in Bodies())foreach(Face2 e in ((object[])b.GetFaces()).Cast<Face2>().Reverse())if(Dist(e.GetClosestPointOn(x,y,z),x,y,z)<1e-6){if(!((Entity)e).Select2(app,mark))throw new Exception("select face");return;}throw new Exception("no face "+x+" "+y+" "+z);}
 static Feature Plane(int n){for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())if(f.GetTypeName2()=="RefPlane"&&n--==0)return f;throw new Exception("plane");}
 static Feature N(object x,string n){var f=x as Feature;if(f==null)throw new Exception("no feature "+n);f.Name=n;L("  "+n+" "+f.GetTypeName2()+" "+f.GetID());return f;}
 static void Sk(Action a){d.SketchManager.InsertSketch(true);d.SketchManager.AddToDB=true;a();d.SketchManager.AddToDB=false;}
 static Feature Boss(string n,double h){return N(d.FeatureManager.FeatureExtrusion3(true,false,false,0,0,h,0,false,false,false,false,0,0,false,false,false,false,true,false,true,0,0,false),n);}
 static Feature Cut(string n,double h){var f=d.FeatureManager.FeatureCut4(true,false,false,h==0?1:0,0,h,0,false,false,false,false,0,0,false,false,false,false,false,false,true,false,false,false,0,0,false,false);return N(f,n);}
 static void Rect(double a,double b,double c,double e){d.SketchManager.CreateCornerRectangle(a,b,0,c,e,0);}
 static void Circ(double x,double y,double r){d.SketchManager.CreateCircleByRadius(x,y,0,r);}
 static string V(double q){return Math.Round(q,7).ToString("R",System.Globalization.CultureInfo.InvariantCulture);}
 // A face as its feature and its surface, which later features do not change.
 static string Label(Face2 f){var ow=f.GetFeature() as Feature;var u=(Surface)f.GetSurface();double[] p=u.IsPlane()?(double[])u.PlaneParams:u.IsCylinder()?(double[])u.CylinderParams:u.IsTorus()?(double[])u.TorusParams:u.IsSphere()?(double[])u.SphereParams:(double[])f.GetBox();
  return "\""+(ow==null?"":ow.Name)+"|"+u.Identity()+"|"+string.Join(" ",p.Select(V))+"\"";}
 static string S(Func<object> f){try{var o=f();if(o is double)return ((double)o).ToString("R",System.Globalization.CultureInfo.InvariantCulture);var a=o as Array;if(a!=null)return string.Join(" ",a.Cast<object>().Select(x=>S(()=>x is Feature?((Feature)x).Name:x)));return ""+o;}catch(Exception x){return "!"+x.GetType().Name;}}
 static string N3(double[] a){return string.Join(" ",a.Select(V));}
 static void Try(string n,Action a){try{a();}catch(Exception x){L("  error "+n+" "+x.GetType().Name+" "+x.Message);}}
 static void Do(string v,Action a){try{L(v);if(d!=null)sw.CloseDoc(d.GetTitle());d=(ModelDoc2)sw.NewDocument(sw.GetUserPreferenceStringValue(8),0,0,0);a();}catch(Exception x){L("error "+v+" "+x);}Save(v);}
 static double Deg(double a){return a*Math.PI/180;}
 static void Save(string v){d.ForceRebuild3(false);int e=0,w=0;bool ok=d.Extension.SaveAs(R+v+".SLDPRT",0,3,null,ref e,ref w);L("save "+v+" "+ok+" "+e+" "+w);Truth(v);}
 static void Truth(string v){j.WriteLine("FILE\t"+v);for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature()){var g=f;Try("props "+f.Name,()=>Props(g));}j.Flush();}
 static string At(object x){var e=x as Edge;if(e==null)return x==null?"null":"other";var q=(CurveParamData)e.GetCurveParams3();return "edge "+N3((double[])q.StartPoint)+" "+N3((double[])q.EndPoint);}

 // What the API tells about fill patterns.
 static string Ents(object x){var a=x as object[];if(a==null)return At2(x);return string.Join(" ; ",a.Select(At2));}
 static string At2(object x){if(x is Face2)return "face "+Label((Face2)x);if(x is Edge)return At(x);if(x is Feature)return "feature "+((Feature)x).Name;if(x is Sketch)return "sketch "+((Feature)x).Name;return x==null?"null":"other";}
 static void Props(Feature f){var data=f.GetDefinition();string h="P\t"+f.GetID()+"\t"+f.Name+"\t"+f.GetTypeName2()+"\t";Action<string,Func<object>> w=(n,g)=>j.WriteLine(h+n+"\t"+S(g));
  var p=data as IFillPatternFeatureData;if(p!=null&&Kind(f,"Pattern")){w("PatternLayoutType",()=>p.PatternLayoutType);w("LayoutSpacingType",()=>p.LayoutSpacingType);w("InstanceSpacing",()=>p.InstanceSpacing);w("StaggerAngle",()=>p.StaggerAngle);w("Margins",()=>p.Margins);w("LoopSpacing",()=>p.LoopSpacing);w("NoOfInstances",()=>p.NoOfInstances);w("PatternLayoutPolygonSides",()=>p.PatternLayoutPolygonSides);w("FeaturesToPatternType",()=>p.FeaturesToPatternType);w("CreateSeedCutType",()=>p.CreateSeedCutType);w("Diameter",()=>p.Diameter);w("GeometryPattern",()=>p.GeometryPattern);
   p.AccessSelections(d,null);w("PatternFeatureArray",()=>Ents(p.PatternFeatureArray));w("PatternFillBoundaryArray",()=>Ents(p.PatternFillBoundaryArray));w("PatternDirection",()=>Ents(p.PatternDirection));p.ReleaseSelectionAccess();return;}
  j.WriteLine(h+"Seen\t"+(data==null?"null":"data"));}
 static bool Kind(Feature f,params string[] words){return words.Any(q=>f.GetTypeName2().IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0)||words.Any(q=>f.Name.StartsWith(q));}
 static Feature Made(string n,int before){Feature made=null;for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())if(f.GetID()>before)made=f;return N(made,n);}
 static int LastId(){int r=0;for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())r=Math.Max(r,f.GetID());return r;}
 static void Fill(string n,int layout,int spacing,double pitch,double stagger,double margin,double loop,int count,int sides,bool seed,int cut){d.ClearSelection2(true);Plane(0).Select2(false,0);Sk(()=>Rect(-.05,-.03,.05,.03));Boss("Plate",.003);
  if(!seed){d.ClearSelection2(true);A(.01,.01,.003,false,0);Sk(()=>Circ(0,0,.0015));Cut("Seed",0);}
  Try(n,()=>{int before=LastId();d.ClearSelection2(true);if(!seed)F("Seed").Select2(false,4);E(0,-.03,.003,true,1);A(.0211,.0113,.003,true,16384);
  var g=(IFillPatternFeatureData)d.FeatureManager.CreateDefinition((int)swFeatureNameID_e.swFmFillPattern);g.FeaturesToPatternType=seed?1:0;g.CreateSeedCutType=cut;g.PatternLayoutType=layout;g.LayoutSpacingType=spacing;g.InstanceSpacing=pitch;g.StaggerAngle=stagger;g.Margins=margin;g.LoopSpacing=loop;g.NoOfInstances=count;g.PatternLayoutPolygonSides=sides;g.Diameter=.003;g.Dimension=.004;g.Diagonal=.005;g.CreateSeedCutPolygonSides=6;g.OuterRadius=.002;g.InnerRadius=.0017;g.Rotation=0;g.GeometryPattern=false;
  object f=d.FeatureManager.CreateFeature(g);L("  fill "+(f!=null));Made("Pattern"+n,before);});}
 [STAThread] static void Main(string[] args){o=new StreamWriter(R+"out.txt");j=new StreamWriter(R+"truth.tsv");
  try{int id=int.Parse(File.ReadAllText(R+"process.txt").Trim());
   sw=(SldWorks)Running("SolidWorks_PID_"+id);if(sw==null)throw new Exception("SolidWorks is not running");
   if(sw.GetProcessID()!=id)throw new Exception("foreign process");
   if(sw.GetDocumentCount()!=0){int n=sw.GetDocumentCount();sw=null;throw new Exception("documents are open: "+n);}
   L("revision "+sw.RevisionNumber());
   var all=new Dictionary<string,Action>{
    {"fill-perforation",()=>Fill("Perforation",3,0,.008,Deg(60),.002,0,0,0,false,0)},{"fill-circular",()=>Fill("Circular",0,0,.009,0,.003,.01,0,0,false,0)},{"fill-count",()=>Fill("Count",0,1,0,0,.004,.011,7,0,false,0)},{"fill-square",()=>Fill("Square",1,0,.0095,0,.0035,.012,0,0,false,0)},{"fill-polygon",()=>Fill("Polygon",2,1,0,0,.0045,.013,3,5,false,0)}};
   var only=File.ReadAllText(R+"only.txt").Split(new[]{' ','\r','\n'},StringSplitOptions.RemoveEmptyEntries);foreach(var x in all)if(only.Length==0||only.Contains(x.Key))Do(x.Key,x.Value);
  }catch(Exception x){L("fatal "+x);}
  try{if(sw!=null&&d!=null)sw.CloseDoc(d.GetTitle());}catch(Exception){}o.Close();j.Close();File.WriteAllText(R+"done.txt","ok");}}
