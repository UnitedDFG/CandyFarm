using System.Runtime.CompilerServices;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CandyFarm.ViewModels;

public abstract class ViewModelBase : ObservableObject
{
    protected bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null) =>
        SetProperty(ref field, value, name);

    protected void Raise([CallerMemberName] string? name = null) =>
        OnPropertyChanged(name);
}
