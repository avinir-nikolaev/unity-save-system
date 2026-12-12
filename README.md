<picture>
  <source media="(max-width: 650px)" srcset="Docs~/cover-mobile.svg">
  <img src="Docs~/cover.svg" width="100%" alt="Checkpoint journal">
</picture>

Two-slot local saves with version checks, SHA-256 integrity checks and recovery from interrupted writes.

[![Core checks](https://github.com/avinir-nikolaev/unity-save-system/actions/workflows/checks.yml/badge.svg)](https://github.com/avinir-nikolaev/unity-save-system/actions/workflows/checks.yml)

### Recover a checkpoint

![A failed checksum sends the reader back to the last valid save.](Docs~/motion.svg)

A failed checksum sends the reader back to the last valid save.

### Try it

Add the following Git URL in Unity 6 → Window → Package Manager → Install package from git URL.

`https://github.com/avinir-nikolaev/unity-save-system.git#v1.0.0`

```csharp
using Avinir.Journal;

var folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString());
var journal = new Journal(folder);
journal.Save("{\"level\":3}");
journal.TryLoad(out string latest);
```

### Recovery model

In Unity, replace the temporary example folder with a dedicated directory under `Application.persistentDataPath`. Serialize your data with `JsonUtility.ToJson`. Supply your own schema migration and JSON validation.

| Slot A | Slot B | Load result |
| --- | --- | --- |
| Revision 7 | Revision 8 | 8 |
| Revision 7 | Truncated 8 | 7 |
| Invalid | Missing | `false` |

Each record stores a little-endian format number and sequence, UTF-8 payload and digest over header + payload. Unknown intact formats throw to prevent accidental downgrade. I/O permission failures propagate. The checksum detects damage and provides no protection against deliberate edits.

Single writer, synchronous local filesystem, 4 MiB per payload. Use at checkpoints, outside the frame loop. Browser storage and cloud conflict resolution are outside this sample.

### Verify

Run `dotnet run --project Checks~` with the .NET 10 SDK from a checkout. The [checks](Checks~/Program.cs) compile the same [source](Runtime/Journal.cs) as the Unity assembly. Unity skips folders ending in `~`.

[More Unity projects](https://github.com/avinir-nikolaev)
