using System; using System.IO; using System.Linq; using System.Collections.Generic; using System.Diagnostics; using System.Runtime.InteropServices; using System.Runtime.InteropServices.ComTypes; using System.Threading;
using SolidWorks.Interop.sldworks; using SolidWorks.Interop.swconst;
class P{
 [DllImport("ole32.dll")] static extern int CreateBindCtx(int r,out IBindCtx c);
 static string R=@"C:\work\scratchpad\openswx-sheet\"; static SldWorks sw; static StreamWriter o,j; static ModelDoc2 d;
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
 static string Sides(Edge e){return "["+string.Join(",",((object[])e.GetTwoAdjacentFaces2()).Select(q=>q==null?"null":Label((Face2)q)))+"]";}
 static List<string> lines=new List<string>();
 static string S(Func<object> f){try{var o=f();if(o is double)return ((double)o).ToString("R",System.Globalization.CultureInfo.InvariantCulture);var a=o as Array;if(a!=null)return string.Join(" ",a.Cast<object>().Select(x=>S(()=>x is Feature?((Feature)x).Name:x)));return ""+o;}catch(Exception x){return "!"+x.GetType().Name;}}
 static string N3(double[] a){return string.Join(" ",a.Select(V));}
 // A selected item with its place.
 static string At(object x){if(x==null)return "null";var e=x as Edge;if(e!=null){var c=(Curve)e.GetCurve();if(c.IsCircle())return "circle "+N3(((double[])c.CircleParams));var q=(CurveParamData)e.GetCurveParams3();return "edge "+N3((double[])q.StartPoint)+" "+N3((double[])q.EndPoint);}
  var f=x as Face2;if(f!=null)return "face "+Label(f);var v=x as Vertex;if(v!=null)return "vertex "+N3((double[])v.GetPoint());var g=x as Feature;if(g!=null)return "feature "+g.GetID()+" "+g.Name;
  var s=x as SketchLine;if(s!=null){var a=(SketchPoint)s.GetStartPoint2();var b=(SketchPoint)s.GetEndPoint2();return "line "+N3(new[]{a.X,a.Y,a.Z,b.X,b.Y,b.Z});}
  var r=x as RefAxis;if(r!=null)return "axis "+N3((double[])r.GetRefAxisParams());if(x is RefPlane)return "plane "+N3(((double[])((RefPlane)x).Transform.ArrayData).Take(12).ToArray());if(x is DisplayDimension)return "dimension "+((Dimension)((DisplayDimension)x).GetDimension2(0)).FullName;if(x is Dimension)return "dimension "+((Dimension)x).FullName;return "other";}
 static readonly Type[] kinds={typeof(IEdgeFlangeFeatureData),typeof(IHemFeatureData),typeof(ISketchedBendFeatureData),typeof(IFlatPatternFeatureData),typeof(IFoldsFeatureData),typeof(ISheetMetalFeatureData),typeof(IOneBendFeatureData),typeof(IBaseFlangeFeatureData),typeof(IBendsFeatureData)};
 static Type Kind(string name){switch(name){case "EdgeFlange":return kinds[0];case "Hem":return kinds[1];case "SM3dBend":return kinds[2];case "FlatPattern":return kinds[3];case "UnFold":case "Fold":return kinds[4];case "SheetMetal":case "TemplateSheetMetal":case "TemplateSheetMetalFeature":return kinds[5];case "OneBend":case "SketchBend":return kinds[6];case "SMBaseFlange":return kinds[7];}return null;}
 static void Props(Feature f){string h=f.GetID()+"\t"+f.Name+"\t"+f.GetTypeName2()+"\t";Action<string,Func<object>> P=(k,q)=>j.WriteLine("P\t"+h+k+"\t"+S(q));
  for(var dd=(DisplayDimension)f.GetFirstDisplayDimension();dd!=null;dd=(DisplayDimension)f.GetNextDisplayDimension(dd)){var m=(Dimension)dd.GetDimension2(0);if(m!=null)P("dim "+m.Name,()=>((double[])m.GetSystemValue3(1,null))[0]);}
  object g=null;try{g=f.GetDefinition();}catch(Exception){}Type t=Kind(f.GetTypeName2());if(t==null||g==null)return;P("interface",()=>t.Name);
  bool ok=false;try{ok=(bool)t.GetMethod("AccessSelections").Invoke(g,new object[]{d,null});}catch(Exception){}P("access",()=>ok);
  foreach(var p in t.GetProperties())if(p.GetIndexParameters().Length==0){var q=p;if(q.PropertyType.IsPrimitive||q.PropertyType==typeof(string))P(q.Name,()=>q.GetValue(g,null));else P(q.Name,()=>{var x=q.GetValue(g,null);var a=x as object[];return a==null?At(x):string.Join("; ",a.Select(At));});}
  if(t.GetMethod("GetFixedFace")!=null)P("GetFixedFace",()=>{var a=new object[]{0.0,0.0,0.0};var x=t.GetMethod("GetFixedFace").Invoke(g,a);return At(x)+" @ "+N3(a.Select(Convert.ToDouble).ToArray());});
  if(t.GetMethod("GetCustomBendAllowance")!=null){object c=null;try{c=t.GetMethod("GetCustomBendAllowance").Invoke(g,new object[0]);}catch(Exception){}if(c!=null)foreach(var p in typeof(ICustomBendAllowance).GetProperties()){var q=p;P("custom "+q.Name,()=>q.GetValue(c,null));}}
  if(t.GetMethod("GetOverrideDefaultParameter2")!=null)for(int i=0;i<6;i++){int k=i;P("override "+k,()=>{var a=new object[]{k,false};var r=t.GetMethod("GetOverrideDefaultParameter2").Invoke(g,a);return r+" "+a[1];});}
  if(ok)try{t.GetMethod("ReleaseSelectionAccess").Invoke(g,new object[0]);}catch(Exception){}j.Flush();}
 static void Save(string v){d.ForceRebuild3(false);int e=0,w=0;bool ok=d.Extension.SaveAs(R+v+".SLDPRT",0,3,null,ref e,ref w);L("save "+v+" "+ok+" "+e+" "+w);Truth(v);}
 static void Truth(string v){j.WriteLine("FILE\t"+v);
  foreach(var b in Bodies()){j.WriteLine("B\t"+N3((double[])b.GetBodyBox()));foreach(Face2 f in (object[])b.GetFaces())j.WriteLine("F\t"+Label(f)+"\t"+N3((double[])f.GetBox()));}
  var all=new List<Feature>();var ids=new HashSet<int>();Action<Feature> add=x=>{if(ids.Add(x.GetID()))all.Add(x);};
  for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature()){add(f);for(var q=(Feature)f.GetFirstSubFeature();q!=null;q=(Feature)q.GetNextSubFeature())add(q);}
  Try("folder",()=>{var sf=((SheetMetalFolder)d.FeatureManager.GetSheetMetalFolder()).GetFeature();j.WriteLine("T\t"+sf.GetID()+"\t"+sf.Name+"\t"+sf.GetTypeName2()+"\t"+sf.IsSuppressed());Props(sf);});
  foreach(var x in all){var y=x;int w;j.WriteLine("T\t"+x.GetID()+"\t"+x.Name+"\t"+x.GetTypeName2()+"\t"+x.IsSuppressed());if(Kind(x.GetTypeName2())!=null)Try("props "+x.Name,()=>Props(y));}}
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
 static void Hem(string n,int type,int pos,bool rev,double len,double gap,double ang,double rad,double miter,bool def,int relief,double ratio,params double[][] at){Try(n,()=>{d.ClearSelection2(true);foreach(var p in at)if(!((Entity)Ed(p[0],p[1],p[2])).Select2(true,0))throw new Exception("select edge");N(d.FeatureManager.InsertSheetMetalHem2(type,pos,rev,len,gap,ang,rad,miter,null,def,relief,1,true,ratio,0,0),n);});}
 static Feature Last(){return (Feature)d.FeatureByPositionReverse(0);}
 static double Wd=.1,Ht=.06;
 static double[] Lo(bool top=true){return P3(Wd/2,0,top?zTop:zTop-T);} static double[] Hi(bool top=true){return P3(Wd/2,Ht,top?zTop:zTop-T);} static double[] Le(bool top=true){return P3(0,Ht/2,top?zTop:zTop-T);} static double[] Ri(bool top=true){return P3(Wd,Ht/2,top?zTop:zTop-T);}
 static void Size(double w,double h){Wd=w;Ht=h;}
 static void Std(){Size(.1,.06);Sheet(Wd,Ht,Cba(2,.44));var b=(double[])Bodies().First().GetBodyBox();zTop=b[5];}
 static void Rule(CustomBendAllowance c,int relief,double ratio,double rw,double rd){Size(.1,.06);Sheet(Wd,Ht,c,relief,ratio,rw,rd);zTop=((double[])Bodies().First().GetBodyBox())[5];Flange("Wall",Deg(90),.02,1,null,.01,Lo());}
 static void Positions(){Std();Flange("Inside",Deg(90),.020,1,null,.01,Lo());Flange("Outside",Deg(60),.021,2,null,.01,Hi());Flange("BendOutside",Deg(120),.022,3,null,.01,Le());Flange("Sharp",Deg(90),.023,5,null,.01,Ri());}
 static void Offsets(){Std();Flange("Tangent",Deg(90),.020,6,null,.01,Lo());Flange("Offset",Deg(90),.021,1,g=>{g.UsePositionOffset=true;g.PositionOffsetType=1;g.PositionOffsetDistance=.003;},.01,Hi());Flange("OffsetBack",Deg(90),.022,1,g=>{g.UsePositionOffset=true;g.PositionOffsetType=1;g.PositionOffsetDistance=.004;g.ReversePositionOffset=true;},.01,Le());Flange("Below",Deg(75),.023,1,null,.01,Ri(false));}
 static void Lengths(){Std();Flange("Outer",Deg(90),.020,1,g=>g.OffsetDimType=1,.01,Lo());Flange("Inner",Deg(90),.021,1,g=>g.OffsetDimType=2,.01,Hi());Flange("TangentLength",Deg(120),.022,1,g=>g.OffsetDimType=3,.01,Le());Flange("Trimmed",Deg(90),.023,1,g=>g.UsePositionTrimSideBends=true,.01,Ri());}
 static void Overrides(){Std();
  Flange("Radius",Deg(90),.02,1,g=>{g.UseDefaultBendRadius=false;g.BendRadius=.0025;},.01,Lo());
  Flange("Factor",Deg(90),.02,1,g=>{g.UseDefaultBendAllowance=false;g.SetCustomBendAllowance(Cba(2,.37));g.UseDefaultBendRelief=false;g.AutoReliefType=1;g.UseReliefRatio=true;g.ReliefRatio=.7;},.01,Hi());
  Flange("Allowance",Deg(90),.02,1,g=>{g.UseDefaultBendAllowance=false;g.SetCustomBendAllowance(Cba(3,.0033));g.UseDefaultBendRelief=false;g.AutoReliefType=3;g.UseReliefRatio=false;g.ReliefWidth=.0012;g.ReliefDepth=.0014;},.01,Le());
  Flange("Deduction",Deg(90),.02,1,g=>{g.UseDefaultBendAllowance=false;g.SetCustomBendAllowance(Cba(4,.0031));g.UseDefaultBendRelief=false;g.AutoReliefType=2;g.ReliefTearType=1;},.01,Ri());}
 static void Edges(){Std();Flange("OfTwo",Deg(90),.015,3,g=>g.GapDistance=.0012,0,Lo(),Ri());Flange("Whole",Deg(90),.012,1,null,0,Hi());}
 static void Hems(){Std();Hem("Closed",1,1,false,.008,0,0,0,0,true,1,.5,Lo());Hem("Open",0,1,false,.009,.0011,0,0,0,true,1,.5,Hi());Hem("TearDrop",2,1,false,0,0,Deg(225),.0013,0,true,1,.5,Le());Hem("Rolled",3,1,false,0,0,Deg(270),.0024,0,true,1,.5,Ri());}
 static void Hems2(){Std();Hem("OpenOutside",0,2,false,.009,.0011,0,0,0,true,1,.5,Lo());Hem("OpenReversed",0,1,true,.0095,.0012,0,0,0,true,1,.5,Hi());Hem("Relieved",0,1,false,.0085,.0013,0,0,0,false,3,.8,Le());}
 static void Hems3(){Std();Hem("HemOfTwo",0,1,false,.009,.0011,0,0,.0007,true,1,.5,Lo(),Ri());}
 static void Bend(string n,double x,double angle,double r,bool flip,short pos,CustomBendAllowance c){Try(n,()=>{d.ClearSelection2(true);A(.005,.055,zTop,false,0);Sk(()=>d.SketchManager.CreateLine(x,0,0,x,Ht,0));d.SketchManager.InsertSketch(true);var s=Newest("ProfileFeature");L("  sketch "+s.Name+" "+s.GetTypeName2());
  Feature f=null;for(int k=0;k<4&&f==null;k++){d.ClearSelection2(true);if(k%2==0){s.Select2(true,0);}bool ok=d.Extension.SelectByID2("","FACE",.005,.055,zTop,true,k<2?0:1,null,0);if(k%2==1)s.Select2(true,0);f=d.FeatureManager.InsertSheetMetal3dBend(angle,r==0,r,flip,pos,c) as Feature;L("  try "+k+" "+ok+" "+(f!=null));}N(f,n);});}
 static void BendsOf(){Size(.2,.06);Sheet(Wd,Ht,Cba(2,.44));zTop=((double[])Bodies().First().GetBodyBox())[5];
  Bend("AtOutside",.17,Deg(90),0,false,3,null);Bend("AtMaterialOutside",.13,Deg(30),0,false,2,null);Bend("AtMaterialInside",.09,Deg(40),.0027,true,1,null);Bend("AtCenter",.05,Deg(50),0,true,0,Cba(3,.0036));}
 static IEnumerable<Face2> Cyl(double r){foreach(var b in Bodies())foreach(Face2 f in (object[])b.GetFaces()){var u=(Surface)f.GetSurface();if(u.IsCylinder()&&Math.Abs(((double[])u.CylinderParams)[6]-r)<1e-7)yield return f;}}
 static Feature Fold(string n,bool unfold,Func<IEnumerable<Face2>> bends){Feature r=null;Try(n,()=>{var before=Last().GetID();for(int k=0;k<4&&r==null;k++){d.ClearSelection2(true);int mf=new[]{1,0,2,1}[k],mb=new[]{4,0,4,2}[k];A(.05,.03,zTop,false,mf);int c=0;foreach(var f in bends()){((Entity)f).Select2(true,mb);c++;}if(unfold)d.InsertSheetMetalUnfold();else d.InsertSheetMetalFold();
   for(int i=0;i<6;i++){var x=(Feature)d.FeatureByPositionReverse(i);if(x!=null&&(x.GetTypeName2()==(unfold?"UnFold":"Fold"))&&x.GetID()>before){r=x;break;}}L("  try "+k+" "+c+" "+(r!=null));}N(r,n);});return r;}
 static Face2 FaceAt(double x,double y,double z){foreach(var b in Bodies())foreach(Face2 f in (object[])b.GetFaces()){if(Dist(f.GetClosestPointOn(x,y,z),x,y,z)<1e-7&&((Surface)f.GetSurface()).IsPlane()&&Math.Abs(((double[])((Surface)f.GetSurface()).PlaneParams)[2])>.9)return f;}throw new Exception("no face");}
 static void Folds(){Std();Flange("A",Deg(90),.02,1,null,.01,Lo());Flange("B",Deg(90),.02,1,null,.01,Hi());
  Fold("UnfoldBoth",true,()=>Cyl(.0015));Fold("FoldOne",false,()=>new[]{(Face2)FaceAt(.05,.0015,zTop)});Fold("FoldRest",false,()=>Cyl(.0015));
  var all=new List<string>();for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())all.Add(f.Name+":"+f.GetTypeName2());L("  "+string.Join(" ",all.Skip(10)));}
 static void Profile(){d.ClearSelection2(true);Plane(0).Select2(false,0);Sk(()=>{d.SketchManager.CreateLine(0,.03,0,0,0,0);d.SketchManager.CreateLine(0,0,0,.05,0,0);d.SketchManager.CreateLine(.05,0,0,.07,-.02,0);});
BaseOf(.04,true,Cba(2,.41),2,0,0,0);}
 static void FlatFixed(){Std();Flange("A",Deg(90),.02,1,null,.01,Lo());Try("flat",()=>{var f=((object[])((FlatPatternFolder)d.FeatureManager.GetFlatPatternFolder()).GetFlatPatterns()).Cast<Feature>().First();var g=(FlatPatternFeatureData)f.GetDefinition();g.AccessSelections(d,null);
  Face2 w=null;foreach(var b in Bodies())foreach(Face2 q in (object[])b.GetFaces()){var u=(Surface)q.GetSurface();if(u.IsPlane()&&Math.Abs(((double[])u.PlaneParams)[1])>.9&&q.GetArea()>.0012)w=q;}g.FixedFace2=w;g.MergeFace=false;g.SimplifyBends=false;L("  modified "+(w!=null)+" "+f.ModifyDefinition(g,d,null));});}
 // Changes the parameters of the sheet metal itself.
 static void Param(bool body,CustomBendAllowance c,int relief,double ratio){Try("param",()=>{Feature f=body?Newest("SheetMetal"):((SheetMetalFolder)d.FeatureManager.GetSheetMetalFolder()).GetFeature();var g=(SheetMetalFeatureData)f.GetDefinition();L("  of "+f.Name+" "+f.GetTypeName2()+" "+g.AccessSelections(d,null));
  if(body)L("  override "+g.SetOverrideDefaultParameter2(0,true)+" "+g.SetOverrideDefaultParameter2(1,true)+" "+g.SetOverrideDefaultParameter2(2,true));if(body)g.BendRadius=.0021;
  g.SetCustomBendAllowance(c);g.UseAutoRelief=relief!=0;if(relief!=0){g.AutoReliefType=relief;if(relief!=2)g.ReliefRatio=ratio;}L("  modified "+f.ModifyDefinition(g,d,null)+" type "+c.Type);});}
 static void FolderWith(int type,double v,int relief,double ratio){Std();Param(false,Cba(type,v),relief,ratio);Flange("Wall",Deg(90),.02,1,null,.01,Lo());}
 static void SheetWith(int type,double v,int relief,double ratio){Std();Param(true,Cba(type,v),relief,ratio);Flange("Wall",Deg(90),.02,1,null,.01,Lo());}
 static void Tears(){Std();
  Flange("Extend",Deg(90),.02,1,g=>{g.UseDefaultBendRelief=false;g.AutoReliefType=2;g.ReliefTearType=2;},.01,Lo());
  Flange("Rip",Deg(90),.02,1,g=>{g.UseDefaultBendRelief=false;g.AutoReliefType=2;g.ReliefTearType=1;},.01,Hi());
  Flange("Both",Deg(45),.017,2,g=>{g.UseDefaultBendRadius=false;g.BendRadius=.003;g.UsePositionOffset=true;g.PositionOffsetType=1;g.PositionOffsetDistance=.002;g.ReversePositionOffset=true;g.UsePositionTrimSideBends=true;g.OffsetDimType=2;},.01,Le());
  Flange("Back",Deg(90),.018,1,g=>g.ReverseOffset=true,.01,Ri());}

 static void Outside(string n){Try("outside",()=>{var f=Newest("Hem");var g=(HemFeatureData)f.GetDefinition();g.AccessSelections(d,null);g.BendPosition=2;L("  outside "+f.ModifyDefinition(g,d,null)+" "+f.Name);});}
 static void HemsMore(){Std();Hem("OutsideClosed",1,1,false,.009,0,0,0,0,true,1,.5,Lo());Outside("");Hem("OutsideTear",2,1,false,0,0,Deg(230),.0012,0,true,1,.5,Hi());Outside("");Hem("InsideLong",0,1,true,.011,.0021,0,0,0,true,1,.5,Le());Hem("RolledBack",3,1,true,0,0,Deg(290),.0021,0,true,1,.5,Ri());Outside("");}
 [STAThread] static void Main(string[] args){o=new StreamWriter(R+"out.txt");j=new StreamWriter(R+"truth.tsv");Process own=null;
  try{own=Process.Start(@"C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS 2025\SOLIDWORKS\SLDWORKS.exe");File.WriteAllText(R+"pid.txt",own.Id.ToString());
   for(int i=0;i<90&&sw==null&&!own.HasExited;i++){Thread.Sleep(1000);sw=(SldWorks)Running("SolidWorks_PID_"+own.Id);}
   if(sw==null)throw new Exception("no own SolidWorks process");
   for(int i=0;i<60&&!sw.StartupProcessCompleted;i++)Thread.Sleep(1000);
   if(sw.GetProcessID()!=own.Id)throw new Exception("foreign process");
   L("revision "+sw.RevisionNumber());
   var all=new Dictionary<string,Action>{{"factor",()=>Rule(Cba(2,.42),2,0,0,0)},{"allowance",()=>Rule(Cba(3,.0031),1,.6,0,0)},{"deduction",()=>Rule(Cba(4,.0029),3,0,.0011,.0013)},{"profile",Profile},{"positions",Positions},{"offsets",Offsets},{"lengths",Lengths},{"overrides",Overrides},{"edges",Edges},{"hems",Hems},{"hems2",Hems2},{"hems3",Hems3},{"bends",BendsOf},{"folds",Folds},{"fixed",FlatFixed},{"sheetfactor",()=>SheetWith(2,.42,2,0)},{"sheetallowance",()=>SheetWith(3,.0031,1,.6)},{"sheetdeduction",()=>SheetWith(4,.0029,3,.7)},{"norelief",()=>SheetWith(2,.36,0,0)},{"tears",Tears},{"folderfactor",()=>FolderWith(2,.41,3,.8)},{"folderallowance",()=>FolderWith(3,.0032,0,0)},{"folderdeduction",()=>FolderWith(4,.0028,2,0)},{"hemsmore",HemsMore}};
   var only=File.ReadAllText(R+"only.txt").Split(new[]{' ','\r','\n'},StringSplitOptions.RemoveEmptyEntries);foreach(var x in all)if(only.Length==0||only.Contains(x.Key))Do(x.Key,x.Value);
  }catch(Exception x){L("fatal "+x);}
  try{if(sw!=null){sw.CloseAllDocuments(true);sw.ExitApp();}}catch(Exception){}o.Close();j.Close();File.WriteAllText(R+"done.txt","ok");}}
