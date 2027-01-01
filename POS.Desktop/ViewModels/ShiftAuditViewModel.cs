using System;
using System.Linq;
using System.Reactive;
using Microsoft.EntityFrameworkCore;
using ReactiveUI;
using POS.Core.Data;
using POS.Core.Models;
using POS.Core.Services;

namespace POS.Desktop.ViewModels;

public class ShiftAuditViewModel : ViewModelBase
{
    private string _reportDisplayText = "Select 'Generate X-Report' or 'Generate Z-Report' below to audit register totals.";
    public string ReportDisplayText
    {
        get => _reportDisplayText;
        set => this.RaiseAndSetIfChanged(ref _reportDisplayText, value);
    }

    private string _refundSaleIdInput = string.Empty;
    public string RefundSaleIdInput
    {
        get => _refundSaleIdInput;
        set => this.RaiseAndSetIfChanged(ref _refundSaleIdInput, value);
    }

    private string _statusMessage = "Ready.";
    public string StatusMessage
    {
        get => _statusMessage;
        set => this.RaiseAndSetIfChanged(ref _statusMessage, value);
    }

    public ReactiveCommand<Unit, Unit> GenerateXReportCommand { get; }
    public ReactiveCommand<Unit, Unit> GenerateZReportCommand { get; }
    public ReactiveCommand<Unit, Unit> ExportCsvCommand { get; }
    public ReactiveCommand<Unit, Unit> ProcessRefundCommand { get; }

    public ShiftAuditViewModel()
    {
        GenerateXReportCommand = ReactiveCommand.Create(() =>
        {
            var start = DateTime.Today;
            var end = DateTime.Today.AddDays(1).AddTicks(-1);
            var data = ReportService.GenerateShiftData(start, end, "X-Report");
            ReportDisplayText = ReportService.FormatReport(data, "Manager");
            StatusMessage = "X-Report (Snapshot) generated.";
        });

        GenerateZReportCommand = ReactiveCommand.Create(() =>
        {
            var start = DateTime.Today;
            var end = DateTime.Today.AddDays(1).AddTicks(-1);
            var data = ReportService.GenerateShiftData(start, end, "Z-Report");
            ReportDisplayText = ReportService.FormatReport(data, "Manager");
            StatusMessage = "Z-Report generated and saved to ShiftReports folder.";
        });

        ExportCsvCommand = ReactiveCommand.Create(() =>
        {
            var exportFolder = CsvExportService.ExportSalesAndInventory();
            ReportDisplayText = $"=== CSV EXPORT SUCCESSFUL ===\n\nGenerated files:\n• Sales_{DateTime.Now:yyyyMMdd_HHmmss}.csv\n• Inventory_{DateTime.Now:yyyyMMdd_HHmmss}.csv\n\nDirectory:\n{exportFolder}";
            StatusMessage = "Exported Sales & Inventory CSV files.";
        });

        ProcessRefundCommand = ReactiveCommand.Create(() =>
        {
            if (!int.TryParse(RefundSaleIdInput?.Trim(), out var saleId))
            {
                StatusMessage = "Enter a valid numeric Sale / Receipt ID.";
                return;
            }

            var (success, message) = SaleService.RefundSale(saleId, "Manager");
            StatusMessage = message;
            if (success)
            {
                RefundSaleIdInput = string.Empty;
            }
        });
    }
}
