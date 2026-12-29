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


   Do("holes",()=>{
     var w=new List<Action<double>>();int n=0;
     Action<string,int,int,string,int,double,double> H=(name,type,fast,size,end,dia,dep)=>{double x=.05*n++;
       Try(name,()=>{Plane(0).Select2(false,0);Sk(()=>Rect(x,0,x+.04,.04));Boss("Block"+n,.03);d.ClearSelection2(true);A(x+.02,.02,.03,false,0);
         double cb=type==0?.011:0,cd=type==0?.0064:0;
         N(d.FeatureManager.HoleWizard5(type,(int)swWzdHoleStandards_e.swStandardISO,fast,size,(short)end,dia,dep,-1,type==0?cb:type==4?dep*.6:0,type==0?cd:type==4?0:0,type==4?2.0594885173533:0,0,0,0,0,0,0,0,0,0,"",false,true,true,true,true,false),name);});};
     int hole=(int)swWzdGeneralHoleTypes_e.swWzdHole,tap=(int)swWzdGeneralHoleTypes_e.swWzdTap,cbr=(int)swWzdGeneralHoleTypes_e.swWzdCounterBore,csk=(int)swWzdGeneralHoleTypes_e.swWzdCounterSink;
     int dr=(int)swWzdHoleStandardFastenerTypes_e.swStandardISODrillSizes,th=(int)swWzdHoleStandardFastenerTypes_e.swStandardISOTappedHole,sc=(int)swWzdHoleStandardFastenerTypes_e.swStandardISOSocketHeadCap;
     L("types "+hole+" "+tap+" "+cbr+" "+csk+" std "+(int)swWzdHoleStandards_e.swStandardISO);
     H("DrillBlind",hole,dr,"\u00D86.0",0,.006,.012);
     H("DrillBlind2",hole,dr,"\u00D86.0",0,.006,.014);
     H("DrillThrough",hole,dr,"\u00D86.0",1,.006,.012);
     H("DrillNext",hole,dr,"\u00D86.0",2,.006,.012);
     H("TapBlind",tap,th,"M6",0,.005,.016);
     H("TapThrough",tap,th,"M6",1,.005,.016);
     H("TapNext",tap,th,"M6",2,.005,.016);
     H("BoreBlind",cbr,sc,"M6",0,.0066,.015);
     H("BoreThrough",cbr,sc,"M6",1,.0066,.015);
     Action<string,int,int> M=(name,end,what)=>{double x=.05*n;H(name,what==3?tap:hole,what==3?th:dr,what==3?"M6":"\u00D86.0",1,.006,.012);
       Try(name+" modify",()=>{var f=(Feature)((PartDoc)d).FeatureByName(name);var z=(IWizardHoleFeatureData2)f.GetDefinition();L("  access "+z.AccessSelections(d,null));
         d.ClearSelection2(true);z.EndCondition=end;
         if(what==1||what==3){A(x+.005,.005,0,false,0);z.SetEndConditionReference(((SelectionMgr)d.SelectionManager).GetSelectedObject6(1,-1));}
         if(what==2){Vx(x,0,0);z.SetEndConditionReference(((SelectionMgr)d.SelectionManager).GetSelectedObject6(1,-1));}
         if(end==5)z.OffsetDistance=.004;
         L("  modify "+name+" "+f.ModifyDefinition(z,d,null));});};
     M("DrillToFace",4,1);
     M("DrillToVertex",3,2);
     M("DrillOffset",5,1);
     M("DrillUpToNext",11,0);
     M("TapToFace",4,3);
   });
  }catch(Exception x){L("fatal "+x);}
  try{if(sw!=null){sw.CloseAllDocuments(true);sw.ExitApp();}}catch(Exception){}o.Close();j.Close();File.WriteAllText(R+"done.txt","ok");}}
