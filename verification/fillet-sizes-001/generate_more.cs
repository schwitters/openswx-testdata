using System; using System.IO; using System.Linq; using System.Collections.Generic; using System.Diagnostics; using System.Runtime.InteropServices; using System.Runtime.InteropServices.ComTypes; using System.Threading;
using SolidWorks.Interop.sldworks; using SolidWorks.Interop.swconst;
class P{
 [DllImport("ole32.dll")] static extern int CreateBindCtx(int r,out IBindCtx c);
 static string R=@"C:\work\scratchpad\openswx-fillet2\"; static SldWorks sw; static StreamWriter o,j; static ModelDoc2 d;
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
 // The edges that a feature will replace, given by a point on each of them.
 static string Edges(double[][] points){return "["+string.Join(",",points.Select(p=>Sides(Ed(p[0],p[1],p[2]))))+"]";}
 static string Item(object x){if(x==null)return "null";var e=x as Edge;if(e!=null)return "{\"edge\":"+Sides(e)+"}";var f=x as Face2;if(f!=null)return "{\"face\":"+Label(f)+"}";if(x is Vertex)return "{\"vertex\":["+string.Join(",",((double[])((Vertex)x).GetPoint()).Select(V))+"]}";return "\"other\"";}
 // What the user has selected. Only available while the model is rolled back.
 static string Selected(Feature f){var g=f.GetDefinition();var r=new List<string>();
  var a=g as ISimpleFilletFeatureData2;if(a!=null){a.AccessSelections(d,null);try{for(int i=0;i<a.FilletItemsCount;i++)r.Add(Item(a.GetFilletItemAtIndex(i)));}finally{a.ReleaseSelectionAccess();}}
  var b=g as IVariableFilletFeatureData2;if(b!=null){b.AccessSelections(d,null);try{for(int i=0;i<b.FilletEdgeCount;i++)r.Add(Item(b.GetFilletEdgeAtIndex(i)));}finally{b.ReleaseSelectionAccess();}}
  var c=g as IChamferFeatureData2;if(c!=null){c.AccessSelections(d,null);try{foreach(var o in new[]{c.Edges,c.Faces})if(o is object[])r.AddRange(((object[])o).Select(Item));}finally{c.ReleaseSelectionAccess();}}
  return "["+string.Join(",",r)+"]";}
 static string S(Func<object> f){try{var o=f();return o is double?((double)o).ToString("R",System.Globalization.CultureInfo.InvariantCulture):""+o;}catch(Exception x){return "!"+x.GetType().Name;}}
 // A selected item with its place.
 static string At(object x){var e=x as Edge;if(e!=null){var c=(CurveParamData)e.GetCurveParams3();var a=(double[])c.StartPoint;var b=(double[])c.EndPoint;return "edge "+V((a[0]+b[0])/2)+" "+V((a[1]+b[1])/2)+" "+V((a[2]+b[2])/2);}
  var v=x as Vertex;if(v!=null)return "vertex "+string.Join(" ",((double[])v.GetPoint()).Select(V));var f=x as Face2;if(f!=null)return "face "+Label(f);return x==null?"null":"other";}
 static void Props(Feature f){var g=f.GetDefinition();string h=f.GetID()+"\t"+f.Name+"\t"+f.GetTypeName2()+"\t";Action<string,Func<object>> P=(k,q)=>j.WriteLine("P\t"+h+k+"\t"+S(q));
  for(var dd=(DisplayDimension)f.GetFirstDisplayDimension();dd!=null;dd=(DisplayDimension)f.GetNextDisplayDimension(dd)){var m=(Dimension)dd.GetDimension2(0);if(m!=null)P("dim "+m.Name,()=>((double[])m.GetSystemValue3(1,null))[0]);}
  foreach(var t in new[]{typeof(ISimpleFilletFeatureData2),typeof(IVariableFilletFeatureData2),typeof(IChamferFeatureData2)}){bool is_t=t==typeof(ISimpleFilletFeatureData2)?g is ISimpleFilletFeatureData2:t==typeof(IVariableFilletFeatureData2)?g is IVariableFilletFeatureData2:g is IChamferFeatureData2;if(!is_t)continue;P("interface",()=>t.Name);
   foreach(var p in t.GetProperties())if(p.GetIndexParameters().Length==0&&(p.PropertyType.IsPrimitive)){var q=p;P(q.Name,()=>q.GetValue(g,null));}}
  var a=g as ISimpleFilletFeatureData2;if(a!=null){P("access",()=>a.AccessSelections(d,null));Try("items",()=>{for(int i=0;i<a.FilletItemsCount;i++){var x=a.GetFilletItemAtIndex(i);P("item "+i,()=>At(x)+" | "+S(()=>a.GetRadius(x))+" "+S(()=>a.GetDistance(x))+" "+S(()=>a.GetConicRhoOrRadius(x)));}
    for(int w=1;w<6;w++){int ww=w;P("faces "+w,()=>{var r=a.GetFaces(ww) as object[];return r==null?"-":string.Join("; ",r.Select(At));});}});a.ReleaseSelectionAccess();}
  var b=g as IVariableFilletFeatureData2;if(b!=null){P("access",()=>b.AccessSelections(d,null));Try("items",()=>{for(int i=0;i<b.FilletEdgeCount;i++){var e=(Edge)b.GetFilletEdgeAtIndex(i);P("item "+i,()=>At(e));foreach(var v in new[]{e.GetStartVertex(),e.GetEndVertex()}){var vv=v;P("end "+i,()=>At(vv)+" | "+S(()=>b.GetRadius(vv))+" "+S(()=>b.GetDistance(vv)));}}
    for(int i=0;i<b.GetControlPointsCount();i++){int k=i;P("control "+i,()=>{double loc;Edge e;double r=b.GetControlPointRadiusAtIndex(k,out loc,out e);return At(e)+" | "+r.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+" "+loc;});}});b.ReleaseSelectionAccess();}
  var c=g as IChamferFeatureData2;if(c!=null){P("access",()=>c.AccessSelections(d,null));Try("items",()=>{for(int i=0;i<3;i++){int k=i;P("edge distance "+i,()=>c.GetEdgeChamferDistance(k));P("vertex distance "+i,()=>c.GetVertexChamferDistance(k));}
    foreach(var o2 in new[]{c.Edges,c.Faces})if(o2 is object[])foreach(var x in (object[])o2){var y=x;P("item",()=>At(y)+" | "+S(()=>c.GetIsFlipped(y)));}});c.ReleaseSelectionAccess();}
  j.Flush();}
 static void Save(string v){d.ForceRebuild3(false);int e=0,w=0;bool ok=d.Extension.SaveAs(R+v+".SLDPRT",0,3,null,ref e,ref w);L("save "+v+" "+ok+" "+e+" "+w);j.WriteLine("FILE\t"+v);foreach(var x in made.Where(q=>!q.Item1.StartsWith("Corner")))Try("props "+x.Item1,()=>Props(F(x.Item1)));}
 static List<Tuple<string,string>> made=new List<Tuple<string,string>>();
 static Edge Ed(double x,double y,double z){foreach(var b in Bodies())foreach(Edge e in ((object[])b.GetEdges()).Cast<Edge>().Reverse())if(Dist(e.GetClosestPointOn(x,y,z),x,y,z)<1e-6)return e;throw new Exception("no edge");}
 static void Try(string n,Action a){try{a();}catch(Exception x){L("  error "+n+" "+x.GetType().Name+" "+x.Message);}}
 static void Do(string v,Action a){made.Clear();try{L(v);if(d!=null)sw.CloseDoc(d.GetTitle());d=(ModelDoc2)sw.NewDocument(sw.GetUserPreferenceStringValue(8),0,0,0);a();}catch(Exception x){L("error "+v+" "+x);}Save(v);}
 [STAThread] static void Main(){o=new StreamWriter(R+"out.txt");j=new StreamWriter(R+"truth.tsv");Process own=null;
  try{own=Process.Start(@"C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS 2025\SOLIDWORKS\SLDWORKS.exe");File.WriteAllText(R+"pid.txt",own.Id.ToString());
   for(int i=0;i<90&&sw==null&&!own.HasExited;i++){Thread.Sleep(2000);sw=(SldWorks)Running("SolidWorks_PID_"+own.Id);}
   if(sw==null)throw new Exception("no own SolidWorks process");
   for(int i=0;i<60&&!sw.StartupProcessCompleted;i++)Thread.Sleep(1000);
   if(sw.GetProcessID()!=own.Id)throw new Exception("foreign process");
   L("revision "+sw.RevisionNumber()+" template "+sw.GetUserPreferenceStringValue(8));

   Do("mixed",()=>{
     FeatureManager fm=d.FeatureManager;
     Plane(0).Select2(false,0);Sk(()=>Rect(0,0,.9,.1));Boss("Plate",.01);
     // Blocks of 20 x 20 x 15 mm, 40 mm apart. Their top is at z = 25 mm.
     int n=0;Func<double> Block=()=>{double x=.02+.04*n++;d.ClearSelection2(true);A(.001,.099,.01,false,0);Sk(()=>Rect(x,.04,x+.02,.06));Boss("Block"+n,.015);return x;};
     Func<double,double,double,double[]> Q=(x,y,z)=>new[]{x,y,z};
     Action<string,double[][],Func<object>> M=(name,edges,make)=>Try(name,()=>{var before="";d.ClearSelection2(true);var f=N(make(),name);made.Add(Tuple.Create(f.Name,before));});
     Action<double[]> S1=p=>E(p[0],p[1],p[2],true,1);
     Func<int,double,object> Fi=(options,r)=>fm.FeatureFillet3(options,r,0,0,0,0,0,null,null,null,null,null,null,null);
     // The edges of the top of a block and the vertical ones.
     Func<double,double[][]> Top=x=>new[]{Q(x+.01,.04,.025),Q(x+.02,.05,.025),Q(x+.01,.06,.025),Q(x,.05,.025)};
     Func<double,double[][]> Side=x=>new[]{Q(x,.04,.018),Q(x+.02,.04,.018),Q(x+.02,.06,.018),Q(x,.06,.018)};
     double c=.003*(1-Math.Sqrt(.5));
     Func<double,double[][]> Arcs=x=>new[]{Q(x+c,.04+c,.025),Q(x+.02-c,.04+c,.025),Q(x+.02-c,.06-c,.025),Q(x+c,.06-c,.025)};
     var none=new double[0][];
     // Vertical edges first, so that the top has a smooth chain of edges.
     Func<double> Round=()=>{var x=Block();M("Corners"+n,none,()=>{foreach(var p in Side(x).Skip(1).Take(1))S1(p);return Fi(195,.003);});return x;};
     Func<object[],object[]> W=q=>q.Select(y=>(object)new DispatchWrapper(y)).ToArray();
     Func<double,double,double,Face2> Fc=(x,y,z)=>{foreach(var b in Bodies())foreach(Face2 f in (object[])b.GetFaces())if(Dist(f.GetClosestPointOn(x,y,z),x,y,z)<1e-6)return f;throw new Exception("no face");};
     Action<string,double,Func<double,object[]>,Func<double,object[]>,Action<ISimpleFilletFeatureData2,object[]>> Make=(name,x,edges,faces,set)=>M(name,none,()=>{var e=edges(x);var f=faces(x);var q=(ISimpleFilletFeatureData2)fm.CreateDefinition((int)swFeatureNameID_e.swFmFillet);q.Initialize(0);
       if(e.Length>0)q.Edges=W(e);if(f.Length>0)q.SetFaces(0,W(f));q.DefaultRadius=.0009;q.PropagateToTangentFaces=true;set(q,e.Concat(f).ToArray());return fm.CreateFeature(q);});
     Func<double,int[],object[]> Es=(x,k)=>k.Select(i=>(object)Ed(Top(x)[i][0],Top(x)[i][1],Top(x)[i][2])).ToArray();
     // The first edge continues over the rounded corner to the second one.
     Make("Chain",Round(),x=>Es(x,new[]{0,2}),x=>new object[0],(q,k)=>{q.IsMultipleRadius=true;q.SetRadius(k[0],.0011);q.SetRadius(k[1],.0014);});
     Make("ChainReversed",Round(),x=>Es(x,new[]{2,0}),x=>new object[0],(q,k)=>{q.IsMultipleRadius=true;q.SetRadius(k[0],.0012);q.SetRadius(k[1],.0015);});
     Make("EdgeAndFace",Block(),x=>new object[]{Ed(x,.04,.018)},x=>new object[]{Fc(x+.02,.05,.018)},(q,k)=>{q.IsMultipleRadius=true;q.SetRadius(k[0],.0013);q.SetRadius(k[1],.0016);});
     Make("MultipleRho",Block(),x=>Es(x,new[]{0,2}),x=>new object[0],(q,k)=>{q.IsMultipleRadius=true;q.ConicTypeForCrossSectionProfile=1;for(int i=0;i<2;i++){q.SetRadius(k[i],.0021+.0002*i);q.SetConicRhoOrRadius(k[i],.3+.2*i);}});
     Make("EqualRadii",Block(),x=>Es(x,new[]{0,1}),x=>new object[0],(q,k)=>{q.IsMultipleRadius=true;q.SetRadius(k[0],.0018);q.SetRadius(k[1],.0018);});
     Func<int,int,double,double,double,double,double,double,object> Ch=(o1,type,w,an,other,v1,v2,v3)=>fm.InsertFeatureChamfer(o1,type,w,an,other,v1,v2,v3);
     {var x=Block();M("ChamferEqual",none,()=>{S1(Top(x)[0]);var f=(Feature)Ch(4,2,.0011,0,.0032,.0011,.0032,0);var q=(IChamferFeatureData2)f.GetDefinition();q.AccessSelections(d,null);q.EqualDistance=true;L("  modify "+f.ModifyDefinition(q,d,null));return f;});}
     {var x=Block();M("ChamferSame",none,()=>{S1(Top(x)[0]);return Ch(4,2,.0012,0,.0012,.0012,.0012,0);});}
     {var x=Block();M("ChamferFaceEdge",none,()=>{A(x+.01,.05,.025,false,1);S1(Side(x)[0]);return Ch(4,1,.0017,Math.PI/6,0,0,0,0);});}
   });
   Do("points",()=>{
     FeatureManager fm=d.FeatureManager;
     Plane(0).Select2(false,0);Sk(()=>Rect(0,0,.9,.1));Boss("Plate",.01);
     // Blocks of 20 x 20 x 15 mm, 40 mm apart. Their top is at z = 25 mm.
     int n=0;Func<double> Block=()=>{double x=.02+.04*n++;d.ClearSelection2(true);A(.001,.099,.01,false,0);Sk(()=>Rect(x,.04,x+.02,.06));Boss("Block"+n,.015);return x;};
     Func<double,double,double,double[]> Q=(x,y,z)=>new[]{x,y,z};
     Action<string,double[][],Func<object>> M=(name,edges,make)=>Try(name,()=>{var before="";d.ClearSelection2(true);var f=N(make(),name);made.Add(Tuple.Create(f.Name,before));});
     Action<double[]> S1=p=>E(p[0],p[1],p[2],true,1);
     Func<int,double,object> Fi=(options,r)=>fm.FeatureFillet3(options,r,0,0,0,0,0,null,null,null,null,null,null,null);
     // The edges of the top of a block and the vertical ones.
     Func<double,double[][]> Top=x=>new[]{Q(x+.01,.04,.025),Q(x+.02,.05,.025),Q(x+.01,.06,.025),Q(x,.05,.025)};
     Func<double,double[][]> Side=x=>new[]{Q(x,.04,.018),Q(x+.02,.04,.018),Q(x+.02,.06,.018),Q(x,.06,.018)};
     double c=.003*(1-Math.Sqrt(.5));
     Func<double,double[][]> Arcs=x=>new[]{Q(x+c,.04+c,.025),Q(x+.02-c,.04+c,.025),Q(x+.02-c,.06-c,.025),Q(x+c,.06-c,.025)};
     var none=new double[0][];
     Action<string,int,Action<IVariableFilletFeatureData2>> Va=(name,count,set)=>{var x=Block();M(name,none,()=>{S1(Top(x)[0]);for(int i=0;i<count;i++)L("  point "+d.Extension.SelectByID2("","POINTREF",x+.004+.005*i,.04,.025,true,256,null,0));
       var f=(Feature)fm.FeatureFillet3(195,.002,0,0,1,0,0,new[]{.0011,.0032},null,null,null,Enumerable.Range(0,count).Select(i=>.0021+.0002*i).ToArray(),null,null);
       if(set!=null){var q=(IVariableFilletFeatureData2)f.GetDefinition();q.AccessSelections(d,null);set(q);L("  modify "+f.ModifyDefinition(q,d,null));}return f;});};
     Va("ThreePoints",3,null);
     Va("MovedPoint",1,q=>q.SetControlPointRadiusAtIndex(0,30,.0025));
     {var x=Block();M("Corner"+n,none,()=>{S1(Side(x)[1]);return Fi(195,.003);});M("VariableChain",none,()=>{S1(Top(x)[0]);return fm.FeatureFillet3(195,.002,0,0,1,0,0,new[]{.0011,.0022},null,null,null,null,null,null);});}
   });
  }catch(Exception x){L("fatal "+x);}
  try{if(sw!=null){sw.CloseAllDocuments(true);sw.ExitApp();}}catch(Exception){}o.Close();j.Close();File.WriteAllText(R+"done.txt","ok");}}
