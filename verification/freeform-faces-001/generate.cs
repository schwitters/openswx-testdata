// SPDX-License-Identifier: MIT
// Copyright (c) 2026 openswx contributors
// Creates the parts of this folder in a SolidWorks 2025 process of its own.
// Build with csc and SolidWorks.Interop.sldworks.dll; the folder must exist.
using System; using System.IO; using System.Linq; using System.Collections.Generic; using System.Diagnostics; using System.Globalization;
using System.Runtime.InteropServices; using System.Runtime.InteropServices.ComTypes; using System.Threading;
using SolidWorks.Interop.sldworks;
class P{
 [DllImport("ole32.dll")] static extern int CreateBindCtx(int r,out IBindCtx c);
 static string R=@"C:\work\scratchpad\freeform-faces\"; static SldWorks sw; static ModelDoc2 m; static List<string> planes; static StreamWriter o;
 static string N(double d){return d.ToString("R",CultureInfo.InvariantCulture);}
 static object Running(string name){IBindCtx c;CreateBindCtx(0,out c);IRunningObjectTable t;c.GetRunningObjectTable(out t);IEnumMoniker e;t.EnumRunning(out e);var a=new IMoniker[1];
  while(e.Next(1,a,IntPtr.Zero)==0){string n;a[0].GetDisplayName(c,null,out n);if(n==name){object x;t.GetObject(a[0],out x);return x;}}return null;}
 static void New(){m=(ModelDoc2)sw.NewDocument(sw.GetUserPreferenceStringValue(8),0,0,0);planes=new List<string>();for(var f=(Feature)m.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())if(f.GetTypeName2()=="RefPlane")planes.Add(f.Name);m.SketchManager.AddToDB=true;}
 static void Plane(string n){m.ClearSelection2(true);if(!m.Extension.SelectByID2(n,"PLANE",0,0,0,false,0,null,0))throw new Exception("plane");}
 static void Sk(string n){Plane(n);m.SketchManager.InsertSketch(true);}
 static string EndSk(){string n=((Feature)m.SketchManager.ActiveSketch).Name;m.SketchManager.InsertSketch(true);return n;}
 static string Above(double d){Plane(planes[0]);var f=(Feature)m.FeatureManager.InsertRefPlane(8,d,0,0,0,0);if(f==null)throw new Exception("offset plane");return f.Name;}
 static void Line(double a,double b,double c,double d){if(m.SketchManager.CreateLine(a,b,0,c,d,0)==null)throw new Exception("line");}
 static void Axis(double h){if(m.SketchManager.CreateCenterLine(0,-h,0,0,h,0)==null)throw new Exception("axis");}
 static void Revolve(double angle){if(m.FeatureManager.FeatureRevolve2(true,true,false,false,false,false,0,0,angle,0,false,false,0,0,0,0,0,true,true,true)==null)throw new Exception("revolve");}
 static void Boss(double d){if(m.FeatureManager.FeatureExtrusion2(true,false,false,0,0,d,0,false,false,false,false,0,0,false,false,false,false,true,true,true,0,0,false)==null)throw new Exception("boss");m.SketchManager.AddToDB=true;}
 static void Loft(string a,double[] p,string b,double[] q){m.ClearSelection2(true);
  if(!m.Extension.SelectByID2(a,"SKETCH",p[0],p[1],p[2],false,1,null,0)||!m.Extension.SelectByID2(b,"SKETCH",q[0],q[1],q[2],true,1,null,0))throw new Exception("profiles");
  if(m.FeatureManager.InsertProtrusionBlend2(false,true,false,1,0,0,1,1,true,true,false,0,0,0,true,true,true,0)==null)throw new Exception("loft");}
 static double[] Square(double r,double turn){double[] first=null;for(int i=0;i<4;i++){double a=turn+Math.PI/4+i*Math.PI/2,b=a+Math.PI/2;Line(r*Math.Cos(a),r*Math.Sin(a),r*Math.Cos(b),r*Math.Sin(b));if(i==0)first=new[]{r*Math.Cos(a),r*Math.Sin(a)};}return first;}
 static void HalfDisc(double x,double r){Line(x-r,0,x+r,0);if(m.SketchManager.CreateArc(x,0,0,x+r,0,0,x-r,0,0,1)==null)throw new Exception("arc");}
 static void Save(string n){m.ForceRebuild3(false);m.ViewZoomtofit2();var bs=(object[])((PartDoc)m).GetBodies2(0,false);if(bs==null||bs.Length!=1)throw new Exception("bodies");var b=(Body2)bs[0];var p=(double[])b.GetMassProperties(1);
  var kinds=((object[])b.GetFaces()).Cast<Face2>().Select(f=>{var s=(Surface)f.GetSurface();return s.IsPlane()?"plane":s.IsCylinder()?"cylinder":s.IsCone()?"cone":s.IsSphere()?"sphere":s.IsTorus()?"torus":s.IsRevolved()?"revolved":s.IsParametric()?"spline":"other";}).GroupBy(x=>x).OrderBy(x=>x.Key).Select(g=>"\""+g.Key+"\":"+g.Count());
  int a=m.SaveAs3(R+n+".SLDPRT",0,1),c=m.SaveAs3(R+n+".STEP",0,1);
  o.WriteLine("{\"name\":\""+n+"\",\"volume_m3\":"+N(p[3])+",\"area_m2\":"+N(p[4])+",\"edges\":"+b.GetEdgeCount()+",\"faces\":{"+string.Join(",",kinds)+"},\"save\":["+a+","+c+"]}");o.Flush();sw.CloseDoc(m.GetTitle());}
 static void Try(string n,Action a){try{New();a();Save(n);}catch(Exception x){o.WriteLine("{\"name\":\""+n+"\",\"error\":\""+x.Message.Replace("\"","'").Replace("\\","/")+"\"}");o.Flush();if(m!=null)sw.CloseDoc(m.GetTitle());}}
 [STAThread] static void Main(){o=new StreamWriter(R+"out.jsonl");Process own=null;bool? inference=null;
  try{own=Process.Start(Process.GetProcessesByName("SLDWORKS").Select(x=>x.MainModule.FileName).FirstOrDefault()??@"C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS 2025\SOLIDWORKS\SLDWORKS.exe");
   File.WriteAllText(R+"pid.txt",own.Id.ToString());
   for(int i=0;i<90&&sw==null&&!own.HasExited;i++){Thread.Sleep(2000);sw=(SldWorks)Running("SolidWorks_PID_"+own.Id);}
   if(sw==null)throw new Exception("no own SolidWorks process");
   for(int i=0;i<60&&!sw.StartupProcessCompleted;i++)Thread.Sleep(1000);
   if(sw.GetProcessID()!=own.Id)throw new Exception("foreign process");
   inference=sw.GetUserPreferenceToggle(97);sw.SetUserPreferenceToggle(97,false);
   o.WriteLine("{\"revision\":\""+sw.RevisionNumber()+"\"}");o.Flush();
   Try("elliptic-ring",()=>{Sk(planes[0]);Axis(.02);if(m.SketchManager.CreateEllipse(.03,0,0,.03,.006,0,.033,0,0)==null)throw new Exception("ellipse");Revolve(2*Math.PI/3);});
   Try("twisted-loft",()=>{Sk(planes[0]);var p=Square(.02,0);var a=EndSk();Sk(Above(.03));var q=Square(.015,Math.PI/9);var b=EndSk();Loft(a,new[]{p[0],p[1],0},b,new[]{q[0],q[1],.03});});
   Try("oblique-half-cone",()=>{Sk(planes[0]);HalfDisc(0,.02);var a=EndSk();Sk(Above(.03));HalfDisc(.006,.01);var b=EndSk();Loft(a,new[]{.02,0,0},b,new[]{.016,0,.03});});
   Try("oblique-half-apex",()=>{Sk(planes[0]);HalfDisc(0,.02);var a=EndSk();Sk(Above(.03));if(m.SketchManager.CreatePoint(.006,0,0)==null)throw new Exception("point");var b=EndSk();Loft(a,new[]{.02,0,0},b,new[]{.006,0,.03});});
   Try("thin-step",()=>{Sk(planes[0]);m.SketchManager.CreateCircleByRadius(0,0,0,.01);Boss(.010001);Sk(planes[0]);m.SketchManager.CreateCircleByRadius(0,0,0,.02);Boss(.01);});
   Try("sphere",()=>{Sk(planes[0]);Axis(.01);Line(0,-.01,0,.01);if(m.SketchManager.CreateArc(0,0,0,0,-.01,0,0,.01,0,1)==null)throw new Exception("arc");Revolve(2*Math.PI);});
  }catch(Exception x){o.WriteLine("{\"fatal\":\""+x.Message.Replace("\"","'").Replace("\\","/")+"\"}");}
  try{if(sw!=null){if(inference!=null)sw.SetUserPreferenceToggle(97,inference.Value);sw.ExitApp();}}catch(Exception){}o.Close();File.WriteAllText(R+"done.txt","ok");}}
