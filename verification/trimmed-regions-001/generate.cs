// SPDX-License-Identifier: MIT
// Copyright (c) 2026 openswx contributors
// Creates the four parts of this folder with SolidWorks 2025. Build with csc and
// SolidWorks.Interop.sldworks.dll; the output folder must exist.
using System; using System.IO; using System.Linq; using System.Collections.Generic; using System.Diagnostics; using System.Globalization;
using SolidWorks.Interop.sldworks;
class P{
 static string R=@"C:\work\scratchpad\trimmed-regions\"; static SldWorks sw; static ModelDoc2 m; static List<string> planes; static StreamWriter o;
 static string N(double d){return d.ToString("R",CultureInfo.InvariantCulture);}
 static void New(){m=(ModelDoc2)sw.NewDocument(sw.GetUserPreferenceStringValue(8),0,0,0);planes=new List<string>();for(var f=(Feature)m.FirstFeature();f!=null;f=(Feature)f.GetNextFeature())if(f.GetTypeName2()=="RefPlane")planes.Add(f.Name);sw.SetUserPreferenceToggle(97,false);m.SketchManager.AddToDB=true;}
 static void Sk(int p){m.ClearSelection2(true);if(!m.Extension.SelectByID2(planes[p],"PLANE",0,0,0,false,0,null,0))throw new Exception("plane");m.SketchManager.InsertSketch(true);}
 static void Circle(double x,double y,double r){if(m.SketchManager.CreateCircleByRadius(x,y,0,r)==null)throw new Exception("circle");}
 static void Boss(double d,double draft){var f=m.FeatureManager.FeatureExtrusion2(true,false,false,0,0,d,0,draft>0,false,false,false,draft,0,false,false,false,false,true,true,true,0,0,false);if(f==null)throw new Exception("boss");m.SketchManager.AddToDB=true;}
 static void Cut(){var f=m.FeatureManager.FeatureCut4(false,false,false,1,1,.01,.01,false,false,false,false,0,0,false,false,false,false,false,true,true,true,true,false,0,0,false,false);if(f==null)throw new Exception("cut");}
 static void Save(string n){m.ForceRebuild3(false);m.ViewZoomtofit2();var bs=(object[])((PartDoc)m).GetBodies2(0,false);if(bs.Length!=1)throw new Exception("bodies "+bs.Length);var b=(Body2)bs[0];var p=(double[])b.GetMassProperties(1);
  var kinds=((object[])b.GetFaces()).Cast<Face2>().Select(f=>{var s=(Surface)f.GetSurface();return s.IsPlane()?"plane":s.IsCylinder()?"cylinder":s.IsCone()?"cone":s.IsSphere()?"sphere":s.IsTorus()?"torus":"other";}).GroupBy(x=>x).OrderBy(x=>x.Key).Select(g=>"\""+g.Key+"\":"+g.Count());
  int a=m.SaveAs3(R+n+".SLDPRT",0,1),c=m.SaveAs3(R+n+".STEP",0,1);
  o.WriteLine("{\"name\":\""+n+"\",\"volume_m3\":"+N(p[3])+",\"area_m2\":"+N(p[4])+",\"edges\":"+b.GetEdgeCount()+",\"faces\":{"+string.Join(",",kinds)+"},\"save\":["+a+","+c+"]}");o.Flush();sw.CloseDoc(m.GetTitle());}
 static void Try(string n,Action a){try{New();a();Save(n);}catch(Exception x){o.WriteLine("{\"name\":\""+n+"\",\"error\":\""+x.Message.Replace("\"","'").Replace("\\","/")+"\"}");o.Flush();if(m!=null)sw.CloseDoc(m.GetTitle());}}
 [STAThread] static void Main(){o=new StreamWriter(R+"out.jsonl");
  if(Process.GetProcessesByName("SLDWORKS").Length>0){o.WriteLine("{\"fatal\":\"busy\"}");o.Close();File.WriteAllText(R+"done.txt","busy");return;}
  sw=(SldWorks)Activator.CreateInstance(Type.GetTypeFromProgID("SldWorks.Application"));sw.Visible=false;sw.UserControl=false;
  o.WriteLine("{\"revision\":\""+sw.RevisionNumber()+"\",\"step_ap\":"+sw.GetUserPreferenceIntegerValue(45)+"}");o.Flush();
  Try("bored-tube",()=>{Sk(0);Circle(0,0,.026);Circle(0,0,.015);Boss(.06,0);Sk(1);Circle(.006,-.03,.005);Cut();Sk(2);Circle(-.018,0,.004);Cut();});
  Try("bored-cone",()=>{Sk(0);Circle(0,0,.03);Boss(.04,12*Math.PI/180);Sk(1);Circle(.004,-.018,.006);Cut();});
  Try("rounded-block",()=>{Sk(0);if(m.SketchManager.CreateCornerRectangle(-.02,-.0125,0,.02,.0125,0)==null)throw new Exception("rect");Boss(.015,0);
   m.ClearSelection2(true);var b=(Body2)((object[])((PartDoc)m).GetBodies2(0,false))[0];foreach(Entity e in (object[])b.GetEdges())e.Select4(true,null);
   if(m.FeatureManager.FeatureFillet(195,.003,0,0,null,null,null)==null)throw new Exception("fillet");});
  Try("scalloped-plate",()=>{Sk(0);double a=.03,h=.05,s=.01;var q=m.SketchManager;
   q.CreateArc(0,-a-h,0,-a,-a,0,a,-a,0,-1);q.CreateArc(a+h,0,0,a,-a,0,a,a,0,-1);q.CreateArc(0,a+h,0,a,a,0,-a,a,0,-1);q.CreateArc(-a-h,0,0,-a,a,0,-a,-a,0,-1);
   q.CreateLine(-s,-.004,0,s,-.004,0);q.CreateArc(s,0,0,s,-.004,0,s,.004,0,1);q.CreateLine(s,.004,0,-s,.004,0);q.CreateArc(-s,0,0,-s,.004,0,-s,-.004,0,1);Boss(.008,0);});
  try{sw.ExitApp();}catch(Exception){}o.Close();File.WriteAllText(R+"done.txt","ok");}}
