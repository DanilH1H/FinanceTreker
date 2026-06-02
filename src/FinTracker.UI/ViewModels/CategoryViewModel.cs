using CommunityToolkit.Mvvm.ComponentModel;
using FinTracker.Core.Enums;
using FinTracker.Core.Models;

namespace FinTracker.UI.ViewModels;

public sealed partial class CategoryViewModel : ObservableObject
{
    public Category Model { get; }

    public CategoryViewModel(Category model)
    {
        Model = model;
    }

    public Guid Id => Model.Id;
    public string Name => Model.Name;
    public CategoryType Type => Model.Type;
    public string TypeName => Type == CategoryType.Income ? "Доход" : "Расход";
    public string Color => Model.Color;
    public bool IsArchived => Model.IsArchived;
    public string StatusName => IsArchived ? "В архиве" : "Активна";
}
