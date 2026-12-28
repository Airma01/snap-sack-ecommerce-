namespace snap_sack_ecommerce_.ViewModels.Admin;

public sealed record StatisticCardViewModel(string Label, string Value, string Detail, string Icon, string Tone);
public sealed record EmptyStateViewModel(string Title, string Message, string? ActionText = null, string? ActionController = null, string? ActionName = null);
