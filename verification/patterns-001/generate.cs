using System; using System.IO; using System.Linq; using System.Collections.Generic; using System.Diagnostics; using System.Runtime.InteropServices; using System.Runtime.InteropServices.ComTypes; using System.Threading;
using SolidWorks.Interop.sldworks; using SolidWorks.Interop.swconst;
class P{
 [DllImport("ole32.dll")] static extern int CreateBindCtx(int r,out IBindCtx c);
 static string R=@"C:\work\scratchpad\openswx-pattern\"; static SldWorks sw; static StreamWriter o,j; static ModelDoc2 d;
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
  var r=x as RefAxis;if(r!=null)return "axis "+N3((double[])r.GetRefAxisParams());if(x is RefPlane)return "plane "+N3(((double[])((RefPlane)x).Transform.ArrayData).Take(12).ToArray());if(x is DisplayDimension)return "dimension "+((Dimension)((DisplayDimension)x).GetDimension2(0)).FullName;if(x is Dimension)return "dimension "+((Dimension)x).FullName;return "other";}
 static void Props(Feature f){var g=f.GetDefinition();string h=f.GetID()+"\t"+f.Name+"\t"+f.GetTypeName2()+"\t";Action<string,Func<object>> P=(k,q)=>j.WriteLine("P\t"+h+k+"\t"+S(q));
  for(var dd=(DisplayDimension)f.GetFirstDisplayDimension();dd!=null;dd=(DisplayDimension)f.GetNextDisplayDimension(dd)){var m=(Dimension)dd.GetDimension2(0);if(m!=null)P("dim "+m.Name,()=>((double[])m.GetSystemValue3(1,null))[0]);}
  Type t=g is ILinearPatternFeatureData?typeof(ILinearPatternFeatureData):g is ICircularPatternFeatureData?typeof(ICircularPatternFeatureData):g is IMirrorPatternFeatureData?typeof(IMirrorPatternFeatureData):g is IMirrorSolidFeatureData?typeof(IMirrorSolidFeatureData):g is ISketchPatternFeatureData?typeof(ISketchPatternFeatureData):null;
  if(t==null){P("interface",()=>"none");return;}P("interface",()=>t.Name);
  bool ok=(bool)t.GetMethod("AccessSelections").Invoke(g,new object[]{d,null});P("access",()=>ok);
  foreach(var p in t.GetProperties())if(p.GetIndexParameters().Length==0){var q=p;if(q.PropertyType.IsPrimitive||q.Name=="SkippedItemArray"||q.Name.StartsWith("Pattern")&&q.Name.EndsWith("FeatureArray"))P(q.Name,()=>q.GetValue(g,null));else if(q.Name!="VarySketch")P(q.Name,()=>{var x=q.GetValue(g,null);var a=x as object[];return a==null?At(x):string.Join("; ",a.Select(At));});}
  foreach(var m in new[]{"GetD1AxisType","GetD2AxisType","GetAxisType","GetMirrorPlaneType","GetPatternBodyCount","GetPatternFeatureCount","GetPatternFaceCount","GetSkippedItemCount"})if(t.GetMethod(m)!=null){var mm=m;P(mm,()=>t.GetMethod(mm).Invoke(g,new object[0]));}
  if(t.GetMethod("GetTransform")!=null)for(int i=0;i<12;i++){int k=i;P("transform "+i,()=>{var pars=t.GetMethod("GetTransform").GetParameters().Length;var x=(MathTransform)t.GetMethod("GetTransform").Invoke(g,pars==0?new object[0]:new object[]{k});return x==null?(object)"null":string.Join(" ",((double[])x.ArrayData).Take(12).Select(V));});}
  t.GetMethod("ReleaseSelectionAccess").Invoke(g,new object[0]);j.Flush();}
 static List<string> made=new List<string>();
 static void Save(string v){d.ForceRebuild3(false);int e=0,w=0;bool ok=d.Extension.SaveAs(R+v+".SLDPRT",0,3,null,ref e,ref w);L("save "+v+" "+ok+" "+e+" "+w);Truth(v);}
 static void Truth(string v){j.WriteLine("FILE\t"+v);
  foreach(var b in Bodies()){j.WriteLine("B\t"+N3((double[])b.GetBodyBox()));foreach(Face2 f in (object[])b.GetFaces()){var u=(Surface)f.GetSurface();if(u.IsCylinder())j.WriteLine("H\t"+N3((double[])u.CylinderParams)+"\t"+N3((double[])f.GetBox()));}}
  foreach(var x in made)Try("props "+x,()=>Props(F(x)));}
 static void Try(string n,Action a){try{a();}catch(Exception x){L("  error "+n+" "+x.GetType().Name+" "+x.Message);}}
 static void Do(string v,Action a){made.Clear();try{L(v);if(d!=null)sw.CloseDoc(d.GetTitle());d=(ModelDoc2)sw.NewDocument(sw.GetUserPreferenceStringValue(8),0,0,0);a();}catch(Exception x){L("error "+v+" "+x);}Save(v);}
 static SelectData Mark(int m){var s=(SelectData)((SelectionMgr)d.SelectionManager).CreateSelectData();s.Mark=m;return s;}
 static void Seg(object s,int m){if(!((SketchSegment)s).Select4(true,Mark(m)))throw new Exception("select segment");}
 static void Fe(Feature f,int m){if(!f.Select2(true,m))throw new Exception("select feature "+f.Name);}
 static void Bo(double x,double y,double z,int m){foreach(var b in Bodies()){var q=(double[])b.GetBodyBox();if(q[0]<x&&x<q[3]&&q[1]<y&&y<q[4]&&q[2]<z&&z<q[5]){if(!b.Select2(true,Mark(m)))throw new Exception("select body");return;}}throw new Exception("no body");}
 // Makes a feature from what the action selects, and names it.
 static Feature M(string n,Action select,Func<object> make){Feature r=null;Try(n,()=>{d.ClearSelection2(true);select();r=N(make(),n);made.Add(n);});return r;}
 static void Skip(string n,params int[] items){Try("skip "+n,()=>{var f=F(n);var g=f.GetDefinition();var l=g as ILinearPatternFeatureData;var c=g as ICircularPatternFeatureData;bool ok;if(l!=null){l.AccessSelections(d,null);l.SkippedItemArray=items;ok=f.ModifyDefinition(l,d,null);}else{c.AccessSelections(d,null);c.SkippedItemArray=items;ok=f.ModifyDefinition(c,d,null);}L("  skip "+n+" "+ok);});}
 static object Lin(int n1,double s1,int n2=1,double s2=.004,bool f1=false,bool f2=false,bool geo=false,bool o1=false,bool byNum=false,bool centroid=true,bool ro=false,double off=0,bool seedOnly=false,string name="NULL"){return d.FeatureManager.FeatureLinearPattern5(n1,s1,n2,s2,f1,f2,name,"NULL",geo,false,o1,false,byNum,false,centroid,true,ro,false,off,0,seedOnly,false);}
 static object Cir(int n,double a,bool equal,bool flip=false,bool two=false,bool sym=false,int n2=1,double a2=0,bool eq2=false,bool geo=false){return d.FeatureManager.FeatureCircularPattern5(n,a,flip,"NULL",geo,equal,false,false,two,sym,n2,a2,"NULL",eq2);}
 static double Deg(double a){return a*Math.PI/180;}
 // A block of 30 x 30 x 10 mm on the plate. The blocks are 40 mm apart, and their top is at z = 20 mm.
 static int n;static double Block(){double x=.01+.04*n++;d.ClearSelection2(true);A(.001,.099,.01,false,0);Sk(()=>Rect(x,.05,x+.03,.08));Boss("Block"+n,.01);return x;}
 static Feature Hole(double x,double y,double z,string name){d.ClearSelection2(true);A(x,y,z,false,0);Sk(()=>Circ(x,y,.001));return Cut(name,.004);}
 static void Plate(){n=0;d.ClearSelection2(true);Plane(0).Select2(false,0);Sk(()=>Rect(0,0,1.0,.1));Boss("Plate",.01);}
 // A block with a seed at its corner.
 static double Seeded(out Feature seed){double x=Block();seed=Hole(x+.005,.055,.02,"Seed"+n);return x;}
 static void EX(double x,int m){E(x+.015,.05,.02,true,m);} static void EY(double x,int m){E(x,.065,.02,true,m);}
 static object Line(double x1,double y1,double x2,double y2,double z){d.ClearSelection2(true);A(x1,y1,z,false,0);object r=null;Sk(()=>r=d.SketchManager.CreateLine(x1,y1,0,x2,y2,0));d.SketchManager.InsertSketch(true);return r;}

 static void Linear(){Plate();Feature s;double x;
  x=Seeded(out s);M("Edge",()=>{EX(x,1);Fe(s,4);},()=>Lin(4,.006));
  x=Seeded(out s);M("EdgeReversed",()=>{EX(x,1);Fe(s,4);},()=>Lin(4,.006,f1:true));
  x=Seeded(out s);M("TwoEdges",()=>{EX(x,1);EY(x,2);Fe(s,4);},()=>Lin(4,.006,3,.007));
  x=Seeded(out s);M("TwoReversed",()=>{EX(x,1);EY(x,2);Fe(s,4);},()=>Lin(4,.006,3,.007,false,true));
  x=Seeded(out s);M("BothReversed",()=>{EX(x,1);EY(x,2);Fe(s,4);},()=>Lin(4,.006,3,.007,true,true));
  x=Seeded(out s);M("SeedOnly",()=>{EX(x,1);EY(x,2);Fe(s,4);},()=>Lin(4,.006,3,.007,seedOnly:true));
  x=Seeded(out s);M("Geometry",()=>{EX(x,1);Fe(s,4);},()=>Lin(4,.006,geo:true));
  x=Seeded(out s);Feature t=Hole(x+.005,.06,.02,"Second"+n);M("TwoSeeds",()=>{EX(x,1);Fe(s,4);Fe(t,4);},()=>Lin(4,.006));
  x=Seeded(out s);M("SkipOne",()=>{EX(x,1);Fe(s,4);},()=>Lin(4,.006));Skip("SkipOne",2);
  x=Seeded(out s);M("SkipSeveral",()=>{EX(x,1);EY(x,2);Fe(s,4);},()=>Lin(4,.006,3,.007));Skip("SkipSeveral",1,4,6,11);
 }
 static void Directions(){Plate();Feature s;double x;object l;
  d.ClearSelection2(true);Plane(0).Select2(false,0);Plane(1).Select2(true,0);d.InsertAxis2(true);var axis=F("Axis1");
  x=Seeded(out s);M("OfAxis",()=>{Fe(axis,1);Fe(s,4);},()=>Lin(4,.006));
  x=Seeded(out s);l=Line(x+.002,.052,x+.002+.02*Math.Cos(Deg(30)),.052+.02*Math.Sin(Deg(30)),.02);M("OfLine",()=>{Seg(l,1);Fe(s,4);},()=>Lin(4,.006));
  x=Seeded(out s);l=Line(x+.002+.02*Math.Cos(Deg(30)),.052+.02*Math.Sin(Deg(30)),x+.002,.052,.02);M("OfLineBack",()=>{Seg(l,1);Fe(s,4);},()=>Lin(4,.006,f1:true));
  x=Seeded(out s);M("OfFace",()=>{A(x+.03,.065,.015,true,1);Fe(s,4);},()=>Lin(4,.006,f1:true));
  x=Seeded(out s);M("OfPlane",()=>{Fe(Plane(2),1);Fe(s,4);},()=>Lin(4,.006));
  x=Seeded(out s);M("ToEdgeBySpacing",()=>{EX(x,1);E(x+.03,.065,.02,true,2097152);Fe(s,4);},()=>Lin(3,.006,o1:true,off:.004));
  x=Seeded(out s);M("ToEdgeByNumber",()=>{EX(x,1);E(x+.03,.065,.02,true,2097152);Fe(s,4);},()=>Lin(3,.006,o1:true,byNum:true,off:.005));
  x=Seeded(out s);M("OfVerticalEdge",()=>{E(x,.05,.015,true,1);Fe(Plane(2),2);Fe(s,4);},()=>Lin(1,.006,4,.006));
  // The dimension from the left edge to the center gives the direction.
  x=Block();d.ClearSelection2(true);A(x+.005,.055,.02,false,0);object c=null;Try("dimension",()=>{d.SketchManager.InsertSketch(true);c=d.SketchManager.CreateCircleByRadius(x+.005,.055,0,.001);d.ClearSelection2(true);((SketchPoint)((SketchArc)c).GetCenterPoint2()).Select4(true,null);E(x,.065,.02,true,0);bool ask=sw.GetUserPreferenceToggle(10);sw.SetUserPreferenceToggle(10,false);object dim=null;try{dim=d.AddHorizontalDimension2(x+.003,.045,.02);}finally{sw.SetUserPreferenceToggle(10,ask);}L("  dimension "+(dim!=null));});
  s=Cut("SeedD",.004);Try("select dimension",()=>{var dd=(DisplayDimension)s.GetFirstDisplayDimension();var sub=(Feature)s.GetFirstSubFeature();var ds=(DisplayDimension)sub.GetFirstDisplayDimension();var nm=((Dimension)ds.GetDimension2(0)).FullName;var parts=nm.Split('@');nm=parts[0]+"@"+parts[1];L("  name "+nm);
   M("OfDimension",()=>{if(!d.Extension.SelectByID2(nm,"DIMENSION",0,0,0,true,1,null,0))throw new Exception("select dimension");Fe(s,4);},()=>Lin(4,.006,name:nm));});
 }
 static void Around(){Plate();Feature s=null;double x=0;
  // The seed is 8 mm from the axis of a post.
  Func<double> Post=()=>{double p=Block();A(p+.015,.065,.02,false,0);Sk(()=>Circ(p+.015,.065,.002));Boss("Post"+n,.003);s=Hole(p+.023,.065,.02,"Seed"+n);return p;};
  Action<double> F1=p=>A(p+.017,.065,.0215,true,1);
  x=Post();M("OfCylinder",()=>{F1(x);Fe(s,4);},()=>Cir(5,2*Math.PI,true));
  x=Post();M("EqualInAngle",()=>{F1(x);Fe(s,4);},()=>Cir(4,Deg(120),true));
  x=Post();M("ByStep",()=>{F1(x);Fe(s,4);},()=>Cir(4,Deg(35),false));
  x=Post();M("StepReversed",()=>{F1(x);Fe(s,4);},()=>Cir(4,Deg(35),false,true));
  x=Post();M("OfCircle",()=>{E(x+.017,.065,.023,true,1);Fe(s,4);},()=>Cir(4,Deg(35),false));
  x=Post();d.ClearSelection2(true);A(x+.017,.065,.0215,true,0);d.InsertAxis2(true);var ax=F("Axis1");M("AroundAxis",()=>{Fe(ax,1);Fe(s,4);},()=>Cir(4,Deg(35),false));
  x=Post();M("Second",()=>{F1(x);Fe(s,4);},()=>Cir(4,Deg(35),false,false,true,false,3,Deg(25)));
  x=Post();M("SecondEqual",()=>{F1(x);Fe(s,4);},()=>Cir(3,Deg(35),false,false,true,false,4,Deg(90),true));
  x=Post();M("Symmetric",()=>{F1(x);Fe(s,4);},()=>Cir(4,Deg(35),false,false,true,true));
  x=Post();M("SkipAround",()=>{F1(x);Fe(s,4);},()=>Cir(6,2*Math.PI,true));Skip("SkipAround",2,4);
  x=Post();M("GeometryAround",()=>{F1(x);Fe(s,4);},()=>Cir(4,Deg(35),false,geo:true));
  x=Block();s=Hole(x+.012,.053,.02,"Seed"+n);M("OfEdge",()=>{E(x,.05,.015,true,1);Fe(s,4);},()=>Cir(3,Deg(25),false));
 }
 static void Mirrors(){Plate();Feature s;double x;
  Func<double,Feature> P=q=>{d.ClearSelection2(true);Plane(2).Select2(false,0);return (Feature)d.FeatureManager.InsertRefPlane(8,q,0,0,0,0);};
  Func<bool,object> Mi=geo=>d.FeatureManager.InsertMirrorFeature2(false,geo,false,false,0);
  x=Seeded(out s);var p1=P(x+.015);M("AtPlane",()=>{Fe(s,1);Fe(p1,2);},()=>Mi(false));
  x=Seeded(out s);var p2=P(x+.015);M("MirrorGeometry",()=>{Fe(s,1);Fe(p2,2);},()=>Mi(true));
  x=Block();s=Hole(x+.026,.03,.01,"Seed"+n);M("AtFace",()=>{Fe(s,1);A(x+.03,.065,.015,true,2);},()=>Mi(false));
  x=Seeded(out s);var p4=P(x+.012);var t=Hole(x+.005,.07,.02,"Second"+n);M("OfTwo",()=>{Fe(s,1);Fe(t,1);Fe(p4,2);},()=>Mi(false));
  x=Seeded(out s);var p5=P(x+.015);M("OfFaces",()=>{A(x+.005,.055,.016,true,128);A(x+.006,.055,.018,true,128);Fe(p5,2);},()=>Mi(true));
  x=Seeded(out s);d.ClearSelection2(true);A(x+.02,.07,.02,false,0);Sk(()=>{d.SketchManager.CreatePoint(x+.012,.06,0);d.SketchManager.CreatePoint(x+.02,.075,0);});var pts=(Feature)d.FeatureByPositionReverse(0);L("  points "+pts.GetTypeName2());d.ClearSelection2(true);
  d.SketchManager.InsertSketch(true);if(d.SketchManager.ActiveSketch!=null)d.SketchManager.InsertSketch(true);
  M("OfSketch",()=>{Fe(s,4);Fe(pts,64);},()=>d.FeatureManager.FeatureSketchDrivenPattern(true,false));
 }
 static Feature Own(string name,double x,double y,double w){d.ClearSelection2(true);Plane(0).Select2(false,0);Sk(()=>Rect(x,y,x+w,y+.01));return N(d.FeatureManager.FeatureExtrusion3(true,false,false,0,0,.01,0,false,false,false,false,0,0,false,false,false,false,false,false,true,0,0,false),name);}
 static void BodiesOf(){
  Own("A",.01,.01,.01);M("BodyLinear",()=>{E(.015,.01,.01,true,1);Bo(.015,.015,.005,256);},()=>Lin(3,.015));
  Own("B",.01,.05,.01);M("BodyAround",()=>{E(.01,.05,.005,true,1);Bo(.015,.055,.005,256);},()=>Cir(3,Deg(100),false));
  Own("C",.10,.01,.01);M("BodyAtFace",()=>{Bo(.105,.015,.005,256);A(.11,.015,.005,true,2);},()=>d.FeatureManager.InsertMirrorFeature2(true,false,true,false,0));
  Own("D",.10,.05,.01);M("BodyAtFaceApart",()=>{Bo(.105,.055,.005,256);A(.11,.055,.005,true,2);},()=>d.FeatureManager.InsertMirrorFeature2(true,false,false,false,0));
  Own("G",.10,.09,.01);M("BodyAtPlane",()=>{Bo(.105,.095,.005,256);Fe(Plane(2),2);},()=>d.FeatureManager.InsertMirrorFeature2(true,false,false,false,0));
 }
 [STAThread] static void Main(){o=new StreamWriter(R+"out.txt");j=new StreamWriter(R+"truth.tsv");Process own=null;
  try{own=Process.Start(@"C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS 2025\SOLIDWORKS\SLDWORKS.exe");File.WriteAllText(R+"pid.txt",own.Id.ToString());
   for(int i=0;i<90&&sw==null&&!own.HasExited;i++){Thread.Sleep(2000);sw=(SldWorks)Running("SolidWorks_PID_"+own.Id);}
   if(sw==null)throw new Exception("no own SolidWorks process");
   for(int i=0;i<60&&!sw.StartupProcessCompleted;i++)Thread.Sleep(1000);
   if(sw.GetProcessID()!=own.Id)throw new Exception("foreign process");
   L("revision "+sw.RevisionNumber()+" template "+sw.GetUserPreferenceStringValue(8));

   L("dxf mapping "+sw.GetUserPreferenceToggle(8)+" dimension dialog "+sw.GetUserPreferenceToggle(10));
   Do("linear",Linear);Do("directions",Directions);Do("around",Around);Do("mirrors",Mirrors);Do("bodies",BodiesOf);
  }catch(Exception x){L("fatal "+x);}
  try{if(sw!=null){sw.CloseAllDocuments(true);sw.ExitApp();}}catch(Exception){}o.Close();j.Close();File.WriteAllText(R+"done.txt","ok");}}
