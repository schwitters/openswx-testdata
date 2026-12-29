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
 static string S(Func<object> f){try{var o=f();return o is double?V((double)o):""+o;}catch(Exception x){return "!"+x.GetType().Name;}}
 static void Ends(Feature f,HashSet<int> seen){if(seen.Add(f.GetID())){object g=null;try{g=f.GetDefinition();}catch(Exception){}
   string h=f.GetID()+"\t"+f.Name+"\t"+f.GetTypeName2()+"\t";
   var x=g as IExtrudeFeatureData2;if(x!=null)j.WriteLine("E\t"+h+string.Join("\t",new[]{S(()=>x.BothDirections),S(()=>x.ReverseDirection),S(()=>x.GetEndCondition(true)),S(()=>x.GetDepth(true)),S(()=>x.GetReverseOffset(true)),S(()=>x.GetEndCondition(false)),S(()=>x.GetDepth(false)),S(()=>x.GetReverseOffset(false)),S(()=>x.FromType),S(()=>x.FromOffsetDistance),S(()=>x.FromOffsetReverse)}));
   var y=g as IRevolveFeatureData2;if(y!=null)j.WriteLine("R\t"+h+string.Join("\t",new[]{S(()=>y.Type),S(()=>y.ReverseDirection),S(()=>y.GetRevolutionAngle(true)),S(()=>y.GetRevolutionAngle(false))}));
   var z=g as IWizardHoleFeatureData2;if(z!=null)j.WriteLine("H\t"+h+string.Join("\t",new[]{S(()=>z.EndCondition),S(()=>z.ReverseDirection),S(()=>z.Depth),S(()=>z.ThreadEndCondition),S(()=>z.Type),S(()=>z.HoleDepth),S(()=>z.ThreadDepth),S(()=>z.TapDrillDepth),S(()=>z.ThruHoleDepth),S(()=>z.Standard2),S(()=>z.FastenerType2),S(()=>z.FastenerSize),S(()=>z.OffsetDistance)}));
   var q=g as ISimpleHoleFeatureData2;if(q!=null)j.WriteLine("S\t"+h+string.Join("\t",new[]{S(()=>q.Type),S(()=>q.ReverseDirection),S(()=>q.Depth)}));}
  for(var k=(Feature)f.GetFirstSubFeature();k!=null;k=(Feature)k.GetNextSubFeature())Ends(k,seen);}
 static void Truth(string v){j.WriteLine("FILE\t"+v+"\t"+((Configuration)d.GetActiveConfiguration()).Name);var seen=new HashSet<int>();for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())Ends(f,seen);j.Flush();}
 static void Sketch(double x){A(.2951,.0451,.01,false,0);Sk(()=>Rect(x,.02,x+.008,.028));}
 static void Vx(double x,double y,double z){foreach(var b in Bodies())foreach(Vertex v in ((object[])b.GetVertices()).Cast<Vertex>())if(Dist(v.GetPoint(),x,y,z)<1e-6){((Entity)v).Select2(true,1);return;}throw new Exception("no vertex");}
 static void Vm(double x,double y,double z,int mark){foreach(var b in Bodies())foreach(Vertex v in ((object[])b.GetVertices()).Cast<Vertex>())if(Dist(v.GetPoint(),x,y,z)<1e-6){((Entity)v).Select2(true,mark);return;}throw new Exception("no vertex");}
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


   Do("revolutions",()=>{
     // The axis is the Z axis. The wall has a face in the plane x = 0, the block surrounds the axis.
     Plane(0).Select2(false,0);Sk(()=>Rect(-.005,-.05,0,.05));
     N(d.FeatureManager.FeatureExtrusion3(true,false,false,6,0,1.2,0,false,false,false,false,0,0,false,false,false,false,true,false,true,0,0,false),"Wall");
     Plane(0).Select2(false,0);Sk(()=>Rect(.03,-.05,.13,.05));
     N(d.FeatureManager.FeatureExtrusion3(true,false,false,6,0,1.2,0,false,false,false,false,0,0,false,false,false,false,true,false,true,0,0,false),"Block");
     int n=0;
     Action<string,bool,bool,bool,int,int,double,double,Action> X=(name,single,cut,rev,t1,t2,a1,a2,sel)=>Try(name,()=>{
       double y=-.5+.03*n++,u=cut?.08:0;d.ClearSelection2(true);Plane(1).Select2(false,0);
       Sk(()=>{Rect(u+.01,y,u+.02,y+.01);d.SketchManager.CreateCenterLine(u,y,0,u,y+.01,0);});
       if(sel!=null)sel();
       N(d.FeatureManager.FeatureRevolve2(single,true,false,cut,rev,t1>2&&t1<6&&!single&&t1==t2,t1,t2,a1,a2,false,false,.001,.001,0,0,0,true,false,true),name);
       j.WriteLine("Q\t"+name+"\t"+t1+"\t"+(single?"-":""+t2)+"\t"+rev);});
     Action face=()=>A(0,.045,.55,true,32),vertex=()=>Vm(0,.05,.6,32);
     X("Blind",true,false,false,0,0,1,0,null);
     X("BlindReversed",true,false,true,0,0,1,0,null);
     X("Full",true,false,false,0,0,2*Math.PI,0,null);
     X("FullReversed",true,false,true,0,0,2*Math.PI,0,null);
     X("Mid",true,false,false,6,0,1.5,0,null);
     X("Two",false,false,false,0,0,1,.7,null);
     X("TwoReversed",false,false,true,0,0,1,.7,null);
     X("Surface",true,false,false,4,0,0,0,face);
     X("SurfaceReversed",true,false,true,4,0,0,0,face);
     X("Vertex",true,false,false,3,0,0,0,vertex);
     X("Offset",true,false,false,5,0,0,0,face);
     X("CutReversed",true,true,true,0,0,1,0,null);
     X("CutMid",true,true,false,6,0,1.5,0,null);
     X("CutTwo",false,true,false,0,0,1,.7,null);
     X("CutFull",true,true,false,0,0,2*Math.PI,0,null);
   });
  }catch(Exception x){L("fatal "+x);}
  try{if(sw!=null){sw.CloseAllDocuments(true);sw.ExitApp();}}catch(Exception){}o.Close();j.Close();File.WriteAllText(R+"done.txt","ok");}}
