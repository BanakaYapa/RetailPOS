# RetailPOS

A cross-platform, enterprise-grade Point of Sale (POS) desktop application built with **.NET 7**, **Avalonia UI (ReactiveUI)**, **Entity Framework Core**, and **SQLite**.

## Architecture

- **`POS.Core`**: Domain models (`Product`, `User`, `Sale`, `SaleItem`, `StockLog`, `Customer`), EF Core SQLite database context (`PosDbContext`), PBKDF2 password hashing (`AuthService`), ASCII receipt formatter (`ReceiptService`), X/Z financial shift auditing (`ReportService`), and CSV exporter (`CsvExportService`).
- **`POS.Desktop`**: Cross-platform MVVM desktop cashier terminal and manager interface built with Avalonia UI and ReactiveUI.
- **`POS.Console`**: CLI utility and database test harness.

## Key Features

- **Security & RBAC**: PBKDF2-SHA256 salted password authentication with role-based views for `Manager` and `Cashier` accounts.
- **High-Speed Checkout**: Real-time barcode scanner wedge support (`Enter` trigger), live catalog filtering, and interactive cart item controls (`+`, `-`, `✕`, Clear).
- **Hold & Recall Orders**: Park active customer carts with attached loyalty profiles and discounts to serve waiting customers, and recall them on demand.
- **Customer Loyalty CRM**: Instant customer lookup/registration by phone number, automatic points accrual (1 pt per $1 spent), and 100-point instant discount redemptions (-$5.00).
- **Financials & Receipts**: Configurable promotional discounts (0%, 5%, 10%, 15%), automatic 8% sales tax calculation, Cash/Card payment modes with live change calculation, and thermal-style ASCII receipt generation saved locally.
- **Inventory & Returns Management**: Visual low-stock alerts, one-click manager stock adjustments (`+10 Stock`, `-1 Damage`), full receipt-based sale refunds with automatic stock restoration, and a timestamped `StockLog` audit trail.
- **Shift Auditing & Exports**: Mid-shift **X-Reports**, End-of-Day **Z-Reports**, and one-click **CSV Exports** for sales history and current inventory valuation.

## Getting Started

### Prerequisites
- [.NET 7.0 SDK](https://dotnet.microsoft.com/download/dotnet/7.0)

### Run the Desktop Application

    dotnet run --project POS.Desktop/POS.Desktop.csproj

### Default Credentials
| Role | Username | Password |
| :--- | :--- | :--- |
| **Manager** | `admin` | `admin123` |
| **Cashier** | `cashier1` | `cashier123` |

*Note: The SQLite database (`pos.db`), generated receipts, shift reports, and CSV exports are automatically stored in your OS local application data folder (`~/.local/share/RetailPOS` on macOS/Linux).*
