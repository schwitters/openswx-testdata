using System; using System.IO; using System.Linq; using System.Collections.Generic; using System.Diagnostics; using System.Runtime.InteropServices; using System.Runtime.InteropServices.ComTypes; using System.Threading;
using SolidWorks.Interop.sldworks;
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
 static Feature Last(){return (Feature)d.FeatureByPositionReverse(0);}
 static string X(Func<Feature> g){try{var f=g();return f==null?"-":f.GetID()+":"+f.Name;}catch(Exception x){return "!"+x.GetType().Name;}}
 static string V(params double[] v){return string.Join(" ",v.Select(q=>q.ToString("R",System.Globalization.CultureInfo.InvariantCulture)));}
 static void Save(string v){d.ForceRebuild3(false);int e=0,w=0;bool ok=d.Extension.SaveAs(R+v+".SLDPRT",0,3,null,ref e,ref w);L("save "+v+" "+ok+" "+e+" "+w);
  j.WriteLine("FILE\t"+v);
  for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())j.WriteLine("F\t"+f.GetID()+"\t"+f.Name+"\t"+f.GetTypeName2());
  foreach(var b in Bodies())foreach(Face2 a in ((object[])b.GetFaces()).Cast<Face2>()){var k=new List<string>();
   var es=(object[])a.GetEdges();if(es!=null)foreach(Edge g in es.Cast<Edge>()){var p=(Vertex)g.GetStartVertex();var q=(Vertex)g.GetEndVertex();
    if(p!=null)k.Add(V((double[])p.GetPoint()));if(q!=null)k.Add(V((double[])q.GetPoint()));if(p==null){var c=(Curve)g.GetCurve();if(c.IsCircle()){var t=(double[])c.CircleParams;k.Add(V(t[0],t[1],t[2],t[6]));}else k.Add("closed");}}
   j.WriteLine("A\t"+b.Name+"\t"+X(()=>(Feature)a.GetFeature())+"\t"+X(()=>a.GetSeedFeature())+"\t"+X(()=>(Feature)a.GetPatternSeedFeature())+"\t"+string.Join(";",k.Distinct()));}
  j.Flush();}
 static void Do(string v,Action a){try{L(v);if(d!=null)sw.CloseDoc(d.GetTitle());d=(ModelDoc2)sw.NewDocument(sw.GetUserPreferenceStringValue(8),0,0,0);a();}catch(Exception x){L("error "+v+" "+x);}Save(v);}
 [STAThread] static void Main(){o=new StreamWriter(R+"out.txt");j=new StreamWriter(R+"truth.tsv");Process own=null;
  try{own=Process.Start(@"C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS 2025\SOLIDWORKS\SLDWORKS.exe");File.WriteAllText(R+"pid.txt",own.Id.ToString());
   for(int i=0;i<90&&sw==null&&!own.HasExited;i++){Thread.Sleep(2000);sw=(SldWorks)Running("SolidWorks_PID_"+own.Id);}
   if(sw==null)throw new Exception("no own SolidWorks process");
   for(int i=0;i<60&&!sw.StartupProcessCompleted;i++)Thread.Sleep(1000);
   if(sw.GetProcessID()!=own.Id)throw new Exception("foreign process");
   L("revision "+sw.RevisionNumber()+" template "+sw.GetUserPreferenceStringValue(8));

   Do("patterns",()=>{Plane(0).Select2(false,0);Sk(()=>Rect(-.05,-.03,.05,.03));Boss("Plate",.01);
     A(0,0,.01,false,0);Sk(()=>Circ(-.045,-.025,.002));Cut("Hole",0);
     E(0,-.03,.01,false,1);F("Hole").Select2(true,4);N(d.FeatureManager.FeatureLinearPattern5(3,.01,1,.01,false,false,"","",false,false,false,false,true,true,false,false,false,false,0,0,false,false),"LinearPattern");
     A(0,0,.01,false,0);Sk(()=>Circ(0,0,.006));Boss("Hub",.004);
     A(0,.02,.01,false,0);Sk(()=>Circ(.012,0,.0015));Boss("Pin",.003);
     A(.006,0,.012,false,1);F("Pin").Select2(true,4);N(d.FeatureManager.FeatureCircularPattern5(5,2*Math.PI,false,"",false,true,false,false,false,false,1,0,"",false),"CircularPattern");
     A(0,.02,.01,false,0);Sk(()=>Rect(.03,.01,.04,.015));Cut("Pocket",.004);
     E(.03,.01,.008,false,1);N(d.FeatureManager.FeatureFillet3(194,.001,0,0,0,0,0,null,null,null,null,null,null,null),"PocketFillet");
     d.ClearSelection2(true);Plane(2).Select2(false,2);F("Pocket").Select2(true,1);F("PocketFillet").Select2(true,1);N(d.FeatureManager.InsertMirrorFeature2(false,false,false,false,0),"Mirror");
     E(.05,.03,.005,false,1);N(d.FeatureManager.FeatureFillet3(194,.004,0,0,0,0,0,null,null,null,null,null,null,null),"Fillet");
     E(-.05,.03,.005,false,0);N(d.FeatureManager.InsertFeatureChamfer(4,1,.003,Math.PI/4,0,0,0,0),"Chamfer");});
   Do("shell",()=>{Plane(0).Select2(false,0);Sk(()=>Rect(0,0,.04,.03));Boss("Block",.02);E(0,0,.01,false,1);N(d.FeatureManager.FeatureFillet3(194,.005,0,0,0,0,0,null,null,null,null,null,null,null),"Fillet");
     A(.02,.015,.02,false,1);d.InsertFeatureShell(.002,false);N(Last(),"Shell");
     A(.02,0,.01,false,0);Sk(()=>Circ(.02,.01,.003));Cut("Hole",0);});
   Do("merged-split",()=>{Plane(0).Select2(false,0);Sk(()=>Rect(0,0,.02,.02));Boss("Left",.01);
     Plane(0).Select2(false,0);Sk(()=>Rect(.02,0,.04,.02));Boss("Right",.01);
     A(.01,.01,.01,false,0);Sk(()=>Rect(.018,-.001,.022,.021));Cut("Groove",.003);
     A(0,.01,.005,false,0);Sk(()=>Circ(-.005,.01,.002));Boss("Peg",.005);});
   Do("derived",()=>{if(((PartDoc)d).InsertPart3(R+"patterns.SLDPRT",1,"")==null)throw new Exception("insert");foreach(var x in new[]{0}){for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())L("   "+f.Name+" "+f.GetTypeName2());}
     A(0,-.02,.01,false,0);Sk(()=>Rect(-.005,-.024,.005,-.018));Cut("OwnCut",.002);
     E(.05,-.03,.005,false,1);N(d.FeatureManager.FeatureFillet3(194,.003,0,0,0,0,0,null,null,null,null,null,null,null),"OwnFillet");});
  }catch(Exception x){L("fatal "+x);}
  try{if(sw!=null){sw.CloseAllDocuments(true);sw.ExitApp();}}catch(Exception){}o.Close();j.Close();File.WriteAllText(R+"done.txt","ok");}}
