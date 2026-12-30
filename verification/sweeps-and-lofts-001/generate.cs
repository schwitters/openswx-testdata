using System; using System.IO; using System.Linq; using System.Collections.Generic; using System.Diagnostics; using System.Runtime.InteropServices; using System.Runtime.InteropServices.ComTypes; using System.Threading;
using SolidWorks.Interop.sldworks; using SolidWorks.Interop.swconst;
class P{
 [DllImport("ole32.dll")] static extern int CreateBindCtx(int r,out IBindCtx c);
 static string R=@"C:\work\scratchpad\openswx-sweeps\"; static SldWorks sw; static StreamWriter o,j; static ModelDoc2 d;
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


 // The feature that a selection of the API belongs to.
 static string Name(object x){if(x==null)return "null";var s=x as Sketch;if(s!=null)x=(Feature)s;var f=x as Feature;if(f!=null)return "\""+f.Name+"\"";return x is Edge?"\"edge\"":"\"other\"";}
 static string Names(object x){var a=x as object[];return "["+(a==null?"":string.Join(",",a.Select(Name)))+"]";}
 static void Save(string v){d.ForceRebuild3(false);
  for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())try{
   var g=f.GetDefinition();var s=g as ISweepFeatureData;var l=g as ILoftFeatureData;string r=null;
   if(s!=null){L("  access "+f.Name+" "+s.AccessSelections(d,null));try{r="\"circle\":"+(s.CircularProfile?"true":"false")+",\"profiles\":["+(s.CircularProfile?"":Name(s.Profile))+"],\"path\":"+Name(s.Path)+",\"guides\":"+Names(s.GuideCurves);}finally{s.ReleaseSelectionAccess();}}
   if(l!=null){L("  access "+f.Name+" "+l.AccessSelections(d,null));try{r="\"profiles\":"+Names(l.Profiles)+",\"guides\":"+Names(l.GuideCurves);}finally{l.ReleaseSelectionAccess();}}
   if(r!=null)j.WriteLine("{\"file\":\""+v+"\",\"feature\":\""+f.Name+"\",\"type\":\""+f.GetTypeName2()+"\","+r+"}");
  }catch(Exception x){L("  definition "+f.Name+" "+x.GetType().Name+" "+x.Message);}
  j.Flush();int e=0,w=0;bool ok=d.Extension.SaveAs(R+v+".SLDPRT",0,3,null,ref e,ref w);L("save "+v+" "+ok+" "+e+" "+w);}
 static void Try(string n,Action a){try{a();}catch(Exception x){L("  error "+n+" "+x.GetType().Name+" "+x.Message);}}
 static void Do(string v,Action a){try{L(v);if(d!=null)sw.CloseDoc(d.GetTitle());d=(ModelDoc2)sw.NewDocument(sw.GetUserPreferenceStringValue(8),0,0,0);a();}catch(Exception x){L("error "+v+" "+x);}Save(v);}

 static Feature Last(string n){return N(d.FeatureByPositionReverse(0),n);}
 // A sketch on a plane that is closed again.
 static Feature On(Feature plane,string n,Action a){d.ClearSelection2(true);plane.Select2(false,0);Sk(a);d.SketchManager.InsertSketch(true);d.ClearSelection2(true);return Last(n);}
 static void Line(double a,double b,double c,double e){if(d.SketchManager.CreateLine(a,b,0,c,e,0)==null)throw new Exception("line");}
 static void Pick(Feature f,int mark){if(!f.Select2(true,mark))throw new Exception("select "+f.Name);}
 static Feature Sweep(string n,double diameter){return N(d.FeatureManager.InsertProtrusionSwept4(false,false,0,false,false,0,0,false,0,0,0,0,true,false,true,0,true,diameter>0,diameter,0),n);}
 static Feature SweepCut(string n,double diameter){return N(d.FeatureManager.InsertCutSwept5(false,false,0,false,false,0,0,false,0,0,0,0,false,true,0,true,false,true,false,diameter>0,diameter,0),n);}
 static Feature Loft(string n){return N(d.FeatureManager.InsertProtrusionBlend2(false,true,false,1,0,0,1,1,true,true,false,0,0,0,true,true,true,0),n);}
 [STAThread] static void Main(){o=new StreamWriter(R+"out.txt");j=new StreamWriter(R+"sketches.jsonl");Process own=null;
  try{own=Process.Start(@"C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS 2025\SOLIDWORKS\SLDWORKS.exe");File.WriteAllText(R+"pid.txt",own.Id.ToString());
   for(int i=0;i<90&&sw==null&&!own.HasExited;i++){Thread.Sleep(2000);sw=(SldWorks)Running("SolidWorks_PID_"+own.Id);}
   if(sw==null)throw new Exception("no own SolidWorks process");
   for(int i=0;i<60&&!sw.StartupProcessCompleted;i++)Thread.Sleep(1000);
   if(sw.GetProcessID()!=own.Id)throw new Exception("foreign process");
   L("revision "+sw.RevisionNumber()+" template "+sw.GetUserPreferenceStringValue(8));


   Do("sweeps",()=>{
     // Profiles are on the front plane. The paths are on the top plane, where the y
     // axis of a sketch is the -z axis of the part.
     Feature front=Plane(0),top=Plane(1);double x=0;
     Action<string> Bent=n=>On(top,n,()=>{Line(x,0,x,.02);Line(x,.02,x+.01,.04);});
     Try("ProfileFirst",()=>{x=.00;var p=On(front,"ProfileA",()=>Rect(x-.002,-.003,x+.002,.003));Bent("PathA");Pick(p,1);Pick(F("PathA"),4);Sweep("ProfileFirst",0);});
     Try("PathFirst",()=>{x=.03;Bent("PathB");On(front,"UnusedB",()=>Circ(x,.015,.001));var p=On(front,"ProfileB",()=>Circ(x,0,.003));Pick(p,1);Pick(F("PathB"),4);Sweep("PathFirst",0);});
     Try("Circle",()=>{x=.06;Bent("PathC");Pick(F("PathC"),4);Sweep("Circle",.004);});
     Try("Spring",()=>{x=.10;var c=On(front,"HelixCircle",()=>Circ(x,0,.01));Pick(c,0);d.InsertHelix(false,true,false,false,0,0,.005,3,0,0);Last("Helix");
       var p=On(top,"ProfileD",()=>Circ(x+.01,0,.001));Pick(p,1);Pick(F("Helix"),4);Sweep("Spring",0);});
     Try("Spatial",()=>{x=.14;var p=On(front,"ProfileE",()=>Circ(x,0,.002));d.ClearSelection2(true);d.SketchManager.Insert3DSketch(true);d.SketchManager.AddToDB=true;
       d.SketchManager.CreateLine(x,0,0,x,0,-.02);d.SketchManager.CreateLine(x,0,-.02,x+.01,.01,-.04);d.SketchManager.AddToDB=false;d.SketchManager.Insert3DSketch(true);d.ClearSelection2(true);Last("PathE");
       Pick(p,1);Pick(F("PathE"),4);Sweep("Spatial",0);});
     Try("Guided",()=>{x=.18;var p=On(front,"ProfileF",()=>Circ(x,0,.004));On(top,"PathF",()=>Line(x,0,x,.03));On(top,"GuideF",()=>Line(x+.004,0,x+.008,.03));
       Pick(p,1);Pick(F("PathF"),4);Pick(F("GuideF"),2);Sweep("Guided",0);});
     Try("Block",()=>{d.ClearSelection2(true);front.Select2(false,0);Sk(()=>Rect(.22,0,.26,.03));Boss("Block",.02);});
     Try("Groove",()=>{x=.23;var p=On(top,"ProfileG",()=>Rect(x-.002,-.002,x+.002,.002));On(front,"PathG",()=>Line(x,0,x,.03));Pick(p,1);Pick(F("PathG"),4);SweepCut("Groove",0);});
     Try("RoundGroove",()=>{x=.25;On(front,"PathH",()=>Line(x,0,x,.03));Pick(F("PathH"),4);SweepCut("RoundGroove",.003);});
     Try("AlongEdge",()=>{d.ClearSelection2(true);E(.24,.03,.02,false,4);Sweep("AlongEdge",.003);});
   });
   Do("lofts",()=>{
     Feature front=Plane(0),top=Plane(1);
     Func<double,string,Feature> Above=(h,n)=>{d.ClearSelection2(true);front.Select2(false,0);return N(d.FeatureManager.InsertRefPlane(8,h,0,0,0,0),n);};
     Feature middle=Above(.02,"Middle"),end=Above(.04,"End");
     Action<double,double> Square=(x,r)=>Rect(x-r,-r,x+r,r);
     Try("Three",()=>{var c=On(end,"EndA",()=>Square(0,.004));var a=On(front,"StartA",()=>Square(0,.008));var b=On(middle,"MiddleA",()=>Square(0,.01));Pick(a,1);Pick(b,1);Pick(c,1);Loft("Three");});
     Try("Reversed",()=>{var a=On(front,"StartB",()=>Square(.04,.008));var b=On(end,"EndB",()=>Square(.04,.004));Pick(b,1);Pick(a,1);Loft("Reversed");});
     Try("GuidedLoft",()=>{var a=On(front,"StartC",()=>Square(.08,.008));var b=On(end,"EndC",()=>Square(.08,.004));var g=On(top,"GuideC",()=>Line(.088,0,.084,-.04));Pick(a,1);Pick(b,1);Pick(g,2);Loft("GuidedLoft");});
   });
  }catch(Exception x){L("fatal "+x);}
  try{if(sw!=null){sw.CloseAllDocuments(true);sw.ExitApp();}}catch(Exception){}o.Close();j.Close();File.WriteAllText(R+"done.txt","ok");}}
