using MudBlazor;

namespace Clinova.Components.Layout;

// The design colours and shapes, in one place. The mobile app mirrors them in theme.ts.
public static class ClinovaTheme
{
    private const string Primary = "#087F8C";
    private const string Ink = "#172B4D";
    private const string Muted = "#64748B";
    private const string Border = "#E2E8F0";

    private static readonly string[] Fonts = ["Inter", "Segoe UI", "Cairo", "Tahoma", "Arial", "sans-serif"];

    public static readonly MudTheme Theme = new()
    {
        PaletteLight = new PaletteLight
        {
            Primary = Primary, Secondary = "#0F9E8E", Success = "#16A34A", Warning = "#B45309",
            Error = "#DC2626", Info = "#2563EB", Background = "#F6F8FB", Surface = "#FFFFFF",
            AppbarBackground = "#FFFFFF", AppbarText = Ink, DrawerBackground = "#FFFFFF", DrawerText = Muted,
            TextPrimary = Ink, TextSecondary = Muted, LinesDefault = Border, LinesInputs = "#CBD5E1",
            TableLines = Border, Divider = Border
        },
        PaletteDark = new PaletteDark
        {
            Primary = "#2BB3C0", Secondary = "#34C7B5", Success = "#22C55E", Background = "#0E1726",
            Surface = "#15213A", AppbarBackground = "#15213A", DrawerBackground = "#15213A",
            TextPrimary = "#E8EEF7", TextSecondary = "#9FB0C7", LinesDefault = "#27354F", TableLines = "#27354F"
        },
        LayoutProperties = new LayoutProperties { DefaultBorderRadius = "10px", DrawerWidthLeft = "248px" },
        Typography = new Typography
        {
            Default = new DefaultTypography { FontFamily = Fonts },
            H4 = new H4Typography { FontFamily = Fonts, FontSize = "1.75rem", FontWeight = "700" },
            H5 = new H5Typography { FontFamily = Fonts, FontWeight = "700" },
            H6 = new H6Typography { FontFamily = Fonts, FontWeight = "700" },
            Button = new ButtonTypography { FontFamily = Fonts, FontWeight = "600", TextTransform = "none" }
        }
    };
}
