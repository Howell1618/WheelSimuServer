# WheelSimu Server 7.0 — transport review preview

**This branch is a source overlay, not a complete buildable upgrade.** The master branch is the older 1.0.0.9 project. The correct base is the uploaded 6.4.1.2 Windows project (WheelSimuServer20261129.zip). `server7-overlay/frmSrv.vb` is a replacement for that base, derived from the Android project's existing 6.4.1.2 preview patch. Do not overwrite the much older master project's frmSrv.vb without migrating the matching Designer, resx, project and dependencies.

Changes: one background service worker, cooperative stop by closing transport, neutral control reset, 1.5 s valid-frame deadline, bounded stream framing and one ACK per accepted frame, UDP source pinning and legacy CC wrap handling, invariant strict frame parsing, vJoy clamping/return-value check, 20 Hz coalesced test display, atomic FFB exchange, IPv4 selection, discovery on 5052. Retains legacy UTF-8 @ protocol, 64-byte ACK, TCP 5050, UDP 5051, SPP and USB tethering. Discovery/control are unauthenticated: use trusted private networks only. Firewall rules must be scoped to private networks and selected ports by the operator.

Known limitations: Windows compile and vJoy/Bluetooth device testing pending; no claim of a release. Bluetooth read cancellation and stream write timeout must be verified with 32feet 4.0.30. Legacy UDP handshake is not cryptographic authentication; short gear pulses can be lost in UDP. Android automatic reconnection is a separate task. A legacy 999999 sequence wrap heuristic cannot perfectly distinguish all delayed packets from new sessions. No true latency/throughput benchmark yet. Existing UI and driver dependencies must be migrated before CI can build.

Manual validation: verify vJoy monitor centered at start/stop; check every pedal and both buttons; split/coalesce TCP frames, malformed/oversized frame, stale UDP sequence and second endpoint; disconnect Wi-Fi, USB, BT and verify controls neutral within timeout; stop/start repeatedly; test discovery on multi-interface machines and private firewall; confirm FFB on/off; test both phone versions.


The original complete 6.4.1.2 baseline is retained in commit 79885304f3a53d78cfc8bebebb38a5f35bc5eded. The main branch contains the candidate communication changes as 6.4.1.3 (keeping protocol major/minor 6.4). The .NET 10 target is experimental until build and hardware checks pass.
