namespace DarkVessels.Web.Navigation;

public sealed record HierarchyBackLink(string Href, string Label)
{
    private static readonly HierarchyBackLink Home = new("/", "Back to home");
    private static readonly HierarchyBackLink NewRequest = new("/selections/new", "Back to new request");
    private static readonly HierarchyBackLink Orders = new("/orders", "Back to orders");

    public static HierarchyBackLink? Resolve(string? page, object? selectionId, object? orderId) => page switch
    {
        "/Index" => null,
        "/Account/Login" or "/Account/Register" or "/Account/AccessDenied" => Home,
        "/Selections/New" => Home,
        "/Selections/Details" => NewRequest,
        "/Selections/Checkout" => NewRequest,
        "/Orders/Index" => Home,
        "/Orders/Details" => Orders,
        "/Results/Details" => OrderDetails(ParseGuid(orderId)),
        "/Results/Preview" => ResultDetails(ParseGuid(orderId)),
        "/Operations/Details" => Home,
        _ => Home
    };

    private static HierarchyBackLink OrderDetails(Guid? orderId) => orderId is { } value
        ? new HierarchyBackLink($"/orders/{value:D}", "Back to order")
        : Orders;

    private static HierarchyBackLink ResultDetails(Guid? orderId) => orderId is { } value
        ? new HierarchyBackLink($"/results/{value:D}", "Back to result")
        : Orders;

    private static Guid? ParseGuid(object? value) => value switch
    {
        Guid guid => guid,
        string text when Guid.TryParse(text, out var guid) => guid,
        _ => null
    };
}
