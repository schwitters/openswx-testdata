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
 static string En(object e,int t){if(e==null)return t+"|null";try{
   var f=e as Face2;if(f!=null){var ow=f.GetFeature() as Feature;var u=(Surface)f.GetSurface();var x=(double[])f.GetBox();string own=ow==null?"-|-":ow.GetID()+"|"+ow.Name;

     return t+"|face|"+own+"|"+u.Identity()+"|"+string.Join(" ",x.Select(V))+"|"+f.GetFaceId();}
   var v=e as Vertex;if(v!=null)return t+"|vertex|"+string.Join(" ",((double[])v.GetPoint()).Select(V));
   var p=e as SketchPoint;if(p!=null){var k=(Feature)p.GetSketch();return t+"|sketchpoint|"+k.GetID()+"|"+k.Name+"|"+V(p.X)+" "+V(p.Y)+" "+V(p.Z);}
   var g=e as Feature;if(g!=null)return t+"|feature|"+g.GetID()+"|"+g.Name+"|"+g.GetTypeName2();
   var q=e as RefPlane;if(q!=null){for(var h=(Feature)d.FirstFeature();h!=null;h=(Feature)h.GetNextFeature())if(h.GetTypeName2()=="RefPlane"&&sw.IsSame(h.GetSpecificFeature2(),e)==1)return t+"|plane|"+h.GetID()+"|"+h.Name;return t+"|plane|-|-";}
   if(e is Body2)return t+"|body|"+((Body2)e).Name;
   return t+"|other|"+e.GetType().Name;}catch(Exception x){return t+"|!"+x.GetType().Name;}}
 // The references are only available while the model is rolled back.
 static void Refs(Feature f){var x=f.GetDefinition() as IExtrudeFeatureData2;if(x==null)return;int e1=x.GetEndCondition(true),e2=x.BothDirections?x.GetEndCondition(false):0;
   if(!new[]{3,4,5}.Contains(e1)&&!new[]{3,4,5}.Contains(e2)&&x.FromType!=1&&x.FromType!=2)return;
   bool ok=false;try{ok=x.AccessSelections(d,null);string r="F\t"+f.GetID()+"\t"+f.Name+"\t"+ok;
     foreach(var w in new[]{true,false}){int t=-1;object e=null;string z;try{e=x.GetEndConditionReference(w,out t);z=En(e,t);}catch(Exception y){z="!"+y.GetType().Name;}r+="\t"+z;}
     {int t=-1;object e=null;string z;try{x.GetFromEntity(out e,out t);z=En(e,t);}catch(Exception y){z="!"+y.GetType().Name;}r+="\t"+z;}
     j.WriteLine(r);}finally{if(ok)x.ReleaseSelectionAccess();}}
 static void Truth(string v){j.WriteLine("FILE\t"+v+"\t"+((Configuration)d.GetActiveConfiguration()).Name);var seen=new HashSet<int>();var l=new List<Feature>();
   for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature()){Ends(f,seen);l.Add(f);}
   foreach(var f in l)try{Refs(f);}catch(Exception x){L("  refs "+v+" "+f.Name+" "+x.GetType().Name);}j.Flush();}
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

   Do("references",()=>{
     FeatureManager fm=d.FeatureManager;
     Plane(0).Select2(false,0);Sk(()=>Rect(0,0,.4,.1));Boss("Plate",.01);
     A(.005,.03,.01,false,0);Sk(()=>Rect(.005,.09,.395,.095));Boss("Wall",.02);
     A(.005,.03,.01,false,0);Sk(()=>Rect(.35,.06,.36,.07));Boss("Post",.015);
     A(.005,.03,.01,false,0);Sk(()=>Rect(.35,.04,.36,.05));Cut("Pocket",.004);
     Try("Fillet",()=>{d.ClearSelection2(true);E(.35,.06,.02,false,1);N(fm.FeatureFillet3(195,.002,0,0,0,0,0,null,null,null,null,null,null,null),"Fillet");});
     Try("Pattern",()=>{d.ClearSelection2(true);E(.1,0,.01,false,1);F("Post").Select2(true,4);N(fm.FeatureLinearPattern5(3,.02,1,.02,true,false,"","",false,false,false,false,false,false,true,true,false,false,0,0,false,false),"Pattern");});
     Try("Plane",()=>{d.ClearSelection2(true);Plane(0).Select2(false,0);N(fm.InsertRefPlane(8,.022,0,0,0,0),"Offset Plane");});
     Try("Point",()=>{d.ClearSelection2(true);Plane(1).Select2(false,0);Sk(()=>d.SketchManager.CreatePoint(.2,.019,0));var f=(Feature)d.FeatureByPositionReverse(0);f.Name="Point Sketch";});
     int n=0;
     Func<string,object> Pick=k=>{d.ClearSelection2(true);
       if(k=="wall")A(.1,.0925,.03,false,0);else if(k=="post")A(.357,.067,.025,false,0);else if(k=="pocket")A(.355,.045,.006,false,0);
       else if(k=="copy"){foreach(var x in new[]{.337,.377,.317,.397})try{A(x,.067,.025,false,0);break;}catch(Exception){}}
       else if(k=="bottom")A(.1,.05,0,false,0);else if(k=="plane")F("Offset Plane").Select2(false,0);
       else if(k=="vertex")Vx(.005,.09,.03);else if(k=="point")((SketchPoint)((object[])((Sketch)F("Point Sketch").GetSpecificFeature2()).GetSketchPoints2())[0]).Select4(false,null);
       var sel=((SelectionMgr)d.SelectionManager).GetSelectedObject6(1,-1);if(sel==null)throw new Exception("nothing selected "+k);return sel;};
     // Creates it blind at the sketch and then sets the references.
     Action<string,bool,int,string,int,string,int,string> M=(name,cut,t1,k1,t2,k2,t0,k0)=>{double x=.02+.02*n++;Try(name,()=>{d.ClearSelection2(true);A(.3951,.0851,.01,false,0);Sk(()=>Rect(x,.02,x+.008,.028));
       bool one=t2<0;var f=N(cut?fm.FeatureCut4(one,false,false,0,0,.003,.002,false,false,false,false,0,0,false,false,false,false,false,false,true,false,false,false,0,0,false,false)
            :fm.FeatureExtrusion3(one,false,false,0,0,.004,.003,false,false,false,false,0,0,false,false,false,false,true,false,true,0,0,false),name);
       var z=(IExtrudeFeatureData2)f.GetDefinition();z.AccessSelections(d,null);
       if(k1!=null){z.SetEndCondition(true,t1);z.SetEndConditionReference(true,Pick(k1));if(t1==5)z.SetDepth(true,.002);}
       if(k2!=null){z.SetEndCondition(false,t2);z.SetEndConditionReference(false,Pick(k2));if(t2==5)z.SetDepth(false,.001);}
       if(k0!=null){var e=Pick(k0);z.FromType=t0;z.SetFromEntity(e);}
       bool ok=f.ModifyDefinition(z,d,null);if(!ok)z.ReleaseSelectionAccess();var y=(IExtrudeFeatureData2)f.GetDefinition();L("  modify "+name+" "+ok+" "+y.GetEndCondition(true)+" "+y.FromType);});};
     M("ToWall",false,4,"wall",-1,null,0,null);
     M("ToPost",false,4,"post",-1,null,0,null);
     M("ToCopy",false,4,"copy",-1,null,0,null);
     M("ToPlane",false,4,"plane",-1,null,0,null);
     M("ToVertex",false,3,"vertex",-1,null,0,null);
     M("ToPoint",false,3,"point",-1,null,0,null);
     M("OffsetWall",false,5,"wall",-1,null,0,null);
     M("OffsetPlane",false,5,"plane",-1,null,0,null);
     M("FromPlane",false,0,null,-1,null,1,"plane");
     M("FromPoint",false,0,null,-1,null,2,"point");
     M("FromPostToWall",false,4,"wall",-1,null,1,"post");
     M("BothRefs",false,4,"wall",4,"pocket",0,null);
     M("CutToPocket",true,4,"pocket",-1,null,0,null);
     M("CutOffsetBottom",true,5,"bottom",-1,null,0,null);
   });
   foreach(var p in Directory.GetFiles(R+"in","*.SLDPRT")){if(d!=null)sw.CloseDoc(d.GetTitle());int e=0,w=0;d=sw.OpenDoc6(p,1,3,"",ref e,ref w);if(d==null){L("open failed "+p+" "+e);continue;}Truth(Path.GetFileNameWithoutExtension(p));}
  }catch(Exception x){L("fatal "+x);}
  try{if(sw!=null){sw.CloseAllDocuments(true);sw.ExitApp();}}catch(Exception){}o.Close();j.Close();File.WriteAllText(R+"done.txt","ok");}}
