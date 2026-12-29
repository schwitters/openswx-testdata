using System; using System.IO; using System.Linq; using System.Collections.Generic; using System.Diagnostics; using System.Runtime.InteropServices; using System.Runtime.InteropServices.ComTypes; using System.Threading;
using SolidWorks.Interop.sldworks; using SolidWorks.Interop.swconst;
class P{
 [DllImport("ole32.dll")] static extern int CreateBindCtx(int r,out IBindCtx c);
 static string R=@"C:\work\scratchpad\openswx-edges\"; static SldWorks sw; static StreamWriter o,j; static ModelDoc2 d;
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
 // The edges that a feature will replace, given by a point on each of them.
 static string Edges(double[][] points){return "["+string.Join(",",points.Select(p=>Sides(Ed(p[0],p[1],p[2]))))+"]";}
 static string Item(object x){if(x==null)return "null";var e=x as Edge;if(e!=null)return "{\"edge\":"+Sides(e)+"}";var f=x as Face2;if(f!=null)return "{\"face\":"+Label(f)+"}";if(x is Vertex)return "{\"vertex\":["+string.Join(",",((double[])((Vertex)x).GetPoint()).Select(V))+"]}";return "\"other\"";}
 // What the user has selected. Only available while the model is rolled back.
 static string Selected(Feature f){var g=f.GetDefinition();var r=new List<string>();
  var a=g as ISimpleFilletFeatureData2;if(a!=null){a.AccessSelections(d,null);try{for(int i=0;i<a.FilletItemsCount;i++)r.Add(Item(a.GetFilletItemAtIndex(i)));}finally{a.ReleaseSelectionAccess();}}
  var b=g as IVariableFilletFeatureData2;if(b!=null){b.AccessSelections(d,null);try{for(int i=0;i<b.FilletEdgeCount;i++)r.Add(Item(b.GetFilletEdgeAtIndex(i)));}finally{b.ReleaseSelectionAccess();}}
  var c=g as IChamferFeatureData2;if(c!=null){c.AccessSelections(d,null);try{foreach(var o in new[]{c.Edges,c.Faces})if(o is object[])r.AddRange(((object[])o).Select(Item));}finally{c.ReleaseSelectionAccess();}}
  return "["+string.Join(",",r)+"]";}
 static void Save(string v){d.ForceRebuild3(false);int e=0,w=0;bool ok=d.Extension.SaveAs(R+v+".SLDPRT",0,3,null,ref e,ref w);L("save "+v+" "+ok+" "+e+" "+w);
  foreach(var x in made){string z;try{z=Selected(F(x.Item1));}catch(Exception y){L("  selection "+x.Item1+" "+y.GetType().Name+" "+y.Message);z="null";}
   int n=0;try{n=F(x.Item1).GetFaceCount();}catch(Exception){}
   j.WriteLine("{\"file\":\""+v+"\",\"feature\":\""+x.Item1+"\",\"new_faces\":"+n+",\"replaced\":"+x.Item2+",\"selected\":"+z+"}");}j.Flush();}
 static List<Tuple<string,string>> made=new List<Tuple<string,string>>();
 static Edge Ed(double x,double y,double z){foreach(var b in Bodies())foreach(Edge e in ((object[])b.GetEdges()).Cast<Edge>().Reverse())if(Dist(e.GetClosestPointOn(x,y,z),x,y,z)<1e-6)return e;throw new Exception("no edge");}
 static void Try(string n,Action a){try{a();}catch(Exception x){L("  error "+n+" "+x.GetType().Name+" "+x.Message);}}
 static void Do(string v,Action a){made.Clear();try{L(v);if(d!=null)sw.CloseDoc(d.GetTitle());d=(ModelDoc2)sw.NewDocument(sw.GetUserPreferenceStringValue(8),0,0,0);a();}catch(Exception x){L("error "+v+" "+x);}Save(v);}
 [STAThread] static void Main(){o=new StreamWriter(R+"out.txt");j=new StreamWriter(R+"edges.jsonl");Process own=null;
  try{own=Process.Start(@"C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS 2025\SOLIDWORKS\SLDWORKS.exe");File.WriteAllText(R+"pid.txt",own.Id.ToString());
   for(int i=0;i<90&&sw==null&&!own.HasExited;i++){Thread.Sleep(2000);sw=(SldWorks)Running("SolidWorks_PID_"+own.Id);}
   if(sw==null)throw new Exception("no own SolidWorks process");
   for(int i=0;i<60&&!sw.StartupProcessCompleted;i++)Thread.Sleep(1000);
   if(sw.GetProcessID()!=own.Id)throw new Exception("foreign process");
   L("revision "+sw.RevisionNumber()+" template "+sw.GetUserPreferenceStringValue(8));

   Do("fillets",()=>{
     FeatureManager fm=d.FeatureManager;
     Plane(0).Select2(false,0);Sk(()=>Rect(0,0,.7,.1));Boss("Plate",.01);
     // Blocks of 20 x 20 x 15 mm, 40 mm apart. Their top is at z = 25 mm.
     int n=0;Func<double> Block=()=>{double x=.02+.04*n++;d.ClearSelection2(true);A(.001,.099,.01,false,0);Sk(()=>Rect(x,.04,x+.02,.06));Boss("Block"+n,.015);return x;};
     Func<double,double,double,double[]> Q=(x,y,z)=>new[]{x,y,z};
     Action<string,double[][],Func<object>> M=(name,edges,make)=>Try(name,()=>{var before=Edges(edges);d.ClearSelection2(true);var f=N(make(),name);made.Add(Tuple.Create(f.Name,before));});
     Action<double[]> S1=p=>E(p[0],p[1],p[2],true,1);
     Func<int,double,object> Fi=(options,r)=>fm.FeatureFillet3(options,r,0,0,0,0,0,null,null,null,null,null,null,null);
     // The edges of the top of a block and the vertical ones.
     Func<double,double[][]> Top=x=>new[]{Q(x+.01,.04,.025),Q(x+.02,.05,.025),Q(x+.01,.06,.025),Q(x,.05,.025)};
     Func<double,double[][]> Side=x=>new[]{Q(x,.04,.018),Q(x+.02,.04,.018),Q(x+.02,.06,.018),Q(x,.06,.018)};
     double c=.003*(1-Math.Sqrt(.5));
     Func<double,double[][]> Arcs=x=>new[]{Q(x+c,.04+c,.025),Q(x+.02-c,.04+c,.025),Q(x+.02-c,.06-c,.025),Q(x+c,.06-c,.025)};
     {var x=Block();M("OneEdge",new[]{Top(x)[0]},()=>{S1(Top(x)[0]);return Fi(195,.002);});}
     {var x=Block();M("ThreeEdges",Top(x).Take(3).ToArray(),()=>{foreach(var p in Top(x).Take(3))S1(p);return Fi(195,.002);});}
     {var x=Block();M("Corners",Side(x),()=>{foreach(var p in Side(x))S1(p);return Fi(195,.003);});
      M("Propagated",Top(x).Concat(Arcs(x)).ToArray(),()=>{S1(Top(x)[0]);return Fi(195,.001);});}
     {var x=Block();M("OfFace",Top(x),()=>{A(x+.01,.05,.025,false,1);return Fi(195,.002);});}
     {var x=Block();M("Variable",new[]{Top(x)[0]},()=>{S1(Top(x)[0]);return fm.FeatureFillet3(195,.002,0,0,1,0,0,new[]{.001,.003},null,null,null,null,null,null);});}
   });
   Do("blends",()=>{
     FeatureManager fm=d.FeatureManager;
     Plane(0).Select2(false,0);Sk(()=>Rect(0,0,.7,.1));Boss("Plate",.01);
     // Blocks of 20 x 20 x 15 mm, 40 mm apart. Their top is at z = 25 mm.
     int n=0;Func<double> Block=()=>{double x=.02+.04*n++;d.ClearSelection2(true);A(.001,.099,.01,false,0);Sk(()=>Rect(x,.04,x+.02,.06));Boss("Block"+n,.015);return x;};
     Func<double,double,double,double[]> Q=(x,y,z)=>new[]{x,y,z};
     Action<string,double[][],Func<object>> M=(name,edges,make)=>Try(name,()=>{var before=Edges(edges);d.ClearSelection2(true);var f=N(make(),name);made.Add(Tuple.Create(f.Name,before));});
     Action<double[]> S1=p=>E(p[0],p[1],p[2],true,1);
     Func<int,double,object> Fi=(options,r)=>fm.FeatureFillet3(options,r,0,0,0,0,0,null,null,null,null,null,null,null);
     // The edges of the top of a block and the vertical ones.
     Func<double,double[][]> Top=x=>new[]{Q(x+.01,.04,.025),Q(x+.02,.05,.025),Q(x+.01,.06,.025),Q(x,.05,.025)};
     Func<double,double[][]> Side=x=>new[]{Q(x,.04,.018),Q(x+.02,.04,.018),Q(x+.02,.06,.018),Q(x,.06,.018)};
     double c=.003*(1-Math.Sqrt(.5));
     Func<double,double[][]> Arcs=x=>new[]{Q(x+c,.04+c,.025),Q(x+.02-c,.04+c,.025),Q(x+.02-c,.06-c,.025),Q(x+c,.06-c,.025)};
     {var x=Block();M("FaceBlend",new[]{Top(x)[0]},()=>{A(x+.01,.05,.025,false,2);A(x+.01,.04,.018,true,4);return Fi(195,.002);});}
     {var x=Block();M("FaceBlend2",new[]{Top(x)[0]},()=>{A(x+.01,.05,.025,false,2);A(x+.01,.04,.018,true,4);return fm.FeatureFillet3(195,.002,0,0,2,0,0,null,null,null,null,null,null,null);});}
     {var x=Block();M("FullRound",new double[0][],()=>{A(x,.05,.018,false,2);A(x+.01,.05,.025,true,512);A(x+.02,.05,.018,true,4);return fm.FeatureFillet3(195,.002,0,0,3,0,0,null,null,null,null,null,null,null);});}
     {var x=Block();d.ClearSelection2(true);A(x+.01,.05,.025,false,0);Sk(()=>Circ(x+.01,.05,.004));Cut("Hole",.006);
      M("HoleEdge",new[]{Q(x+.014,.05,.025)},()=>{S1(Q(x+.014,.05,.025));return Fi(195,.001);});
      // Both edges of the new face between them.
      M("OnFillet",new[]{Q(x+.015,.05,.025)},()=>{S1(Q(x+.015,.05,.025));return Fi(195,.0005);});}
     Try("Pattern",()=>{d.ClearSelection2(true);A(.001,.099,.01,false,0);Sk(()=>Rect(.02,.01,.03,.02));Boss("Seed",.008);d.ClearSelection2(true);E(.1,0,.01,false,1);F("Seed").Select2(true,4);
      N(fm.FeatureLinearPattern5(3,.03,1,.02,true,false,"","",false,false,false,false,false,false,true,true,false,false,0,0,false,false),"Pattern");
      double x=0;foreach(var q in new[]{.05,-.01})try{Ed(q+.005,.01,.018);x=q;}catch(Exception){}
      M("OnPattern",new[]{Q(x+.005,.01,.018)},()=>{S1(Q(x+.005,.01,.018));return Fi(195,.001);});});
   });
   Do("chamfers",()=>{
     FeatureManager fm=d.FeatureManager;
     Plane(0).Select2(false,0);Sk(()=>Rect(0,0,.7,.1));Boss("Plate",.01);
     // Blocks of 20 x 20 x 15 mm, 40 mm apart. Their top is at z = 25 mm.
     int n=0;Func<double> Block=()=>{double x=.02+.04*n++;d.ClearSelection2(true);A(.001,.099,.01,false,0);Sk(()=>Rect(x,.04,x+.02,.06));Boss("Block"+n,.015);return x;};
     Func<double,double,double,double[]> Q=(x,y,z)=>new[]{x,y,z};
     Action<string,double[][],Func<object>> M=(name,edges,make)=>Try(name,()=>{var before=Edges(edges);d.ClearSelection2(true);var f=N(make(),name);made.Add(Tuple.Create(f.Name,before));});
     Action<double[]> S1=p=>E(p[0],p[1],p[2],true,1);
     Func<int,double,object> Fi=(options,r)=>fm.FeatureFillet3(options,r,0,0,0,0,0,null,null,null,null,null,null,null);
     // The edges of the top of a block and the vertical ones.
     Func<double,double[][]> Top=x=>new[]{Q(x+.01,.04,.025),Q(x+.02,.05,.025),Q(x+.01,.06,.025),Q(x,.05,.025)};
     Func<double,double[][]> Side=x=>new[]{Q(x,.04,.018),Q(x+.02,.04,.018),Q(x+.02,.06,.018),Q(x,.06,.018)};
     double c=.003*(1-Math.Sqrt(.5));
     Func<double,double[][]> Arcs=x=>new[]{Q(x+c,.04+c,.025),Q(x+.02-c,.04+c,.025),Q(x+.02-c,.06-c,.025),Q(x+c,.06-c,.025)};
     {var x=Block();M("ChamferAngle",new[]{Top(x)[0],Top(x)[1]},()=>{S1(Top(x)[0]);S1(Top(x)[1]);return fm.InsertFeatureChamfer(4,1,.002,Math.PI/6,0,0,0,0);});}
     {var x=Block();M("ChamferTwo",new[]{Top(x)[0]},()=>{S1(Top(x)[0]);return fm.InsertFeatureChamfer(4,2,.001,Math.PI/4,.003,.001,.003,0);});}
     {var x=Block();M("ChamferVertex",new double[0][],()=>{foreach(var b in Bodies())foreach(Vertex v in ((object[])b.GetVertices()).Cast<Vertex>())if(Dist(v.GetPoint(),x,.04,.025)<1e-6)((Entity)v).Select2(false,1);return fm.InsertFeatureChamfer(4,3,.002,Math.PI/4,0,.002,.003,.004);});}
     {var x=Block();M("ChamferFace",Top(x),()=>{A(x+.01,.05,.025,false,1);return fm.InsertFeatureChamfer(4,1,.002,Math.PI/4,0,0,0,0);});}
     {var x=Block();M("Corners2",Side(x),()=>{foreach(var p in Side(x))S1(p);return Fi(195,.003);});
      M("ChamferPropagated",Top(x).Concat(Arcs(x)).ToArray(),()=>{S1(Top(x)[0]);return fm.InsertFeatureChamfer(4,1,.001,Math.PI/4,0,0,0,0);});}
   });
  }catch(Exception x){L("fatal "+x);}
  try{if(sw!=null){sw.CloseAllDocuments(true);sw.ExitApp();}}catch(Exception){}o.Close();j.Close();File.WriteAllText(R+"done.txt","ok");}}
