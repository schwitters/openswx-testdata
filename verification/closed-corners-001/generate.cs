// SPDX-License-Identifier: MIT
// Copyright (c) 2026 openswx contributors
using System; using System.IO; using System.Linq; using System.Collections.Generic; using System.Diagnostics; using System.Runtime.InteropServices; using System.Runtime.InteropServices.ComTypes; using System.Threading;
using SolidWorks.Interop.sldworks; using SolidWorks.Interop.swconst;
class P{
 [DllImport("ole32.dll")] static extern int CreateBindCtx(int r,out IBindCtx c);
 static string R=@"C:\work\scratchpad\openswx-corner\"; static SldWorks sw; static StreamWriter o,j; static ModelDoc2 d;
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
 static string At(object x){var f=x as Face2;if(f!=null)return "face "+Label(f);var g=x as Feature;if(g!=null)return "feature "+g.GetID();var p=x as SketchPoint;if(p!=null)return "point "+N3(new[]{p.X,p.Y,p.Z});var v=x as Vertex;if(v!=null)return "vertex "+N3((double[])v.GetPoint());return x==null?"null":"other";}
 static void Truth(string v){j.WriteLine("FILE\t"+v);for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature()){var g=f;Try("props "+f.Name,()=>Props(g));}j.Flush();}
 // What the API tells about corners and sketch patterns.
 static void Props(Feature f){Action<string,Func<object>> P=(k,q)=>j.WriteLine("P\t"+f.GetID()+"\t"+f.Name+"\t"+f.GetTypeName2()+"\t"+k+"\t"+S(q));
  object data=f.GetDefinition();
  var c=data as IClosedCornerFeatureData;if(c!=null&&f.GetTypeName2()!="SketchPattern"){P("CornerType",()=>c.CornerType);P("GapDistance",()=>c.GapDistance);P("OverlapUnderlapRatio",()=>c.OverlapUnderlapRatio);P("OpenBendRegion",()=>c.OpenBendRegion);
   if(c.AccessSelections(d,null)){P("Faces",()=>string.Join("; ",((object[])c.Faces).Select(At)));c.ReleaseSelectionAccess();}return;}
  if(f.GetTypeName2()!="SketchPattern")return;var s=(ISketchPatternFeatureData)data;
  P("UseCentroid",()=>s.UseCentroid);P("GeometryPattern",()=>s.GeometryPattern);P("GetReferencePointType",()=>s.GetReferencePointType());
  if(s.AccessSelections(d,null)){P("GetBasePoint",()=>s.GetBasePoint());P("Sketch",()=>At(s.Sketch));P("ReferencePoint",()=>At(s.ReferencePoint));P("PatternFeatureArray",()=>string.Join("; ",((object[])s.PatternFeatureArray).Select(At)));s.ReleaseSelectionAccess();}}
 // Four walls outside of a sheet, with an open corner between each two.
 static void Walls(params double[] angles){Std();var at=new[]{Lo(),Ri(),Hi(),Le()};for(int i=0;i<4;i++)Flange("Wall"+(i+1),Deg(angles.Length>i?angles[i]:90),.02,3,null,0,at[i]);}
 // The end of a wall, as the planar face with this normal and place.
 static Face2 End(string wall,int axis,double place){foreach(var b in Bodies())foreach(Face2 f in (object[])b.GetFaces()){var u=(Surface)f.GetSurface();if(!u.IsPlane())continue;var q=(double[])u.PlaneParams;var x=(double[])f.GetBox();
   if(Math.Abs(Math.Abs(q[axis])-1)<1e-6&&Math.Abs(q[3+axis]-place)<1e-6&&x[5]-x[2]>.01)if(((Feature)f.GetFeature()).Name==wall)return f;}return null;}
 static void Corner(string n,Action<ClosedCornerFeatureData> set,params object[] at){Try(n,()=>{var faces=new List<Face2>();for(int i=0;i<at.Length;i+=3){var f=End((string)at[i],(int)at[i+1],(double)at[i+2]);L("  end "+at[i]+" "+(f!=null));if(f!=null)faces.Add(f);}
   Feature made=null;for(int mark=0;mark<2&&made==null;mark++){int before=Last().GetID();d.ClearSelection2(true);foreach(var f in faces)((Entity)f).Select2(true,mark);d.InsertSheetMetalClosedCorner();for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())if(f.GetID()>before&&f.GetTypeName2().Contains("Corner"))made=f;}
   N(made,n);if(set!=null){var g=(ClosedCornerFeatureData)made.GetDefinition();L("  access "+g.AccessSelections(d,null));set(g);L("  modified "+made.ModifyDefinition(g,d,null));}});}
 static Action<ClosedCornerFeatureData> Set(int type,double gap,double ratio,bool open){return g=>{g.CornerType=type;g.GapDistance=gap;if(type!=1)g.OverlapUnderlapRatio=ratio;g.OpenBendRegion=open;};}
 static void Types(){Walls();
  Corner("Butt",Set(1,.00021,1,false),"Wall1",0,Wd);Corner("Overlap",Set(2,.00032,.75,false),"Wall2",1,Ht);Corner("Underlap",Set(3,.00043,.6,false),"Wall3",0,0.0);Corner("Default",null,"Wall4",1,0.0);}
 static void Options(){Walls();
  Corner("ButtOpen",Set(1,.00021,1,true),"Wall1",0,Wd);Corner("OverlapOpen",Set(2,.00032,.5,true),"Wall2",1,Ht);Corner("UnderlapOpen",Set(3,.0011,.25,true),"Wall3",0,0.0);Corner("WholeRatio",Set(2,.0005,1,false),"Wall4",1,0.0);}
 static void Several(){Walls();Corner("TwoEnds",Set(2,.0006,.8,false),"Wall1",0,Wd,"Wall3",0,0.0);Corner("BothSides",Set(1,.0007,1,false),"Wall2",1,Ht,"Wall4",1,0.0);}
 // A block with a hole and points for its copies. The point (0.012, 0.012) has the hole.
 static void Points(string n,bool centroid,bool geometry,Func<object> point){Try(n,()=>{d.ClearSelection2(true);Plane(0).Select2(false,0);Sk(()=>Rect(0,0,.1,.06));d.SketchManager.InsertSketch(true);Newest("ProfileFeature").Select2(false,0);Boss("Block",.01);
   d.ClearSelection2(true);Plane(0).Select2(false,0);Sk(()=>Circ(.012,.012,.003));d.SketchManager.InsertSketch(true);Newest("ProfileFeature").Select2(false,0);var cut=d.FeatureManager.FeatureCut4(true,false,true,1,0,.01,.01,false,false,false,false,0,0,false,false,false,false,false,true,true,false,false,false,0,0,false,false) as Feature;if(cut==null)throw new Exception("no cut");N(cut,"Hole");
   d.ClearSelection2(true);Plane(0).Select2(false,0);Sk(()=>{foreach(var p in new[]{P3(.012,.012,0),P3(.04,.02,0),P3(.07,.02,0),P3(.055,.045,0)})d.SketchManager.CreatePoint(p[0],p[1],0);});d.SketchManager.InsertSketch(true);var s=N(Newest("ProfileFeature"),"Places");
   Feature made=null;for(int k=0;k<2&&made==null;k++){d.ClearSelection2(true);s.Select2(false,64);F("Hole").Select2(true,4);if(!centroid){var q=point();bool ok=q is Vertex?((Entity)q).Select2(true,32):((SketchPoint)q).Select4(true,Mark(32));L("  point "+ok);}made=d.FeatureManager.FeatureSketchDrivenPattern(centroid,geometry);}N(made,n);});}
 static SelectData Mark(int mark){var x=(SelectData)((SelectionMgr)d.SelectionManager).CreateSelectData();x.Mark=mark;return x;}
 static object PlacePoint(int i){return ((object[])((Sketch)F("Places").GetSpecificFeature2()).GetSketchPoints2())[i];}
 [STAThread] static void Main(string[] args){o=new StreamWriter(R+"out.txt");j=new StreamWriter(R+"truth.tsv");
  try{int id=int.Parse(File.ReadAllText(R+"process.txt").Trim());
   sw=(SldWorks)Running("SolidWorks_PID_"+id);if(sw==null)throw new Exception("SolidWorks is not running");
   if(sw.GetProcessID()!=id)throw new Exception("foreign process");
   if(sw.GetDocumentCount()!=0){int n=sw.GetDocumentCount();sw=null;throw new Exception("documents are open: "+n);}
   L("revision "+sw.RevisionNumber());
   var all=new Dictionary<string,Action>{{"types",Types},{"options",Options},{"several",Several},{"centroid",()=>Points("Centroid",true,false,null)},{"point",()=>Points("Point",false,false,()=>PlacePoint(1))},{"geometry",()=>Points("Geometry",true,true,null)}};
   var only=File.ReadAllText(R+"only.txt").Split(new[]{' ','\r','\n'},StringSplitOptions.RemoveEmptyEntries);foreach(var x in all)if(only.Length==0||only.Contains(x.Key))Do(x.Key,x.Value);
  }catch(Exception x){L("fatal "+x);}
  try{if(sw!=null&&d!=null)sw.CloseDoc(d.GetTitle());}catch(Exception){}o.Close();j.Close();File.WriteAllText(R+"done.txt","ok");}}
