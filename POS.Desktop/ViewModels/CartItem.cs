using ReactiveUI;
using POS.Core.Models;

namespace POS.Desktop.ViewModels;

public class CartItem : ReactiveObject
{
    public Product Product { get; set; } = null!;
    
    private int _quantity = 1;
    public int Quantity
    {
        get => _quantity;
        set
        {
            this.RaiseAndSetIfChanged(ref _quantity, value);
            this.RaisePropertyChanged(nameof(TotalPrice));
        }
    }

    public decimal TotalPrice => Product.Price * Quantity;
}
