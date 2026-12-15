using System.Runtime.CompilerServices;

// The editor tests check the builders' rules (scanned plants, scan folders) without making them public API.
[assembly: InternalsVisibleTo("Aetherforge.Tests.EditMode")]
