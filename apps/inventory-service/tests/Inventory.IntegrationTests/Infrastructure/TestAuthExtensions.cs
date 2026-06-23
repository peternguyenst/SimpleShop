namespace Inventory.IntegrationTests.Infrastructure;

/// <summary>Ergonomic helpers to act as a given identity in tests via the <see cref="TestAuthHandler"/> headers.</summary>
public static class TestAuthExtensions
{
    public static HttpClient AsAdmin(this HttpClient client, string userId = "admin-user")
        => client.WithUser(userId, "admin");

    public static HttpClient AsUser(this HttpClient client, string userId = "user-1")
        => client.WithUser(userId);

    public static HttpClient Anonymous(this HttpClient client)
    {
        client.DefaultRequestHeaders.Remove(TestAuthHandler.UserHeader);
        client.DefaultRequestHeaders.Remove(TestAuthHandler.RolesHeader);
        return client;
    }

    private static HttpClient WithUser(this HttpClient client, string userId, params string[] roles)
    {
        client.DefaultRequestHeaders.Remove(TestAuthHandler.UserHeader);
        client.DefaultRequestHeaders.Remove(TestAuthHandler.RolesHeader);
        client.DefaultRequestHeaders.Add(TestAuthHandler.UserHeader, userId);
        if (roles.Length > 0)
            client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, string.Join(',', roles));
        return client;
    }
}
