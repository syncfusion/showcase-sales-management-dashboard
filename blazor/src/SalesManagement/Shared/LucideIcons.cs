// Lucide 1.52.0 icons (the reference's lucide-react version) as inline SVG: the same 24x24 stroke paths,
// aria-hidden when decorative. Only the icons the app uses are listed.
namespace SalesManagement.Shared;

public static class LucideIcons
{
    public static readonly IReadOnlyDictionary<string, string> Paths = new Dictionary<string, string>
    {
        ["LayoutDashboard"] = @"<rect width=""7"" height=""9"" x=""3"" y=""3"" rx=""1"" /><rect width=""7"" height=""5"" x=""14"" y=""3"" rx=""1"" /><rect width=""7"" height=""9"" x=""14"" y=""12"" rx=""1"" /><rect width=""7"" height=""5"" x=""3"" y=""16"" rx=""1"" />",
        ["ShoppingCart"] = @"<path d=""m2.05 2.05 1.099-.028a1 1 0 0 1 1.008.815l2.69 14.347A1 1 0 0 0 7.83 18H18"" /><path d=""M4.563 5h16.435a1 1 0 0 1 .981 1.204l-1.026 6.226A2 2 0 0 1 18.962 14H6.25"" /><circle cx=""18"" cy=""20"" r=""2"" /><circle cx=""8"" cy=""20"" r=""2"" />",
        ["CalendarDays"] = @"<path d=""M8 2v3"" /><path d=""M16 2v3"" /><rect x=""3"" y=""3"" width=""18"" height=""18"" rx=""2"" /><path d=""M3 9h18"" /><path d=""M8 13h.01"" /><path d=""M12 13h.01"" /><path d=""M16 13h.01"" /><path d=""M8 17h.01"" /><path d=""M12 17h.01"" /><path d=""M16 17h.01"" />",
        ["Users"] = @"<path d=""M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2"" /><path d=""M16 3.128a4 4 0 0 1 0 7.744"" /><path d=""M22 21v-2a4 4 0 0 0-3-3.87"" /><circle cx=""9"" cy=""7"" r=""4"" />",
        ["Network"] = @"<rect x=""16"" y=""16"" width=""6"" height=""6"" rx=""1"" /><rect x=""2"" y=""16"" width=""6"" height=""6"" rx=""1"" /><rect x=""9"" y=""2"" width=""6"" height=""6"" rx=""1"" /><path d=""M5 16v-3a1 1 0 0 1 1-1h12a1 1 0 0 1 1 1v3"" /><path d=""M12 12V8"" />",
        ["RotateCcw"] = @"<path d=""M3 12a9 9 0 1 0 9-9 9.75 9.75 0 0 0-6.74 2.74L3 8"" /><path d=""M3 3v5h5"" />",
        ["Moon"] = @"<path d=""M20.985 12.486a9 9 0 1 1-9.473-9.472c.405-.022.617.46.402.803a6 6 0 0 0 8.268 8.268c.344-.215.825-.004.803.401"" />",
        ["Sun"] = @"<circle cx=""12"" cy=""12"" r=""4"" /><path d=""M12 2v2"" /><path d=""M12 20v2"" /><path d=""m4.93 4.93 1.41 1.41"" /><path d=""m17.66 17.66 1.41 1.41"" /><path d=""M2 12h2"" /><path d=""M20 12h2"" /><path d=""m6.34 17.66-1.41 1.41"" /><path d=""m19.07 4.93-1.41 1.41"" />",
        ["Menu"] = @"<path d=""M4 5h16"" /><path d=""M4 12h16"" /><path d=""M4 19h16"" />",
        ["PanelLeftClose"] = @"<rect width=""18"" height=""18"" x=""3"" y=""3"" rx=""2"" /><path d=""M9 3v18"" /><path d=""m16 15-3-3 3-3"" />",
        ["PanelLeftOpen"] = @"<rect width=""18"" height=""18"" x=""3"" y=""3"" rx=""2"" /><path d=""M9 3v18"" /><path d=""m14 9 3 3-3 3"" />",
        ["X"] = @"<path d=""M18 6 6 18"" /><path d=""m6 6 12 12"" />",
        ["AlertTriangle"] = @"<path d=""m21.73 18-8-14a2 2 0 0 0-3.48 0l-8 14A2 2 0 0 0 4 21h16a2 2 0 0 0 1.73-3"" /><path d=""M12 9v4"" /><path d=""M12 17h.01"" />",
        ["Inbox"] = @"<polyline points=""22 12 16 12 14 15 10 15 8 12 2 12"" /><path d=""M5.45 5.11 2 12v6a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2v-6l-3.45-6.89A2 2 0 0 0 16.76 4H7.24a2 2 0 0 0-1.79 1.11z"" />",
        ["CircleDollarSign"] = @"<circle cx=""12"" cy=""12"" r=""10"" /><path d=""M16 8h-6a2 2 0 1 0 0 4h4a2 2 0 1 1 0 4H8"" /><path d=""M12 18V6"" />",
        ["Package"] = @"<path d=""M11 21.73a2 2 0 0 0 2 0l7-4A2 2 0 0 0 21 16V8a2 2 0 0 0-1-1.73l-7-4a2 2 0 0 0-2 0l-7 4A2 2 0 0 0 3 8v8a2 2 0 0 0 1 1.73z"" /><path d=""M12 22V12"" /><polyline points=""3.29 7 12 12 20.71 7"" /><path d=""m7.5 4.27 9 5.15"" />",
        ["Receipt"] = @"<path d=""M12 17V7"" /><path d=""M16 8h-6a2 2 0 0 0 0 4h4a2 2 0 0 1 0 4H8"" /><path d=""M4 3a1 1 0 0 1 1-1 1.3 1.3 0 0 1 .7.2l.933.6a1.3 1.3 0 0 0 1.4 0l.934-.6a1.3 1.3 0 0 1 1.4 0l.933.6a1.3 1.3 0 0 0 1.4 0l.933-.6a1.3 1.3 0 0 1 1.4 0l.934.6a1.3 1.3 0 0 0 1.4 0l.933-.6A1.3 1.3 0 0 1 19 2a1 1 0 0 1 1 1v18a1 1 0 0 1-1 1 1.3 1.3 0 0 1-.7-.2l-.933-.6a1.3 1.3 0 0 0-1.4 0l-.934.6a1.3 1.3 0 0 1-1.4 0l-.933-.6a1.3 1.3 0 0 0-1.4 0l-.933.6a1.3 1.3 0 0 1-1.4 0l-.934-.6a1.3 1.3 0 0 0-1.4 0l-.933.6a1.3 1.3 0 0 1-.7.2 1 1 0 0 1-1-1z"" />",
        ["TrendingUp"] = @"<path d=""M16 7h6v6"" /><path d=""m22 7-8.5 8.5-5-5L2 17"" />",
        ["Search"] = @"<path d=""m21 21-4.34-4.34"" /><circle cx=""11"" cy=""11"" r=""8"" />",
        ["CalendarPlus"] = @"<path d=""M16 18h6"" /><path d=""M16 2v3"" /><path d=""M19 15v6"" /><path d=""M21 11.5V5a2 2 0 00-2-2H5a2 2 0 00-2 2v14a2 2 0 002 2h8.3"" /><path d=""M3 9h18"" /><path d=""M8 2v3"" />",
        ["Maximize2"] = @"<path d=""M15 3h6v6"" /><path d=""m21 3-7 7"" /><path d=""m3 21 7-7"" /><path d=""M9 21H3v-6"" />",
    };
}
