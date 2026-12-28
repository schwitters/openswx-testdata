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
 static void Truth(string v){j.WriteLine("FILE\t"+v+"\t"+((Configuration)d.GetActiveConfiguration()).Name);var seen=new HashSet<string>();for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())Dims(f,"",seen);j.Flush();}
 static void Save(string v){d.ForceRebuild3(false);int e=0,w=0;bool ok=d.Extension.SaveAs(R+v+".SLDPRT",0,3,null,ref e,ref w);L("save "+v+" "+ok+" "+e+" "+w);Truth(v);}
 static void Tol(string dim,int type,double a,double b){var m=(Dimension)d.Parameter(dim);if(m==null)throw new Exception("no dimension "+dim);var t=(DimensionTolerance)m.Tolerance;t.Type=type;L("  tol "+dim+" "+t.SetValues(a,b)+" "+t.Type);}
 static Edge Ed(double x,double y,double z){foreach(var b in Bodies())foreach(Edge e in ((object[])b.GetEdges()).Cast<Edge>())if(Dist(e.GetClosestPointOn(x,y,z),x,y,z)<1e-6)return e;throw new Exception("no edge");}
 static void Try(string n,Action a){try{a();}catch(Exception x){L("  error "+n+" "+x.GetType().Name+" "+x.Message);}}
 static void Do(string v,Action a){try{L(v);if(d!=null)sw.CloseDoc(d.GetTitle());d=(ModelDoc2)sw.NewDocument(sw.GetUserPreferenceStringValue(8),0,0,0);a();}catch(Exception x){L("error "+v+" "+x);}Save(v);}
 [STAThread] static void Main(){o=new StreamWriter(R+"out.txt");j=new StreamWriter(R+"truth.tsv");Process own=null;
  try{own=Process.Start(@"C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS 2025\SOLIDWORKS\SLDWORKS.exe");File.WriteAllText(R+"pid.txt",own.Id.ToString());
   for(int i=0;i<90&&sw==null&&!own.HasExited;i++){Thread.Sleep(2000);sw=(SldWorks)Running("SolidWorks_PID_"+own.Id);}
   if(sw==null)throw new Exception("no own SolidWorks process");
   for(int i=0;i<60&&!sw.StartupProcessCompleted;i++)Thread.Sleep(1000);
   if(sw.GetProcessID()!=own.Id)throw new Exception("foreign process");
   L("revision "+sw.RevisionNumber()+" template "+sw.GetUserPreferenceStringValue(8));


   Do("dimensions",()=>{
     Plane(0).Select2(false,0);Sk(()=>Rect(-.05,-.03,.05,.03));N(d.FeatureManager.FeatureExtrusion3(false,false,false,0,0,.012,.007,true,false,false,false,3*Math.PI/180,0,false,false,false,false,true,false,true,0,0,false),"TwoSides");
     A(0,0,.012,false,0);Sk(()=>Circ(0,0,.01));Boss("Hub",.006);
     A(0,0,.018,false,0);Sk(()=>Circ(0,0,.004));Cut("Blind",.009);
     E(.004,0,.018,false,0);N(d.FeatureManager.InsertFeatureChamfer(4,1,.0015,Math.PI/6,0,0,0,0),"Chamfer");
     E(.01,0,.018,false,1);N(d.FeatureManager.FeatureFillet3(194,.0025,0,0,0,0,0,null,null,null,null,null,null,null),"Fillet");
     Plane(1).Select2(false,0);Sk(()=>{Rect(.07,0,.08,.01);d.SketchManager.CreateCenterLine(.06,0,0,.06,.02,0);});N(d.FeatureManager.FeatureRevolve2(true,true,false,false,false,false,0,0,4.5,0,false,false,0,0,0,0,0,false,true,true),"Revolve");
     Plane(0).Select2(false,0);N(d.FeatureManager.InsertRefPlane(8,.025,0,0,0,0),"Offset");
     Try("tol",()=>{Tol("D1@TwoSides",4,-.0002,.0002);Tol("D1@Fillet",2,-.0001,.0003);Tol("D1@Hub",3,-.0004,.0005);Tol("D1@Blind",1,0,0);});
     d.ClearSelection2(true);
     Try("config",()=>{var c=((Configuration)d.GetActiveConfiguration()).Name;d.AddConfiguration3("Second","","",0);var m=(Dimension)d.Parameter("D1@Hub");L("  set "+m.SetSystemValue3(.008,1,null));d.ForceRebuild3(false);Truth("dimensions#Second");d.ShowConfiguration2(c);});});
   Do("sheet",()=>{
     Plane(0).Select2(false,0);Sk(()=>Rect(0,0,.08,.05));var cba=d.FeatureManager.CreateCustomBendAllowance();cba.Type=2;cba.KFactor=.45;N(d.FeatureManager.InsertSheetMetalBaseFlange2(.002,false,.003,.02,.01,false,0,0,1,cba,true,0,.0001,.0001,.5,true,false,true,true),"Base");
     Try("edge",()=>{double z=0;Edge e=null;foreach(var q in new[]{0.0,.002,-.002})try{e=Ed(.08,.025,q);z=q;if(q!=0)break;}catch{}
       var sk=d.InsertSketchForEdgeFlange(e,Math.PI/2,false);L("  sketch "+(sk!=null));var sf=sk as Feature;d.SketchManager.InsertSketch(true);if(sf==null)sf=(Feature)d.FeatureByPositionReverse(0);L("  "+sf.Name);
       N(d.FeatureManager.InsertSheetMetalEdgeFlange2(new object[]{e},new object[]{sf},129,Math.PI/2,.004,1,.02,2,.5,.001,.001,2,null),"EdgeFlange");});
     Try("bend",()=>{A(.03,.025,0,false,0);Sk(()=>d.SketchManager.CreateLine(.02,0,0,.02,.05,0));N(d.FeatureManager.InsertSheetMetal3dBend(1.0,false,.005,false,(short)2,null),"SketchedBend");});});
   Do("wizard",()=>{
     Plane(0).Select2(false,0);Sk(()=>Rect(0,0,.06,.04));Boss("Block",.03);
     A(.03,.02,.03,false,0);
     var h=d.FeatureManager.HoleWizard5((int)swWzdGeneralHoleTypes_e.swWzdTap,(int)swWzdHoleStandards_e.swStandardISO,(int)swWzdHoleStandardFastenerTypes_e.swStandardISOTappedHole,"M6",0,.005,.016,-1,.012,.006,2.0594885173533,0,0,0,0,0,0,0,0,0,"",false,true,true,true,true,false);N(h,"Tapped");
     E(0,0,.015,false,1);N(d.FeatureManager.FeatureFillet3(194,.003,0,0,0,0,0,null,null,null,null,null,null,null),"Fillet");});
   Do("tolerances",()=>{int[] ty={0,1,2,3,4,5,6,7,8,9,10,11};
     Plane(0).Select2(false,0);Sk(()=>Rect(0,0,.13,.02));Boss("Plate",.01);
     for(int n=0;n<ty.Length;n++){int q=n;A(.125,.001,.01,false,0);Sk(()=>Circ(.005+q*.01,.01,.003));Boss("T"+ty[n],.002+.001*n);
       Try("t"+n,()=>{var m=(Dimension)d.Parameter("D1@T"+ty[q]);var t=(DimensionTolerance)m.Tolerance;t.Type=ty[q];bool a=t.SetValues(-.0001*(q+1),.0002*(q+1));bool b=t.SetFitValues("H7","g6");L("  T"+ty[q]+" type "+t.Type+" values "+a+" fit "+b+" "+t.GetHoleFitValue()+"/"+t.GetShaftFitValue());});}});
  }catch(Exception x){L("fatal "+x);}
  try{if(sw!=null){sw.CloseAllDocuments(true);sw.ExitApp();}}catch(Exception){}o.Close();j.Close();File.WriteAllText(R+"done.txt","ok");}}
