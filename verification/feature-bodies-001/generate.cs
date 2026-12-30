using System; using System.IO; using System.Linq; using System.Collections.Generic; using System.Diagnostics; using System.Runtime.InteropServices; using System.Runtime.InteropServices.ComTypes; using System.Threading;
using SolidWorks.Interop.sldworks; using SolidWorks.Interop.swconst;
class P{
 [DllImport("ole32.dll")] static extern int CreateBindCtx(int r,out IBindCtx c);
 static string R=@"C:\work\scratchpad\openswx-scope\"; static SldWorks sw; static StreamWriter o,j; static ModelDoc2 d;
 static object Running(string name){IBindCtx c;CreateBindCtx(0,out c);IRunningObjectTable t;c.GetRunningObjectTable(out t);IEnumMoniker e;t.EnumRunning(out e);var a=new IMoniker[1];
  while(e.Next(1,a,IntPtr.Zero)==0){string n;a[0].GetDisplayName(c,null,out n);if(n==name){object x;t.GetObject(a[0],out x);return x;}}return null;}
 static double sx,sy;static SelectData Data(int mark){var q=(SelectData)((SelectionMgr)d.SelectionManager).CreateSelectData();q.Mark=mark;return q;}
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

 static string S(Func<object> f){try{var o=f();return o is double?V((double)o):o is bool?((bool)o?"true":"false"):o==null?"null":""+o;}catch(Exception x){return "\"!"+x.GetType().Name+"\"";}}
 static string K(string k,Func<object> f){return ",\""+k+"\":"+S(f);}
 static string P3(double[] p){return "["+string.Join(",",p.Select(q=>V(Math.Round(q,9))))+"]";}
 // The axis as a point and a direction in the coordinates of the part.
 static string Line(object o){
  var g=o as SketchSegment;if(g!=null){var l=(SketchLine)g;var t=((Sketch)g.GetSketch()).ModelToSketchTransform.IInverse();var u=(MathUtility)sw.GetMathUtility();
   Func<SketchPoint,double[]> at=q=>(double[])((MathPoint)((MathPoint)u.CreatePoint(new[]{q.X,q.Y,q.Z})).MultiplyTransform(t)).ArrayData;
   var a=at((SketchPoint)l.GetStartPoint2());var b=at((SketchPoint)l.GetEndPoint2());return "{\"kind\":\"sketch line\",\"sketch\":\""+((Feature)g.GetSketch()).Name+"\",\"from\":"+P3(a)+",\"to\":"+P3(b)+"}";}
  var e=o as Edge;if(e!=null)return "{\"kind\":\"edge\",\"from\":"+P3((double[])((Vertex)e.GetStartVertex()).GetPoint())+",\"to\":"+P3((double[])((Vertex)e.GetEndVertex()).GetPoint())+"}";
  var r=o as RefAxis;var n="";if(r==null&&o is Feature){r=((Feature)o).GetSpecificFeature2() as RefAxis;n=((Feature)o).Name;}
  if(r!=null){var p=(double[])r.GetRefAxisParams();return "{\"kind\":\"axis\",\"name\":\""+n+"\",\"from\":"+P3(p.Take(3).ToArray())+",\"to\":"+P3(p.Skip(3).Take(3).ToArray())+"}";}
  return "null";}
 static void Ends(Feature f,HashSet<int> seen){if(seen.Add(f.GetID())){object g=null;try{g=f.GetDefinition();}catch(Exception){}
   string h="{\"id\":"+f.GetID()+",\"name\":\""+f.Name+"\",\"type\":\""+f.GetTypeName2()+"\"";
   var x=g as IExtrudeFeatureData2;if(x!=null){h+=K("merge",()=>x.Merge)+K("thin",()=>x.IsThinFeature())+K("thin_type",()=>x.ThinWallType)+K("wall",()=>x.GetWallThickness(true))+K("second_wall",()=>x.GetWallThickness(false))+K("cap",()=>x.CapEnds)+K("cap_thickness",()=>x.CapThickness)
     +K("draft",()=>x.GetDraftWhileExtruding(true))+K("draft_angle",()=>x.GetDraftAngle(true))+K("draft_outward",()=>x.GetDraftOutward(true))+K("second_draft",()=>x.GetDraftWhileExtruding(false))+K("second_draft_angle",()=>x.GetDraftAngle(false))+K("second_draft_outward",()=>x.GetDraftOutward(false))
     +K("scope",()=>x.FeatureScope)+K("auto_select",()=>x.AutoSelect)+K("both",()=>x.BothDirections)+K("auto_fillet",()=>x.GetAutoFilletCorners())+K("auto_fillet_radius",()=>x.GetAutoFilletRadius());
     bool a=false;try{a=x.AccessSelections(d,null);h+=K("contours",()=>x.GetContoursCount())+K("scope_bodies",()=>x.GetFeatureScopeBodiesCount());}catch(Exception){}finally{if(a)x.ReleaseSelectionAccess();}
     j.WriteLine(h+"}");}
   var y=g as IRevolveFeatureData2;if(y!=null){h+=K("merge",()=>y.Merge)+K("thin",()=>y.IsThinFeature())+K("thin_type",()=>y.ThinWallType)+K("wall",()=>y.GetWallThickness(true))+K("second_wall",()=>y.GetWallThickness(false))+K("scope",()=>y.FeatureScope)+K("auto_select",()=>y.AutoSelect)+K("reversed",()=>y.ReverseDirection)+K("axis_type",()=>y.GetAxisType());
     bool a=false;try{a=y.AccessSelections(d,null);h+=K("contours",()=>y.GetContoursCount())+K("scope_bodies",()=>y.GetFeatureScopeBodiesCount())+K("axis",()=>Line(y.Axis));}catch(Exception){}finally{if(a)y.ReleaseSelectionAccess();}
     j.WriteLine(h+"}");}}
  for(var k=(Feature)f.GetFirstSubFeature();k!=null;k=(Feature)k.GetNextSubFeature())Ends(k,seen);}
 static void Truth(string v){j.WriteLine("{\"file\":\""+v+"\"}");var seen=new HashSet<int>();var all=new List<Feature>();for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())all.Add(f);foreach(var f in all)Info(f);AllBodies("end");j.Flush();}
 static void Body(double x,double y,double z){foreach(var b in Bodies())foreach(Face2 e in ((object[])b.GetFaces()).Cast<Face2>())if(Dist(e.GetClosestPointOn(x,y,z),x,y,z)<1e-6){var q=((SelectionMgr)d.SelectionManager).CreateSelectData();q.Mark=8;if(!b.Select2(true,(SelectData)q))throw new Exception("select body");return;}throw new Exception("no body");}
 static void Save(string v){d.ForceRebuild3(false);int e=0,w=0;bool ok=d.Extension.SaveAs(R+v+".SLDPRT",0,3,null,ref e,ref w);L("save "+v+" "+ok+" "+e+" "+w);Truth(v);}
 static void Tol(string dim,int type,double a,double b){var m=(Dimension)d.Parameter(dim);if(m==null)throw new Exception("no dimension "+dim);var t=(DimensionTolerance)m.Tolerance;t.Type=type;L("  tol "+dim+" "+t.SetValues(a,b)+" "+t.Type);}
 static Edge Ed(double x,double y,double z){foreach(var b in Bodies())foreach(Edge e in ((object[])b.GetEdges()).Cast<Edge>())if(Dist(e.GetClosestPointOn(x,y,z),x,y,z)<1e-6)return e;throw new Exception("no edge");}
 static void Try(string n,Action a){try{a();}catch(Exception x){L("  error "+n+" "+x.GetType().Name+" "+x.Message);}}
 static void Do(string v,Action a){try{L(v);if(d!=null)sw.CloseDoc(d.GetTitle());d=(ModelDoc2)sw.NewDocument(sw.GetUserPreferenceStringValue(8),0,0,0);a();}catch(Exception x){L("error "+v+" "+x);}Save(v);}

 static string Edges(object o){var a=o as object[];if(a==null)return "null";return "["+string.Join(",",a.Cast<Edge>().Select(e=>{var c=(Curve)e.GetCurve();var q=(CurveParamData)e.GetCurveParams3();var m=(double[])e.Evaluate2((q.UMinValue+q.UMaxValue)/2,0);
   return "{\"kind\":\""+(c.IsLine()?"line":c.IsCircle()?"circle":"other")+"\",\"from\":"+P3((double[])q.StartPoint)+",\"to\":"+P3((double[])q.EndPoint)+",\"middle\":"+P3(m.Take(3).ToArray())+"}";}))+"]";}
 static string Pt(object o){var p=(SketchPoint)o;return P3(new[]{p.X,p.Y,p.Z});}
 static string Segs(object o){var a=o as object[];if(a==null)return "null";return "["+string.Join(",",a.Cast<SketchSegment>().Select(s=>{var l=s as SketchLine;if(l!=null)return "{\"kind\":\"line\",\"from\":"+Pt(l.GetStartPoint2())+",\"to\":"+Pt(l.GetEndPoint2())+"}";
   var c=s as SketchArc;if(c!=null)return "{\"kind\":\"arc\",\"center\":"+Pt(c.GetCenterPoint2())+",\"from\":"+Pt(c.GetStartPoint2())+",\"to\":"+Pt(c.GetEndPoint2())+"}";return "null";}))+"]";}
 static string Chosen(object o){var a=o as object[];if(a==null)return "[]";return "["+string.Join(",",a.Select(x=>{var r=x as SketchRegion;if(r!=null)return "{\"region\":"+Edges(r.GetEdges())+"}";var c=x as SketchContour;return c==null?"null":"{\"contour\":"+Segs(c.GetSketchSegments())+"}";}))+"]";}
 static string BodyNames(object o){var a=o as object[];if(a==null)return "[]";return "["+string.Join(",",a.Cast<Body2>().Select(b=>{var bx=(double[])b.GetBodyBox();var fs=b.GetFeatures() as object[];
   return "{\"name\":\""+b.Name+"\",\"box\":"+P3(bx)+",\"features\":["+(fs==null?"":string.Join(",",fs.Cast<Feature>().Select(f=>"\""+f.Name+"\"")))+"]}";}))+"]";}
 static void Info(Feature f){string h="{\"id\":"+f.GetID()+",\"name\":\""+f.Name+"\",\"type\":\""+f.GetTypeName2()+"\"";object g=null;try{g=f.GetDefinition();}catch(Exception){}
   var x=g as IExtrudeFeatureData2;var y=g as IRevolveFeatureData2;if(x==null&&y==null)return;bool a=false;
   // Rolls the part back to the feature.
   try{if(x!=null){a=x.AccessSelections(d,null);h+=K("access",()=>a)+K("merge",()=>x.Merge)+K("scope",()=>x.FeatureScope)+K("auto_select",()=>x.AutoSelect)+K("scope_count",()=>x.GetFeatureScopeBodiesCount())+",\"scope_bodies\":"+BodyNames(x.FeatureScopeBodies)+",\"contours\":"+Chosen(x.Contours);}
     else{a=y.AccessSelections(d,null);h+=K("access",()=>a)+K("merge",()=>y.Merge)+K("scope",()=>y.FeatureScope)+K("auto_select",()=>y.AutoSelect)+K("scope_count",()=>y.GetFeatureScopeBodiesCount())+",\"scope_bodies\":"+BodyNames(y.FeatureScopeBodies)+",\"contours\":"+Chosen(y.Contours);}
   }catch(Exception e){h+=",\"error\":\""+e.GetType().Name+"\"";}finally{if(a){if(x!=null)x.ReleaseSelectionAccess();else y.ReleaseSelectionAccess();}}
   j.WriteLine(h+"}");j.Flush();}
 static void AllBodies(string when){j.WriteLine("{\"bodies\":\""+when+"\",\"list\":"+BodyNames(Bodies().Cast<object>().ToArray())+"}");}
 [STAThread] static void Main(){o=new StreamWriter(R+"out.txt");j=new StreamWriter(R+"attributes.jsonl");Process own=null;
  try{own=Process.Start(@"C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS 2025\SOLIDWORKS\SLDWORKS.exe");File.WriteAllText(R+"pid.txt",own.Id.ToString());
   for(int i=0;i<90&&sw==null&&!own.HasExited;i++){Thread.Sleep(2000);sw=(SldWorks)Running("SolidWorks_PID_"+own.Id);}
   if(sw==null)throw new Exception("no own SolidWorks process");
   for(int i=0;i<60&&!sw.StartupProcessCompleted;i++)Thread.Sleep(1000);
   if(sw.GetProcessID()!=own.Id)throw new Exception("foreign process");
   L("revision "+sw.RevisionNumber()+" template "+sw.GetUserPreferenceStringValue(8));



   FeatureManager fm=null;int n=0;
   // The regions and contours of the last sketch, in the order of the API.
   Action<bool,int[]> choose=(regions,list)=>{var q=(Feature)d.FeatureByPositionReverse(0);var s=(Sketch)q.GetSpecificFeature2();d.ClearSelection2(true);var a=(object[])(regions?s.GetSketchRegions():s.GetSketchContours());
     L("  "+(regions?"regions ":"contours ")+(a==null?0:a.Length));foreach(int i in list){bool ok=regions?((SketchRegion)a[i]).Select2(true,Data(4)):((SketchContour)a[i]).Select2(true,Data(4));if(!ok)throw new Exception("select "+i);}};
   Action<string,Action,bool,int[]> C=(name,sketch,regions,list)=>Try(name,()=>{fm=d.FeatureManager;sx=.02+.03*(n%10);sy=.02+.03*(n/10);n++;d.ClearSelection2(true);Plane(0).Select2(false,0);Sk(sketch);if(list!=null)choose(regions,list);
     N(fm.FeatureExtrusion3(true,false,false,0,0,.004,0,false,false,false,false,0,0,false,false,false,false,false,true,true,0,0,false),name);});
   Action hole=()=>{Rect(sx,sy,sx+.02,sy+.02);Circ(sx+.01,sy+.01,.005);};
   Action three=()=>{Rect(sx,sy,sx+.005,sy+.005);Rect(sx+.007,sy,sx+.012,sy+.005);Circ(sx+.017,sy+.0025,.0025);};
   Action crossed=()=>{Circ(sx+.007,sy+.008,.006);Circ(sx+.014,sy+.008,.006);};
   Action nested=()=>{Circ(sx+.01,sy+.01,.009);Circ(sx+.01,sy+.01,.006);Circ(sx+.01,sy+.01,.003);};
   Action split=()=>{Rect(sx,sy,sx+.02,sy+.02);d.SketchManager.CreateLine(sx-.002,sy+.01,0,sx+.022,sy+.012,0);};
   Do("contours",()=>{n=0;
     C("Whole",hole,true,null);for(int i=0;i<2;i++){int k=i;C("HoleRegion"+k,hole,true,new[]{k});C("HoleContour"+k,hole,false,new[]{k});}
     for(int i=0;i<3;i++){int k=i;C("ThreeRegion"+k,three,true,new[]{k});}
     C("ThreeRegions01",three,true,new[]{0,1});C("ThreeRegions12",three,true,new[]{1,2});C("ThreeContours02",three,false,new[]{0,2});C("ThreeContoursAll",three,false,new[]{0,1,2});
     for(int i=0;i<3;i++){int k=i;C("Crossed"+k,crossed,true,new[]{k});C("Nested"+k,nested,true,new[]{k});}
     C("CrossedAll",crossed,true,new[]{0,1,2});C("Nested02",nested,true,new[]{0,2});
     for(int i=0;i<2;i++){int k=i;C("Split"+k,split,true,new[]{k});}
   });
   // A row of four separate blocks for each case.
   Action<string,int> row=(name,r)=>{for(int i=0;i<4;i++){int k=i;d.ClearSelection2(true);Plane(0).Select2(false,0);Sk(()=>Rect(.03*k,.03*r,.03*k+.02,.03*r+.02));
     N(d.FeatureManager.FeatureExtrusion3(true,false,false,0,0,.01,0,false,false,false,false,0,0,false,false,false,false,false,true,true,0,0,false),name+"Block"+k);}};
   Func<int,int[],Action> bodies=(r,list)=>()=>{foreach(int i in list)Body(.03*i+.001,.03*r+.001,.01);};
   Action<string,bool,bool,bool,int[],bool> S=(name,cut,scope,auto,list,wide)=>Try(name,()=>{int r=n++;row(name,r);fm=d.FeatureManager;d.ClearSelection2(true);Plane(0).Select2(false,0);
     Sk(()=>Rect(wide?.005:.005,.03*r+.005,wide?.105:.045,.03*r+.01));if(list!=null)bodies(r,list)();
     N(cut?fm.FeatureCut4(false,false,false,1,1,.01,.01,false,false,false,false,0,0,false,false,false,false,false,scope,auto,false,false,false,0,0,false,false)
          :fm.FeatureExtrusion3(true,false,false,0,0,.015,0,false,false,false,false,0,0,false,false,false,false,true,scope,auto,0,0,false),name);});
   Do("scope",()=>{n=0;
     S("CutAll",true,false,true,null,true);S("CutAuto",true,true,true,null,true);S("CutAutoTwo",true,true,true,null,false);S("CutOne",true,true,false,new[]{1},true);S("CutTwo",true,true,false,new[]{0,2},true);S("CutTwoSwapped",true,true,false,new[]{2,0},true);S("CutThree",true,true,false,new[]{1,2,3},true);
     S("BossAuto",false,true,true,null,true);S("BossAutoTwo",false,true,true,null,false);S("BossOne",false,true,false,new[]{1},true);S("BossTwo",false,true,false,new[]{0,2},true);
     // A second feature on bodies that others have changed.
     Try("CutAgain",()=>{d.ClearSelection2(true);Plane(0).Select2(false,0);Sk(()=>Rect(.005,.03*9+.012,.105,.03*9+.015));bodies(9,new[]{1,3})();fm=d.FeatureManager;
       N(fm.FeatureCut4(false,false,false,1,1,.01,.01,false,false,false,false,0,0,false,false,false,false,false,true,false,false,false,false,0,0,false,false),"CutAgain");});
     foreach(bool auto in new[]{true,false}){string name=auto?"RevolveAuto":"RevolveTwo";Try(name,()=>{int r=n++;row(name,r);d.ClearSelection2(true);Plane(0).Select2(false,0);
       Sk(()=>{Rect(.005,.03*r+.005,.105,.03*r+.008);d.SketchManager.CreateCenterLine(0,.03*r+.003,0,.11,.03*r+.003,0);});if(!auto)bodies(r,new[]{1,2})();
       N(d.FeatureManager.FeatureRevolve2(true,true,false,true,false,false,0,0,2,0,false,false,.001,.001,0,.0008,.0013,true,true,auto),name);});}
     S("BossAll",false,false,true,null,true);
   });
  }catch(Exception x){L("fatal "+x);}
  try{if(sw!=null){sw.CloseAllDocuments(true);sw.ExitApp();}}catch(Exception){}o.Close();j.Close();File.WriteAllText(R+"done.txt","ok");}}
