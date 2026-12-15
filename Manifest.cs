using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Email Protection",
    Id = "PV.EmailProtectionModule",
    Author = "Patrik Volka",
    Website = "https://patrik-volka.cz",
    Version = "3.0.0",
    Description = "Automaticky chrání emailové adresy před spam boty pomocí XOR obfuskace a JavaScriptu.",
    Dependencies = new[] { "OrchardCore.Contents", "OrchardCore.Settings", "OrchardCore.Resources" },
    Category = "Security",
    Tags = new[] { "email", "protection", "anti-spam", "security" }
)]