using System; using System.IO; using System.Linq; using System.Collections.Generic; using System.Diagnostics; using System.Runtime.InteropServices; using System.Runtime.InteropServices.ComTypes; using System.Threading;
using SolidWorks.Interop.sldworks; using SolidWorks.Interop.swconst;
class P{
 [DllImport("ole32.dll")] static extern int CreateBindCtx(int r,out IBindCtx c);
 static string R=@"C:\work\scratchpad\openswx-threads\"; static SldWorks sw; static StreamWriter o,j; static ModelDoc2 d;
 static object Running(string name){IBindCtx c;CreateBindCtx(0,out c);IRunningObjectTable t;c.GetRunningObjectTable(out t);IEnumMoniker e;t.EnumRunning(out e);var a=new IMoniker[1];
  while(e.Next(1,a,IntPtr.Zero)==0){string n;a[0].GetDisplayName(c,null,out n);if(n==name){object x;t.GetObject(a[0],out x);return x;}}return null;}
 static Stopwatch W=Stopwatch.StartNew(); static void L(string s){o.WriteLine(((int)W.Elapsed.TotalSeconds)+" "+s);o.Flush();}
 static Feature F(string n){for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature()){if(f.Name==n)return f;for(var c=(Feature)f.GetFirstSubFeature();c!=null;c=(Feature)c.GetNextSubFeature())if(c.Name==n)return c;}throw new Exception("no feature "+n);}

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


 static string V(double x){return x.ToString("R",System.Globalization.CultureInfo.InvariantCulture);}
 static string Vs(IEnumerable<double> x){return "["+string.Join(",",x.Select(V))+"]";}
 static string T(string x){return "\""+(x??"").Replace("\\","\\\\").Replace("\"","\\\"")+"\"";}
 static void Thread_(string v,string parent,Feature f){
  var g=f.GetDefinition() as ICosmeticThreadFeatureData;if(g==null)return;
  string edge="null";L("  access "+f.Name+" "+g.AccessSelections(d,null));
  try{var e=g.Edge as Edge;if(e!=null){var c=(Curve)e.GetCurve();if(c.IsCircle())edge=Vs((double[])c.CircleParams);}}finally{g.ReleaseSelectionAccess();}
  var t=g.PatternedTransforms as object[];
  j.WriteLine("{\"file\":\""+v+"\",\"feature\":"+T(f.Name)+",\"parent\":"+T(parent)+",\"id\":"+f.GetID()+",\"suppressed\":"+(f.IsSuppressed()?"true":"false")
   +",\"diameter\":"+V(g.Diameter)+",\"diameter_type\":"+g.DiameterType+",\"end\":"+g.EndCondition+",\"depth\":"+V(g.BlindDepth)+",\"standard\":"+g.Standard+",\"type\":"+T(g.StandardType)+",\"size\":"+T(g.Size)+",\"callout\":"+T(g.ThreadCallout)
   +",\"edge\":"+edge+",\"copies\":["+(t==null?"":string.Join(",",t.Select(m=>Vs((double[])((MathTransform)m).ArrayData))))+"]}");j.Flush();}
 static void Threads(string v){
  for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature()){
   Try("thread "+f.Name,()=>Thread_(v,"",f));
   for(var c=(Feature)f.GetFirstSubFeature();c!=null;c=(Feature)c.GetNextSubFeature()){var x=c;Try("thread "+c.Name,()=>Thread_(v,f.Name,x));}}}
 static void Save(string v){d.ForceRebuild3(false);Threads(v);
  int e=0,w=0;bool ok=d.Extension.SaveAs(R+v+".SLDPRT",0,3,null,ref e,ref w);L("save "+v+" "+ok+" "+e+" "+w);}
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
 [STAThread] static void Main(){o=new StreamWriter(R+"out.txt");j=new StreamWriter(R+"threads.jsonl");Process own=null;
  try{own=Process.Start(@"C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS 2025\SOLIDWORKS\SLDWORKS.exe");File.WriteAllText(R+"pid.txt",own.Id.ToString());
   for(int i=0;i<90&&sw==null&&!own.HasExited;i++){Thread.Sleep(2000);sw=(SldWorks)Running("SolidWorks_PID_"+own.Id);}
   if(sw==null)throw new Exception("no own SolidWorks process");
   for(int i=0;i<60&&!sw.StartupProcessCompleted;i++)Thread.Sleep(1000);
   if(sw.GetProcessID()!=own.Id)throw new Exception("foreign process");
   L("revision "+sw.RevisionNumber()+" template "+sw.GetUserPreferenceStringValue(8));


   Do("threads",()=>{
     Feature front=Plane(0),top=Plane(1);const int none=-2,din=4,iso=8;
     Action<string,double,double,double,int,string,string,double,int,double,string> Cosmetic=(n,x,y,z,standard,type,size,dia,end,depth,note)=>Try(n,()=>{
       d.ClearSelection2(true);E(x,y,z,false,0);N(d.FeatureManager.InsertCosmeticThread3(standard,type,size,dia,end,depth,note),n);});
     // The holes are part of the plate. The last text has a comma as in some countries.
     d.ClearSelection2(true);front.Select2(false,0);
     Sk(()=>{Rect(0,0,.10,.04);Circ(.01,.01,.0025);Circ(.03,.01,.00425);Circ(.05,.01,.0034);Circ(.07,.01,.0025);Circ(.09,.01,.0025);Circ(.01,.03,.0025);Circ(.03,.03,.0025);});Boss("Plate",.02);
     Cosmetic("Free",.0125,.01,.02,none,"","",.006,0,.01,"M6 own text");
     Cosmetic("Sized",.03425,.01,.02,din,"Machine Threads","M10",.01,0,.012,"");
     Cosmetic("Through",.0534,.01,.02,iso,"Machine Threads","M8",.008,2,.001,"");
     Cosmetic("UpToNext",.0725,.01,.02,iso,"Tapped Hole","M6",.006,1,.01,"");
     Cosmetic("FromBelow",.0925,.01,0,none,"","",.006,0,.008,"M6x0,75 fine");
     Cosmetic("TwoDiameters",.0125,.03,.02,none,"","",.006,3,.002,"free text");
     Cosmetic("Suppressed",.0325,.03,.02,none,"","",.006,0,.01,"M6");
     Try("suppress",()=>{var f=F("Suppressed");f.Select2(false,0);L("  suppress "+d.EditSuppress2());});
     Try("Bolt",()=>{d.ClearSelection2(true);front.Select2(false,0);Sk(()=>Circ(.13,.02,.004));Boss("Bolt",.03);});
     Cosmetic("External",.134,.02,.03,din,"Machine Threads","M8",.0065,0,.015,"");
     Cosmetic("ExternalFree",.134,.02,0,none,"","",.0066,0,.005,"M8x1 left");
     // Four holes around the axis of a block. The sketch plane is its lower side.
     Try("Block",()=>{d.ClearSelection2(true);front.Select2(false,0);Sk(()=>{Rect(.20,-.02,.24,.02);Circ(.22,0,.004);});Boss("Block",.02);});
     Try("Side",()=>{d.ClearSelection2(true);top.Select2(false,0);var side=(Feature)d.FeatureManager.InsertRefPlane(8,.02,0,0,0,0);d.ClearSelection2(true);side.Select2(false,0);Sk(()=>Circ(.22,-.01,.0025));
       N(d.FeatureManager.FeatureCut4(true,false,false,0,0,.01,0,false,false,false,false,0,0,false,false,false,false,false,false,true,false,false,false,0,0,false,false),"Side");});
     Cosmetic("SideThread",.2225,.02,.01,none,"","",.006,0,.007,"M6");
     Try("Around",()=>{d.ClearSelection2(true);A(.224,0,.01,false,1);Pick(F("Side"),4);Pick(F("SideThread"),4);N(d.FeatureManager.FeatureCircularPattern5(3,Math.PI/2,false,"",false,false,false,false,false,false,1,0,"",false),"Around");});
     // Tapped holes of the hole wizard: a single one, one at three places, and
     // one that a linear and one that a circular pattern repeats
     Action<string> Tap=n=>N(d.FeatureManager.HoleWizard5((int)swWzdGeneralHoleTypes_e.swWzdTap,(int)swWzdHoleStandards_e.swStandardISO,(int)swWzdHoleStandardFastenerTypes_e.swStandardISOTappedHole,"M6",0,.005,.016,-1,
       .012,-1,-1,-1,-1,2.0594885173533,(int)swWzdHoleCosmeticThreadTypes_e.swCosmeticThreadWithCallout,0,-1,-1,-1,-1,"",false,true,true,true,true,false),n);
     Action<double,double,double,double,double,double> Ray=(x,y,z,u,v,w)=>{d.ClearSelection2(true);L("  ray "+d.Extension.SelectByRay(x,y,z,u,v,w,.0005,(int)swSelectType_e.swSelFACES,false,0,0));};
     Action<string,double> Base=(n,x)=>{d.ClearSelection2(true);front.Select2(false,0);Sk(()=>Rect(x,0,x+.04,.04));Boss("Block"+n,.03);};
     Try("Tapped",()=>{Base("Tapped",.30);Ray(.32,.02,.05,0,0,-1);Tap("Tapped");});
     Try("TappedThree",()=>{Base("TappedThree",.35);Ray(.36,.01,.05,0,0,-1);Tap("TappedThree");
       for(var c=(Feature)F("TappedThree").GetFirstSubFeature();c!=null;c=(Feature)c.GetNextSubFeature()){var k=c.GetSpecificFeature2() as Sketch;if(k==null)continue;var q=k.GetSketchPoints2() as object[];if(q==null||q.Length!=1)continue;
         d.ClearSelection2(true);c.Select2(false,0);d.EditSketch();d.SketchManager.AddToDB=true;d.SketchManager.CreatePoint(.38,.01,0);d.SketchManager.CreatePoint(.36,.025,0);d.SketchManager.AddToDB=false;d.SketchManager.InsertSketch(true);break;}});
     Try("TappedRow",()=>{Base("TappedRow",.40);Ray(.41,.01,.05,0,0,-1);Tap("TappedRow");d.ClearSelection2(true);E(.42,0,.03,false,1);Pick(F("TappedRow"),4);
       N(d.FeatureManager.FeatureLinearPattern5(2,.015,1,.01,false,false,"","",false,false,false,false,true,true,false,false,false,false,0,0,false,false),"Row");});
     Try("TappedAround",()=>{d.ClearSelection2(true);front.Select2(false,0);Sk(()=>{Rect(.45,-.03,.51,.03);Circ(.48,0,.004);});Boss("BlockTappedAround",.02);Ray(.49,.05,.01,0,-1,0);Tap("TappedAround");
       d.ClearSelection2(true);A(.484,0,.01,false,1);Pick(F("TappedAround"),4);N(d.FeatureManager.FeatureCircularPattern5(3,Math.PI/2,false,"",false,false,false,false,false,false,1,0,"",false),"TappedAroundPattern");});
   });
  }catch(Exception x){L("fatal "+x);}
  try{if(sw!=null){sw.CloseAllDocuments(true);sw.ExitApp();}}catch(Exception){}o.Close();j.Close();File.WriteAllText(R+"done.txt","ok");}}
