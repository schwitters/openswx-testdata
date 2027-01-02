// SPDX-License-Identifier: MIT
// Copyright (c) 2026 openswx contributors
using System; using System.IO; using System.Linq; using System.Collections.Generic; using System.Diagnostics; using System.Runtime.InteropServices; using System.Runtime.InteropServices.ComTypes; using System.Threading;
using SolidWorks.Interop.sldworks; using SolidWorks.Interop.swconst;
class P{
 [DllImport("ole32.dll")] static extern int CreateBindCtx(int r,out IBindCtx c);
 static string R=@"C:\work\scratchpad\openswx-rip\"; static SldWorks sw; static StreamWriter o,j; static ModelDoc2 d;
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
 static string S(Func<object> f){try{var o=f();if(o is double)return ((double)o).ToString("R",System.Globalization.CultureInfo.InvariantCulture);var a=o as Array;if(a!=null)return string.Join(" ",a.Cast<object>().Select(x=>S(()=>x is Feature?((Feature)x).Name:x)));return ""+o;}catch(Exception x){return "!"+x.GetType().Name;}}
 static string N3(double[] a){return string.Join(" ",a.Select(V));}
 static void Try(string n,Action a){try{a();}catch(Exception x){L("  error "+n+" "+x.GetType().Name+" "+x.Message);}}
 static void Do(string v,Action a){try{L(v);if(d!=null)sw.CloseDoc(d.GetTitle());d=(ModelDoc2)sw.NewDocument(sw.GetUserPreferenceStringValue(8),0,0,0);a();}catch(Exception x){L("error "+v+" "+x);}Save(v);}
 static double Deg(double a){return a*Math.PI/180;}
 const double T=.002;
 static CustomBendAllowance Cba(int type,double v){var c=(CustomBendAllowance)d.FeatureManager.CreateCustomBendAllowance();c.Type=type;if(type==2)c.KFactor=v;if(type==3)c.BendAllowance=v;if(type==4)c.BendDeduction=v;return c;}
 static void BaseOf(double depth,bool thicken,CustomBendAllowance c,int relief,double ratio,double rw,double rd){d.SketchManager.InsertSketch(true);var s=Last();L("  sketch "+s.Name+" "+s.GetTypeName2());Feature f=null;
  for(int k=0;k<3&&f==null;k++){d.ClearSelection2(true);s.Select2(false,0);if(k==0)f=d.FeatureManager.InsertSheetMetalBaseFlange2(T,thicken,.0015,depth,0,false,0,0,1,c,false,relief,rw,rd,ratio,rw==0,true,false,true) as Feature;
   else{var g=(BaseFlangeFeatureData)d.FeatureManager.CreateDefinition((int)swFeatureNameID_e.swFmBaseFlange);if(k==2)g.OverrideDefaultSheetMetalParameters=true;g.Thickness=T;g.BendRadius=.0015;g.ReverseThickness=thicken;g.D1EndConditionType=0;g.D1EndConditionDistance=depth;g.OffsetDirections=1;g.Initialize(false,false,c,false,relief,rw==0,ratio,rw,rd);f=d.FeatureManager.CreateFeature(g) as Feature;}
   L("  base "+k+" "+(f!=null)+" "+Bodies().Count());if(f==null&&Bodies().Any())f=Newest("SMBaseFlange");}
  N(f,"Base");}
 static Feature Newest(string type){Feature r=null;for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())if(f.GetTypeName2()==type)r=f;return r;}
 // relief: 1 rectangular, 2 tear, 3 obround. A flat sheet from z = 0 to 2 mm.
 static void Sheet(double w,double h,CustomBendAllowance c,int relief=1,double ratio=.5,double rw=0,double rd=0){d.ClearSelection2(true);Plane(0).Select2(false,0);Sk(()=>Rect(0,0,w,h));
BaseOf(.01,false,c,relief,ratio,rw,rd);var b=(double[])Bodies().First().GetBodyBox();L("  box "+N3(b));}
 static Edge Ed(double x,double y,double z){foreach(var b in Bodies())foreach(Edge e in ((object[])b.GetEdges()).Cast<Edge>())if(Dist(e.GetClosestPointOn(x,y,z),x,y,z)<1e-6)return e;throw new Exception("no edge "+x+" "+y+" "+z);}
 static double Z(bool top){var b=(double[])Bodies().First().GetBodyBox();return zTop+(top?0:-T);} static double zTop=T;
 // Draws the outline of a flange on an edge.
 static object Outline(Edge e,double angle,double len,double cut,bool flip){var f=(Feature)d.InsertSketchForEdgeFlange(e,angle,flip);if(f==null)throw new Exception("no sketch");f.Select2(false,0);d.EditSketch();var s=(Sketch)d.GetActiveSketch2();((Entity)e).Select4(false,null);d.SketchManager.SketchUseEdge(false);
  var l=(SketchLine)((object[])s.GetSketchSegments())[0];var a=(SketchPoint)l.GetStartPoint2();var b=(SketchPoint)l.GetEndPoint2();double x1=a.X,y1=a.Y,x2=b.X,y2=b.Y;double sg=Math.Sign(x2-x1);
  if(cut>0){((SketchSegment)l).Select4(false,null);d.EditDelete();x1+=sg*cut;x2-=sg*cut;}
  d.SetAddToDB(true);d.SetDisplayWhenAdded(false);if(cut>0)d.CreateLine2(x1,y1,0,x2,y2,0);d.CreateLine2(x1,y1,0,x1,y1+len,0);d.CreateLine2(x1,y1+len,0,x2,y2+len,0);d.CreateLine2(x2,y2+len,0,x2,y2,0);d.SetDisplayWhenAdded(true);d.SetAddToDB(false);d.InsertSketch2(true);return s;}
 static void Flange(string n,double angle,double len,int pos,Action<EdgeFlangeFeatureData> more,double cut,params double[][] at){Try(n,()=>{var es=at.Select(p=>Ed(p[0],p[1],p[2])).ToArray();var sk=new List<object>();for(int i=0;i<es.Length;i++)sk.Add(Outline(es[i],angle,len,cut,false));
  es=at.Select(p=>Ed(p[0],p[1],p[2])).ToArray();var sa=sk.Cast<Sketch>().ToArray();L("  outlines "+n+" "+sa.Length+" active "+(d.SketchManager.ActiveSketch!=null));
  Action<EdgeFlangeFeatureData> fill=g=>{g.UseDefaultBendRadius=true;g.BendAngle=angle;g.OffsetType=1;g.OffsetDistance=len;g.OffsetDimType=1;g.PositionType=pos;g.UseDefaultBendAllowance=true;g.UseDefaultBendRelief=true;if(more!=null)more(g);};
  var h=(EdgeFlangeFeatureData)d.FeatureManager.CreateDefinition((int)swFeatureNameID_e.swFmEdgeFlange);h.AddEdges(es,sa);fill(h);d.ClearSelection2(true);Feature f=d.FeatureManager.CreateFeature(h) as Feature;L("  created "+(f!=null));
  if(f==null){d.ClearSelection2(true);f=d.FeatureManager.InsertSheetMetalEdgeFlange2(es,sa,1+128,angle,0.0,pos,len,1,.5,0,0,1,null) as Feature;L("  inserted "+(f!=null));
   if(f!=null&&more!=null){var g=(EdgeFlangeFeatureData)f.GetDefinition();g.AccessSelections(d,null);fill(g);L("  modified "+f.ModifyDefinition(g,d,null));}}
  N(f,n);});}
 static double[] P3(double x,double y,double z){return new[]{x,y,z};}
 static Feature Last(){return (Feature)d.FeatureByPositionReverse(0);}
 static double Wd=.1,Ht=.06;
 static double[] Lo(bool top=true){return P3(Wd/2,0,top?zTop:zTop-T);} static double[] Hi(bool top=true){return P3(Wd/2,Ht,top?zTop:zTop-T);} static double[] Le(bool top=true){return P3(0,Ht/2,top?zTop:zTop-T);} static double[] Ri(bool top=true){return P3(Wd,Ht/2,top?zTop:zTop-T);}
 static void Size(double w,double h){Wd=w;Ht=h;}
 static void Std(){Size(.1,.06);Sheet(Wd,Ht,Cba(2,.44));var b=(double[])Bodies().First().GetBodyBox();zTop=b[5];}
 static void Save(string v){d.ForceRebuild3(false);int e=0,w=0;bool ok=d.Extension.SaveAs(R+v+".SLDPRT",0,3,null,ref e,ref w);L("save "+v+" "+ok+" "+e+" "+w);Truth(v);}
 static void Truth(string v){j.WriteLine("FILE\t"+v);for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature()){var g=f;Try("props "+f.Name,()=>Props(g));}j.Flush();}
 static string At(object x){var e=x as Edge;if(e==null)return x==null?"null":"other";var q=(CurveParamData)e.GetCurveParams3();return "edge "+N3((double[])q.StartPoint)+" "+N3((double[])q.EndPoint);}

 // What the API tells about rips and curves through points.
 static void Props(Feature f){var data=f.GetDefinition();string h="P\t"+f.GetID()+"\t"+f.Name+"\t"+f.GetTypeName2()+"\t";
  var r=data as IRipFeatureData;if(r!=null&&f.GetTypeName2().Contains("Rip")){j.WriteLine(h+"Gap\t"+S(()=>r.Gap));r.AccessSelections(d,null);
   foreach(var e in ((object[])r.Edges))j.WriteLine(h+"Edge\t"+At(e)+"\t"+S(()=>r.GetDirection(e)));r.ReleaseSelectionAccess();return;}
  var c=data as IFreePointCurveFeatureData;if(c!=null&&f.GetTypeName2().Contains("Curve"))j.WriteLine(h+"PointArray\t"+S(()=>c.PointArray));
  if(f.GetTypeName2()=="CoordSys"){var t=((ICoordinateSystemFeatureData)data).Transform;j.WriteLine(h+"Transform\t"+S(()=>t.ArrayData));}}
 static Feature Made(string n,int before){Feature made=null;for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())if(f.GetID()>before)made=f;return N(made,n);}
 static int LastId(){int r=0;for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())r=Math.Max(r,f.GetID());return r;}
 const double Wx=.06,Wy=.04,Hz=.02,Th=.001;
 // An open box with walls of 1 mm.
 static void Box(){d.ClearSelection2(true);Plane(0).Select2(false,0);Sk(()=>Rect(0,0,Wx,Wy));Boss("Block",Hz);d.ClearSelection2(true);A(Wx/2,Wy/2,Hz,false,1);int before=LastId();d.InsertFeatureShell(Th,false);Made("Shell",before);}
 static double[] Corner(int i){return P3(i==1||i==2?Wx:0,i>=2?Wy:0,Hz/2);}
 // directions: for each corner 0 none, or the mark of the selection.
 static void Rip(string n,double gap,params int[] marks){Box();Try(n,()=>{d.ClearSelection2(true);for(int i=0;i<marks.Length;i++)if(marks[i]!=0){var p=Corner(i);E(p[0],p[1],p[2],true,marks[i]);}int before=LastId();d.InsertRip(gap);Made(n,before);});}
 static void Points(string n,params double[] v){Try(n,()=>{d.ClearSelection2(true);int before=LastId();d.InsertCurveFileBegin();for(int i=0;i<v.Length;i+=3)d.InsertCurveFilePoint(v[i],v[i+1],v[i+2]);L("  curve "+d.InsertCurveFileEnd());Made(n,before);});}
 static void Curves(){Points("Typed",0,0,0,.01,.005,.002,.02,-.003,.007,.03,.004,.011);Points("TwoPoints",.05,.01,0,.06,.02,.03);
  Try("file",()=>{File.WriteAllText(R+"curve.sldcrv","0mm 30mm 0mm\r\n12mm 34mm 5mm\r\n25mm 31mm 9mm\r\n");d.ClearSelection2(true);int before=LastId();L("  file "+d.InsertCurveFile(R+"curve.sldcrv"));Made("FromFile",before);});}
 [STAThread] static void Main(string[] args){o=new StreamWriter(R+"out.txt");j=new StreamWriter(R+"truth.tsv");
  try{int id=int.Parse(File.ReadAllText(R+"process.txt").Trim());
   sw=(SldWorks)Running("SolidWorks_PID_"+id);if(sw==null)throw new Exception("SolidWorks is not running");
   if(sw.GetProcessID()!=id)throw new Exception("foreign process");
   if(sw.GetDocumentCount()!=0){int n=sw.GetDocumentCount();sw=null;throw new Exception("documents are open: "+n);}
   L("revision "+sw.RevisionNumber());
   var all=new Dictionary<string,Action>{{"both",()=>Rip("Both",.0001,64,64,64,64)},{"current",()=>Rip("Current",.0002,16,16,16,16)},{"other",()=>Rip("Other",.0003,32,32,32,32)},{"mixed",()=>Rip("Mixed",.0004,16,32,64,0)},{"curves",Curves}};
   var only=File.ReadAllText(R+"only.txt").Split(new[]{' ','\r','\n'},StringSplitOptions.RemoveEmptyEntries);foreach(var x in all)if(only.Length==0||only.Contains(x.Key))Do(x.Key,x.Value);
  }catch(Exception x){L("fatal "+x);}
  try{if(sw!=null&&d!=null)sw.CloseDoc(d.GetTitle());}catch(Exception){}o.Close();j.Close();File.WriteAllText(R+"done.txt","ok");}}
