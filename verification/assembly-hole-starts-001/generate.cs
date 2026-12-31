// SPDX-License-Identifier: MIT
// Copyright (c) 2026 openswx contributors
// Creates the files of this folder in a running SolidWorks 2025.
// Build with csc and SolidWorks.Interop.sldworks.dll. The folder must exist and
// have the file use.txt with the number of the process.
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

  const string Folder = @"C:\work\scratchpad\openswx-afaces\";
  const int PartTemplate = 8, AssemblyTemplate = 9, InferenceToggle = 97;
  const int LinearPattern = 108, CircularPattern = 109, MirrorComponent = 116;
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
  static string Names(object components) { var a = components as object[]; return a == null ? "null" : A(a.Select(Name)); }
  static string Ints(object value) { var a = value as int[]; return a == null ? "[]" : A(a.Select(i => i.ToString())); }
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

  static Component2 Place(string file, double x, double y, double z, double[] turn = null) {
    var assembly = (AssemblyDoc)model;
    var component = (Component2)assembly.AddComponent5(Folder + file, 0, "", false, "", 0, 0, 0);
    if (component == null) throw new Exception("place " + file);
    model.ClearSelection2(true); component.Select4(false, null, false); assembly.UnfixComponent();
    var r = turn ?? new double[] {1, 0, 0, 0, 1, 0, 0, 0, 1};
    component.Transform2 = (MathTransform)((MathUtility)app.GetMathUtility()).CreateTransform(r.Concat(new[] {x, y, z, 1, 0, 0, 0}).ToArray());
    return component;
  }

  static readonly string[] Letters = {"a", "b", "c", "d"};
  static Component2[] plates;

  static void Parts() {
    New(PartTemplate); Sketch(0); model.SketchManager.CreateCornerRectangle(0, 0, 0, .04, .04, 0); Boss(.01); Save("plate.SLDPRT"); Close();
    New(AssemblyTemplate); app.OpenDoc6(Folder + "plate.SLDPRT", 1, 1, "", ref dummy, ref dummy2); Place("plate.SLDPRT", 0, 0, 0); Place("plate.SLDPRT", 0, .05, 0); Save("pair.SLDASM"); Close();
  }
  static string Title() { return Path.GetFileNameWithoutExtension(model.GetTitle()); }
  static int dummy, dummy2, mark = 128;

  // Plates at x = 0, 50, 100 and 150 mm.
  static void Assembly(string name, Action build) {
    try {
      app.OpenDoc6(Folder + "plate.SLDPRT", 1, 1, "", ref dummy, ref dummy2);
      app.OpenDoc6(Folder + "pair.SLDASM", 2, 1, "", ref dummy, ref dummy2);
      New(AssemblyTemplate);
      plates = Letters.Select((x, i) => Place("plate.SLDPRT", .05 * i, 0, 0)).ToArray();
      model.ForceRebuild3(false);
      build();
      model.ForceRebuild3(false);
      Truth(name);
      Save(name + ".SLDASM");
    } catch (Exception x) { Log(name + " failed: " + x); }
    app.CloseDoc(model.GetTitle());
    app.CloseDoc("pair.SLDASM"); app.CloseDoc("plate.SLDPRT");
  }
  static void Truth(string name) {
    for (var f = (Feature)model.FirstFeature(); f != null; f = (Feature)f.GetNextFeature()) {
      dynamic data = null; try { data = f.GetDefinition(); } catch (Exception) { }
      if (data is IExtrudeFeatureData2 || data is IWizardHoleFeatureData2 || data is ILinearPatternFeatureData || data is ISketchPatternFeatureData || data is IMirrorPatternFeatureData) {
        string text = f.Name + " id " + f.GetID() + " error " + f.GetErrorCode();
        try { text += " scope " + data.AssemblyFeatureScope + " auto " + data.AutoSelectComponents + " propagate " + data.PropagateFeatureToParts; } catch (Exception) { text += " no scope options"; }
        try { text += " featurescope " + data.FeatureScope + " autoselect " + data.AutoSelect + " bodies " + data.GetFeatureScopeBodiesCount(); } catch (Exception) { }
        try { var a = ((AssemblyDoc)model).GetFeatureScope(f) as object[]; text += " GET " + (a == null ? "null" : string.Join(",", a.Select(c => ((Component2)c).Name2 + "#" + ((Component2)c).GetID()))); } catch (Exception x) { text += " GET " + x.Message; }
        truth.WriteLine(name + "\t" + text);
      }
    }
    foreach (Component2 c in (object[])((AssemblyDoc)model).GetComponents(false)) {
      object info; var bodies = c.GetBodies3(0, out info) as object[];
      if (bodies == null) continue;
      truth.WriteLine(name + "\tcomponent " + c.Name2 + " id " + c.GetID() + " faces " + string.Join(",", bodies.Select(b => ((Body2)b).GetFaceCount().ToString())));
    }
    truth.Flush();
  }
  // Holes at the centres of the plates with these numbers.
  static void Holes(string name, double y, params int[] at) {
    Sketch(0);
    foreach (int i in at) model.SketchManager.CreateCircleByRadius(.05 * i + .02, y, 0, .003);
    EndSketch(name + "-sketch");
  }
  static Feature Cut(string name, bool scope, bool auto, bool propagate, int[] selected, params int[] at) { return CutAt(name, .02, scope, auto, propagate, selected, at); }
  static Feature CutAt(string name, double y, bool scope, bool auto, bool propagate, int[] selected, params int[] at) {
    Holes(name, y, at);
    model.ClearSelection2(true);
    ((Feature)Find("ProfileFeature")).Select2(false, 0);
    if (selected != null) foreach (int i in selected) {
      var data = ((SelectionMgr)model.SelectionManager).CreateSelectData(); data.Mark = mark;
      if (!plates[i].Select4(true, data, false)) Log("not selected");
    }
    var f = (Feature)model.FeatureManager.FeatureCut4(false, false, false, 1, 1, .02, .02, false, false, false, false, 0, 0, false, false, false, false, false, scope, auto, scope, auto, propagate, 0, 0, false, false);
    if (f == null) throw new Exception("cut " + name);
    f.Name = name;
    return f;
  }

  static Component2 Again(int i) { return plates[i]; }
  static void Move(int i, double x, double y) {
    plates[i].Transform2 = (MathTransform)((MathUtility)app.GetMathUtility()).CreateTransform(new double[] {1, 0, 0, 0, 1, 0, 0, 0, 1, x, y, 0, 1, 0, 0, 0});
  }
  static void Rebuild() { model.ForceRebuild3(false); }
  static int Kind(string name) { return (int)Enum.Parse(typeof(SolidWorks.Interop.swconst.swWzdHoleStandardFastenerTypes_e), name); }
  // A pocket of 3 mm from below.
  static void Pocket(string name, double x, double y) {
    Sketch(0);
    model.SketchManager.CreateCornerRectangle(x, y, 0, x + .015, y + .015, 0);
    EndSketch(name + "-sketch");
    model.ClearSelection2(true);
    Find("ProfileFeature").Select2(false, 0);
    var cut = (Feature)model.FeatureManager.FeatureCut4(true, false, true, 0, 0, .003, .003, false, false, false, false, 0, 0, false, false, false, false, false, true, true, true, true, false, 0, 0, false, false);
    if (cut == null) throw new Exception("cut " + name);
    cut.Name = name;
  }
  // A hole in the first face that a ray from above or below hits.
  static void Hole(string name, double x, double y, bool above) {
    model.ClearSelection2(true);
    if (!model.Extension.SelectByRay(x, y, above ? .1 : -.1, 0, 0, above ? -1 : 1, .0001, 2, false, 0, 0)) throw new Exception("face " + name);
    var hole = (Feature)model.FeatureManager.HoleWizard5(2, (int)SolidWorks.Interop.swconst.swWzdHoleStandards_e.swStandardISO, Kind("swStandardISODrillSizes"), "\u00D86.0", 0, .0061, .004, -1, 1, 2.05948851735331, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, "", false, true, true, true, true, false);
    if (hole == null) { Log("no hole " + name); return; }
    hole.Name = name;
  }
  static void StartTruth(string file) {
    for (var f = (Feature)model.FirstFeature(); f != null; f = (Feature)f.GetNextFeature()) {
      if (f.GetTypeName2() == "Cut" || f.GetTypeName2() == "ICE") Log(file + " cut " + f.Name + " " + f.GetID());
      if (f.GetTypeName2() != "HoleWzd") continue;
      string text = "S {\"file\": \"" + file + "\", \"id\": " + f.GetID() + ", \"name\": \"" + f.Name + "\"";
      for (var s = (Feature)f.GetFirstSubFeature(); s != null; s = (Feature)s.GetNextSubFeature()) {
        var sketch = s.GetSpecificFeature2() as Sketch;
        if (sketch == null) continue;
        int kind = 0;
        object on = sketch.GetReferenceEntity(ref kind);
        var face = on as Face2;
        if (face == null) continue;
        var maker = (Feature)face.GetFeature();
        var component = (Component2)((Entity)face).GetComponent();
        text += ", \"sketch\": " + s.GetID() + ", \"feature\": " + Q(maker == null ? null : maker.Name) + ", \"feature_id\": " + (maker == null ? -1 : maker.GetID()) + ", \"feature_type\": " + Q(maker == null ? null : maker.GetTypeName2()) + ", \"component\": " + Q(component == null ? null : component.Name2);
        break;
      }
      truth.WriteLine(text + "}");
    }
  }
  static void Run() {
    Assembly("start-faces", () => {
      Place("pair.SLDASM", 0, .1, 0); model.ForceRebuild3(false);
      Pocket("pocket", .005, .005); model.ForceRebuild3(false);
      Hole("on-part", .06, .01, true);
      Hole("on-pocket", .0125, .0125, false);
      Hole("on-nested", .02, .17, true);
      model.ForceRebuild3(false); StartTruth("start-faces");
    });
    // Loose sketches shift the numbers of the part, so that its boss has that of
    // the cut in the assembly.
    New(PartTemplate);
    for (int i = 0; i < 3; ++i) { Sketch(0); model.SketchManager.CreateLine(0, -.05, 0, .01, -.05, 0); EndSketch("loose-" + i); }
    Sketch(0); model.SketchManager.CreateCornerRectangle(0, 0, 0, .04, .04, 0); Boss(.01);
    for (var f = (Feature)model.FirstFeature(); f != null; f = (Feature)f.GetNextFeature()) if (f.GetTypeName2() == "Extrusion") Log("boss " + f.GetID());
    Save("shifted.SLDPRT");
    Assembly("same-number", () => {
      Place("shifted.SLDPRT", 0, .1, 0); model.ForceRebuild3(false);
      Pocket("pocket", .005, .105); model.ForceRebuild3(false);
      Hole("on-boss", .03, .13, true);
      Hole("on-pocket", .0125, .1125, false);
      Hole("on-other-boss", .13, .03, true);
      model.ForceRebuild3(false); StartTruth("same-number");
    });
    app.CloseDoc("shifted.SLDPRT");
  }

  [STAThread]
  static void Main() {
    log = new StreamWriter(Folder + "out.txt"); truth = new StreamWriter(Folder + "truth.txt");
    bool? inference = null;
    try {
      app = (SldWorks)Running("SolidWorks_PID_" + File.ReadAllText(Folder + "use.txt").Trim());
      if (app == null) throw new Exception("SolidWorks not found");
      Log("revision " + app.RevisionNumber() + " open documents " + app.GetDocumentCount());
      if (app.GetDocumentCount() != 0) throw new Exception("the user has open documents");
      inference = app.GetUserPreferenceToggle(InferenceToggle); app.SetUserPreferenceToggle(InferenceToggle, false);
      Parts(); Run();
      Log("open documents " + app.GetDocumentCount());
    } catch (Exception x) { Log("fatal " + x); }
    try { if (inference != null) app.SetUserPreferenceToggle(InferenceToggle, inference.Value); } catch (Exception) { }
    log.Close(); truth.Close(); File.WriteAllText(Folder + "done.txt", "ok");
  }
}
