using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reactive;
using ReactiveUI;
using POS.Core.Data;
using POS.Core.Models;
using POS.Core.Services;

namespace POS.Desktop.ViewModels;

public class StaffManagementViewModel : ViewModelBase
{
    private List<User> _allUsers = new();

    public ObservableCollection<User> StaffList { get; } = new();
    public ObservableCollection<string> AvailableRoles { get; } = new() { "Cashier", "Manager" };

    private string _searchFilter = string.Empty;
    public string SearchFilter
    {
        get => _searchFilter;
        set
        {
            this.RaiseAndSetIfChanged(ref _searchFilter, value);
            ApplyFilter();
        }
    }

    private User? _selectedUser;
    public User? SelectedUser
    {
        get => _selectedUser;
        set
        {
            this.RaiseAndSetIfChanged(ref _selectedUser, value);
            LoadSelectedUserIntoForm();
        }
    }

    // Form fields
    private int _formUserId;
    public int FormUserId
    {
        get => _formUserId;
        set => this.RaiseAndSetIfChanged(ref _formUserId, value);
    }

    private string _formUsername = string.Empty;
    public string FormUsername
    {
        get => _formUsername;
        set => this.RaiseAndSetIfChanged(ref _formUsername, value);
    }

    private string _formPassword = string.Empty;
    public string FormPassword
    {
        get => _formPassword;
        set => this.RaiseAndSetIfChanged(ref _formPassword, value);
    }

    private string _formRole = "Cashier";
    public string FormRole
    {
        get => _formRole;
        set => this.RaiseAndSetIfChanged(ref _formRole, value);
    }

    private bool _formIsActive = true;
    public bool FormIsActive
    {
        get => _formIsActive;
        set => this.RaiseAndSetIfChanged(ref _formIsActive, value);
    }

    private string _statusFeedback = "Ready.";
    public string StatusFeedback
    {
        get => _statusFeedback;
        set => this.RaiseAndSetIfChanged(ref _statusFeedback, value);
    }

    public bool IsEditing => FormUserId > 0;
    public string PasswordWatermark => IsEditing ? "Leave blank to keep existing password" : "Enter account password...";

    // Commands
    public ReactiveCommand<Unit, Unit> SaveStaffCommand { get; }
    public ReactiveCommand<Unit, Unit> ResetFormCommand { get; }
    public ReactiveCommand<Unit, Unit> ToggleActiveStatusCommand { get; }

    public StaffManagementViewModel()
    {
        SaveStaffCommand = ReactiveCommand.Create(SaveStaffAccount);
        ResetFormCommand = ReactiveCommand.Create(ResetForm);
        ToggleActiveStatusCommand = ReactiveCommand.Create(ToggleSelectedUserStatus);

        LoadStaff();
    }

    public void LoadStaff()
    {
        using var context = new PosDbContext();
        _allUsers = context.Users.OrderBy(u => u.Username).ToList();
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        StaffList.Clear();
        var q = SearchFilter?.Trim();

        var query = string.IsNullOrWhiteSpace(q)
            ? _allUsers
            : _allUsers.Where(u =>
                u.Username.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                u.Role.Contains(q, StringComparison.OrdinalIgnoreCase));

        foreach (var user in query)
        {
            StaffList.Add(user);
        }
    }

    private void LoadSelectedUserIntoForm()
    {
        if (SelectedUser == null)
        {
            ResetForm();
            return;
        }

        FormUserId = SelectedUser.Id;
        FormUsername = SelectedUser.Username;
        FormPassword = string.Empty;
        FormRole = AvailableRoles.Contains(SelectedUser.Role) ? SelectedUser.Role : "Cashier";
        FormIsActive = SelectedUser.IsActive;

        this.RaisePropertyChanged(nameof(IsEditing));
        this.RaisePropertyChanged(nameof(PasswordWatermark));
    }

    private void ResetForm()
    {
        FormUserId = 0;
        FormUsername = string.Empty;
        FormPassword = string.Empty;
        FormRole = "Cashier";
        FormIsActive = true;
        SelectedUser = null;

        this.RaisePropertyChanged(nameof(IsEditing));
        this.RaisePropertyChanged(nameof(PasswordWatermark));
    }

    private void SaveStaffAccount()
    {
        var username = FormUsername?.Trim();
        if (string.IsNullOrWhiteSpace(username))
        {
            StatusFeedback = "Username is required.";
            return;
        }

        using var context = new PosDbContext();

        if (FormUserId == 0)
        {
            // Creation
            if (string.IsNullOrWhiteSpace(FormPassword))
            {
                StatusFeedback = "Password is required for a new user account.";
                return;
            }

            var existing = context.Users.FirstOrDefault(u => u.Username.ToLower() == username.ToLower());
            if (existing != null)
            {
                StatusFeedback = $"Username '{username}' is already taken.";
                return;
            }

            var newUser = new User
            {
                Username = username,
                PasswordHash = AuthService.HashPassword(FormPassword.Trim()),
                Role = FormRole,
                IsActive = FormIsActive
            };
            context.Users.Add(newUser);
            context.SaveChanges();

            StatusFeedback = $"Created staff account: {newUser.Username} ({newUser.Role})";
        }
        else
        {
            // Update
            var user = context.Users.Find(FormUserId);
            if (user == null)
            {
                StatusFeedback = "Staff member not found.";
                return;
            }

            // Guard: Prevent deactivating the last active manager
            if (user.Role == "Manager" && (!FormIsActive || FormRole != "Manager"))
            {
                var otherActiveManagers = context.Users.Count(u => u.Id != user.Id && u.Role == "Manager" && u.IsActive);
                if (otherActiveManagers == 0)
                {
                    StatusFeedback = "Cannot deactivate or change the role of the only active Manager.";
                    return;
                }
            }

            user.Username = username;
            user.Role = FormRole;
            user.IsActive = FormIsActive;

            if (!string.IsNullOrWhiteSpace(FormPassword))
            {
                user.PasswordHash = AuthService.HashPassword(FormPassword.Trim());
            }

            context.SaveChanges();
            StatusFeedback = $"Updated account: {user.Username}";
        }

        ResetForm();
        LoadStaff();
    }

    private void ToggleSelectedUserStatus()
    {
        if (FormUserId == 0) return;

        using var context = new PosDbContext();
        var user = context.Users.Find(FormUserId);
        if (user == null) return;

        if (user.IsActive && user.Role == "Manager")
        {
            var otherActiveManagers = context.Users.Count(u => u.Id != user.Id && u.Role == "Manager" && u.IsActive);
            if (otherActiveManagers == 0)
            {
                StatusFeedback = "Cannot deactivate the only active Manager account.";
                return;
            }
        }

        user.IsActive = !user.IsActive;
        context.SaveChanges();

        StatusFeedback = user.IsActive 
            ? $"Activated '{user.Username}'." 
            : $"Deactivated '{user.Username}'.";

        ResetForm();
        LoadStaff();
    }
}
