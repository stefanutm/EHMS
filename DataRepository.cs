using System.Text.Json;
using System.Globalization;
using MySqlConnector;

namespace Ehms;

internal sealed record TableData(string[] Headers, string[][] Rows, int TotalCount);
internal sealed record DashboardSummary(string MonthlyRevenue, string ActiveServices, string OpenTickets, string PendingInvoices, string InvoiceBalance);

internal sealed class DataRepository
{
    private readonly string _connectionString;
    public bool IsAvailable { get; private set; }
    public string Status { get; private set; } = "Demo data";

    public DataRepository()
    {
        var configPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EHMS", "appsettings.json");
        string? configured = null;
        if (File.Exists(configPath))
        {
            try { configured = JsonDocument.Parse(File.ReadAllText(configPath)).RootElement.GetProperty("ConnectionString").GetString(); }
            catch { }
        }
        configured ??= Environment.GetEnvironmentVariable("EHMS_DB_CONNECTION");
        _connectionString = configured ?? "Server=localhost;Port=3306;Database=ehms;User ID=root;Password=;Connection Timeout=3;Default Command Timeout=5;";
    }

    public async Task ProbeAsync()
    {
        try
        {
            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();
            IsAvailable = true;
            Status = "MySQL · ehms";
        }
        catch
        {
            IsAvailable = false;
            Status = "Demo data · MySQL unavailable";
        }
    }

    public async Task<TableData?> LoadAsync(string module)
    {
        if (!IsAvailable || !Queries.TryGetValue(module, out var query)) return null;
        try
        {
            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();
            await using var command = new MySqlCommand(query.Sql, connection);
            var rows = new List<string[]>();
            await using (var reader = await command.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    var values = new string[query.Headers.Length];
                    for (var i = 0; i < values.Length; i++) values[i] = reader.IsDBNull(i) ? "—" : Convert.ToString(reader.GetValue(i), System.Globalization.CultureInfo.InvariantCulture) ?? "—";
                    rows.Add(values);
                }
            }
            await using var countCommand = new MySqlCommand(query.CountSql, connection);
            var count = Convert.ToInt32(await countCommand.ExecuteScalarAsync());
            return new TableData(query.Headers, rows.ToArray(), count);
        }
        catch
        {
            IsAvailable = false;
            Status = "Demo data · MySQL connection lost";
            return null;
        }
    }

    public async Task<DashboardSummary?> LoadDashboardAsync()
    {
        if (!IsAvailable) return null;
        try
        {
            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();
            await using var command = new MySqlCommand("""
                SELECT
                  (SELECT COALESCE(SUM(p.price),0) FROM services s JOIN products p ON p.id=s.product_id WHERE s.status='active' AND p.billing_period LIKE '%month%'),
                  (SELECT COUNT(*) FROM services WHERE status='active'),
                  (SELECT COUNT(*) FROM support_tickets WHERE status IN ('open','pending','in_progress')),
                  (SELECT COUNT(*) FROM invoices WHERE status IN ('unpaid','overdue')),
                  (SELECT COALESCE(SUM(total),0) FROM invoices WHERE status IN ('unpaid','overdue'))
                """, connection);
            await using var reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync()) return null;
            return new DashboardSummary(
                "RON " + Convert.ToDecimal(reader.GetValue(0)).ToString("N2", CultureInfo.InvariantCulture),
                Convert.ToString(reader.GetValue(1), CultureInfo.InvariantCulture) ?? "0",
                Convert.ToString(reader.GetValue(2), CultureInfo.InvariantCulture) ?? "0",
                Convert.ToString(reader.GetValue(3), CultureInfo.InvariantCulture) ?? "0",
                "RON " + Convert.ToDecimal(reader.GetValue(4)).ToString("N2", CultureInfo.InvariantCulture));
        }
        catch
        {
            IsAvailable = false;
            Status = "Demo data · MySQL connection lost";
            return null;
        }
    }

    private sealed record Query(string[] Headers, string Sql, string CountSql);
    private static readonly Dictionary<string, Query> Queries = new()
    {
        ["Clients"] = new(["Client", "Type", "Email", "Services", "Since", "Status"], """
            SELECT COALESCE(NULLIF(c.company,''), u.name), IF(c.company IS NULL OR c.company='', 'Individual', 'Company'), u.email,
                   CAST(COUNT(DISTINCT s.id) AS CHAR), DATE_FORMAT(c.created_at, '%b %d, %Y'), IF(u.is_active, 'Active', 'Inactive')
            FROM clients c JOIN users u ON u.id=c.user_id LEFT JOIN services s ON s.client_id=c.id
            GROUP BY c.id,u.name,u.email,c.company,c.created_at,u.is_active ORDER BY c.id DESC LIMIT 100
            """, "SELECT COUNT(*) FROM clients"),
        ["Orders"] = new(["Order", "Client", "Product", "Created", "Total", "Status"], """
            SELECT o.order_number, COALESCE(NULLIF(c.company,''),u.name), COALESCE(GROUP_CONCAT(DISTINCT p.name SEPARATOR ', '),'—'),
                   DATE_FORMAT(o.created_at, '%b %d, %Y'), CONCAT(o.currency,' ',FORMAT(o.total,2)), o.status
            FROM orders o JOIN clients c ON c.id=o.client_id JOIN users u ON u.id=c.user_id
            LEFT JOIN order_items oi ON oi.order_id=o.id LEFT JOIN products p ON p.id=oi.product_id
            GROUP BY o.id,o.order_number,c.company,u.name,o.created_at,o.currency,o.total,o.status ORDER BY o.id DESC LIMIT 100
            """, "SELECT COUNT(*) FROM orders"),
        ["Services"] = new(["Service", "Client", "Product", "Renewal", "Server", "Status"], """
            SELECT s.service_number, COALESCE(NULLIF(c.company,''),u.name), p.name, COALESCE(DATE_FORMAT(s.renews_at,'%b %d, %Y'),'—'), COALESCE(s.hostname,'—'), s.status
            FROM services s JOIN clients c ON c.id=s.client_id JOIN users u ON u.id=c.user_id JOIN products p ON p.id=s.product_id
            ORDER BY s.id DESC LIMIT 100
            """, "SELECT COUNT(*) FROM services"),
        ["Billing"] = new(["Invoice", "Client", "Issued", "Due date", "Amount", "Status"], """
            SELECT i.invoice_number, COALESCE(NULLIF(c.company,''),u.name), DATE_FORMAT(i.created_at,'%b %d, %Y'),
                   COALESCE(DATE_FORMAT(i.due_at,'%b %d, %Y'),'—'), CONCAT(i.currency,' ',FORMAT(i.total,2)), i.status
            FROM invoices i JOIN clients c ON c.id=i.client_id JOIN users u ON u.id=c.user_id ORDER BY i.id DESC LIMIT 100
            """, "SELECT COUNT(*) FROM invoices"),
        ["Support"] = new(["Ticket", "Subject", "Client", "Priority", "Updated", "Status"], """
            SELECT t.ticket_number,t.subject,COALESCE(NULLIF(c.company,''),u.name),t.priority,DATE_FORMAT(t.updated_at,'%b %d, %Y %H:%i'),t.status
            FROM support_tickets t JOIN clients c ON c.id=t.client_id JOIN users u ON u.id=c.user_id ORDER BY t.id DESC LIMIT 100
            """, "SELECT COUNT(*) FROM support_tickets"),
        ["Infrastructure"] = new(["Hostname", "Location", "Provider", "CPU", "Storage", "Status"], """
            SELECT hostname,COALESCE(location,'—'),COALESCE(provider,'—'),'—',CONCAT(COALESCE(capacity_percent,0),'%'),status
            FROM servers ORDER BY id DESC LIMIT 100
            """, "SELECT COUNT(*) FROM servers"),
        ["Products"] = new(["Product", "Category", "Billing", "Price", "Services", "Status"], """
            SELECT p.name,p.category,COALESCE(p.billing_period,'—'),CONCAT('RON ',FORMAT(p.price,2)),CAST(COUNT(s.id) AS CHAR),IF(p.is_active,'Active','Inactive')
            FROM products p LEFT JOIN services s ON s.product_id=p.id GROUP BY p.id,p.name,p.category,p.billing_period,p.price,p.is_active ORDER BY p.sort_order,p.id LIMIT 100
            """, "SELECT COUNT(*) FROM products"),
        ["Audit log"] = new(["Event", "User", "Action", "Entity", "Time", "Status"], """
            SELECT CONCAT('#AU-',a.id),COALESCE(u.name,'System'),a.action,CONCAT(COALESCE(a.entity_type,'—'),' · ',COALESCE(a.entity_id,'—')),
                   DATE_FORMAT(a.created_at,'%b %d, %Y %H:%i'),'Success'
            FROM audit_logs a LEFT JOIN users u ON u.id=a.user_id ORDER BY a.id DESC LIMIT 100
            """, "SELECT COUNT(*) FROM audit_logs")
    };
}
