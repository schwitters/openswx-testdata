using System; using System.IO; using System.Linq; using System.Collections.Generic; using System.Diagnostics; using System.Runtime.InteropServices; using System.Runtime.InteropServices.ComTypes; using System.Threading;
using SolidWorks.Interop.sldworks; using SolidWorks.Interop.swconst;
class P{
 [DllImport("ole32.dll")] static extern int CreateBindCtx(int r,out IBindCtx c);
 static string R=@"C:\work\scratchpad\openswx-bodies\"; static SldWorks sw; static StreamWriter o,j; static ModelDoc2 d;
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
 static string Sides(Edge e){return "["+string.Join(",",((object[])e.GetTwoAdjacentFaces2()).Select(q=>q==null?"null":Label((Face2)q)))+"]";}
 static List<string> lines=new List<string>();
 static string S(Func<object> f){try{var o=f();if(o is double)return ((double)o).ToString("R",System.Globalization.CultureInfo.InvariantCulture);var a=o as Array;if(a!=null)return string.Join(" ",a.Cast<object>().Select(x=>S(()=>x is Feature?((Feature)x).Name:x)));return ""+o;}catch(Exception x){return "!"+x.GetType().Name;}}
 static string N3(double[] a){return string.Join(" ",a.Select(V));}
 // A selected item with its place.
 static string At(object x){if(x==null)return "null";var e=x as Edge;if(e!=null){var c=(Curve)e.GetCurve();if(c.IsCircle())return "circle "+N3(((double[])c.CircleParams));var q=(CurveParamData)e.GetCurveParams3();return "edge "+N3((double[])q.StartPoint)+" "+N3((double[])q.EndPoint);}
  var f=x as Face2;if(f!=null)return "face "+Label(f);var v=x as Vertex;if(v!=null)return "vertex "+N3((double[])v.GetPoint());var g=x as Feature;if(g!=null)return "feature "+g.GetID()+" "+g.Name;
  var s=x as SketchLine;if(s!=null){var a=(SketchPoint)s.GetStartPoint2();var b=(SketchPoint)s.GetEndPoint2();return "line "+N3(new[]{a.X,a.Y,a.Z,b.X,b.Y,b.Z});}
  var bo=x as Body2;if(bo!=null)return "body "+bo.Name+" "+N3((double[])bo.GetBodyBox());var sk=x as Sketch;if(sk!=null)return "feature "+((Feature)sk).GetID()+" "+((Feature)sk).Name;var r=x as RefAxis;if(r!=null)return "axis "+N3((double[])r.GetRefAxisParams());if(x is RefPlane)return "plane "+N3(((double[])((RefPlane)x).Transform.ArrayData).Take(12).ToArray());if(x is DisplayDimension)return "dimension "+((Dimension)((DisplayDimension)x).GetDimension2(0)).FullName;if(x is Dimension)return "dimension "+((Dimension)x).FullName;return "other";}
 static readonly Type[] kinds={typeof(IShellFeatureData),typeof(ISimpleHoleFeatureData2),typeof(ICombineBodiesFeatureData),typeof(IDeleteBodyFeatureData),typeof(IMoveCopyBodyFeatureData),typeof(ISweepFeatureData),typeof(ILoftFeatureData)};
 static Type Kind(string name){switch(name){case "Shell":return kinds[0];case "SketchHole":return kinds[1];case "CombineBodies":return kinds[2];case "DeleteBody":return kinds[3];case "MoveCopyBody":return kinds[4];case "Sweep":case "SweepCut":return kinds[5];case "Blend":case "BlendCut":return kinds[6];}return null;}
 static void Props(Feature f){string h=f.GetID()+"\t"+f.Name+"\t"+f.GetTypeName2()+"\t";Action<string,Func<object>> P=(k,q)=>j.WriteLine("P\t"+h+k+"\t"+S(q));
  for(var dd=(DisplayDimension)f.GetFirstDisplayDimension();dd!=null;dd=(DisplayDimension)f.GetNextDisplayDimension(dd)){var m=(Dimension)dd.GetDimension2(0);if(m!=null)P("dim "+m.Name,()=>((double[])m.GetSystemValue3(1,null))[0]);}
  object g=null;try{g=f.GetDefinition();}catch(Exception){}Type t=Kind(f.GetTypeName2());if(t==null||g==null)return;P("interface",()=>t.Name);
  bool ok=false;try{ok=(bool)t.GetMethod("AccessSelections").Invoke(g,new object[]{d,null});}catch(Exception){}P("access",()=>ok);
  foreach(var p in t.GetProperties())if(p.GetIndexParameters().Length==0){var q=p;if(q.PropertyType.IsPrimitive||q.PropertyType==typeof(string))P(q.Name,()=>q.GetValue(g,null));else P(q.Name,()=>{var x=q.GetValue(g,null);var a=x as object[];return a==null?At(x):string.Join("; ",a.Select(At));});}
  var u=g as IShellFeatureData;if(u!=null){int n=u.GetMultipleThicknessFacesCount();for(int i=0;i<n;i++){int k=i;P("thickness "+k,()=>u.GetMultipleThicknessAtIndex(k));}}
  var c=g as ISweepFeatureData;if(c!=null){P("twist",()=>c.GetTwistAngle());P("twist2",()=>c.GetD2TwistAngle());P("wall",()=>c.GetWallThickness(true));P("wall2",()=>c.GetWallThickness(false));P("path type",()=>c.GetPathType());}
  var l=g as ILoftFeatureData;if(l!=null){P("wall",()=>l.GetWallThickness(true));P("wall2",()=>l.GetWallThickness(false));}
  if(ok)try{t.GetMethod("ReleaseSelectionAccess").Invoke(g,new object[0]);}catch(Exception){}j.Flush();}
 static void Save(string v){d.ForceRebuild3(false);int e=0,w=0;bool ok=d.Extension.SaveAs(R+v+".SLDPRT",0,3,null,ref e,ref w);L("save "+v+" "+ok+" "+e+" "+w);Truth(v);}
 static void Truth(string v){j.WriteLine("FILE\t"+v);
  foreach(var b in Bodies()){j.WriteLine("B\t"+b.Name+"\t"+C(((double[])b.GetMassProperties(1))[3])+"\t"+N3((double[])b.GetBodyBox()));foreach(Face2 f in (object[])b.GetFaces())j.WriteLine("F\t"+Label(f)+"\t"+N3((double[])f.GetBox()));}
  var all=new List<Feature>();var ids=new HashSet<int>();Action<Feature> add=x=>{if(ids.Add(x.GetID()))all.Add(x);};
  for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature()){add(f);for(var q=(Feature)f.GetFirstSubFeature();q!=null;q=(Feature)q.GetNextSubFeature())add(q);}
  foreach(var x in all){var y=x;int w;j.WriteLine("T\t"+x.GetID()+"\t"+x.Name+"\t"+x.GetTypeName2()+"\t"+x.IsSuppressed());if(Kind(x.GetTypeName2())!=null)Try("props "+x.Name,()=>Props(y));}}
 static void Try(string n,Action a){try{a();}catch(Exception x){L("  error "+n+" "+x.GetType().Name+" "+x.Message);}}
 static void Do(string v,Action a){try{L(v);if(d!=null)sw.CloseDoc(d.GetTitle());d=(ModelDoc2)sw.NewDocument(sw.GetUserPreferenceStringValue(8),0,0,0);a();}catch(Exception x){L("error "+v+" "+x);}Save(v);}
 static string C(double q){return q.ToString("R",System.Globalization.CultureInfo.InvariantCulture);}
 static double Deg(double a){return a*Math.PI/180;}
 static Feature Last(string n){return N(d.FeatureByPositionReverse(0),n);}
 static Feature On(Feature plane,string n,Action a){d.ClearSelection2(true);plane.Select2(false,0);Sk(a);d.SketchManager.InsertSketch(true);d.ClearSelection2(true);return Last(n);}
 static void Line(double a,double b,double c,double e){if(d.SketchManager.CreateLine(a,b,0,c,e,0)==null)throw new Exception("line");}
 static void Pick(Feature f,int mark){if(!f.Select2(true,mark))throw new Exception("select "+f.Name);}
 static Feature Solid(string n,double a,double b,double c,double e,double h,bool merge=true){d.ClearSelection2(true);Plane(0).Select2(false,0);Sk(()=>Rect(a,b,c,e));var f=N(d.FeatureManager.FeatureExtrusion3(true,false,false,0,0,h,0,false,false,false,false,0,0,false,false,false,false,merge,false,true,0,0,false),n);d.ClearSelection2(true);return f;}
 static Feature Tube(string n,double x,double y,double r,double h,bool merge=true){d.ClearSelection2(true);Plane(0).Select2(false,0);Sk(()=>Circ(x,y,r));var f=N(d.FeatureManager.FeatureExtrusion3(true,false,false,0,0,h,0,false,false,false,false,0,0,false,false,false,false,merge,false,true,0,0,false),n);d.ClearSelection2(true);return f;}
 static SelectData Mark(int m){var s=(SelectData)((SelectionMgr)d.SelectionManager).CreateSelectData();s.Mark=m;return s;}
 // Bodies.
 static Body2 Box(double x,double y,double z){foreach(var b in Bodies()){var q=(double[])b.GetBodyBox();if(x>=q[0]&&x<=q[3]&&y>=q[1]&&y<=q[4]&&z>=q[2]&&z<=q[5])return b;}throw new Exception("no body");}
 static void Combine(int kind){Solid("A",0,0,.05,.04,.03);Solid("B",.03,.01,.08,.03,.02,false);Tube("C",.01,.02,.006,.05,false);
  var b=Bodies().ToArray();L("  bodies "+string.Join(",",b.Select(q=>q.Name)));Body2 main=b.First(q=>Math.Abs(((double[])q.GetBodyBox())[1])<1e-6);var tools=b.Where(q=>q!=main).ToArray();
  d.ClearSelection2(true);Feature f;if(kind==15902)f=d.FeatureManager.InsertCombineFeature(kind,main,tools.Cast<object>().Select(q=>new DispatchWrapper(q)).ToArray());else f=d.FeatureManager.InsertCombineFeature(kind,null,(kind==15901?b.Take(2):b).Cast<object>().Select(q=>new DispatchWrapper(q)).ToArray());N(f,"Combined");}
 static void Four(){Solid("A",0,0,.02,.02,.01,false);Solid("B",.03,0,.05,.02,.01,false);Solid("C",.06,0,.08,.02,.01,false);Tube("D",.1,.01,.006,.01,false);}
 static void Select(params double[] xs){d.ClearSelection2(true);foreach(double x in xs)if(!Box(x,.01,.005).Select2(true,Mark(1)))throw new Exception("select body");}
 static void Deleted(){Four();Select(.04,.1);N(d.FeatureManager.InsertDeleteBody2(false),"Deleted");}
 static void Kept(){Four();Select(.04,.1);N(d.FeatureManager.InsertDeleteBody2(true),"Kept");}
 static void Move(string n,double[] t,double[] p,double[] r,bool copy,int count,params double[] xs){Select(xs);var f=d.FeatureManager.InsertMoveCopyBody2(t[0],t[1],t[2],0,p[0],p[1],p[2],r[0],r[1],r[2],copy,count);d.ClearSelection2(true);N(f,n);}
 static readonly double[] O3={0,0,0};
 static void Moved(){Four();Try("Moved",()=>Move("Moved",new[]{.001,.052,.003},O3,O3,false,1,.04));}
 static void Copied(){Four();Try("Copied",()=>Move("Copied",new[]{.002,.05,.004},O3,O3,true,3,.01,.07));}
 static void Turned(){Four();Try("Turned",()=>Move("Turned",O3,new[]{.04,.01,.005},new[]{Deg(20),Deg(30),Deg(40)},false,1,.04));}
 static void TurnedCopies(){Four();Try("TurnedCopies",()=>Move("TurnedCopies",O3,new[]{.2,.1,.05},new[]{0,0,Deg(25)},true,2,.01));}
 static void MovedAlong(){Four();Try("Along",()=>{Select(.04);E(0,.01,0,true,2);var f=d.FeatureManager.InsertMoveCopyBody2(0,0,0,.033,0,0,0,0,0,0,true,2);d.ClearSelection2(true);N(f,"Along");});
  Try("Around",()=>{Select(.1);E(0,0,.005,true,2);var f=d.FeatureManager.InsertMoveCopyBody2(0,0,0,0,0,0,0,Deg(15),0,0,false,1);d.ClearSelection2(true);N(f,"Around");});}
 [STAThread] static void Main(string[] args){o=new StreamWriter(R+"out.txt");j=new StreamWriter(R+"truth.tsv");Process own=null;
  try{own=Process.Start(@"C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS 2025\SOLIDWORKS\SLDWORKS.exe");File.WriteAllText(R+"pid.txt",own.Id.ToString());
   for(int i=0;i<90&&sw==null&&!own.HasExited;i++){Thread.Sleep(1000);sw=(SldWorks)Running("SolidWorks_PID_"+own.Id);}
   if(sw==null)throw new Exception("no own SolidWorks process");
   for(int i=0;i<60&&!sw.StartupProcessCompleted;i++)Thread.Sleep(1000);
   if(sw.GetProcessID()!=own.Id)throw new Exception("foreign process");
   L("revision "+sw.RevisionNumber());
   var all=new Dictionary<string,Action>{{"add",()=>Combine(15903)},{"subtract",()=>Combine(15902)},{"common",()=>Combine(15901)},{"deleted",Deleted},{"kept",Kept},{"moved",Moved},{"copied",Copied},{"turned",Turned},{"turnedcopies",TurnedCopies},{"along",MovedAlong}};
   var only=File.ReadAllText(R+"only.txt").Split(new[]{' ','\r','\n'},StringSplitOptions.RemoveEmptyEntries);foreach(var x in all)if(only.Length==0||only.Contains(x.Key))Do(x.Key,x.Value);
  }catch(Exception x){L("fatal "+x);}
  try{if(sw!=null){sw.CloseAllDocuments(true);sw.ExitApp();}}catch(Exception){}o.Close();j.Close();File.WriteAllText(R+"done.txt","ok");}}
