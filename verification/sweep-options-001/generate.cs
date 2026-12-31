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
 // Simple holes on the top of a block.
 static void Hole(string n,double x,double y,double dia,int end,double depth,Action select=null,double offset=0,bool draft=false,bool inward=false,double angle=0,bool reverse=false,bool translate=false,bool flip=false){d.ClearSelection2(true);
  if(!d.Extension.SelectByID2("","FACE",x,y,.03,false,0,null,0))throw new Exception("select face");if(select!=null)select();
  var f=d.FeatureManager.SimpleHole2(dia,true,false,flip,end,0,end==5?offset:depth,0,draft,false,inward,false,angle,0,reverse,false,translate,false,true,true,false,false,false);d.ClearSelection2(true);N(f,n);}
 static void V0(double x,double y,double z){foreach(var b in Bodies())foreach(Edge e in (object[])b.GetEdges())foreach(var q in new[]{e.GetStartVertex(),e.GetEndVertex()}){var v=q as Vertex;if(v!=null&&Dist(v.GetPoint(),x,y,z)<1e-7){((Entity)v).Select2(true,1);return;}}throw new Exception("no vertex");}
 // Sweeps. The path is on the top plane, the profile on the front plane.
 static double X;
 static Feature Sweep(string n,int twist=0,double angle=0,int start=0,int end=0,bool thin=false,double t1=0,double t2=0,int thinType=0,bool merge=true,bool smooth=true,double diameter=0,bool advanced=false,bool tangent=false,int align=0,bool ends=false,int direction=0,bool propagate=false,double curve=.01){
  var p=diameter>0?null:On(Plane(0),"Profile"+n,()=>Rect(X-.002,-.003,X+.002,.003));On(Plane(1),"Path"+n,()=>{Line(X,0,X,.02);if(curve!=0)Line(X,.02,X+curve,.04);});if(p!=null)Pick(p,1);Pick(F("Path"+n),4);
  var f=d.FeatureManager.InsertProtrusionSwept4(propagate,ends,twist,tangent,advanced,start,end,thin,t1,t2,thinType,align,merge,false,true,angle,smooth,diameter>0,diameter,direction);X+=.03;d.ClearSelection2(true);return N(f,n);}
 static void Sweeps(){X=0;Try("Plain",()=>Sweep("Plain"));Try("KeepNormal",()=>Sweep("KeepNormal",1));Try("Twist",()=>Sweep("Twist",8,Deg(70),curve:0));Try("Apart",()=>Sweep("Apart",merge:false));Try("NoSmooth",()=>Sweep("NoSmooth",smooth:false));
  Try("Tangent",()=>Sweep("Tangent",tangent:true));Try("Advanced",()=>Sweep("Advanced",advanced:true));Try("StartNormal",()=>Sweep("StartNormal",start:1));Try("EndNormal",()=>Sweep("EndNormal",end:1));}
 static void Thins(){X=0;Try("Thin0",()=>Sweep("Thin0",thin:true,t1:.0005,t2:.0007,thinType:0));Try("Thin1",()=>Sweep("Thin1",thin:true,t1:.0005,t2:.0007,thinType:1));Try("Thin2",()=>Sweep("Thin2",thin:true,t1:.0005,t2:.0007,thinType:2));Try("Thin3",()=>Sweep("Thin3",thin:true,t1:.0005,t2:.0007,thinType:3));
  Try("Round",()=>Sweep("Round",diameter:.004));Try("RoundThin",()=>Sweep("RoundThin",diameter:.004,thin:true,t1:.0006));Try("Aligned",()=>Sweep("Aligned",align:2));Try("Ends",()=>Sweep("Ends",ends:true));}
 static Feature Above(double h,string n){d.ClearSelection2(true);Plane(0).Select2(false,0);var f=N(d.FeatureManager.InsertRefPlane(8,h,0,0,0,0),n);d.ClearSelection2(true);return f;}
 static Feature Middle,End;
 static Feature Loft(string n,bool closed=false,bool tangent=true,bool rational=false,short start=0,short end=0,double ls=1,double le=1,bool ds=true,bool de=true,bool thin=false,double t1=0,double t2=0,short thinType=0,bool merge=true,int influence=0,bool three=false,bool centre=false,bool guide=false){
  var a=On(Plane(0),"First"+n,()=>Rect(X-.005,-.005,X+.005,.005));var b=three?On(Middle,"Second"+n,()=>Rect(X-.004,-.008,X+.004,.004)):null;var c=On(End,"Last"+n,()=>Rect(X-.003,-.003,X+.003,.003));
  Feature m=null,g=null;if(centre)m=On(Plane(1),"Centre"+n,()=>{d.SketchManager.CreateArc(X-.05,-.02,0,X,0,0,X,-.04,0,1);});if(guide)g=On(Plane(2),"Guide"+n,()=>Line(0,.005,-.04,.003));
  Pick(a,1);if(b!=null)Pick(b,1);Pick(c,1);if(m!=null)Pick(m,4);if(g!=null)Pick(g,2);var f=d.FeatureManager.InsertProtrusionBlend2(closed,tangent,rational,1,start,end,ls,le,ds,de,thin,t1,t2,thinType,merge,false,true,influence);X+=.03;d.ClearSelection2(true);return N(f,n);}
 static void Lofts(){X=0;Middle=Above(.02,"Middle");End=Above(.04,"End");Try("Plain",()=>Loft("Plain"));Try("Three",()=>Loft("Three",three:true));Try("NoTangent",()=>Loft("NoTangent",tangent:false));Try("Smooth",()=>Loft("Smooth",rational:true));
  Try("StartNormal",()=>Loft("StartNormal",start:1,ls:1.5));Try("EndNormal",()=>Loft("EndNormal",end:1,le:.7,de:false));Try("BothNormal",()=>Loft("BothNormal",start:1,end:1,ls:1.2,le:1.3,ds:false));Try("Apart",()=>Loft("Apart",merge:false));}
 static void LoftsMore(){X=0;Middle=Above(.02,"Middle");End=Above(.04,"End");Try("Centre",()=>Loft("Centre",centre:true));Try("Thin0",()=>Loft("Thin0",thin:true,t1:.0005,t2:.0007));Try("Thin2",()=>Loft("Thin2",thin:true,t1:.0005,t2:.0007,thinType:2));Try("Thin3",()=>Loft("Thin3",thin:true,t1:.0005,t2:.0007,thinType:3));}
 // More sweeps through the feature data. Each path and profile is moved by X.
 static Feature Space(string n,Action a){d.ClearSelection2(true);d.SketchManager.Insert3DSketch(true);d.SketchManager.AddToDB=true;a();d.SketchManager.AddToDB=false;d.SketchManager.Insert3DSketch(true);d.ClearSelection2(true);return Last(n);}
 static void Line3(double a,double b,double c,double e,double f,double g){if(d.SketchManager.CreateLine(a,b,c,e,f,g)==null)throw new Exception("line3");}
 static Feature Data(string n,Action<ISweepFeatureData> set,Feature path=null,int guides=0,bool cut=false,double y=0,int twist=0,double angle=0,int align=0,int direction=0,bool propagate=false,bool thin=false){
  double x=X;X+=.03;var p=On(Plane(0),"Profile"+n,()=>Rect(x-.002,y-.003,x+.002,y+.003));if(path==null)path=On(Plane(1),"Path"+n,()=>{Line(x,0,x,.02);Line(x,.02,x+.01,.04);});
  Feature a=guides>0?On(Plane(1),"GuideA"+n,()=>Line(x+.002,0,x+.004,.02)):null,b=guides>1?On(Plane(2),"GuideB"+n,()=>Line(0,.003,.02,.004)):null;
  Pick(p,1);if(a!=null)Pick(a,2);if(b!=null)Pick(b,2);Pick(path,4);
  var f=cut?d.FeatureManager.InsertCutSwept5(propagate,false,twist,false,false,0,0,thin,.0005,.0007,3,align,false,true,angle,true,false,true,false,false,0,direction):d.FeatureManager.InsertProtrusionSwept4(propagate,false,twist,false,false,0,0,thin,.0005,.0007,3,align,true,false,true,angle,true,false,0,direction);d.ClearSelection2(true);N(f,n);
  if(set!=null){var g=(ISweepFeatureData)f.GetDefinition();L("  access "+g.AccessSelections(d,null));set(g);L("  modify "+f.ModifyDefinition(g,d,null));d.ClearSelection2(true);}return f;}
 static Feature Straight(string n){double x=X;return On(Plane(1),"Path"+n,()=>Line(x,0,x,.02));}
 static Feature Through(string n){double x=X;return On(Plane(1),"Path"+n,()=>{Line(x,-.02,x,.02);});}
 static Feature Curved(string n){double x=X;return Space("Path"+n,()=>{Line3(x,0,0,x,0,.02);Line3(x,0,.02,x+.01,.01,.04);});}
 static void SweepData(){X=0;Try("Vector",()=>Data("Vector",g=>{g.TwistControlType=0;g.PathAlignmentType=2;g.SetPathAlignmentDirectionVector(Plane(1));}));
  Try("NormalTwist",()=>Data("NormalTwist",null,Straight("NormalTwist"),twist:9,angle:Deg(50)));
  Try("TwistBack",()=>Data("TwistBack",g=>{g.D1ReverseTwistDir=true;},Straight("TwistBack"),twist:8,angle:Deg(40)));
  Try("MinTwist",()=>Data("MinTwist",null,Curved("MinTwist"),align:10));Try("Natural",()=>Data("Natural",null,Curved("Natural")));
  Try("AllFaces",()=>Data("AllFaces",g=>{g.PathAlignmentType=3;}));Try("Propagate",()=>Data("Propagate",null,propagate:true));}
 static void SweepWays(){X=0;for(int i=0;i<3;i++){int k=i;Try("Way"+k,()=>Data("Way"+k,null,Through("Way"+k),direction:k));}}
 static void SweepWayTwist(){X=0;Try("WayTwist",()=>Data("WayTwist",null,Through("WayTwist"),twist:8,angle:Deg(30),direction:1));}
 static void SweepGuides(){Try("OneGuide",()=>Data("OneGuide",null,Straight("OneGuide"),1));}
 static void SweepGuide2(){Try("FirstGuide",()=>Data("FirstGuide",null,Straight("FirstGuide"),1,twist:2));}
 static void SweepGuide3(){Try("TwoGuides",()=>Data("TwoGuides",null,Straight("TwoGuides"),2,twist:3));}
 static void SweepCuts(){d.ClearSelection2(true);Plane(0).Select2(false,0);Sk(()=>Rect(-.01,-.02,.15,.02));N(d.FeatureManager.FeatureExtrusion3(true,false,false,6,0,.12,0,false,false,false,false,0,0,false,false,false,false,true,false,true,0,0,false),"A");X=0;
  Try("Plain",()=>Data("Plain",null,null,0,true));Try("KeepNormal",()=>Data("KeepNormal",null,null,0,true,twist:1));Try("Thin",()=>Data("Thin",null,null,0,true,thin:true));Try("Twist",()=>Data("Twist",null,Straight("Twist"),0,true,twist:8,angle:Deg(35)));}
 // The path is an edge of a block.
 static void SweepEdge(){Solid("A",0,0,.05,.04,.03);Try("Edge",()=>{E(.025,0,.03,false,4);var f=d.FeatureManager.InsertProtrusionSwept4(false,false,0,false,false,0,0,false,0,0,0,0,true,false,true,0,true,true,.004,0);d.ClearSelection2(true);N(f,"Edge");});
  Try("CutEdge",()=>{E(.025,.04,.03,false,4);var f=d.FeatureManager.InsertCutSwept5(false,true,0,false,false,0,0,false,0,0,0,0,false,true,0,true,false,true,false,true,.006,0);d.ClearSelection2(true);N(f,"CutEdge");});}
 // Sections around the vertical axis.
 static Feature Around(string n,int i,int count,double r){double a=2*Math.PI*i/count,c=Math.Cos(a),s=Math.Sin(a);Func<double,double,double[]> P=(u,v)=>new[]{(.05+u)*c,v,(.05+u)*s};var q=new[]{P(-r,-r),P(r,-r),P(r,r),P(-r,r)};
  return Space(n,()=>{for(int k=0;k<4;k++){var x=q[k];var y=q[(k+1)%4];Line3(x[0],x[1],x[2],y[0],y[1],y[2]);}});}
 static void Ring(bool closed){var all=Enumerable.Range(0,4).Select(i=>Around("Section"+i,i,4,.005+.001*i)).ToArray();foreach(var a in all)Pick(a,1);
  var f=d.FeatureManager.InsertProtrusionBlend2(closed,true,false,1,0,0,1,1,true,true,false,0,0,0,true,false,true,0);d.ClearSelection2(true);N(f,closed?"Closed":"Open");}
 static void LoftGuides(){X=0;Middle=Above(.02,"Middle");End=Above(.04,"End");Try("Guided",()=>Loft("Guided",guide:true));}
 static void LoftGuides2(int k){X=0;Middle=Above(.02,"Middle");End=Above(.04,"End");Try("Influence",()=>Loft("Influence",guide:true,influence:k));}
 static void LoftVector(){X=0;Middle=Above(.02,"Middle");End=Above(.04,"End");Try("Vector",()=>{var a=On(Plane(0),"First",()=>Rect(-.005,-.005,.005,.005));var c=On(End,"Last",()=>Rect(-.003,-.003,.003,.003));Pick(a,1);Pick(c,1);Pick(Plane(0),8);Pick(Plane(0),32);
  var f=d.FeatureManager.InsertProtrusionBlend2(false,true,false,1,2,2,1.1,1.2,true,false,false,0,0,0,true,false,true,0);d.ClearSelection2(true);N(f,"Vector");});}
 static void LoftCuts(){Solid("A",-.02,-.02,.08,.02,.04);End=Above(.04,"End");X=0;Action<string,bool,bool,int> cut=(n,thin,tangent,start)=>{var a=On(Plane(0),"First"+n,()=>Rect(X-.005,-.005,X+.005,.005));var c=On(End,"Last"+n,()=>Rect(X-.003,-.003,X+.003,.003));Pick(a,1);Pick(c,1);
  var f=d.FeatureManager.InsertCutBlend(false,tangent,false,1,(short)start,0,thin,.0005,.0007,3,false,true);X+=.03;d.ClearSelection2(true);N(f,n);};
  Try("Plain",()=>cut("Plain",false,true,0));Try("Thin",()=>cut("Thin",true,true,0));Try("StartNormal",()=>cut("StartNormal",false,false,1));}
 // Offsets from a surface with a single option.
 static void Offsets(){Solid("A",0,0,.12,.06,.03);Try("Reverse",()=>Hole("Reverse",.01,.01,.004,5,0,()=>A(.02,.02,0,true,1),.007,false,false,0,true,false));Try("Translate",()=>Hole("Translate",.03,.01,.004,5,0,()=>A(.02,.02,0,true,1),.007,false,false,0,false,true));
  Try("DraftSurface",()=>Hole("DraftSurface",.05,.01,.004,4,0,()=>A(.02,.02,0,true,1),0,true,false,Deg(2)));Try("DraftOffset",()=>Hole("DraftOffset",.07,.01,.004,5,0,()=>A(.02,.02,0,true,1),.007,true,false,Deg(2),true,false));
  foreach(var q in new[]{new{n="CutReverse",r=true,t=false,x=.01},new{n="CutTranslate",r=false,t=true,x=.03},new{n="CutNone",r=false,t=false,x=.05},new{n="CutBoth",r=true,t=true,x=.07}}){var w=q;Try(w.n,()=>{var top=Above(.03,"Top"+w.n);var k=On(top,"Sketch"+w.n,()=>Rect(w.x,.03,w.x+.005,.035));Pick(k,0);A(.02,.02,0,true,1);
   var f=d.FeatureManager.FeatureCut4(true,false,false,5,0,.006,0,false,false,false,false,0,0,w.r,false,w.t,false,false,false,true,false,false,false,0,0,false,false);d.ClearSelection2(true);N(f,w.n);});}}
 // Sweeps and lofts that continue the faces of a block.
 static void EdgePaths(){int c=0;foreach(int k in new[]{0,3}){int w=k;double z=.02+.03*c++;Try("Align"+w,()=>{string n="Align"+w;var b=Above(z-.02,"Base"+n);b.Select2(false,0);double x=0;Sk(()=>Rect(x,0,x+.05,.04));N(d.FeatureManager.FeatureExtrusion3(true,false,false,0,0,.02,0,false,false,false,false,0,0,false,false,false,false,true,false,true,0,0,false),"Block"+n);
   var p=On(Plane(2),"Profile"+n,()=>Rect(-z-.003,.001,-z+.003,.004));Pick(p,1);if(!d.Extension.SelectByRay(x+.025,-.01,z+.0,0,1,0,.0005,1,true,4,0))throw new Exception("edge");
   var f=d.FeatureManager.InsertProtrusionSwept4(false,false,0,false,false,0,0,false,0,0,0,(short)w,true,false,true,0,true,false,0,0);d.ClearSelection2(true);N(f,n);});}}
 static void LoftFaces(){Solid("A",0,0,.02,.02,.02);Try("Faces",()=>{var e=Above(.05,"End");var c=On(e,"Last",()=>Rect(.005,.005,.015,.015));d.ClearSelection2(true);A(.01,.01,.02,true,1);Pick(c,1);
   var f=d.FeatureManager.InsertProtrusionBlend2(false,true,false,1,3,1,1.1,1.2,true,true,false,0,0,0,true,false,true,0);d.ClearSelection2(true);N(f,"Faces");});}
 [STAThread] static void Main(string[] args){o=new StreamWriter(R+"out.txt");j=new StreamWriter(R+"truth.tsv");Process own=null;
  try{own=Process.Start(@"C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS 2025\SOLIDWORKS\SLDWORKS.exe");File.WriteAllText(R+"pid.txt",own.Id.ToString());
   for(int i=0;i<90&&sw==null&&!own.HasExited;i++){Thread.Sleep(1000);sw=(SldWorks)Running("SolidWorks_PID_"+own.Id);}
   if(sw==null)throw new Exception("no own SolidWorks process");
   for(int i=0;i<60&&!sw.StartupProcessCompleted;i++)Thread.Sleep(1000);
   if(sw.GetProcessID()!=own.Id)throw new Exception("foreign process");
   L("revision "+sw.RevisionNumber());
   var all=new Dictionary<string,Action>{{"sweeps",Sweeps},{"thins",Thins},{"lofts",Lofts},{"loftsmore",LoftsMore},{"sweepdata",SweepData},{"sweepways",SweepWays},{"sweepwaytwist",SweepWayTwist},{"sweepguide",SweepGuides},{"sweepguide2",SweepGuide2},{"sweepguide3",SweepGuide3},{"sweepcuts",SweepCuts},{"sweepedge",SweepEdge},{"loftring",()=>Ring(true)},{"loftopen",()=>Ring(false)},{"loftguide",LoftGuides},{"loftguide1",()=>LoftGuides2(1)},{"loftguide2",()=>LoftGuides2(2)},{"loftguide3",()=>LoftGuides2(3)},{"loftvector",LoftVector},{"loftcuts",LoftCuts},{"offsets",Offsets},{"edgepaths",EdgePaths},{"loftfaces",LoftFaces}};
   var only=File.ReadAllText(R+"only.txt").Split(new[]{' ','\r','\n'},StringSplitOptions.RemoveEmptyEntries);foreach(var x in all)if(only.Length==0||only.Contains(x.Key))Do(x.Key,x.Value);
  }catch(Exception x){L("fatal "+x);}
  try{if(sw!=null){sw.CloseAllDocuments(true);sw.ExitApp();}}catch(Exception){}o.Close();j.Close();File.WriteAllText(R+"done.txt","ok");}}
