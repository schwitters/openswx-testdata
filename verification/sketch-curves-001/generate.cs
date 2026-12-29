using System; using System.IO; using System.Linq; using System.Collections.Generic; using System.Diagnostics; using System.Runtime.InteropServices; using System.Runtime.InteropServices.ComTypes; using System.Threading;
using SolidWorks.Interop.sldworks; using SolidWorks.Interop.swconst;
class P{
 [DllImport("ole32.dll")] static extern int CreateBindCtx(int r,out IBindCtx c);
 static string R=@"C:\work\scratchpad\openswx-feat\"; static SldWorks sw; static StreamWriter o,j; static ModelDoc2 d;
 static object Running(string name){IBindCtx c;CreateBindCtx(0,out c);IRunningObjectTable t;c.GetRunningObjectTable(out t);IEnumMoniker e;t.EnumRunning(out e);var a=new IMoniker[1];
  while(e.Next(1,a,IntPtr.Zero)==0){string n;a[0].GetDisplayName(c,null,out n);if(n==name){object x;t.GetObject(a[0],out x);return x;}}return null;}
 static void L(string s){o.WriteLine(s);o.Flush();}
 static Feature F(string n){for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())if(f.Name==n)return f;throw new Exception("no feature "+n);}

 static IEnumerable<Body2> Bodies(){var b=(object[])((PartDoc)d).GetBodies2(-1,false);return b==null?new Body2[0]:b.Cast<Body2>();}
 static double Dist(object p,double x,double y,double z){var q=(double[])p;return Math.Sqrt((q[0]-x)*(q[0]-x)+(q[1]-y)*(q[1]-y)+(q[2]-z)*(q[2]-z));}
 static void E(double x,double y,double z,bool app,int mark){foreach(var b in Bodies())foreach(Edge e in ((object[])b.GetEdges()).Cast<Edge>())if(Dist(e.GetClosestPointOn(x,y,z),x,y,z)<1e-6){if(!((Entity)e).Select2(app,mark))throw new Exception("select edge");return;}throw new Exception("no edge "+x+" "+y+" "+z);}
 static void A(double x,double y,double z,bool app,int mark){foreach(var b in Bodies())foreach(Face2 e in ((object[])b.GetFaces()).Cast<Face2>())if(Dist(e.GetClosestPointOn(x,y,z),x,y,z)<1e-6){if(!((Entity)e).Select2(app,mark))throw new Exception("select face");return;}throw new Exception("no face "+x+" "+y+" "+z);}
 static Feature Plane(int n){for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())if(f.GetTypeName2()=="RefPlane"&&n--==0)return f;throw new Exception("plane");}
 static Feature N(object x,string n){var f=x as Feature;if(f==null)throw new Exception("no feature "+n);f.Name=n;L("  "+n+" "+f.GetTypeName2()+" "+f.GetID());return f;}
 static void Sk(Action a){d.SketchManager.InsertSketch(true);d.SketchManager.AddToDB=true;a();d.SketchManager.AddToDB=false;}
 static Feature Boss(string n,double h){return N(d.FeatureManager.FeatureExtrusion3(true,false,false,0,0,h,0,false,false,false,false,0,0,false,false,false,false,true,false,true,0,0,false),n);}
 static Feature Cut(string n,double h){var f=d.FeatureManager.FeatureCut4(true,false,false,h==0?1:0,0,h,0,false,false,false,false,0,0,false,false,false,false,false,false,true,false,false,false,0,0,false,false);return N(f,n);}
 static void Rect(double a,double b,double c,double e){d.SketchManager.CreateCornerRectangle(a,b,0,c,e,0);}
 static void Circ(double x,double y,double r){d.SketchManager.CreateCircleByRadius(x,y,0,r);}

 static string V(double q){return q.ToString("R",System.Globalization.CultureInfo.InvariantCulture);}
 static void Dims(Feature f,string parent,HashSet<string> seen){
  for(var dd=(DisplayDimension)f.GetFirstDisplayDimension();dd!=null;dd=(DisplayDimension)f.GetNextDisplayDimension(dd)){var m=(Dimension)dd.GetDimension2(0);if(m==null)continue;
   var t=(DimensionTolerance)m.Tolerance;string tol="-";try{double a,b;t.GetMinValue2(out a);t.GetMaxValue2(out b);tol=t.Type+" "+V(a)+" "+V(b)+" "+t.GetHoleFitValue()+" "+t.GetShaftFitValue();}catch(Exception x){tol="!"+x.GetType().Name;}
   var v=(double[])m.GetSystemValue3(1,null);var k="D\t"+f.GetID()+"\t"+f.Name+"\t"+f.GetTypeName2()+"\t"+m.Name+"\t"+m.FullName+"\t"+V(v[0])+"\t"+m.GetType()+"\t"+dd.Type2+"\t"+dd.Diametric+"\t"+tol+"\t"+m.DrivenState;if(seen.Add(k))j.WriteLine(k);}
  for(var g=(Feature)f.GetFirstSubFeature();g!=null;g=(Feature)g.GetNextSubFeature())Dims(g,f.Name,seen);}

 static string Id(object x){var i=(int[])x;return i[0]+","+i[1];}
 static string Pt(SketchPoint p){return p==null?"-":Id(p.GetID())+":"+V(p.X)+":"+V(p.Y)+":"+V(p.Z);}
 static string Seg(SketchSegment s){int t=s.GetType();string h=t+"\t"+Id(s.GetID())+"\t"+(s.ConstructionGeometry?1:0)+"\t";
  if(t==0){var l=(SketchLine)s;return h+Pt((SketchPoint)l.GetStartPoint2())+"\t"+Pt((SketchPoint)l.GetEndPoint2());}
  if(t==1){var a=(SketchArc)s;return h+Pt((SketchPoint)a.GetStartPoint2())+"\t"+Pt((SketchPoint)a.GetEndPoint2())+"\t"+Pt((SketchPoint)a.GetCenterPoint2())+"\t"+V(a.GetRadius())+"\t"+a.GetRotationDir()+"\t"+a.IsCircle();}
  if(t==2){var e=(SketchEllipse)s;return h+Pt((SketchPoint)e.GetStartPoint2())+"\t"+Pt((SketchPoint)e.GetEndPoint2())+"\t"+Pt((SketchPoint)e.GetCenterPoint2())+"\t"+Pt((SketchPoint)e.GetMajorPoint2())+"\t"+Pt((SketchPoint)e.GetMinorPoint2());}
  if(t==3){var p=(SketchSpline)s;var q=p.GetPoints2() as object[];return h+(q==null?"none":string.Join("\t",q.Cast<SketchPoint>().Select(Pt)));}
  if(t==4){var x=(SketchText)s;return h+x.Text+"\t"+string.Join(" ",((double[])x.GetCoordinates())==null?new string[0]:((double[])x.GetCoordinates()).Select(V));}
  if(t==5){var e=(SketchParabola)s;return h+Pt((SketchPoint)e.GetStartPoint2())+"\t"+Pt((SketchPoint)e.GetEndPoint2())+"\t"+Pt((SketchPoint)e.GetFocalPoint2())+"\t"+Pt((SketchPoint)e.GetApexPoint2());}
  return h;}
 static void More(SketchSegment s){int t=s.GetType();
  if(t==3||t==5){try{var c=(Curve)s.GetCurve();double a,b;bool cl,pe;c.GetEndParams(out a,out b,out cl,out pe);
    var pts=new List<string>();for(int i=0;i<=16;i++){var q=(double[])c.Evaluate2(a+(b-a)*i/16,0);pts.Add(V(q[0])+":"+V(q[1])+":"+V(q[2]));}j.WriteLine("E\t"+Id(s.GetID())+"\t"+cl+"\t"+V(a)+"\t"+V(b)+"\t"+string.Join("\t",pts));
    var p=c.GetBCurveParams5(false,false,false,cl);object k,z;p.GetKnotPoints(out k);p.GetControlPoints(out z);j.WriteLine("B\t"+Id(s.GetID())+"\t"+p.Dimension+"\t"+p.Order+"\t"+p.Periodic+"\t"+string.Join(" ",((double[])k).Select(V))+"\t"+string.Join(" ",((double[])z).Select(V)));}catch(Exception x){j.WriteLine("B!\t"+x.GetType().Name);}
    if(t==3)try{var u=(SketchSpline)s;j.WriteLine("N\t"+u.IsStyleSpline+"\t"+u.CurveDegree+"\t"+u.CurveType+"\t"+u.IsRationalCurve+"\t"+u.GetSplineHandleCount());}catch(Exception x){j.WriteLine("N!\t"+x.GetType().Name);}}
  if(t==4){var u=(SketchText)s;var f=(TextFormat)u.GetTextFormat();var e=u.GetEdges() as object[];j.WriteLine("T\t"+f.TypeFaceName+"\t"+V(f.CharHeight)+"\t"+f.CharHeightInPts+"\t"+f.Bold+"\t"+f.Italic+"\t"+V(f.WidthFactor)+"\t"+V(f.CharSpacingFactor)+"\t"+u.GetUseDocTextFormat()+"\t"+(e==null?-1:e.Length));}}
 static string Ent(object x){var s=x as SketchSegment;if(s!=null)return "S"+s.GetType()+","+Id(s.GetID());var p=x as SketchPoint;if(p!=null)return "P"+Id(p.GetID());return x==null?"null":"other";}
 static void Sketches(Feature f,HashSet<int> seen){if(seen.Add(f.GetID())){var k=f.GetSpecificFeature2() as Sketch;if(k!=null&&f.GetTypeName2().Contains("rofile")){
    j.WriteLine("K\t"+f.GetID()+"\t"+f.Name+"\t"+f.GetTypeName2()+"\t"+k.Is3D()+"\t"+string.Join(" ",((double[])k.ModelToSketchTransform.ArrayData).Select(V)));
    var g=k.GetSketchSegments() as object[];if(g!=null)foreach(SketchSegment s in g){try{j.WriteLine("G\t"+Seg(s));More(s);}catch(Exception x){j.WriteLine("G!\t"+s.GetType()+"\t"+x.GetType().Name);}}
    var q=k.GetSketchPoints2() as object[];if(q!=null)foreach(SketchPoint p in q)j.WriteLine("P\t"+p.Type+"\t"+Pt(p));
    try{var r=k.RelationManager.GetRelations(0) as object[];if(r!=null)foreach(SketchRelation z in r){var e=z.GetEntities() as object[];j.WriteLine("R\t"+z.GetRelationType()+"\t"+z.Suppressed+"\t"+(e==null?"-":string.Join("\t",e.Select(Ent))));}}catch(Exception x){j.WriteLine("R!\t"+x.GetType().Name);}
    try{for(var b=(DisplayDimension)f.GetFirstDisplayDimension();b!=null;b=(DisplayDimension)f.GetNextDisplayDimension(b)){var m=(Dimension)b.GetDimension2(0);if(m!=null)j.WriteLine("D\t"+m.FullName+"\t"+b.Type2+"\t"+V(((double[])m.GetSystemValue3(1,null))[0])+"\t"+m.DrivenState);}}catch(Exception x){j.WriteLine("D!\t"+x.GetType().Name);}
  }}
  for(var u=(Feature)f.GetFirstSubFeature();u!=null;u=(Feature)u.GetNextSubFeature())Sketches(u,seen);}
 static void Truth(string v){j.WriteLine("FILE\t"+v+"\t"+((Configuration)d.GetActiveConfiguration()).Name);var seen=new HashSet<int>();
   for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())try{Sketches(f,seen);}catch(Exception x){L("  sketch "+v+" "+f.Name+" "+x.GetType().Name);}j.Flush();}
 static void Sketch(double x){A(.2951,.0451,.01,false,0);Sk(()=>Rect(x,.02,x+.008,.028));}
 static void Vx(double x,double y,double z){foreach(var b in Bodies())foreach(Vertex v in ((object[])b.GetVertices()).Cast<Vertex>())if(Dist(v.GetPoint(),x,y,z)<1e-6){((Entity)v).Select2(true,1);return;}throw new Exception("no vertex");}
 static void Save(string v){d.ForceRebuild3(false);int e=0,w=0;bool ok=d.Extension.SaveAs(R+v+".SLDPRT",0,3,null,ref e,ref w);L("save "+v+" "+ok+" "+e+" "+w);Truth(v);}
 static void Tol(string dim,int type,double a,double b){var m=(Dimension)d.Parameter(dim);if(m==null)throw new Exception("no dimension "+dim);var t=(DimensionTolerance)m.Tolerance;t.Type=type;L("  tol "+dim+" "+t.SetValues(a,b)+" "+t.Type);}
 static Edge Ed(double x,double y,double z){foreach(var b in Bodies())foreach(Edge e in ((object[])b.GetEdges()).Cast<Edge>())if(Dist(e.GetClosestPointOn(x,y,z),x,y,z)<1e-6)return e;throw new Exception("no edge");}
 static void Try(string n,Action a){try{a();}catch(Exception x){L("  error "+n+" "+x.GetType().Name+" "+x.Message);}}
 static void Do(string v,Action a){try{L(v);if(d!=null)sw.CloseDoc(d.GetTitle());d=(ModelDoc2)sw.NewDocument(sw.GetUserPreferenceStringValue(8),0,0,0);a();}catch(Exception x){L("error "+v+" "+x);}Save(v);}
 [STAThread] static void Main(){o=new StreamWriter(R+"out.txt");j=new StreamWriter(R+"truth.tsv");j.AutoFlush=true;Process own=null;
  try{own=Process.Start(@"C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS 2025\SOLIDWORKS\SLDWORKS.exe");File.WriteAllText(R+"pid.txt",own.Id.ToString());
   for(int i=0;i<90&&sw==null&&!own.HasExited;i++){Thread.Sleep(2000);sw=(SldWorks)Running("SolidWorks_PID_"+own.Id);}
   if(sw==null)throw new Exception("no own SolidWorks process");
   for(int i=0;i<60&&!sw.StartupProcessCompleted;i++)Thread.Sleep(1000);
   if(sw.GetProcessID()!=own.Id)throw new Exception("foreign process");
   L("revision "+sw.RevisionNumber()+" template "+sw.GetUserPreferenceStringValue(8));


   Do("curves",()=>{var m=d.SketchManager;
     Action<string,int,Action> K=(n,pl,a)=>Try(n,()=>{d.ClearSelection2(true);Plane(pl).Select2(false,0);m.InsertSketch(true);m.AddToDB=true;try{a();}finally{m.AddToDB=false;d.ClearSelection2(true);m.InsertSketch(true);}var f=(Feature)d.FeatureByPositionReverse(0);f.Name=n;L("  "+n+" "+f.GetTypeName2()+" "+f.GetID());});
     Action<string,Action> K3=(n,a)=>Try(n,()=>{d.ClearSelection2(true);m.Insert3DSketch(true);m.AddToDB=true;try{a();}finally{m.AddToDB=false;d.ClearSelection2(true);m.Insert3DSketch(true);}var f=(Feature)d.FeatureByPositionReverse(0);f.Name=n;L("  "+n+" "+f.GetTypeName2()+" "+f.GetID());});
     Func<double,double,double,double,SketchSegment> Ln=(a,b,c,e)=>(SketchSegment)m.CreateLine(a,b,0,c,e,0);
     Func<double[],SketchSegment> Sp=x=>(SketchSegment)m.CreateSpline2(x,false);
     Action<string,object[]> C=(r,x)=>{d.ClearSelection2(true);foreach(var y in x){var u=y as SketchSegment;if(u!=null)u.Select4(true,null);else((SketchPoint)y).Select4(true,null);}d.SketchAddConstraints(r);d.ClearSelection2(true);};
     Action<Action> Quiet=a=>{int k=(int)swUserPreferenceToggle_e.swInputDimValOnCreate;bool old=sw.GetUserPreferenceToggle(k);sw.SetUserPreferenceToggle(k,false);try{a();}finally{sw.SetUserPreferenceToggle(k,old);}};
     K("Two Points",0,()=>Sp(new double[]{.01,.01,0,.05,.03,0}));
     K("Three Points",1,()=>Sp(new double[]{.01,.01,0,.03,.04,0,.06,.01,0}));
     K("Seven Points",2,()=>Sp(new double[]{0,0,0,.01,.02,0,.03,.01,0,.04,.05,0,.06,.04,0,.07,0,0,.09,.01,0}));
     K("Closed Five",0,()=>Sp(new double[]{.02,.02,0,.05,.01,0,.08,.03,0,.06,.07,0,.03,.05,0,.02,.02,0}));
     K("Natural Ends",0,()=>{object st;m.CreateSpline3(new double[]{.01,.01,0,.03,.04,0,.06,.01,0,.08,.02,0},null,null,true,out st);});
     K("Tangency",0,()=>{var x=(SketchSpline)Sp(new double[]{.01,.01,0,.03,.04,0,.06,.01,0,.08,.02,0});var h=x.AddTangencyControl(.03,.04,0);L("   handle "+(h!=null));});
     K("Curvature",0,()=>{var x=(SketchSpline)Sp(new double[]{.01,.01,0,.03,.04,0,.06,.01,0,.08,.02,0});var h=x.AddCurvatureControl(.03,.04,0);L("   handle "+(h!=null));});
     K("Equation",0,()=>m.CreateEquationSpline2("","0.02*sin(x*100)","","0.01","0.06",false,0,0,0,true,true));
     K("Parametric",0,()=>m.CreateEquationSpline2("0.03*cos(t)","0.02*sin(t)","","0","4",false,0,0.01,0.02,true,true));
     K("By Knots",0,()=>{var p=m.CreateSplineParamData();p.Dimension=3;p.Order=4;p.Periodic=0;p.ControlPointsCount=5;object k=new double[]{0,0,0,0,.4,1,1,1,1},c=new double[]{.01,.01,0,.02,.05,0,.04,.06,0,.06,.02,0,.08,.03,0};L("   "+p.SetKnotPoints(k)+" "+p.SetControlPoints(c));var r=m.CreateSplinesByEqnParams2(p) as object[];L("   "+(r==null?-1:r.Length));});
     K("Rational",0,()=>{var p=m.CreateSplineParamData();p.Dimension=4;p.Order=3;p.Periodic=0;p.ControlPointsCount=3;double w=Math.Sqrt(.5);object k=new double[]{0,0,0,1,1,1},c=new double[]{.03,0,0,1,.03*w,.03*w,0,w,0,.03,0,1};L("   "+p.SetKnotPoints(k)+" "+p.SetControlPoints(c));var r=m.CreateSplinesByEqnParams2(p) as object[];L("   "+(r==null?-1:r.Length));});
     K("Conic",0,()=>m.CreateConic(.01,.01,0,.07,.01,0,.04,.06,0,.04,.04,0));
     K("Construction Spline",0,()=>{var x=Sp(new double[]{.01,.01,0,.03,.04,0,.06,.01,0});x.ConstructionGeometry=true;Sp(new double[]{.01,.05,0,.03,.08,0,.06,.05,0});});
     K("Trimmed",0,()=>{var x=Sp(new double[]{0,.02,0,.02,.05,0,.05,.01,0,.08,.03,0});Ln(.035,-.02,.035,.09);m.AddToDB=false;d.ClearSelection2(true);x.Select4(false,null);L("   trim "+m.SketchTrim((int)swSketchTrimChoice_e.swSketchTrimClosest,.079,.029,0));});
     K("Spline And Lines",0,()=>{var a=Ln(0,0,.02,0);var x=Sp(new double[]{.02,0,0,.04,.01,0,.06,.04,0});var b=Ln(.06,.04,.06,.07);m.CreateCircleByRadius(.1,.05,0,.01);m.AddToDB=false;C("sgTANGENT",new object[]{a,x});C("sgTANGENT",new object[]{x,b});C("sgHORIZONTAL2D",new object[]{a});});
     K("Texts",0,()=>{var x=(SketchText)d.InsertSketchText(.01,.02,0,"First",0,0,0,100,100);var y=(SketchText)d.InsertSketchText(.01,.05,0,"Zweite Zeile \u00e4\u00df\u20ac",0,0,0,80,120);var t=(TextFormat)y.GetTextFormat();t.CharHeight=.007;t.TypeFaceName="Arial";t.Bold=true;t.Italic=true;L("   "+y.SetTextFormat(false,t));Ln(0,0,.03,0);});
     K("Text Points",0,()=>{var y=(SketchText)d.InsertSketchText(.01,.05,0,"Pt 24",0,0,0,100,100);var t=(TextFormat)y.GetTextFormat();t.CharHeightInPts=24;t.TypeFaceName="Courier New";L("   "+y.SetTextFormat(false,t));});
     K("Text On Curve",0,()=>{var c=(SketchSegment)m.CreateArc(.05,.02,0,.08,.02,0,.02,.02,0,1);d.ClearSelection2(true);c.Select4(false,null);var y=(SketchText)d.InsertSketchText(0,0,0,"Round",1,0,0,100,100);L("   "+(y!=null));});
     K3("Lines 3D",()=>{m.CreateLine(.01,.02,.03,.04,.05,.06);m.CreateLine(.04,.05,.06,.07,.05,.01);});
     K3("Curves 3D",()=>{m.CreateLine(0,0,0,0,0,.05);m.CreateArc(.05,0,.02,.07,0,.02,.05,.02,.02,1);m.CreateCircleByRadius(.1,.1,.03,.01);m.CreateSpline2(new double[]{0,0,.05,.02,.01,.08,.05,-.01,.06,.08,.02,.02},false);});
     K3("Points 3D",()=>{m.CreatePoint(.09,.08,.07);m.CreatePoint(.01,-.02,.03);});
     K3("Construction 3D",()=>{((SketchSegment)m.CreateLine(0,0,0,.05,.04,.03)).ConstructionGeometry=true;m.CreateCenterLine(.01,.01,.01,.02,.03,.04);m.CreateLine(.05,.04,.03,.06,.04,.03);});
     K3("Relations 3D",()=>{m.AddToDB=false;var a=(SketchSegment)m.CreateLine(.01,.02,.03,.05,.021,.031);var b=(SketchSegment)m.CreateLine(.05,.021,.031,.051,.06,.032);var c=(SketchSegment)m.CreateLine(.051,.06,.032,.052,.061,.08);var e=(SketchSegment)m.CreateLine(.1,.1,.0,.11,.14,.01);
       C("sgALONGX3D",new object[]{a});C("sgALONGY3D",new object[]{b});C("sgALONGZ",new object[]{c});C("sgPARALLEL",new object[]{e,b});
       Quiet(()=>{a.Select4(false,null);var x=d.AddDimension2(.03,.01,.03);L("   dim "+(x!=null));d.ClearSelection2(true);b.Select4(false,null);c.Select4(true,null);x=d.AddDimension2(.07,.05,.05);L("   dim "+(x!=null));});});
     Try("Body",()=>{d.ClearSelection2(true);Plane(0).Select2(false,0);Sk(()=>Rect(.2,.0,.3,.05));Boss("Block",.03);K3("Body Edges 3D",()=>{m.AddToDB=false;d.ClearSelection2(true);E(.25,0,.03,false,0);E(.3,.02,.03,true,0);m.SketchUseEdge3(false,false);m.AddToDB=true;m.CreateLine(.3,.05,.03,.32,.08,.09);});});
   });
  }catch(Exception x){L("fatal "+x);}
  try{if(sw!=null){sw.CloseAllDocuments(true);sw.ExitApp();}}catch(Exception){}o.Close();j.Close();File.WriteAllText(R+"done.txt","ok");}}
