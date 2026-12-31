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
  static void PickComponent(Component2 component, int mark, bool append = true) {
    var data = ((SelectionMgr)model.SelectionManager).CreateSelectData(); data.Mark = mark;
    if (!component.Select4(append, data, false)) Log("component not selected");
  }

  static string ReferenceName(object entity) {
    var feature = entity as Feature;
    if (feature != null) return Q(feature.Name);
    if (entity == null) return "null";
    foreach (var pair in new Dictionary<string, Func<bool>> {{"face", () => entity is Face2}, {"edge", () => entity is Edge}, {"vertex", () => entity is Vertex}, {"sketch point", () => entity is SketchPoint}, {"sketch segment", () => entity is SketchSegment}, {"axis", () => entity is RefAxis}, {"plane", () => entity is RefPlane}, {"component", () => entity is Component2}, {"point", () => entity is RefPoint}})
      if (pair.Value()) return Q("<" + pair.Key + ">");
    return "\"<other>\"";
  }
  static string PatternText(Feature f) {
    var linear = f.GetDefinition() as LocalLinearPatternFeatureData;
    if (linear != null) {
      linear.AccessSelections(model, null);
      var s = "{\"kind\":\"linear\",\"seeds\":" + Get(() => Names(linear.SeedComponentArray)) + ",\"skipped\":" + Get(() => Ints(linear.SkippedItemArray)) + ",\"seed_only\":" + B(linear.D2PatternSeedOnly) + ",\"sync\":" + B(linear.SynchronizeFlexibleComponents) + ",\"rotate\":" + B(linear.RotateInstances) + ",\"rotation_angle\":" + N(linear.RotationAngle) + ",\"force_seed_configuration\":" + B(linear.ForceUseSeedConfiguration) +
        ",\"d1\":{\"axis\":" + Get(() => ReferenceName(linear.D1Axis)) + ",\"axis_type\":" + linear.GetD1AxisType() + ",\"reverse\":" + B(linear.D1ReverseDirection) + ",\"spacing\":" + N(linear.D1Spacing) + ",\"count\":" + linear.D1TotalInstances + ",\"end\":" + linear.D1EndCondition + ",\"end_offset\":" + N(linear.D1EndRefOffset) + "}" +
        ",\"d2\":{\"axis\":" + Get(() => ReferenceName(linear.D2Axis)) + ",\"axis_type\":" + linear.GetD2AxisType() + ",\"reverse\":" + B(linear.D2ReverseDirection) + ",\"spacing\":" + N(linear.D2Spacing) + ",\"count\":" + linear.D2TotalInstances + ",\"end\":" + linear.D2EndCondition + "}}";
      linear.ReleaseSelectionAccess(); return s;
    }
    var circular = f.GetDefinition() as LocalCircularPatternFeatureData;
    if (circular != null) {
      circular.AccessSelections(model, null);
      var s = "{\"kind\":\"circular\",\"seeds\":" + Get(() => Names(circular.SeedComponentArray)) + ",\"skipped\":" + Get(() => Ints(circular.SkippedItemArray)) + ",\"axis\":" + Get(() => ReferenceName(circular.Axis)) + ",\"axis_type\":" + circular.GetAxisType() + ",\"reverse\":" + B(circular.ReverseDirection) + ",\"spacing\":" + N(circular.Spacing) + ",\"count\":" + circular.TotalInstances + ",\"equal\":" + B(circular.EqualSpacing) + ",\"sync\":" + B(circular.SynchronizeFlexibleComponents) + ",\"direction2\":" + B(circular.Direction2) + ",\"symmetric\":" + B(circular.Symmetric) + ",\"equal2\":" + B(circular.EqualSpacing2) + ",\"spacing2\":" + N(circular.Spacing2) + ",\"count2\":" + circular.TotalInstances2 + "}";
      circular.ReleaseSelectionAccess(); return s;
    }
    var mirror = f.GetDefinition() as MirrorComponentFeatureData;
    if (mirror != null) {
      mirror.AccessSelections(model, null);
      var s = "{\"kind\":\"mirror\",\"plane\":" + Get(() => ReferenceName(mirror.MirrorPlane)) + ",\"type\":" + mirror.MirrorType + ",\"origin_components\":" + Get(() => Names(mirror.ComponentsToInstanceAlignToComponentOrigin)) + ",\"origin_orientations\":" + Get(() => Ints(mirror.ComponentOrientationsAlignToComponentOrigin)) + ",\"selection_components\":" + Get(() => Names(mirror.ComponentsToInstanceAlignToSelection)) + ",\"opposite\":" + Get(() => Names(mirror.OppositeHandComponents)) + ",\"sync\":" + B(mirror.SyncFlexibleSubAssemblies) + "}";
      mirror.ReleaseSelectionAccess(); return s;
    }
    return "null";
  }
  static void Dump(string file) {
    foreach (var root in new[] {model.FirstFeature()})
      for (var f = (Feature)root; f != null; f = (Feature)f.GetNextFeature()) {
        var type = f.GetTypeName2();
        if (type.Contains("Pattern") || type.Contains("Mirror"))
          truth.WriteLine("{\"file\":" + Q(file) + ",\"record\":\"pattern\",\"name\":" + Q(f.Name) + ",\"id\":" + f.GetID() + ",\"type\":" + Q(type) + ",\"error\":" + f.GetErrorCode() + ",\"definition\":" + Get(() => PatternText(f)) + "}");
      }
    var components = ((AssemblyDoc)model).GetComponents(true) as object[];
    if (components != null)
      foreach (Component2 c in components)
        truth.WriteLine("{\"file\":" + Q(file) + ",\"record\":\"component\",\"name\":" + Q(c.Name2) + ",\"id\":" + c.GetID() + ",\"pattern_instance\":" + B(c.IsPatternInstance()) + ",\"mirrored\":" + B(c.IsMirrored()) + ",\"suppressed\":" + B(c.IsSuppressed()) + ",\"path\":" + Q(Path.GetFileName(c.GetPathName())) + ",\"transform\":" + D(c.Transform2 == null ? null : ((MathTransform)c.Transform2).ArrayData) + "}");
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

  static void Finish(Feature feature, string name) { if (feature == null) Log("failed " + name); else { feature.Name = name; Log("made " + name); } }
  static void Linear(string name, Component2[] seeds, Action direction1, Action direction2, int n1, double s1, bool r1, int n2 = 1, double s2 = .05, bool r2 = false, bool seedOnly = false, int[] skipped = null) {
    model.ClearSelection2(true);
    foreach (var c in seeds) PickComponent(c, 1);
    if (direction1 != null) direction1();
    if (direction2 != null) direction2();
    var f = (Feature)model.FeatureManager.FeatureLinearPattern5(n1, s1, n2, s2, r1, r2, "NULL", "NULL", false, false, false, false, true, true, false, false, false, false, 0, 0, seedOnly, false);
    Finish(f, name);
    if (f == null || skipped == null) return;
    var data = (LocalLinearPatternFeatureData)f.GetDefinition();
    data.AccessSelections(model, null); data.SkippedItemArray = skipped;
    Log("skip " + f.ModifyDefinition(data, model, null));
  }
  static void Circular(string name, Component2[] seeds, Action axis, int n, double angle, bool reverse, bool equal, bool second = false, bool symmetric = false, int n2 = 1, double angle2 = 1, bool equal2 = false, int[] skipped = null) {
    model.ClearSelection2(true);
    foreach (var c in seeds) PickComponent(c, 1);
    axis();
    var f = (Feature)model.FeatureManager.FeatureCircularPattern5(n, angle, reverse, "NULL", false, equal, false, false, second, symmetric, n2, angle2, "NULL", equal2);
    Finish(f, name);
    if (f == null || skipped == null) return;
    var data = (LocalCircularPatternFeatureData)f.GetDefinition();
    data.AccessSelections(model, null); data.SkippedItemArray = skipped;
    Log("skip " + f.ModifyDefinition(data, model, null));
  }
  static void Mirror(string name, Component2[] seeds, int[] orientations, int type, Action plane, bool opposite = false) {
    model.ClearSelection2(true);
    plane();
    var selected = ((SelectionMgr)model.SelectionManager).GetSelectedObject6(1, -1);
    var data = (MirrorComponentFeatureData)model.FeatureManager.CreateDefinition(MirrorComponent);
    data.MirrorPlane = selected;
    if (opposite) { data.OppositeHandComponents = seeds; data.CreateDerivedConfigurations = true; }
    else { data.ComponentsToInstanceAlignToComponentOrigin = seeds; data.ComponentOrientationsAlignToComponentOrigin = orientations; }
    data.MirrorType = type;
    Finish(model.FeatureManager.CreateFeature(data), name);
  }
  static Action OnPlane(int index, int mark) { return () => Plane(Planes()[index], true, mark); }
  static Action Own(string name, string type, int mark) { return () => Pick(name, type, mark); }

  static void Patterns() {
    Func<int, Component2> at = i => Place("block.SLDPRT", .01 + .1 * i, .02, .03);
    double[] turned = {0, 1, 0, -1, 0, 0, 0, 0, 1};
    Assembly("linear-axis", () => { var c = at(0); Marks(); Linear("p", new[] {c}, Own("axis", "AXIS", 2), null, 4, .05, false); });
    Assembly("linear-reversed", () => { var c = at(0); Marks(); Linear("p", new[] {c}, Own("axis", "AXIS", 2), null, 3, .045, true); });
    Assembly("linear-edge", () => { var c = at(0); Linear("p", new[] {c}, () => PickEntity(EdgeOf(c, 0), 2), null, 3, .06, false); });
    Assembly("linear-face", () => { var c = at(0); Linear("p", new[] {c}, () => PickEntity(FaceOf(c, 1, 1), 2), null, 3, .055, false); });
    Assembly("linear-plane", () => { var c = at(0); Linear("p", new[] {c}, OnPlane(1, 2), null, 3, .052, false); });
    Assembly("linear-line", () => { var c = at(0); Marks(); Linear("p", new[] {c}, Own("Line1@marks", "EXTSKETCHSEGMENT", 2), null, 3, .057, false); });
    Assembly("linear-two", () => { var c = at(0); Linear("p", new[] {c}, () => PickEntity(EdgeOf(c, 0), 2), () => PickEntity(EdgeOf(c, 1), 4), 3, .06, false, 2, .04, true); });
    Assembly("linear-seed-only", () => { var c = at(0); Linear("p", new[] {c}, () => PickEntity(EdgeOf(c, 0), 2), () => PickEntity(EdgeOf(c, 1), 4), 3, .06, false, 4, .04, false, true); });
    Assembly("linear-skipped", () => { var c = at(0); Linear("p", new[] {c}, () => PickEntity(EdgeOf(c, 0), 2), () => PickEntity(EdgeOf(c, 1), 4), 4, .06, false, 3, .04, false, false, new[] {4, 7}); });
    Assembly("linear-skipped-one", () => { var c = at(0); Linear("p", new[] {c}, () => PickEntity(EdgeOf(c, 0), 2), null, 5, .06, false, 1, .05, false, false, new[] {2}); });
    Assembly("linear-seeds", () => { var c = at(0); var d = Place("pin.SLDPRT", 0, .3, 0, turned); var u = Place("unit.SLDASM", 0, .5, 0); Marks(); Linear("p", new[] {c, d, u}, Own("axis", "AXIS", 2), null, 3, .07, false); });
    Assembly("linear-turned", () => { var c = Place("block.SLDPRT", .02, .03, .04, turned); Linear("p", new[] {c}, () => PickEntity(EdgeOf(c, 0), 2), null, 3, .061, false); });
    Assembly("circular-axis", () => { var c = at(0); Marks(); Circular("p", new[] {c}, Own("axis", "AXIS", 2), 4, 2 * Math.PI, false, true); });
    Assembly("circular-step", () => { var c = at(0); Marks(); Circular("p", new[] {c}, Own("axis", "AXIS", 2), 3, .7, true, false); });
    Assembly("circular-face", () => { var c = at(0); var d = Place("pin.SLDPRT", .1, .2, 0); Circular("p", new[] {c}, () => PickEntity(FaceOf(d, -1, 0), 2), 5, Math.PI, false, true); });
    Assembly("circular-edge", () => { var c = at(0); Circular("p", new[] {c}, () => PickEntity(EdgeOf(c, 2), 2), 3, .9, false, false); });
    Assembly("circular-second", () => { var c = at(0); Marks(); Circular("p", new[] {c}, Own("axis", "AXIS", 2), 3, .5, false, false, true, false, 2, .8, false); });
    Assembly("circular-symmetric", () => { var c = at(0); Marks(); Circular("p", new[] {c}, Own("axis", "AXIS", 2), 3, .5, false, false, true, true, 3, .5, false); });
    Assembly("circular-skipped", () => { var c = at(0); var d = Place("pin.SLDPRT", 0, .3, 0); Marks(); Circular("p", new[] {c, d}, Own("axis", "AXIS", 2), 6, 2 * Math.PI, false, true, false, false, 1, 1, false, new[] {2, 4}); });
    for (int o = 0; o < 4; ++o) { int code = o; Assembly("mirror-" + code, () => { var c = at(0); Mirror("p", new[] {c}, new[] {code}, 0, OnPlane(0, 1)); }); }
    Assembly("mirror-mass", () => { var c = at(0); Mirror("p", new[] {c}, new[] {0}, 1, OnPlane(2, 1)); });
    Assembly("mirror-origin", () => { var c = at(0); Mirror("p", new[] {c}, new[] {0}, 2, OnPlane(2, 1)); });
    Assembly("mirror-turned", () => { var c = Place("block.SLDPRT", .02, .03, .04, turned); Marks(); Mirror("p", new[] {c}, new[] {1}, 0, Own("plane", "PLANE", 1)); });
    Assembly("mirror-face", () => { var c = at(0); var d = at(1); Mirror("p", new[] {c}, new[] {0}, 0, () => PickEntity(FaceOf(d, 0, 1), 1)); });
    Assembly("mirror-several", () => { var c = at(0); var d = Place("pin.SLDPRT", .3, .3, 0, turned); var u = Place("unit.SLDASM", .1, .5, 0); Mirror("p", new[] {c, d, u}, new[] {0, 2, 1}, 0, OnPlane(2, 1)); });
    Assembly("mirror-opposite", () => { var c = at(0); Mirror("p", new[] {c}, null, 0, OnPlane(2, 1), true); });
    Assembly("nested", () => { var c = at(0); Linear("first", new[] {c}, () => PickEntity(EdgeOf(c, 0), 2), null, 2, .06, false);
      Marks(); Circular("second", new[] {c}, Own("axis", "AXIS", 2), 3, .5, false, false);
      Mirror("third", new[] {c}, new[] {0}, 0, OnPlane(2, 1)); Linear("fourth", new[] {c}, OnPlane(0, 2), null, 3, .05, true); });
  }

  static void Change(string name, Action<LocalLinearPatternFeatureData> change) {
    var f = Find("LocalLPattern"); var data = (LocalLinearPatternFeatureData)f.GetDefinition();
    data.AccessSelections(model, null); change(data);
    Log("change " + name + " " + f.ModifyDefinition(data, model, null));
  }
  static void MorePatterns() {
    Func<int, Component2> at = i => Place("block.SLDPRT", .01 + .1 * i, .02, .03);
    Action<Component2> simple = c => Linear("p", new[] {c}, () => PickEntity(EdgeOf(c, 0), 2), null, 3, .06, true);
    Func<Component2, object> far = c => FaceOf(c, 0, 1);
    Assembly("linear-up-to", () => { var c = at(0); var d = at(6); simple(c); Change("p", x => { x.D1EndCondition = 1; x.D1EndReference = far(d); x.D1EndUseSpacing = true; x.D1Spacing = .06; x.D1EndRefOffset = .013; }); });
    Assembly("linear-up-to-count", () => { var c = at(0); var d = at(6); simple(c); Change("p", x => { x.D1EndCondition = 1; x.D1EndReference = far(d); x.D1EndUseSpacing = false; x.D1TotalInstances = 5; x.D1EndRefOffset = .013; x.D1EndRefReverseOffset = true; }); });
    Assembly("linear-rotated", () => { var c = at(0); simple(c); Change("p", x => { x.RotateInstances = true; x.RotationAngle = .4; x.RotationAxis = EdgeOf(c, 0); }); });
    Assembly("linear-rotated-fixed", () => { var c = at(0); simple(c); Change("p", x => { x.RotateInstances = true; x.RotationAngle = .4; x.RotationAxis = EdgeOf(c, 0); x.FixedAxisOfRotation = true; x.ReverseAxisOfRotation = true; }); });
    Assembly("linear-both-reversed", () => { var c = at(0); Marks(); Linear("p", new[] {c}, Own("axis", "AXIS", 2), () => PickEntity(EdgeOf(c, 1), 4), 2, .06, true, 3, .04, true); });
    Assembly("circular-equal-two", () => { var c = at(0); Marks(); Circular("p", new[] {c}, Own("axis", "AXIS", 2), 3, 1, false, true, true, false, 4, 1.5, true); });
    Assembly("circular-equal-step", () => { var c = at(0); Marks(); Circular("p", new[] {c}, Own("axis", "AXIS", 2), 3, 1, true, true, true, false, 4, .3, false); });
    Assembly("circular-step-equal", () => { var c = at(0); Marks(); Circular("p", new[] {c}, Own("axis", "AXIS", 2), 3, .4, false, false, true, false, 4, 1.7, true); });
    Assembly("circular-equal-symmetric", () => { var c = at(0); Marks(); Circular("p", new[] {c}, Own("axis", "AXIS", 2), 3, 1, false, true, true, true, 3, 1, true); });
    Assembly("circular-second-skipped", () => { var c = at(0); Marks(); Circular("p", new[] {c}, Own("axis", "AXIS", 2), 4, .4, false, false, true, false, 5, .3, false, new[] {2, 5}); });
    Assembly("suppressed", () => { var c = at(0); var d = Place("pin.SLDPRT", 0, .3, 0); Linear("p", new[] {c}, OnPlane(1, 2), null, 3, .052, false); Linear("q", new[] {d}, OnPlane(0, 2), null, 3, .05, false); Linear("r", new[] {d}, OnPlane(2, 2), null, 3, .051, false);
      var f = Find("LocalLPattern"); model.ClearSelection2(true); ((Feature)((AssemblyDoc)model).FeatureByName("q")).Select2(false, 0); Log("suppress " + model.EditSuppress2()); });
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
      Patterns(); MorePatterns();
    } catch (Exception x) { Log("fatal " + x); }
    try { if (app != null) { if (inference != null) app.SetUserPreferenceToggle(InferenceToggle, inference.Value); app.ExitApp(); } } catch (Exception) { }
    log.Close(); truth.Close(); File.WriteAllText(Folder + "done.txt", "ok");
  }
}
