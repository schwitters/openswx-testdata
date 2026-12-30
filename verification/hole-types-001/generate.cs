using System; using System.IO; using System.Linq; using System.Collections.Generic; using System.Diagnostics; using System.Runtime.InteropServices; using System.Runtime.InteropServices.ComTypes; using System.Threading;
using SolidWorks.Interop.sldworks; using SolidWorks.Interop.swconst;
class P{
 [DllImport("ole32.dll")] static extern int CreateBindCtx(int r,out IBindCtx c);
 static string R=@"C:\work\scratchpad\openswx-hole\"; static SldWorks sw; static StreamWriter o,j; static ModelDoc2 d;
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
 static IEnumerable<Feature> Feats(){for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())if(f.GetTypeName2()=="HoleWzd")yield return f;}
 static void Props(Feature f){var z=(IWizardHoleFeatureData2)f.GetDefinition();
  foreach(var p in typeof(IWizardHoleFeatureData2).GetProperties()){if(p.GetIndexParameters().Length>0||p.PropertyType==typeof(object)||p.PropertyType.IsInterface)continue;var q=p;j.WriteLine("P\t"+f.GetID()+"\t"+f.Name+"\t"+q.Name+"\t"+S(()=>q.GetValue(z,null)));}
  Dims(f,"",new HashSet<string>());}
 [STAThread] static void Main(){o=new StreamWriter(R+"out.txt");j=new StreamWriter(R+"truth.tsv");Process own=null;
  try{own=Process.Start(@"C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS 2025\SOLIDWORKS\SLDWORKS.exe");File.WriteAllText(R+"pid.txt",own.Id.ToString());
   for(int i=0;i<90&&sw==null&&!own.HasExited;i++){Thread.Sleep(2000);sw=(SldWorks)Running("SolidWorks_PID_"+own.Id);}
   if(sw==null)throw new Exception("no own SolidWorks process");
   for(int i=0;i<60&&!sw.StartupProcessCompleted;i++)Thread.Sleep(1000);
   if(sw.GetProcessID()!=own.Id)throw new Exception("foreign process");
   L("revision "+sw.RevisionNumber()+" template "+sw.GetUserPreferenceStringValue(8));


   Action<string,Action> Part=(v,a)=>{Do(v,a);foreach(var f in Feats())Props(f);j.Flush();};
   int iso=(int)swWzdHoleStandards_e.swStandardISO;
   foreach(var t in new[]{"swStandardISO"})L("standard "+t+" "+iso);
   foreach(var n in Enum.GetNames(typeof(swWzdHoleStandardFastenerTypes_e)))if(n.StartsWith("swStandardISO"))L("fastener "+n+" "+(int)Enum.Parse(typeof(swWzdHoleStandardFastenerTypes_e),n));
   Func<string,int> FT=n=>(int)Enum.Parse(typeof(swWzdHoleStandardFastenerTypes_e),n);
   int n0=0; double cs=1.5707963267949,dr=2.05948851735331;
   // values: twelve numbers, -1 for the default
   Action<string,int,int,string,int,double,double,double,double[]> H=(name,type,fast,size,end,dia,dep,len,v)=>{double x=.06*n0++;
     Try(name,()=>{Plane(0).Select2(false,0);Sk(()=>Rect(x,0,x+.05,.05));Boss("Block"+n0,.03);d.ClearSelection2(true);A(x+.025,.025,.03,false,0);
       var w=new double[12];for(int k=0;k<12;k++)w[k]=k<v.Length?v[k]:-1;
       N(d.FeatureManager.HoleWizard5(type,iso,fast,size,(short)end,dia,dep,len,w[0],w[1],w[2],w[3],w[4],w[5],w[6],w[7],w[8],w[9],w[10],w[11],"",false,true,true,true,true,false),name);});};
   int drill=FT("swStandardISODrillSizes"),tapped=FT("swStandardISOTappedHole"),cap=FT("swStandardISOSocketHeadCap");
   int csf=Enum.GetNames(typeof(swWzdHoleStandardFastenerTypes_e)).Where(q=>q.StartsWith("swStandardISOCTSK")||q.StartsWith("swStandardISOSocketCountersunk")).Select(FT).FirstOrDefault();
   int pipe=Enum.GetNames(typeof(swWzdHoleStandardFastenerTypes_e)).Where(q=>q.StartsWith("swStandardISO")&&q.Contains("Pipe")).Select(FT).FirstOrDefault();
   L("used "+csf+" "+pipe);
   Part("plain",()=>{n0=0;
     foreach(int end in new[]{0,1}){string e=end==0?"Blind":"Through";
       H("Hole"+e,2,drill,"\u00D86.0",end,.0061,.012,-1,new[]{1,dr});
       H("Hole"+e+"Near",2,drill,"\u00D86.0",end,.0062,.0121,-1,new[]{1,dr,.0091,cs});
       H("Hole"+e+"Far",2,drill,"\u00D86.0",end,.0063,.0122,-1,new[]{1,dr,-1,-1,.0092,cs});
       H("Hole"+e+"Both",2,drill,"\u00D86.0",end,.0064,.0123,-1,new[]{1,dr,.0093,cs,.0094,1.4});
       H("Slot"+e,8,drill,"\u00D86.0",end,.0065,.0124,.0201,new[]{1,dr});
       H("Slot"+e+"Near",8,drill,"\u00D86.0",end,.0066,.0125,.0202,new[]{1,dr,.0095,cs});
     }});
   Part("bores",()=>{n0=0;
     foreach(int end in new[]{0,1}){string e=end==0?"Blind":"Through";
       H("Bore"+e,0,cap,"M6",end,.0066,.0151,-1,new[]{.0111,.0064,0,1,dr});
       H("Bore"+e+"Clearance",0,cap,"M6",end,.0067,.0152,-1,new[]{.0112,.0065,.001,1,dr});
       H("Bore"+e+"Near",0,cap,"M6",end,.0068,.0153,-1,new[]{.0113,.0066,0,1,dr,.0131,cs});
       H("Bore"+e+"Under",0,cap,"M6",end,.0069,.0154,-1,new[]{.0114,.0067,0,1,dr,-1,-1,.0081,cs});
       H("Bore"+e+"All",0,cap,"M6",end,.007,.0155,-1,new[]{.0115,.0068,.001,1,dr,.0132,cs,.0082,1.4,.0083,1.5});
       H("BoreSlot"+e,6,cap,"M6",end,.0066,.0156,.0201,new[]{.0116,.0069,0,1,dr});
     }});
   Part("sinks",()=>{n0=0;
     foreach(int end in new[]{0,1}){string e=end==0?"Blind":"Through";
       H("Sink"+e,1,csf,"M6",end,.0066,.0151,-1,new[]{.0126,cs,0,1,dr});
       H("Sink"+e+"Clearance",1,csf,"M6",end,.0067,.0152,-1,new[]{.0127,cs,.001,1,dr,-1,-1,-1,0});
       H("Sink"+e+"Clearance2",1,csf,"M6",end,.0067,.0153,-1,new[]{.0128,cs,.0011,1,dr,-1,-1,-1,1});
       H("Sink"+e+"Far",1,csf,"M6",end,.0068,.0154,-1,new[]{.0129,cs,0,1,dr,.0084,1.4});
       H("SinkSlot"+e,7,csf,"M6",end,.0066,.0155,.0201,new[]{.013,cs,0,1,dr});
       H("SinkSlot"+e+"Clearance",7,csf,"M6",end,.0066,.0156,.0202,new[]{.0131,cs,.001,1,dr,-1,-1,-1,0});
     }});
   Part("taps",()=>{n0=0;
     foreach(int end in new[]{0,1}){string e=end==0?"Blind":"Through";
       H("Tap"+e,4,tapped,"M6",end,.005,.0161,-1,new[]{.0096,-1,-1,-1,-1,dr,0,0});
       H("Tap"+e+"Cosmetic",4,tapped,"M6",end,.005,.0162,-1,new[]{.0097,-1,-1,-1,-1,dr,1,0});
       H("Tap"+e+"Callout",4,tapped,"M6",end,.005,.0163,-1,new[]{.0098,-1,-1,-1,-1,dr,2,0});
       H("Tap"+e+"Near",4,tapped,"M6",end,.005,.0164,-1,new[]{.0099,.0071,cs,-1,-1,dr,1,0});
       H("Tap"+e+"Both",4,tapped,"M6",end,.005,.0165,-1,new[]{.01,.0072,cs,.0073,1.4,dr,1,0});
       H("Tap"+e+"All",4,tapped,"M6",end,.005,.0166,-1,new[]{.0101,-1,-1,-1,-1,dr,1,1});
       H("Pipe"+e,3,pipe,"G1/8",end,.0088,.0167,-1,new[]{.0102,-1,-1,-1,-1,dr,1,0});
       H("Pipe"+e+"Near",3,pipe,"G1/8",end,.0088,.0168,-1,new[]{.0103,.0115,cs,-1,-1,dr,1,0});
     }});
  }catch(Exception x){L("fatal "+x);}
  try{if(sw!=null){sw.CloseAllDocuments(true);sw.ExitApp();}}catch(Exception){}o.Close();j.Close();File.WriteAllText(R+"done.txt","ok");}}
