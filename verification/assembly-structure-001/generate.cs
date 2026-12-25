// SPDX-License-Identifier: MIT
// Copyright (c) 2026 openswx contributors
// Creates the files of this folder with SolidWorks 2025. Build with csc and
// SolidWorks.Interop.sldworks.dll; the output folder must exist.
using System; using System.IO; using System.Text; using System.Linq; using System.Collections.Generic; using System.Diagnostics; using System.Globalization;
using SolidWorks.Interop.sldworks;
class P{
 static string R=@"C:\work\scratchpad\assembly-structure\"; static SldWorks sw;
 static string N(double d){return d.ToString("R",CultureInfo.InvariantCulture);}
 static string Q(string s){var b=new StringBuilder("\"");foreach(char c in s??""){if(c=='"'||c=='\\')b.Append('\\').Append(c);else if(c<32||c>126)b.Append("\\u").Append(((int)c).ToString("x4"));else b.Append(c);}return b.Append('"').ToString();}
 static void W(string s){File.AppendAllText(R+"out.jsonl",s+"\n",new UTF8Encoding(false));}
 static SldWorks Start(){var s=(SldWorks)Activator.CreateInstance(Type.GetTypeFromProgID("SldWorks.Application"));s.Visible=false;s.UserControl=false;s.SetUserPreferenceToggle(97,false);return s;}
 static ModelDoc2 m; static List<string> planes;
 static void New(int template){m=(ModelDoc2)sw.NewDocument(sw.GetUserPreferenceStringValue(template),0,0,0);planes=new List<string>();for(var f=(Feature)m.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())if(f.GetTypeName2()=="RefPlane")planes.Add(f.Name);}
 static void Sk(int p){m.ClearSelection2(true);m.Extension.SelectByID2(planes[p],"PLANE",0,0,0,false,0,null,0);m.SketchManager.InsertSketch(true);m.SketchManager.AddToDB=true;}
 static void Boss(double d){if(m.FeatureManager.FeatureExtrusion2(true,false,false,0,0,d,0,false,false,false,false,0,0,false,false,false,false,true,true,true,0,0,false)==null)throw new Exception("boss");}
 static void Save(string n){m.ForceRebuild3(false);if(m.SaveAs3(R+@"syn\"+n,0,1)!=0)throw new Exception("save "+n);}
 static Component2 Add(ModelDoc2 a,string file,string cfg,double[] rows){var c=(Component2)((AssemblyDoc)a).AddComponent5(R+@"syn\"+file,0,"",cfg!=null,cfg??"",0,0,0);if(c==null)throw new Exception("add "+file);
  a.ClearSelection2(true);c.Select4(false,null,false);((AssemblyDoc)a).UnfixComponent();var u=(MathUtility)sw.GetMathUtility();c.Transform2=(MathTransform)u.CreateTransform(rows);return c;}
 static double[] T(double x,double y,double z,double deg,int axis){double c=Math.Cos(deg*Math.PI/180),s=Math.Sin(deg*Math.PI/180);var r=axis==2?new[]{c,s,0,-s,c,0,0,0,1}:axis==0?new[]{1,0,0,0,c,s,0,-s,c}:new[]{c,0,-s,0,1,0,s,0,c};return r.Concat(new[]{x,y,z,1.0,0,0,0}).ToArray();}
 static void Synthetic(){Directory.CreateDirectory(R+"syn");
  New(8);Sk(0);m.SketchManager.CreateCornerRectangle(0,0,0,.04,.02,0);Boss(.005);
  Sk(0);m.SketchManager.CreateCircleByRadius(.01,.01,0,.004);var cut=m.FeatureManager.FeatureCut4(false,false,false,1,1,.01,.01,false,false,false,false,0,0,false,false,false,false,false,true,true,true,true,false,0,0,false,false);if(cut==null)throw new Exception("cut");
  var first=((Configuration)m.GetActiveConfiguration()).Name;m.ConfigurationManager.AddConfiguration2("plain","","",0,"","",false);m.ShowConfiguration2("plain");m.ClearSelection2(true);cut.Select2(false,0);m.EditSuppress2();m.ForceRebuild3(false);m.ShowConfiguration2(first);Save("bracket.SLDPRT");sw.CloseDoc(m.GetTitle());
  New(8);Sk(0);m.SketchManager.CreateCircleByRadius(0,0,0,.004);Boss(.02);Save("Stift-Ø8 'lang'.SLDPRT");sw.CloseDoc(m.GetTitle());
  New(8);Sk(0);m.SketchManager.CreateCircleByRadius(0,0,0,.008);m.SketchManager.CreateCircleByRadius(0,0,0,.0045);Boss(.0015);Save("washer.SLDPRT");
  foreach(var f in new[]{"bracket.SLDPRT","Stift-Ø8 'lang'.SLDPRT"}){int e=0,w=0;sw.OpenDoc6(R+@"syn\"+f,1,1,"",ref e,ref w);}
  New(9);Add(m,"bracket.SLDPRT","plain",T(0,0,0,0,2));Add(m,"Stift-Ø8 'lang'.SLDPRT",null,T(.01,.01,-.0075,0,2));Add(m,"Stift-Ø8 'lang'.SLDPRT",null,T(.05,.01,.01,90,1));Save("unit.SLDASM");
  New(9);Add(m,"unit.SLDASM",null,T(0,0,0,0,2));Add(m,"unit.SLDASM",null,T(.1,.03,.02,35,0));Add(m,"bracket.SLDPRT",first,T(-.03,-.05,.01,90,2));
  var h=Add(m,"Stift-Ø8 'lang'.SLDPRT",null,T(.02,-.06,0,0,2));h.Visible=0;
  var x=Add(m,"Stift-Ø8 'lang'.SLDPRT",null,T(.04,-.06,0,0,2));m.ClearSelection2(true);x.Select4(false,null,false);m.EditSuppress2();
  var v=Add(m,"washer.SLDPRT",null,T(.01,.01,.013,0,2));int mv=v.MakeVirtual2(false)?1:0;Save("machine.SLDASM");
  var names=((object[])((AssemblyDoc)m).GetComponents(false)).Cast<Component2>().Select(c=>Q(c.Name2+"|"+c.ReferencedConfiguration+"|"+c.GetSuppression2()+"|"+c.Visible+"|"+(c.IsVirtual?1:0)));
  W("{\"syn\":[\"virtual "+mv+"\","+string.Join(",",names)+"]}");int s=m.SaveAs3(R+@"syn\machine.STEP",0,3);W("{\"synstep\":"+s+"}");sw.CloseAllDocuments(true);}
 static void Drilled(){
  New(9);var a=Add(m,"bracket.SLDPRT","plain",T(0,0,0,0,2));var b=Add(m,"bracket.SLDPRT","plain",T(0,0,.005,0,2));var c=Add(m,"bracket.SLDPRT","plain",T(.1,0,0,0,2));var u=Add(m,"unit.SLDASM",null,T(0,0,.01,0,2));Save("drilled.SLDASM");
  Sk(0);m.SketchManager.CreateCircleByRadius(.03,.01,0,.003);
  var f=m.FeatureManager.FeatureCut4(false,false,false,1,1,.01,.01,false,false,false,false,0,0,false,false,false,false,false,true,true,true,true,false,0,0,false,false);
  W("{\"cut\":"+(f!=null?1:0)+"}");Save("drilled.SLDASM");int s=m.SaveAs3(R+@"syn\drilled.STEP",0,3);W("{\"drilled\":"+s+"}");
  foreach(Component2 k in (object[])((AssemblyDoc)m).GetComponents(false)){object info;var bs=(object[])k.GetBodies3(0,out info);if(bs!=null)foreach(Body2 q in bs){var p=(double[])q.GetMassProperties(1);W("{\"comp\":"+Q(k.Name2)+",\"faces\":"+q.GetFaceCount()+",\"vol\":"+N(p[3]*1e9)+"}");}}
  sw.CloseAllDocuments(true);}
 static Feature Hole(double x,double y,double r){Sk(0);m.SketchManager.CreateCircleByRadius(x,y,0,r);var f=m.FeatureManager.FeatureCut4(false,false,false,1,1,.01,.01,false,false,false,false,0,0,false,false,false,false,false,true,true,true,true,false,0,0,false,false);if(f==null)throw new Exception("hole");return f;}
 static void Dump(string tag){foreach(Component2 k in (object[])((AssemblyDoc)m).GetComponents(false)){object info;var bs=(object[])k.GetBodies3(0,out info);if(bs!=null)foreach(Body2 q in bs){var p=(double[])q.GetMassProperties(1);W("{\"asm\":"+Q(tag)+",\"comp\":"+Q(k.Name2)+",\"faces\":"+q.GetFaceCount()+",\"vol\":"+N(p[3]*1e9)+"}");}}}
 static void Step(string n){W("{\"step\":"+Q(n)+",\"r\":"+m.SaveAs3(R+@"syn\"+n,0,3)+"}");}
 static void More(){
  New(8);Sk(0);m.SketchManager.CreateCornerRectangle(0,0,0,.02,.02,0);m.SketchManager.CreateCornerRectangle(.03,0,0,.05,.02,0);Boss(.005);Save("twin.SLDPRT");
  New(9);Add(m,"unit.SLDASM",null,T(0,0,0,0,2));Add(m,"unit.SLDASM",null,T(0,.03,0,0,2));Save("outer.SLDASM");
  // one body, then both bodies of a part with two bodies
  New(9);Add(m,"twin.SLDPRT",null,T(0,0,0,0,2));Add(m,"twin.SLDPRT",null,T(0,.03,0,0,2));Save("drilled-twin.SLDASM");
  Hole(.01,.01,.003);Hole(.01,.04,.003);Hole(.04,.04,.002);Save("drilled-twin.SLDASM");Step("drilled-twin.STEP");Dump("twin");
  // two levels
  New(9);Add(m,"outer.SLDASM",null,T(0,0,0,0,2));Add(m,"outer.SLDASM",null,T(.1,0,0,90,2));Add(m,"bracket.SLDPRT","plain",T(0,0,.03,0,2));Save("drilled-deep.SLDASM");
  var first=((Configuration)m.GetActiveConfiguration()).Name;var f=Hole(.03,.04,.003);var g=Hole(.03,.01,.002);
  m.ForceRebuild3(false);Dump("deep");Save("drilled-deep.SLDASM");Step("drilled-deep.STEP");
  sw.CloseAllDocuments(true);}
 static void Open(params string[] names){foreach(var f in names){int e=0,w=0;sw.OpenDoc6(R+@"syn\"+f,f.EndsWith("PRT")?1:2,1,"",ref e,ref w);}}
 [STAThread] static void Main(){if(Process.GetProcessesByName("SLDWORKS").Length>0)return;sw=Start();
  Synthetic();Open("bracket.SLDPRT","Stift-Ø8 'lang'.SLDPRT","unit.SLDASM");Drilled();
  Open("bracket.SLDPRT","Stift-Ø8 'lang'.SLDPRT","unit.SLDASM");More();sw.ExitApp();}}
