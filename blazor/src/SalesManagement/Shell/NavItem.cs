namespace SalesManagement.Shell;

/// <summary>One page in the navigation (reference AppShell.tsx NavItem); Icon is a Lucide icon name.</summary>
public sealed record NavItem(string Id, string Label, string Href, string Icon);
