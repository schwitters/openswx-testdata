// SPDX-License-Identifier: MIT
// Copyright (c) 2026 openswx contributors
// Creates the files of this folder in a SolidWorks 2025 process of its own.
// Build with csc and SolidWorks.Interop.sldworks.dll; the folder must exist.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Threading;
using SolidWorks.Interop.sldworks;

class Generator {
  [DllImport("ole32.dll")]
  static extern int CreateBindCtx(int reserved, out IBindCtx context);

  const string Folder = @"C:\work\scratchpad\openswx-asm\";
  const int PartTemplate = 8, AssemblyTemplate = 9, InferenceToggle = 97;
  static SldWorks app;
  static ModelDoc2 model;
  static StreamWriter log, truth;
  static HashSet<string> only;

  static object Running(string name) {
    IBindCtx context;
    CreateBindCtx(0, out context);
    IRunningObjectTable table;
    context.GetRunningObjectTable(out table);
    IEnumMoniker all;
    table.EnumRunning(out all);
    var one = new IMoniker[1];
    while (all.Next(1, one, IntPtr.Zero) == 0) {
      string found;
      one[0].GetDisplayName(context, null, out found);
      if (found != name) continue;
      object result;
      table.GetObject(one[0], out result);
      return result;
    }
    return null;
  }
  static void Log(string text) { log.WriteLine(text); log.Flush(); }
  static string N(double value) { return value.ToString("R", CultureInfo.InvariantCulture); }
  static string Q(string text) { return text == null ? "null" : "\"" + text.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\""; }
  static string A(IEnumerable<string> values) { return "[" + string.Join(",", values) + "]"; }
  static string D(object value) { var d = value as double[]; return d == null ? "null" : A(d.Select(N)); }
  static string B(bool value) { return value ? "true" : "false"; }
  static string Name(object component) { var c = component as Component2; var f = component as Feature; return c != null ? Q(c.Name2) : f != null ? Q(f.Name) : "null"; }
  static string Get(Func<string> read) { try { return read(); } catch (Exception) { return "\"error\""; } }

  static void New(int template) { model = (ModelDoc2)app.NewDocument(app.GetUserPreferenceStringValue(template), 0, 0, 0); }
  static List<string> Planes() {
    var names = new List<string>();
    for (var f = (Feature)model.FirstFeature(); f != null; f = (Feature)f.GetNextFeature())
      if (f.GetTypeName2() == "RefPlane") names.Add(f.Name);
    return names;
  }
  static Feature Find(string type) {
    Feature found = null;
    for (var f = (Feature)model.FirstFeature(); f != null; f = (Feature)f.GetNextFeature())
      if (f.GetTypeName2() == type) found = f;
    return found;
  }
  static void Plane(string name, bool append = false, int mark = 0) {
    if (!model.Extension.SelectByID2(name, "PLANE", 0, 0, 0, append, mark, null, 0)) throw new Exception("plane " + name);
  }
  static void Sketch(int plane) {
    model.ClearSelection2(true);
    Plane(Planes()[plane]);
    model.SketchManager.InsertSketch(true);
    model.SketchManager.AddToDB = true;
  }
  static void EndSketch(string name) {
    model.SketchManager.AddToDB = false;
    model.SketchManager.InsertSketch(true);
    Find("ProfileFeature").Name = name;
  }
  static void Boss(double depth) {
    model.SketchManager.AddToDB = false;
    if (model.FeatureManager.FeatureExtrusion2(true, false, false, 0, 0, depth, 0, false, false, false, false, 0, 0, false, false, false, false, true, true, true, 0, 0, false) == null) throw new Exception("boss");
  }
  static void Save(string file) {
    model.ForceRebuild3(false);
    int e = 0, w = 0;
    if (!model.Extension.SaveAs(Folder + file, 0, 1, null, ref e, ref w)) throw new Exception("save " + file + " " + e);
    Log("saved " + file);
  }
  static void Close() { app.CloseDoc(model.GetTitle()); }

  // An axis, a plane, a coordinate system, a point and a sketch.
  static void Marks() {
    var planes = Planes();
    model.ClearSelection2(true); Plane(planes[0]); Plane(planes[1], true); model.InsertAxis2(true); Find("RefAxis").Name = "axis";
    model.ClearSelection2(true); Plane(planes[0], false, 0);
    ((Feature)model.FeatureManager.InsertRefPlane(8, .07, 0, 0, 0, 0)).Name = "plane";
    Sketch(0);
    model.SketchManager.CreatePoint(.01, .012, 0);
    model.SketchManager.CreateLine(.02, .001, 0, .03, .011, 0);
    EndSketch("marks");
    model.ClearSelection2(true);
    if (!model.Extension.SelectByID2("Point1@marks", "EXTSKETCHPOINT", 0, 0, 0, false, 1, null, 0)) Log("no sketch point");
    var system = model.FeatureManager.InsertCoordinateSystem(false, false, false);
    if (system == null) Log("no coordinate system"); else system.Name = "system";
    model.ClearSelection2(true);
    model.Extension.SelectByID2("Line1@marks", "EXTSKETCHSEGMENT", 0, 0, 0, false, 0, null, 0);
    model.FeatureManager.InsertReferencePoint(2, 0, .004, 1);
    var point = Find("RefPoint"); if (point == null) Log("no reference point"); else point.Name = "point";
  }
  static void Parts() {
    New(PartTemplate); Sketch(0); model.SketchManager.CreateCornerRectangle(0, 0, 0, .04, .03, 0); model.SketchManager.CreateCircleByRadius(.03, .02, 0, .004); Boss(.02); Marks(); Save("block.SLDPRT"); Close();
    New(PartTemplate); Sketch(0); model.SketchManager.CreateCircleByRadius(0, 0, 0, .004); Boss(.015); Save("pin.SLDPRT"); Close();
    OpenParts(); New(AssemblyTemplate); Place("block.SLDPRT", .01, .02, .03); Place("pin.SLDPRT", 0, 0, 0); Marks(); Save("unit.SLDASM"); Close();
  }

  static Component2 Place(string file, double x, double y, double z, double[] turn = null) {
    var assembly = (AssemblyDoc)model;
    var component = (Component2)assembly.AddComponent5(Folder + file, 0, "", false, "", 0, 0, 0);
    if (component == null) throw new Exception("place " + file);
    model.ClearSelection2(true); component.Select4(false, null, false); assembly.UnfixComponent();
    var r = turn ?? new double[] {1, 0, 0, 0, 1, 0, 0, 0, 1};
    component.Transform2 = (MathTransform)((MathUtility)app.GetMathUtility()).CreateTransform(r.Concat(new[] {x, y, z, 1, 0, 0, 0}).ToArray());
    return component;
  }
  static string Title() { return Path.GetFileNameWithoutExtension(model.GetTitle()); }
  static bool Pick(string path, string type, int mark, bool append = true, double x = 0, double y = 0, double z = 0) {
    var ok = model.Extension.SelectByID2(path, type, x, y, z, append, mark, null, 0);
    if (!ok) Log("not selected: " + path);
    return ok;
  }
  static Face2 FaceOf(Component2 component, int axis, double sign) {
    object info;
    foreach (Body2 body in (object[])component.GetBodies3(0, out info))
      foreach (Face2 face in (object[])body.GetFaces()) {
        var surface = (Surface)face.GetSurface();
        if (axis < 0) { if (surface.IsCylinder()) return face; continue; }
        if (surface.IsPlane() && ((double[])face.Normal)[axis] * sign > .99) return face;
      }
    throw new Exception("face");
  }
  static Edge EdgeOf(Component2 component, int axis) {
    object info;
    foreach (Body2 body in (object[])component.GetBodies3(0, out info))
      foreach (Edge edge in (object[])body.GetEdges()) {
        var curve = (Curve)edge.GetCurve();
        if (curve.IsLine() && Math.Abs(((double[])curve.LineParams)[3 + axis]) > .99) return edge;
      }
    throw new Exception("edge");
  }
  static void PickEntity(object entity, int mark, bool append = true) {
    var data = ((SelectionMgr)model.SelectionManager).CreateSelectData(); data.Mark = mark;
    if (!((Entity)entity).Select4(append, data)) Log("entity not selected");
  }

  static string ReferenceName(object entity) {
    var feature = entity as Feature;
    if (feature != null) return Q(feature.Name);
    if (entity == null) return "null";
    foreach (var pair in new Dictionary<string, Func<bool>> {{"face", () => entity is Face2}, {"edge", () => entity is Edge}, {"vertex", () => entity is Vertex}, {"sketch point", () => entity is SketchPoint}, {"sketch segment", () => entity is SketchSegment}, {"axis", () => entity is RefAxis}, {"plane", () => entity is RefPlane}, {"component", () => entity is Component2}, {"point", () => entity is RefPoint}})
      if (pair.Value()) return Q("<" + pair.Key + ">");
    return "\"<other>\"";
  }
  static void Dump(string file) {
    foreach (var root in new[] {model.FirstFeature()})
      for (var f = (Feature)root; f != null; f = (Feature)f.GetNextFeature()) {
        var type = f.GetTypeName2();
        if (type == "MateGroup")
          for (var m = (Feature)f.GetFirstSubFeature(); m != null; m = (Feature)m.GetNextSubFeature()) {
            var mate = m.GetSpecificFeature2() as Mate2;
            if (mate == null) continue;
            var sides = new List<string>();
            for (int i = 0; i < mate.GetMateEntityCount(); ++i) {
              var e = (MateEntity2)mate.MateEntity(i);
              if (e == null) { sides.Add("null"); continue; }
              sides.Add("{\"component\":" + Name(e.ReferenceComponent) + ",\"type\":" + e.ReferenceType2 + ",\"select_type\":" + e.ReferenceType + ",\"reference\":" + Get(() => ReferenceName(e.Reference)) + ",\"params\":" + D(e.EntityParams) + "}");
            }
            truth.WriteLine("{\"file\":" + Q(file) + ",\"record\":\"mate\",\"name\":" + Q(m.Name) + ",\"id\":" + m.GetID() + ",\"type\":" + Q(m.GetTypeName2()) + ",\"error\":" + m.GetErrorCode() + ",\"sides\":" + A(sides) + "}");
          }
      }
    truth.Flush();
  }
  static void OpenParts() {
    foreach (var part in new[] {"block.SLDPRT", "pin.SLDPRT", "unit.SLDASM"}) { int e = 0, w = 0; if (File.Exists(Folder + part)) app.OpenDoc6(Folder + part, part.EndsWith("PRT") ? 1 : 2, 1, "", ref e, ref w); }
  }
  static void Assembly(string name, Action build) {
    if (only != null && !only.Contains(name)) return;
    try {
      OpenParts();
      New(AssemblyTemplate);
      Save(name + ".SLDASM");
      build();
      Save(name + ".SLDASM");
      Dump(name);
    } catch (Exception x) { Log("error " + name + " " + x.Message); }
    app.CloseAllDocuments(true);
  }

  static void Mate(string name, int type, Action first, Action second, int align = 2) {
    model.ClearSelection2(true);
    first(); second();
    int error;
    var mate = (object)((AssemblyDoc)model).AddMate5(type, align, false, .02, .02, .02, 1, 1, .5, .5, .5, false, false, 0, out error);
    if (mate == null) { Log("mate " + name + " failed " + error); return; }
    ((Feature)mate).Name = name; Log("mate " + name + " " + error);
  }
  static void Mates() {
    int slot = 0;
    Func<Component2> block = () => { ++slot; return Place("block.SLDPRT", .1 * slot, .05 * (slot % 3), .03); };
    Func<Component2, string, string, Action> of = (c, name, type) => () => Pick(name + "@" + c.Name2.Replace("/", "@" + Title() + "/") + "@" + (c.Name2.Contains("/") ? "unit" : Title()), type, 1);
    Func<string, string, Action> own = (name, type) => () => Pick(name, type, 1);
    var kinds = new[] {
      new[] {"plane", "PLANE", "plane"}, new[] {"axis", "AXIS", "axis"}, new[] {"system", "COORDSYS", "system"}, new[] {"point", "DATUMPOINT", "point"},
      new[] {"Point1@marks", "EXTSKETCHPOINT", "sketch-point"}, new[] {"Line1@marks", "EXTSKETCHSEGMENT", "sketch-line"}, new[] {"Point1@Origin", "EXTSKETCHPOINT", "origin"}};
    Func<Component2, int, Action> kind = (c, i) => of(c, kinds[i][0], kinds[i][1]);
    Assembly("mates-components", () => {
      var a = block();
      for (int i = 0; i < kinds.Length; ++i) { int k = i; var b = block(); Mate(kinds[k][2] + "--" + kinds[k][2], k == 2 ? 20 : 0, kind(a, k), kind(b, k)); }
      var c = block(); Mate("face--plane", 0, () => PickEntity(FaceOf(a, 2, 1), 1), kind(c, 0));
      c = block(); Mate("plane--face", 0, kind(a, 0), () => PickEntity(FaceOf(c, 2, 1), 1));
      c = block(); Mate("hole--axis", 1, () => PickEntity(FaceOf(a, -1, 0), 1), kind(c, 1));
      c = block(); Mate("edge--axis", 0, () => PickEntity(EdgeOf(a, 0), 1), kind(c, 1));
      c = block(); Mate("point--plane", 0, kind(a, 3), kind(c, 0));
      c = block(); Mate("origin--plane", 0, kind(a, 6), kind(c, 0));
      c = block(); Mate("vertex--origin", 0, () => PickEntity(EdgeOf(a, 0).GetStartVertex(), 1), kind(c, 6));
      c = block(); Mate("plane--plane-distance", 5, kind(a, 0), kind(c, 0));
      c = block(); Mate("plane--plane-angle", 6, kind(a, 0), kind(c, 0));
      c = block(); Mate("plane--plane-parallel", 3, kind(a, 0), kind(c, 0));
    });
    Assembly("mates-own", () => {
      slot = 0; Marks();
      for (int i = 0; i < kinds.Length; ++i) { int k = i; var b = block(); Mate(kinds[k][2] + "--own", k == 2 ? 20 : 0, kind(b, k), own(kinds[k][0], kinds[k][1])); }
      for (int i = 0; i < kinds.Length; ++i) { int k = i; if (k == 2) continue; var b = block(); Mate("own--" + kinds[k][2], 0, own(kinds[k][0], kinds[k][1]), kind(b, k)); }
      var c = block(); Mate("face--own-plane", 0, () => PickEntity(FaceOf(c, 2, 1), 1), own("plane", "PLANE"));
      c = block(); Mate("own-origin--system", 20, own("Point1@Origin", "EXTSKETCHPOINT"), kind(c, 2));
      c = block(); Mate("own-origin--origin", 20, own("Point1@Origin", "EXTSKETCHPOINT"), kind(c, 6));
      c = block(); Mate("own-plane--point", 0, own("plane", "PLANE"), kind(c, 3));
      c = block(); Mate("own-plane--distance", 5, own("plane", "PLANE"), kind(c, 0));
    });
    Assembly("mates-nested", () => {
      slot = 0; var u = Place("unit.SLDASM", 0, .5, 0); var inner = ((object[])u.GetChildren()).Cast<Component2>().First(x => x.Name2.Contains("block"));
      for (int i = 0; i < kinds.Length; ++i) { int k = i; var b = block(); Mate(kinds[k][2] + "--unit", k == 2 ? 20 : 0, kind(b, k), kind(u, k)); }
      for (int i = 0; i < kinds.Length; ++i) { int k = i; var b = block(); Mate(kinds[k][2] + "--inner", k == 2 ? 20 : 0, kind(b, k), kind(inner, k)); }
    });
  }

  [STAThread]
  static void Main() {
    if (File.Exists(Folder + "only.txt")) only = new HashSet<string>(File.ReadAllLines(Folder + "only.txt").Where(x => x != ""));
    log = new StreamWriter(Folder + "out.txt"); truth = new StreamWriter(Folder + "truth.jsonl");
    Process own = null; bool? inference = null;
    try {
      own = Process.Start(@"C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS 2025\SOLIDWORKS\SLDWORKS.exe");
      File.WriteAllText(Folder + "pid.txt", own.Id.ToString());
      for (int i = 0; i < 45 && app == null && !own.HasExited; ++i) { Thread.Sleep(2000); app = (SldWorks)Running("SolidWorks_PID_" + own.Id); }
      if (app == null) throw new Exception("no own SolidWorks process");
      for (int i = 0; i < 60 && !app.StartupProcessCompleted; ++i) Thread.Sleep(1000);
      if (app.GetProcessID() != own.Id) throw new Exception("foreign process");
      inference = app.GetUserPreferenceToggle(InferenceToggle); app.SetUserPreferenceToggle(InferenceToggle, false);
      Log("revision " + app.RevisionNumber());
      if (!File.Exists(Folder + "unit.SLDASM")) Parts();
      Mates();
    } catch (Exception x) { Log("fatal " + x); }
    try { if (app != null) { if (inference != null) app.SetUserPreferenceToggle(InferenceToggle, inference.Value); app.ExitApp(); } } catch (Exception) { }
    log.Close(); truth.Close(); File.WriteAllText(Folder + "done.txt", "ok");
  }
}
