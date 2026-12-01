# WheelSimu versioning

A.B.C.D: A = project major, B = shared compatibility minor, C = platform major, D = platform minor. Android and Windows must share A.B; C.D may differ. Android versionCode and Windows AssemblyFileVersion are independent cumulative release identifiers. Increment them for subsequent releases; never reset them to the shared project version.

Current target: Android 7.0.0.11 (preview, versionCode 33); Windows 7.0.1.0 (file version 1.0.2.3). Preview status is separate from the four numeric fields.
