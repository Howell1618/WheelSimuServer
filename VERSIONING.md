# WheelSimu versioning

A.B.C.D: A = project major, B = shared compatibility minor, C = platform major, D = platform minor. Android and Windows must share A.B; C.D may differ. Android versionCode and Windows AssemblyFileVersion are independent cumulative release identifiers. Increment them for subsequent releases; never reset them to the shared project version.

Current target: Android 7.0.0.11 (preview, versionCode 33); Windows 7.0.1.6 (file version 1.0.2.9). Preview status is separate from the four numeric fields.

Builds must validate the active AssemblyVersion attribute (not commented examples) against compiled assembly metadata before uploading versioned artifacts. The net10-slim artifact requires the x86 .NET 10 Desktop Runtime; net10 includes the runtime.
