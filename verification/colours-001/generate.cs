// SPDX-License-Identifier: MIT
// Copyright (c) 2026 openswx contributors
// Creates the files of this folder in a SolidWorks 2025 process of its own.
// Build with csc and SolidWorks.Interop.sldworks.dll; the folder must exist.
using System; using System.IO; using System.Linq; using System.Collections.Generic; using System.Diagnostics;
using System.Runtime.InteropServices; using System.Runtime.InteropServices.ComTypes; using System.Threading;
using SolidWorks.Interop.sldworks;
class P{
 [DllImport("ole32.dll")] static extern int CreateBindCtx(int r,out IBindCtx c);
 static string R=@"C:\work\scratchpad\colours\"; static SldWorks sw; static ModelDoc2 m; static List<string> planes; static StreamWriter o;
 static object Running(string name){IBindCtx c;CreateBindCtx(0,out c);IRunningObjectTable t;c.GetRunningObjectTable(out t);IEnumMoniker e;t.EnumRunning(out e);var a=new IMoniker[1];
  while(e.Next(1,a,IntPtr.Zero)==0){string n;a[0].GetDisplayName(c,null,out n);if(n==name){object x;t.GetObject(a[0],out x);return x;}}return null;}
 static void L(string s){o.WriteLine(s);o.Flush();}
 static void New(int template){m=(ModelDoc2)sw.NewDocument(sw.GetUserPreferenceStringValue(template),0,0,0);planes=new List<string>();for(var f=(Feature)m.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())if(f.GetTypeName2()=="RefPlane")planes.Add(f.Name);}
 static Feature Box(double x,double y,double w,double h,double d,bool merge){m.ClearSelection2(true);m.Extension.SelectByID2(planes[0],"PLANE",0,0,0,false,0,null,0);m.SketchManager.InsertSketch(true);m.SketchManager.AddToDB=true;m.SketchManager.CreateCornerRectangle(x,y,0,x+w,y+h,0);
  var f=m.FeatureManager.FeatureExtrusion2(true,false,false,0,0,d,0,false,false,false,false,0,0,false,false,false,false,merge,true,true,0,0,false);if(f==null)throw new Exception("boss");return f;}
 // red, green, blue, ambient, diffuse, specular, shininess, transparency, emission
 static double[] C(int r,int g,int b){return new[]{r/255.0,g/255.0,b/255.0,.5,1,.5,.4,0,0};}
 static void Save(string n){m.ForceRebuild3(false);if(m.SaveAs3(R+n,0,1)!=0)throw new Exception("save "+n);L("saved "+n);}
 static void Step(string n){L("step "+n+" "+m.SaveAs3(R+n,0,3));}
 static Component2 Add(string file,double x,double y){var a=(AssemblyDoc)m;var c=(Component2)a.AddComponent5(R+file,0,"",false,"",0,0,0);if(c==null)throw new Exception("add "+file);
  m.ClearSelection2(true);c.Select4(false,null,false);a.UnfixComponent();var u=(MathUtility)sw.GetMathUtility();c.Transform2=(MathTransform)u.CreateTransform(new[]{1.0,0,0,0,1,0,0,0,1,x,y,0,1,0,0,0});return c;}
 static void Paint(Component2 c,double[] v){c.MaterialPropertyValues=v;var r=(double[])c.MaterialPropertyValues;L("component "+c.Name2+" "+(r==null?"null":string.Join(" ",r.Take(3))));}
 static void Open(params string[] names){foreach(var f in names){int e=0,w=0;sw.OpenDoc6(R+f,f.EndsWith("PRT")?1:2,1,"",ref e,ref w);}}
 static Face2 Top(Body2 b){foreach(Face2 f in (object[])b.GetFaces()){var n=(double[])f.Normal;if(n[2]>.9)return f;}return null;}
 static void Parts(){
  // one colour for the part
  New(8);Box(0,0,.02,.01,.005,true);m.MaterialPropertyValues=C(0,0,255);Save("plain.SLDPRT");Step("plain.STEP");sw.CloseDoc(m.GetTitle());
  // no colour set at all
  New(8);Box(0,0,.01,.01,.01,true);Save("default.SLDPRT");Step("default.STEP");sw.CloseDoc(m.GetTitle());
  // part, body, feature and face
  New(8);Box(0,0,.02,.02,.005,true);var boss=Box(.005,.005,.01,.01,.01,true);Box(.03,0,.01,.02,.005,false);Box(.05,0,.01,.02,.005,false);
  m.MaterialPropertyValues=C(0,255,0);
  boss.SetMaterialPropertyValues2(C(255,128,0),1,null);
  var bodies=((object[])((PartDoc)m).GetBodies2(0,false)).Cast<Body2>().OrderBy(b=>((double[])b.GetBodyBox())[0]).ToArray();
  bodies[1].MaterialPropertyValues2=C(128,0,128);bodies[2].MaterialPropertyValues2=C(0,128,128);
  Top(bodies[2]).MaterialPropertyValues=C(255,0,0);Top(bodies[0]).MaterialPropertyValues=C(255,255,0);
  Save("painted.SLDPRT");Step("painted.STEP");sw.CloseDoc(m.GetTitle());}
 static void Assemblies(){Open("plain.SLDPRT","default.SLDPRT","painted.SLDPRT");
  New(9);Add("plain.SLDPRT",0,0);Paint(Add("plain.SLDPRT",0,.02),C(255,0,255));Add("painted.SLDPRT",0,.04);Paint(Add("painted.SLDPRT",0,.07),C(64,64,64));Save("inner.SLDASM");Step("inner.STEP");
  New(9);Add("inner.SLDASM",0,0);Paint(Add("inner.SLDASM",.1,0),C(200,150,100));Paint(Add("default.SLDPRT",-.02,0),C(10,20,30));Add("default.SLDPRT",-.04,0);Save("outer.SLDASM");Step("outer.STEP");
  sw.CloseAllDocuments(true);}
 [STAThread] static void Main(){o=new StreamWriter(R+"out.txt");Process own=null;bool? inference=null,appearances=null;int protocol=0;
  try{own=Process.Start(@"C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS 2025\SOLIDWORKS\SLDWORKS.exe");File.WriteAllText(R+"pid.txt",own.Id.ToString());
   for(int i=0;i<90&&sw==null&&!own.HasExited;i++){Thread.Sleep(2000);sw=(SldWorks)Running("SolidWorks_PID_"+own.Id);}
   if(sw==null)throw new Exception("no own SolidWorks process");
   for(int i=0;i<60&&!sw.StartupProcessCompleted;i++)Thread.Sleep(1000);
   if(sw.GetProcessID()!=own.Id)throw new Exception("foreign process");
   inference=sw.GetUserPreferenceToggle(97);sw.SetUserPreferenceToggle(97,false);
   // STEP AP214 with appearances
   protocol=sw.GetUserPreferenceIntegerValue(75);appearances=sw.GetUserPreferenceToggle(787);L("before "+protocol+" "+appearances);
   sw.SetUserPreferenceIntegerValue(75,214);sw.SetUserPreferenceToggle(787,true);L("revision "+sw.RevisionNumber());
   Parts();Assemblies();
  }catch(Exception x){L("fatal "+x);}
  try{if(sw!=null){if(appearances!=null){sw.SetUserPreferenceIntegerValue(75,protocol);sw.SetUserPreferenceToggle(787,appearances.Value);L("after "+sw.GetUserPreferenceIntegerValue(75)+" "+sw.GetUserPreferenceToggle(787));}if(inference!=null)sw.SetUserPreferenceToggle(97,inference.Value);sw.ExitApp();}}catch(Exception){}o.Close();File.WriteAllText(R+"done.txt","ok");}}
