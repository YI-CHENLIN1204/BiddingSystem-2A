using 崴正.Models;
using 崴正.Services;

internal static class BundledQuantityBaseline
{
    public static void Run()
    {
        int count = 0;
        void Check(bool condition, string message)
        {
            if (!condition) throw new Exception("FAIL " + message);
            count++;
            Console.WriteLine("PASS " + message);
        }
        foreach (var (name, unit, material) in new[] {
            ("鋼筋及綁紮", "kg", "Rebar"),
            ("預拌混凝土及壓送搗築", "m3", "Concrete")
        })
        {
            var row = new TenderImportRowDto { ItemName = name, Unit = unit, Qty = 10m };
            Check(TwoAScopePolicy.IsExplicitSupplyAndInstall(name, null), name + " recognized bundle");
            Check(TenderImportInspectionService.ClassifyQuantityCandidate(name, null) == "Excluded", name + " no automatic quantity");
            Check(TargetQuantityReview.Options(row).SequenceEqual(new[] { "Exclude" }), name + " current manual limitation");
            Check(!TargetQuantityReview.Options(row).Contains(material), name + " current material choice blocked");
        }
        foreach (var (name, unit) in new[] { ("鋼筋綁紮工資", "kg"), ("混凝土澆置工資", "m3"), ("鋼筋不足噸數運費補貼", "kg") })
        {
            var row = new TenderImportRowDto { ItemName = name, Unit = unit, Qty = 10m };
            Check(TargetQuantityReview.Options(row).SequenceEqual(new[] { "Exclude" }), name + " pure service excluded");
        }
        foreach (var (name, unit, material) in new[] { ("鋼筋材料", "kg", "Rebar"), ("預拌混凝土", "m3", "Concrete") })
        {
            var row = new TenderImportRowDto { ItemName = name, Unit = unit, Qty = 10m };
            Check(TargetQuantityReview.Options(row).Contains(material), name + " ordinary material unaffected");
            row.Qty = 0m;
            Check(!TargetQuantityReview.Options(row).Contains(material), name + " zero rejected");
        }
        Console.WriteLine($"D168 BASELINE PASS {count} checks; characterization only, not a product fix");
    }
}
