using System; using System.IO; using System.Linq; using System.Collections.Generic; using System.Diagnostics; using System.Runtime.InteropServices; using System.Runtime.InteropServices.ComTypes; using System.Threading;
using SolidWorks.Interop.sldworks; using SolidWorks.Interop.swconst;
class P{
 [DllImport("ole32.dll")] static extern int CreateBindCtx(int r,out IBindCtx c);
 static string R=@"C:\work\scratchpad\openswx-attributes\"; static SldWorks sw; static StreamWriter o,j; static ModelDoc2 d;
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
 static void Truth(string v){j.WriteLine("{\"file\":\""+v+"\"}");var seen=new HashSet<int>();var all=new List<Feature>();for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())all.Add(f);foreach(var f in all)Ends(f,seen);j.Flush();}
 static void Body(double x,double y,double z){foreach(var b in Bodies())foreach(Face2 e in ((object[])b.GetFaces()).Cast<Face2>())if(Dist(e.GetClosestPointOn(x,y,z),x,y,z)<1e-6){var q=((SelectionMgr)d.SelectionManager).CreateSelectData();q.Mark=8;if(!b.Select2(true,(SelectData)q))throw new Exception("select body");return;}throw new Exception("no body");}
 static void Save(string v){d.ForceRebuild3(false);int e=0,w=0;bool ok=d.Extension.SaveAs(R+v+".SLDPRT",0,3,null,ref e,ref w);L("save "+v+" "+ok+" "+e+" "+w);Truth(v);}
 static void Tol(string dim,int type,double a,double b){var m=(Dimension)d.Parameter(dim);if(m==null)throw new Exception("no dimension "+dim);var t=(DimensionTolerance)m.Tolerance;t.Type=type;L("  tol "+dim+" "+t.SetValues(a,b)+" "+t.Type);}
 static Edge Ed(double x,double y,double z){foreach(var b in Bodies())foreach(Edge e in ((object[])b.GetEdges()).Cast<Edge>())if(Dist(e.GetClosestPointOn(x,y,z),x,y,z)<1e-6)return e;throw new Exception("no edge");}
 static void Try(string n,Action a){try{a();}catch(Exception x){L("  error "+n+" "+x.GetType().Name+" "+x.Message);}}
 static void Do(string v,Action a){try{L(v);if(d!=null)sw.CloseDoc(d.GetTitle());d=(ModelDoc2)sw.NewDocument(sw.GetUserPreferenceStringValue(8),0,0,0);a();}catch(Exception x){L("error "+v+" "+x);}Save(v);}
 [STAThread] static void Main(){o=new StreamWriter(R+"out.txt");j=new StreamWriter(R+"attributes.jsonl");Process own=null;
  try{own=Process.Start(@"C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS 2025\SOLIDWORKS\SLDWORKS.exe");File.WriteAllText(R+"pid.txt",own.Id.ToString());
   for(int i=0;i<90&&sw==null&&!own.HasExited;i++){Thread.Sleep(2000);sw=(SldWorks)Running("SolidWorks_PID_"+own.Id);}
   if(sw==null)throw new Exception("no own SolidWorks process");
   for(int i=0;i<60&&!sw.StartupProcessCompleted;i++)Thread.Sleep(1000);
   if(sw.GetProcessID()!=own.Id)throw new Exception("foreign process");
   L("revision "+sw.RevisionNumber()+" template "+sw.GetUserPreferenceStringValue(8));



   var fm=d==null?null:d.FeatureManager;int n=0;
   // Everything about one extrusion. Each case changes one of these values.
   Action reset=null;bool cut=false,merge=true,scope=true,auto=true,single=true;bool[] dr=null,din=null;double[] da=null;int thin=-1,cap=0;double t1=.001,t2=.0015;bool bends=false;Action extra=null,sketch=null;
   reset=()=>{cut=false;merge=scope=auto=single=true;dr=new[]{false,false};din=new[]{true,true};da=new[]{.1,.2};thin=-1;cap=0;t1=.001;t2=.0015;bends=false;extra=null;sketch=null;};
   Action<string,Action> X=(name,set)=>Try(name,()=>{reset();set();fm=d.FeatureManager;double x=.01+.015*(n%36),y=.01+.02*(n/36);n++;
     d.ClearSelection2(true);A(.0005,.0005,.01,false,0);if(sketch!=null){sx=x;sy=y;Sk(sketch);}else Sk(()=>Rect(x,y,x+.008,y+.008));
     sx=x;sy=y;if(extra!=null)extra();
     object f;int e2=0;double h=.004,h2=.003;
     if(thin<0&&!cut)f=fm.FeatureExtrusion3(single,false,false,0,e2,h,h2,dr[0],dr[1],din[0],din[1],da[0],da[1],false,false,false,false,merge,scope,auto,0,0,false);
     else if(thin<0)f=fm.FeatureCut4(single,false,false,0,e2,h,h2,dr[0],dr[1],din[0],din[1],da[0],da[1],false,false,false,false,false,scope,auto,false,false,false,0,0,false,false);
     else if(!cut)f=fm.FeatureExtrusionThin2(single,false,false,0,e2,h,h2,dr[0],dr[1],din[0],din[1],da[0],da[1],false,false,false,false,merge,t1,t2,.0007,thin,cap,bends,.0012,scope,auto,0,0,false);
     else f=fm.FeatureCutThin2(single,false,false,0,e2,h,h2,dr[0],dr[1],din[0],din[1],da[0],da[1],false,false,false,false,t1,t2,.0007,thin,cap,bends,.0012,scope,auto,0,0,false);
     N(f,name);});
   Action plate=()=>{n=0;Plane(0).Select2(false,0);Sk(()=>Rect(0,0,.6,.1));Boss("Plate",.01);};
   Do("extrusions",()=>{plate();
     X("Plain",()=>{});X("NoMerge",()=>{merge=false;});X("AllBodies",()=>{scope=false;});X("NoAuto",()=>{auto=false;extra=()=>Body(.0005,.0005,.01);});
     X("DraftIn",()=>{dr[0]=true;});X("DraftOut",()=>{dr[0]=true;din[0]=false;});X("Two",()=>{single=false;});
     X("TwoDraftFirst",()=>{single=false;dr[0]=true;});X("TwoDraftSecond",()=>{single=false;dr[1]=true;});X("TwoDraftSecondOut",()=>{single=false;dr[1]=true;din[1]=false;});X("TwoDraftBoth",()=>{single=false;dr[0]=dr[1]=true;din[0]=false;});
     X("Thin0",()=>{thin=0;});X("Thin1",()=>{thin=1;});X("Thin2",()=>{thin=2;});X("Thin3",()=>{thin=3;});X("ThinNoMerge",()=>{thin=0;merge=false;});X("ThinDraft",()=>{thin=0;dr[0]=true;});X("ThinTwo",()=>{thin=0;single=false;});
     X("ThinOpen",()=>{thin=0;sketch=()=>{d.SketchManager.CreateLine(sx,sy,0,sx+.008,sy,0);d.SketchManager.CreateLine(sx+.008,sy,0,sx+.008,sy+.008,0);};});
     X("ThinOpenBends",()=>{thin=0;bends=true;sketch=()=>{d.SketchManager.CreateLine(sx,sy,0,sx+.008,sy,0);d.SketchManager.CreateLine(sx+.008,sy,0,sx+.008,sy+.008,0);};});
     X("Cut",()=>{cut=true;});X("CutAllBodies",()=>{cut=true;scope=false;});X("CutNoAuto",()=>{cut=true;auto=false;extra=()=>Body(.0005,.0005,.01);});X("CutDraftIn",()=>{cut=true;dr[0]=true;});X("CutDraftOut",()=>{cut=true;dr[0]=true;din[0]=false;});
     X("CutThin0",()=>{cut=true;thin=0;});X("CutThin3",()=>{cut=true;thin=3;});
     X("Regions",()=>{sketch=()=>{Rect(sx,sy,sx+.008,sy+.008);Circ(sx+.004,sy+.004,.002);};});
     Func<double,double,Action> region=(a,b)=>()=>{var q=(Feature)d.FeatureByPositionReverse(0);d.ClearSelection2(true);if(!d.Extension.SelectByID2(q.Name,"SKETCHREGION",sx+a,sy+b,.01,true,4,null,0))throw new Exception("select region");};
     X("RegionInner",()=>{sketch=()=>{Rect(sx,sy,sx+.008,sy+.008);Circ(sx+.004,sy+.004,.002);};extra=region(.004,.004);});
     X("RegionOuter",()=>{sketch=()=>{Rect(sx,sy,sx+.008,sy+.008);Circ(sx+.004,sy+.004,.002);};extra=region(.001,.001);});
     X("TwoSquares",()=>{sketch=()=>{Rect(sx,sy,sx+.003,sy+.003);Rect(sx+.005,sy+.005,sx+.008,sy+.008);};});
     X("FirstSquare",()=>{sketch=()=>{Rect(sx,sy,sx+.003,sy+.003);Rect(sx+.005,sy+.005,sx+.008,sy+.008);};extra=region(.001,.001);});
     X("SecondSquare",()=>{sketch=()=>{Rect(sx,sy,sx+.003,sy+.003);Rect(sx+.005,sy+.005,sx+.008,sy+.008);};extra=region(.006,.006);});
   });
   Do("thin-base",()=>{fm=d.FeatureManager;Plane(0).Select2(false,0);Sk(()=>Rect(0,0,.03,.02));N(fm.FeatureExtrusionThin2(true,false,false,0,0,.01,.01,false,false,false,false,0,0,false,false,false,false,true,.001,.0015,.0007,0,1,false,.0012,true,true,0,0,false),"Capped");});
   Do("revolutions",()=>{
     Plane(1).Select2(false,0);Sk(()=>Rect(-.6,-.02,.6,.02));N(d.FeatureManager.FeatureExtrusion3(true,false,false,6,0,.004,0,false,false,false,false,0,0,false,false,false,false,true,false,true,0,0,false),"Plate");
     d.ClearSelection2(true);Plane(0).Select2(true,0);Plane(2).Select2(true,0);d.InsertAxis2(true);N(d.FeatureByPositionReverse(0),"Axis");
     Plane(0).Select2(false,0);Sk(()=>d.SketchManager.CreateLine(.4,.03,0,.45,.05,0));N(d.FeatureByPositionReverse(0),"Lines");
     int m=0;
     // A square in the front plane that is turned about something in this plane.
     Action<string,bool,bool,bool,bool,bool,int,Action<double>,Action> Y=(name,mg,cu,sc,au,rev,tt,line,sel)=>Try(name,()=>{double x=-.55+.04*m++;d.ClearSelection2(true);Plane(0).Select2(false,0);
       Sk(()=>{Rect(x,cu?.0005:.001,x+.01,.006);if(line!=null)line(x);});sx=x;if(sel!=null)sel();
       N(d.FeatureManager.FeatureRevolve2(true,true,tt>=0,cu,rev,false,0,0,2,0,false,false,.001,.001,Math.Max(tt,0),.0008,.0013,mg,sc,au),name);});
     Action<double> center=x=>d.SketchManager.CreateCenterLine(x-.002,0,0,x+.015,0,0),slanted=x=>d.SketchManager.CreateCenterLine(x-.002,-.001,0,x+.015,-.004,0);
     Y("Plain",true,false,true,true,false,-1,center,null);Y("Reversed",true,false,true,true,true,-1,center,null);Y("Slanted",true,false,true,true,false,-1,slanted,null);Y("Backwards",true,false,true,true,false,-1,x=>d.SketchManager.CreateCenterLine(x+.015,0,0,x-.002,0,0),null);
     Y("NoMerge",false,false,true,true,false,-1,center,null);Y("AllBodies",true,false,false,true,false,-1,center,null);Y("NoAuto",true,false,true,false,false,-1,center,()=>Body(.5999,.002,.0));
     Y("Thin0",true,false,true,true,false,0,center,null);Y("Thin1",true,false,true,true,false,1,center,null);Y("Thin2",true,false,true,true,false,2,center,null);Y("Thin3",true,false,true,true,false,3,center,null);Y("ThinNoMerge",false,false,true,true,false,0,center,null);
     Y("Cut",true,true,true,true,false,-1,center,null);Y("CutAllBodies",true,true,false,true,false,-1,center,null);Y("CutThin0",true,true,true,true,false,0,center,null);
     Y("SideOfSquare",true,false,true,true,false,-1,null,()=>{d.ClearSelection2(true);var q=(Feature)d.FeatureByPositionReverse(0);q.Select2(false,0);var g=((object[])((Sketch)q.GetSpecificFeature2()).GetSketchSegments());if(!((SketchSegment)g[0]).Select4(true,Data(16)))throw new Exception("select line");});
     Y("ByAxis",true,false,true,true,false,-1,null,()=>{((Feature)d.FeatureByPositionReverse(0)).Select2(false,0);F("Axis").Select2(true,16);});
     Y("ByEdge",true,false,true,true,false,-1,null,()=>{((Feature)d.FeatureByPositionReverse(0)).Select2(false,0);E(.1,.002,.02,true,16);});
     Y("ByOtherSketch",true,false,true,true,false,-1,null,()=>{((Feature)d.FeatureByPositionReverse(0)).Select2(false,0);var g=((object[])((Sketch)F("Lines").GetSpecificFeature2()).GetSketchSegments());if(!((SketchSegment)g[0]).Select4(true,Data(16)))throw new Exception("select line");});
   });
  }catch(Exception x){L("fatal "+x);}
  try{if(sw!=null){sw.CloseAllDocuments(true);sw.ExitApp();}}catch(Exception){}o.Close();j.Close();File.WriteAllText(R+"done.txt","ok");}}
