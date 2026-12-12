using System;
using Avinir.Journal;

var folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString());
var journal = new Journal(folder);
journal.Save("{\"level\":3}");
journal.TryLoad(out string latest);

try
{
    Check(latest == "{\"level\":3}", "round trip");
    journal.Save("level 4");
    string slot = System.IO.Path.Combine(folder, "checkpoint-1.bin");
    var bytes = System.IO.File.ReadAllBytes(slot);
    bytes[12] ^= 1;
    System.IO.File.WriteAllBytes(slot, bytes);
    Check(journal.TryLoad(out var recovered) && recovered == latest, "corruption");
    journal.Save("level 5");
    System.IO.File.WriteAllBytes(slot, new byte[5]);
    Check(journal.TryLoad(out recovered) && recovered == latest, "interrupted write");
    journal.Save("雪");
    Check(new Journal(folder).TryLoad(out recovered) && recovered == "雪", "restart");
}
finally { System.IO.Directory.Delete(folder, true); }

Console.WriteLine("All checks passed.");

static void Check(bool condition, string scenario)
{
    if (!condition) throw new Exception(scenario);
}
