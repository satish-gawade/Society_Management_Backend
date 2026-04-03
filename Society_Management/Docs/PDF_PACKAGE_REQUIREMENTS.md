# NuGet Package Dependencies for Bill PDF Generation

## Required Packages

Add the following NuGet package to your project:

```xml
<PackageReference Include="QuestPDF" Version="2023.12.6" />
```

## Installation Command

Run this command in the Package Manager Console or Terminal:

```bash
dotnet add package QuestPDF
```

## Package Information

- **QuestPDF**: A modern open-source .NET library for PDF document generation
- **Version**: 2023.12.6 (latest stable version)
- **License**: Community License (free for open-source projects)
- **Features Used**:
  - Document creation and layout
  - Text formatting and styling
  - Tables and structured content
  - Header and footer components
  - Professional invoice/bill templates

## Alternative PDF Libraries

If QuestPDF is not suitable, you can also use:

1. **iTextSharp** (paid license required for commercial use)
2. **PDFSharp** (open source, basic features)
3. **Syncfusion PDF** (paid license required)

## Implementation Notes

The current implementation uses QuestPDF for its:
- Easy-to-use fluent API
- Professional document layouts
- Good performance for batch generation
- Comprehensive styling options
- Community license for open source projects

## License Configuration

The service automatically configures QuestPDF for community use:

```csharp
QuestPDF.Settings.License = LicenseType.Community;
```

For commercial use, upgrade to a paid license and change to:
```csharp
QuestPDF.Settings.License = LicenseType.Professional;
```