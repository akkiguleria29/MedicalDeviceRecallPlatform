using System.Globalization;
using System.Text;
using MedicalDeviceRecallPlatform.Models;
using Microsoft.AspNetCore.Identity;

namespace MedicalDeviceRecallPlatform.Data
{
    // Creates the database and loads demo users and the FDA recall dataset on first run
    public static class DbSeeder
    {
        private const string DatasetFileName = "FDAdataset.csv";

        public static void Seed(AppDbContext context, string webRootPath)
        {
            context.Database.EnsureCreated();
            SeedUsers(context);
            SeedNotices(context, Path.Combine(webRootPath, "data", DatasetFileName));
        }

        // Demo accounts (passwords are stored hashed, never as plain text)
        private static void SeedUsers(AppDbContext context)
        {
            if (context.Users.Any())
            {
                return;
            }

            var hasher = new PasswordHasher<AppUser>();
            var users = new List<(string Email, string Name, string Role, string Password)>
            {
                ("employee@andtr.com", "Emma Clarke", UserRoles.Employee, "Employee123!"),
                ("employee2@andtr.com", "Daniel Shah", UserRoles.Employee, "Employee123!"),
                ("customer@cityhospital.org", "City Hospital Procurement", UserRoles.Customer, "Customer123!"),
                ("customer2@carehealth.org", "CareHealth Clinics", UserRoles.Customer, "Customer123!")
            };

            foreach (var (email, name, role, password) in users)
            {
                var user = new AppUser { Email = email, FullName = name, Role = role };
                user.PasswordHash = hasher.HashPassword(user, password);
                context.Users.Add(user);
            }

            context.SaveChanges();
        }

        // Imports the recall notices from the CSV version of the provided FDA dataset
        private static void SeedNotices(AppDbContext context, string csvPath)
        {
            if (context.Notices.Any() || !File.Exists(csvPath))
            {
                return;
            }

            var rows = ParseCsv(File.ReadAllText(csvPath, Encoding.UTF8));
            if (rows.Count < 2)
            {
                return;
            }

            // Find each column by its header name, so the column order does not matter
            var header = rows[0].Select(column => column.Trim().ToUpperInvariant()).ToList();
            int Column(string name) => header.IndexOf(name);
            string Value(List<string> row, string name)
            {
                var index = Column(name);
                return index >= 0 && index < row.Count ? row[index].Trim() : string.Empty;
            }

            foreach (var row in rows.Skip(1).Where(row => row.Any(cell => !string.IsNullOrWhiteSpace(cell))))
            {
                context.Notices.Add(new Notice
                {
                    ProductCode = Value(row, "PRODUCT CODE"),
                    ProductCodeName = Value(row, "PRODUCT CODE NAME"),
                    RegulationNumber = Value(row, "REGULATION NUMBER"),
                    RecallNumber = Value(row, "RECALL_NUMBER"),
                    ProductDescription = Value(row, "PRODUCT_DESCRIPTION"),
                    TradeName = Truncate(Value(row, "TRADE_NAME"), 150),
                    RecallClass = int.TryParse(Value(row, "RECALL_CLASS"), out var recallClass) ? recallClass : 0,
                    ClassificationDate = ParseDate(Value(row, "CENTER_CLASSIFICATION_DT")),
                    PostedDate = ParseDate(Value(row, "POSTED_INTERNET_DT")),
                    TerminationDate = ParseDate(Value(row, "TERMINATION_DT")),
                    FeiNumber = Value(row, "FEI_NUMBER"),
                    FirmName = Truncate(Value(row, "FIRM_NAME"), 100),
                    RecallReason = Value(row, "MANUFACTURER_RECALL_REASON")
                });
            }

            context.SaveChanges();
        }

        // Simple CSV parser that supports quoted values containing commas, quotes and new lines
        private static List<List<string>> ParseCsv(string text)
        {
            var rows = new List<List<string>>();
            var row = new List<string>();
            var cell = new StringBuilder();
            var inQuotes = false;

            for (var index = 0; index < text.Length; index++)
            {
                var character = text[index];
                if (inQuotes)
                {
                    if (character == '"' && index + 1 < text.Length && text[index + 1] == '"')
                    {
                        cell.Append('"');
                        index++;
                    }
                    else if (character == '"')
                    {
                        inQuotes = false;
                    }
                    else
                    {
                        cell.Append(character);
                    }
                }
                else if (character == '"')
                {
                    inQuotes = true;
                }
                else if (character == ',')
                {
                    row.Add(cell.ToString());
                    cell.Clear();
                }
                else if (character == '\n')
                {
                    row.Add(cell.ToString().TrimEnd('\r'));
                    cell.Clear();
                    rows.Add(row);
                    row = new List<string>();
                }
                else
                {
                    cell.Append(character);
                }
            }

            if (cell.Length > 0 || row.Count > 0)
            {
                row.Add(cell.ToString().TrimEnd('\r'));
                rows.Add(row);
            }

            return rows;
        }

        // Dates in the CSV are stored as yyyy-MM-dd
        private static DateTime? ParseDate(string value) =>
            DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                ? date
                : null;

        private static string Truncate(string value, int maxLength) =>
            value.Length <= maxLength ? value : value[..maxLength];
    }
}
