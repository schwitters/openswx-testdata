using System; using System.IO; using System.Linq; using System.Collections.Generic; using System.Diagnostics; using System.Runtime.InteropServices; using System.Runtime.InteropServices.ComTypes; using System.Threading;
using SolidWorks.Interop.sldworks; using SolidWorks.Interop.swconst;
class P{
 [DllImport("ole32.dll")] static extern int CreateBindCtx(int r,out IBindCtx c);
 static string R=@"C:\work\scratchpad\openswx-reference\"; static SldWorks sw; static StreamWriter o,j; static ModelDoc2 d;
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
 static void Save(string v){d.ForceRebuild3(false);int e=0,w=0;bool ok=d.Extension.SaveAs(R+v+".SLDPRT",0,3,null,ref e,ref w);L("save "+v+" "+ok+" "+e+" "+w);Truth(v);}
 static Edge Ed(double x,double y,double z){foreach(var b in Bodies())foreach(Edge e in ((object[])b.GetEdges()).Cast<Edge>())if(Dist(e.GetClosestPointOn(x,y,z),x,y,z)<1e-6)return e;throw new Exception("no edge");}
 static void Try(string n,Action a){try{a();}catch(Exception x){L("  error "+n+" "+x.GetType().Name+" "+x.Message);}}
 static void Do(string v,Action a){try{L(v);if(d!=null)sw.CloseDoc(d.GetTitle());d=(ModelDoc2)sw.NewDocument(sw.GetUserPreferenceStringValue(8),0,0,0);a();}catch(Exception x){L("error "+v+" "+x);}Save(v);}

 static string Pt(object o){var p=(SketchPoint)o;return P3(new[]{p.X,p.Y,p.Z});}
 static string Q(string s){return "\""+s+"\"";}
 static string Arr(object o){var a=o as double[];return a==null?"null":P3(a);}
 // What a reference is: a feature, or a face, edge or vertex of a body.
 static string Ref(object o){
  if(o==null)return "null";
  var f=o as Feature;if(f!=null)return "{\"kind\":\"feature\",\"name\":"+Q(f.Name)+"}";
  var a=o as Face2;if(a!=null)return "{\"kind\":\"face\",\"feature\":"+Q(((Feature)a.GetFeature()).Name)+",\"normal\":"+Arr(a.Normal)+",\"point\":"+P3(((double[])a.GetClosestPointOn(0,0,0)).Take(3).ToArray())+"}";
  var e=o as Edge;if(e!=null){var q=(CurveParamData)e.GetCurveParams3();return "{\"kind\":\"edge\",\"from\":"+Arr(q.StartPoint)+",\"to\":"+Arr(q.EndPoint)+"}";}
  var v=o as Vertex;if(v!=null)return "{\"kind\":\"vertex\",\"point\":"+Arr(v.GetPoint())+"}";
  var p=o as SketchPoint;if(p!=null)return "{\"kind\":\"sketch point\",\"point\":"+P3(new[]{p.X,p.Y,p.Z})+"}";
  var g=o as SketchSegment;if(g!=null)return "{\"kind\":\"sketch curve\",\"sketch\":"+Q(((Feature)g.GetSketch()).Name)+"}";
  return "{\"kind\":\"other\"}";}
 static string Refs(object o){var a=o as object[];return a==null?(o==null?"[]":"["+Ref(o)+"]"):"["+string.Join(",",a.Select(Ref))+"]";}
 static string M(object o){return o==null?"null":Arr(((MathTransform)o).ArrayData);}
 static string R3(string k,Func<int,object> f){return ",\""+k+"\":["+string.Join(",",new[]{0,1,2}.Select(i=>{int n=i;return S(()=>f(n));}))+"]";}
 static void Info(Feature f){
  string type=f.GetTypeName2();if(!new[]{"RefPlane","RefAxis","RefPoint","CoordSys"}.Contains(type))return;
  string h="{\"id\":"+f.GetID()+",\"name\":"+Q(f.Name)+",\"type\":"+Q(type);object s=null,g=null;
  try{s=f.GetSpecificFeature2();}catch(Exception){}try{g=f.GetDefinition();}catch(Exception){}
  try{
   if(type=="RefPlane")h+=",\"transform\":"+M(((RefPlane)s).Transform);
   if(type=="RefAxis")h+=",\"params\":"+Arr(((RefAxis)s).GetRefAxisParams());
   if(type=="RefPoint")h+=",\"point\":"+Arr(((MathPoint)((RefPoint)s).GetRefPoint()).ArrayData);
   if(type=="CoordSys")h+=",\"transform\":"+M(((CoordinateSystemFeatureData)g).Transform);
  }catch(Exception e){h+=",\"error\":"+Q(e.GetType().Name);}
  // Rolls the part back to the feature.
  bool a=false;var x=g as IRefPlaneFeatureData;var y=g as IRefAxisFeatureData;var z=g as IRefPointFeatureData;var c=g as ICoordinateSystemFeatureData;
  try{
   if(x!=null){a=x.AccessSelections(d,null);h+=K("plane_type",()=>x.Type)+K("plane_type2",()=>x.Type2)+K("angle",()=>x.Angle)+K("distance",()=>x.Distance)+K("reversed",()=>x.ReverseDirection)
     +R3("constraints",i=>x.Constraint[i])+R3("values",i=>x.AngleOrDistance[i])+R3("reference_reversed",i=>x.ReversedReferenceDirection[i])+",\"references\":["+string.Join(",",new[]{0,1,2}.Select(i=>{try{return Ref(x.Reference[i]);}catch(Exception){return "null";}}))+"],\"selections\":"+Refs(x.Selections);}
   if(y!=null){a=y.AccessSelections(d,null);object types;h+=K("axis_type",()=>y.Type)+",\"selections\":"+Refs(y.GetSelections(out types));}
   if(z!=null){a=z.AccessSelections(d,null);h+=K("point_type",()=>z.Type)+K("along",()=>z.AlongCurveOption)+K("distance",()=>z.Distance)+",\"selections\":"+Refs(z.Selections);}
   if(c!=null){a=c.AccessSelections((ModelDoc2)d,null);h+=K("x_flipped",()=>c.XFlipped)+K("y_flipped",()=>c.YFlipped)+K("z_flipped",()=>c.ZFlipped)+",\"origin\":"+Ref(c.OriginEntity)+",\"x\":"+Refs(c.XAxisEntities)+",\"y\":"+Refs(c.YAxisEntities)+",\"z\":"+Refs(c.ZAxisEntities);}
  }catch(Exception e){h+=",\"error\":"+Q(e.GetType().Name);}
  finally{if(a){if(x!=null)x.ReleaseSelectionAccess();if(y!=null)y.ReleaseSelectionAccess();if(z!=null)z.ReleaseSelectionAccess();if(c!=null)c.ReleaseSelectionAccess();}}
  j.WriteLine(h+"}");j.Flush();}
 static void Truth(string v){j.WriteLine("{\"file\":\""+v+"\"}");var all=new List<Feature>();for(var f=(Feature)d.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())all.Add(f);foreach(var f in all)Info(f);j.Flush();}
 static Vertex Vx(double x,double y,double z){foreach(var b in Bodies())foreach(Vertex v in ((object[])b.GetVertices()??new object[0]).Cast<Vertex>())if(Dist(v.GetPoint(),x,y,z)<1e-6)return v;throw new Exception("no vertex "+x+" "+y+" "+z);}
 static void W(double x,double y,double z,bool app,int mark){if(!((Entity)Vx(x,y,z)).Select2(app,mark))throw new Exception("select vertex");}
 static void B(Feature f,bool app,int mark){if(!f.Select2(app,mark))throw new Exception("select "+f.Name);}
 static void Poly(params double[] p){for(int i=0;i<p.Length;i+=2){int k=(i+2)%p.Length;d.SketchManager.CreateLine(p[i],p[i+1],0,p[k],p[k+1],0);}}
 static void Extrude(string n,Action a,double h){d.ClearSelection2(true);B(Plane(0),false,0);Sk(a);N(d.FeatureManager.FeatureExtrusion3(true,false,false,0,0,h,0,false,false,false,false,0,0,false,false,false,false,false,true,true,0,0,false),n);}
 // A block, a cylinder and a wedge without right angles.
 static void Solids(){Extrude("Block",()=>Rect(.01,.02,.05,.05),.02);Extrude("Cylinder",()=>Circ(.08,.035,.01),.03);Extrude("Wedge",()=>Poly(.12,.02,.16,.03,.13,.055),.025);}
 static Feature Last(){return (Feature)d.FeatureByPositionReverse(0);}
 static void Case(string n,Action select,Func<object> make){Try(n,()=>{d.ClearSelection2(true);int before=Last().GetID();select();var o=make();var f=o as Feature;if(f==null){f=Last();if(f.GetID()==before)f=null;}N(f,n);});}
 [STAThread] static void Main(){o=new StreamWriter(R+"out.txt");j=new StreamWriter(R+"geometry.jsonl");Process own=null;
  try{own=Process.Start(@"C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS 2025\SOLIDWORKS\SLDWORKS.exe");File.WriteAllText(R+"pid.txt",own.Id.ToString());
   for(int i=0;i<90&&sw==null&&!own.HasExited;i++){Thread.Sleep(2000);sw=(SldWorks)Running("SolidWorks_PID_"+own.Id);}
   if(sw==null)throw new Exception("no own SolidWorks process");
   for(int i=0;i<60&&!sw.StartupProcessCompleted;i++)Thread.Sleep(1000);
   if(sw.GetProcessID()!=own.Id)throw new Exception("foreign process");
   L("revision "+sw.RevisionNumber()+" template "+sw.GetUserPreferenceStringValue(8));




   Func<int,int,double,int,Func<object>> RPt=(a,b,c,e)=>()=>{object made=d.FeatureManager.InsertReferencePoint(a,b,c,e);var l=made as object[];return l==null?made:l[0];};
   Func<bool,bool,bool,Func<object>> CI=(x,y,z)=>()=>d.FeatureManager.InsertCoordinateSystem(x,y,z);
   // Selects a direction for an axis with the given mark.
   Action<string,int> way=(name,mark)=>{switch(name){
     case "Long":E(.14,.025,.025,true,mark);break;case "Short":E(.125,.0375,.025,true,mark);break;case "Down":E(.12,.02,.01,true,mark);break;
     case "Vertical":E(.05,.03,.02,true,mark);break;case "Level":E(.03,.05,.02,true,mark);break;case "Face":A(.14,.025,.01,true,mark);break;case "Corner":W(.05,.05,.02,true,mark);break;}};
   Action<string,string,string,string,bool,bool,bool> CS=(name,x,y,z,fx,fy,fz)=>Case(name,()=>{W(.12,.02,.025,false,1);if(x!="")way(x,2);if(y!="")way(y,4);if(z!="")way(z,8);},CI(fx,fy,fz));
   Do("axis-systems",()=>{Solids();
     foreach(string q in new[]{"Long","Short","Down","Vertical","Level","Face","Corner"}){CS("X"+q,q,"","",false,false,false);CS("Z"+q,"","",q,false,false,false);}
     CS("FlipFreeX","","","Face",true,false,false);CS("FlipFreeY","","","Face",false,true,false);
   });
   Do("axis-pairs",()=>{Solids();
     CS("XLongYShort","Long","Short","",false,false,false);CS("XShortYLong","Short","Long","",false,false,false);
     CS("YLongZShort","","Long","Short",false,false,false);CS("YShortZLong","","Short","Long",false,false,false);
     CS("XLongZShort","Long","","Short",false,false,false);CS("XShortZLong","Short","","Long",false,false,false);
     CS("XFaceYLong","Face","Long","",false,false,false);CS("XFaceZShort","Face","","Short",false,false,false);CS("XCornerYShort","Corner","Short","",false,false,false);CS("YFaceZCorner","","Face","Corner",false,false,false);
     CS("FlipX","Long","Short","",true,false,false);CS("FlipY","Long","Short","",false,true,false);CS("FlipZ","Long","Short","",false,false,true);CS("FlipXY","Long","Short","",true,true,false);
     CS("FlipXZ","Long","","Short",true,false,true);CS("FlipYZ","","Long","Short",false,true,true);
   });
   Do("y-systems",()=>{Solids();CS("YLong","","Long","",false,false,false);CS("YDown","","Down","",false,false,false);CS("FlipFreeZ","","Long","",false,false,true);});
   Do("sketch-point",()=>{Solids();
     d.ClearSelection2(true);B(Plane(1),false,0);Sk(()=>{d.SketchManager.CreatePoint(.011,.013,0);d.SketchManager.CreateLine(.02,-.01,0,.05,-.03,0);});N(Last(),"Points");
     Case("OnSketchPoint",()=>{bool found=false;foreach(SketchPoint p in ((object[])((Sketch)F("Points").GetSpecificFeature2()).GetSketchPoints2()).Cast<SketchPoint>())if(!found&&Math.Abs(p.X-.011)<1e-6){found=p.Select4(false,Data(1));}if(!found)throw new Exception("select point");},RPt(7,0,0,1));
     Case("OnLine",()=>{var s=((object[])((Sketch)F("Points").GetSpecificFeature2()).GetSketchSegments())[0] as SketchSegment;if(!s.Select4(false,Data(0)))throw new Exception("select line");},RPt(2,1,50,1));
   });
  }catch(Exception x){L("fatal "+x);}
  try{if(sw!=null){sw.CloseAllDocuments(true);sw.ExitApp();}}catch(Exception){}o.Close();j.Close();File.WriteAllText(R+"done.txt","ok");}}
