using Ekom.Models.Orders;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Ekom.Tests.Tests;

public class OrderStateQueryTests
{
    // The mapping the predicate replaced: the legacy status is turned into a state first, then compared.
    private const string Legacy = "CASE OrderStatusCol WHEN '0' THEN 'Cancelled' WHEN '1' THEN 'Closed' WHEN '2' THEN 'PaymentFailed' WHEN '3' THEN 'Incomplete' WHEN '4' THEN 'OfflinePayment' WHEN '5' THEN 'Pending' WHEN '6' THEN 'ReadyForDispatch' WHEN '7' THEN 'ReadyForDispatchWhenStockArrives' WHEN '8' THEN 'Dispatched' WHEN '9' THEN 'WaitingForPayment' WHEN '10' THEN 'Returned' WHEN '11' THEN 'Wishlist' WHEN '12' THEN 'ReadyForPickup' ELSE OrderStatusCol END";
    private static readonly string Order = $"COALESCE(OrderStateCol, CASE WHEN {Legacy} IN ('Incomplete','WaitingForPayment','PaymentFailed','Wishlist') THEN 'Draft' WHEN {Legacy} IN ('Closed','Returned') THEN 'Closed' WHEN {Legacy} = 'Cancelled' THEN 'Cancelled' WHEN {Legacy} IN ('Pending','OfflinePayment','ReadyForDispatch','ReadyForDispatchWhenStockArrives','ReadyForPickup','Dispatched') THEN 'Open' END)";
    private static readonly string Payment = $"COALESCE(PaymentStateCol, CASE WHEN PaidDate IS NOT NULL OR {Legacy} IN ('Closed','OfflinePayment','ReadyForDispatch','ReadyForDispatchWhenStockArrives','ReadyForPickup','Dispatched') THEN 'Paid' WHEN {Legacy} = 'PaymentFailed' THEN 'Failed' WHEN {Legacy} = 'Incomplete' THEN 'NotStarted' WHEN {Legacy} IN ('Cancelled','WaitingForPayment','Wishlist','Pending') THEN 'Pending' END)";
    private static readonly string Fulfillment = $"COALESCE(FulfillmentStateCol, CASE WHEN {Legacy} IN ('Closed','Dispatched','Returned') THEN 'Fulfilled' WHEN {Legacy} = 'ReadyForPickup' THEN 'Packed' WHEN {Legacy} IN ('Cancelled','Incomplete','WaitingForPayment','PaymentFailed','Wishlist','Pending','OfflinePayment','ReadyForDispatch','ReadyForDispatchWhenStockArrives') THEN 'Unfulfilled' END)";

    [Fact]
    public void PredicateSelectsTheOrdersTheLegacyStatusMappingSelects()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        Execute(connection, "CREATE TABLE EkomOrders (ReferenceId INTEGER PRIMARY KEY, OrderStatusCol TEXT, OrderStateCol TEXT, PaymentStateCol TEXT, FulfillmentStateCol TEXT, PaidDate TEXT)");

        // Every legacy status by name and by number, an unknown one, with and without a paid date,
        // not migrated, fully migrated and with only one state stored.
        var statuses = Enum.GetNames<Ekom.Utilities.OrderStatus>().Concat(Enumerable.Range(0, 14).Select(x => x.ToString())).Append("Unknown");
        string?[][] stored =
        {
            new string?[] { null, null, null },
            new string?[] { "Open", "Paid", "Unfulfilled" },
            new string?[] { "Closed", "Refunded", "Fulfilled" },
            new string?[] { "Draft", "Failed", null },
            new string?[] { "Draft", "NotStarted", "Unfulfilled" },
            new string?[] { "Cancelled", null, "Packed" },
            new string?[] { null, "Pending", "Picking" },
            new string?[] { null, "Authorized", null },
        };
        foreach (string status in statuses)
            foreach (string? paid in new[] { null, "2026-01-01" })
                foreach (var state in stored)
                    Execute(connection, "INSERT INTO EkomOrders (OrderStatusCol, OrderStateCol, PaymentStateCol, FulfillmentStateCol, PaidDate) VALUES ($a, $b, $c, $d, $e)", status, state[0], state[1], state[2], paid);

        var orders = new[] { "" }.Concat(Subsets(Enum.GetNames<OrderStatus>())).ToArray();
        var payments = new[] { "" }.Concat(Enum.GetNames<PaymentStatus>()).Append("Paid,Pending").Append("Pending,Authorized,PartiallyPaid,Failed").Append("Paid,Failed,Refunded").ToArray();
        var fulfillments = new[] { "" }.Concat(Enum.GetNames<FulfillmentStatus>()).Append("Unfulfilled,Picking,Picked,Packed,PartiallyFulfilled").Append("Fulfilled,Unfulfilled").ToArray();

        int matched = 0;
        foreach (string order in orders)
            foreach (string payment in payments)
                foreach (string fulfillment in fulfillments)
                {
                    string expected = $"({Reference(order.Length == 0 ? "Open,Closed" : order, Order)} AND {Reference(payment, Payment)} AND {Reference(fulfillment, Fulfillment)})";
                    string filter = $"states:{order};{payment};{fulfillment}";
                    var ids = Ids(connection, OrderStateQuery.Predicate(filter)!);
                    Assert.True(Ids(connection, expected).SequenceEqual(ids), filter);
                    matched += ids.Count;
                }

        Assert.NotEqual(0, matched);
        Assert.Equal(Ids(connection, OrderStateQuery.Predicate("states:;;")!), Ids(connection, OrderStateQuery.Predicate("AllOrders")!));
    }

    [Fact]
    public void PredicateComparesStoredColumnsWithoutMappingTheLegacyStatusPerRow()
    {
        string predicate = OrderStateQuery.Predicate("states:Open;Pending,Paid;Unfulfilled")!;

        Assert.DoesNotContain("CASE", predicate, StringComparison.Ordinal);
        Assert.DoesNotContain("COALESCE", predicate, StringComparison.Ordinal);
        Assert.Contains(" AND 1 = 0 AND ", OrderStateQuery.Predicate("states:Open;Nope;")!, StringComparison.Ordinal);
    }

    private static string Reference(string values, string expression)
        => values.Length == 0 ? "1 = 1" : expression + " IN (" + string.Join(",", values.Split(',').Select(x => "'" + x + "'")) + ")";

    private static IEnumerable<string> Subsets(string[] names)
        => Enumerable.Range(1, (1 << names.Length) - 1).Select(mask => string.Join(",", names.Where((_, index) => (mask & (1 << index)) != 0)));

    private static List<long> Ids(SqliteConnection connection, string predicate)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT ReferenceId FROM EkomOrders WHERE {predicate} ORDER BY ReferenceId";
        using var reader = command.ExecuteReader();
        var ids = new List<long>();
        while (reader.Read()) ids.Add(reader.GetInt64(0));
        return ids;
    }

    private static void Execute(SqliteConnection connection, string sql, params string?[] values)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        for (int i = 0; i < values.Length; i++) command.Parameters.AddWithValue("$" + (char)('a' + i), (object?)values[i] ?? DBNull.Value);
        command.ExecuteNonQuery();
    }
}
