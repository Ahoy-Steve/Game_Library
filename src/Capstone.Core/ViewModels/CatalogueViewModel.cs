using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using Capstone.Core.Model;
using Capstone.Core.Storage;
using SharpQuest.Contracts;

namespace Capstone.Core.ViewModels;

/// <summary>
/// What the window shows, as plain C#: the list, the search box, the selection, the buttons.
/// It has never heard of a Button, a Window or Avalonia, which is why the tests can drive it.
/// </summary>
public sealed class CatalogueViewModel : ICatalogueViewModel
{
    private readonly GameLibrary _library;

    // ONE collection, for the life of the view model. A binding holds on to the instance it was given,
    // so replacing it would leave the window showing the old one forever. Observable: it announces changes.
    private readonly ObservableCollection<IItem> _shown = [];

    private readonly RelayCommand _remove;
    private string _filter = "";
    private IItem? _selected;

    public CatalogueViewModel(GameLibrary library)
    {
        ArgumentNullException.ThrowIfNull(library);
        _library = library;

        // Whenever the list changes, so does the count. One place, so no path can forget it.
        _shown.CollectionChanged += (_, _) => Announce(nameof(Count));

        // Commands are built once, here. A property that built a new one on every read would hand
        // the button an object that nobody ever raises CanExecuteChanged on.
        AddCommand = new RelayCommand(Add, CanAdd);
        _remove = new RelayCommand(_ => RemoveSelected(), _ => _selected is not null);

        Refill();

        // Lab 06's event, paying its debt: the store announces, the view model adds, the window redraws.
        _library.ItemAdded += OnItemAdded;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    // ---- the list ---------------------------------------------------------------------------

    public IEnumerable<IItem> Items => _shown;

    public int Count => _shown.Count;

    // ---- the search box ---------------------------------------------------------------------

    public string Filter
    {
        get => _filter;
        set
        {
            var wanted = value ?? "";     
            if (wanted == _filter) return;     

            _filter = wanted;
            Announce(nameof(Filter));
            Refill();
            
            if (_selected is not null && !_shown.Contains(_selected))
                Selected = null;
        }
    }

    // ---- the selection ----------------------------------------------------------------------

    public IItem? Selected
    {
        get => _selected;
        set
        {
            if (ReferenceEquals(_selected, value)) return;

            _selected = value;
            Announce(nameof(Selected));
            Announce(nameof(Details));          
            _remove.RaiseCanExecuteChanged();
        }
    }

    public string Details => _selected switch
    {
        null => "Nothing selected.",
        IDescribable described => described.Describe(),
        var item => item.DisplayName,
    };

    // ---- the buttons ------------------------------------------------------------------------

    public ICommand AddCommand { get; }

    public ICommand RemoveCommand => _remove;

    // Only a game that isn't already in the store can be added, so a click can never raise the store's duplicate error
    // inside the window. (A form that builds a new Game would pass it as the command parameter.)
    private bool CanAdd(object? parameter) =>
        parameter is Game game && _library.FindById(game.Id) is null;

    private void Add(object? parameter)
    {
        // Through the store, so Lab 02's rules still apply and Lab 08 can save it.
        // The store's ItemAdded event puts it in the list: nothing is added to _shown here.
        if (parameter is Game game)
            _library.Add(game);
    }

    private void RemoveSelected()
    {
        if (_selected is not { } doomed) return;

        _library.Remove(doomed.Id);
        _shown.Remove(doomed);
        Selected = null;   // never leave Selected pointing at something that isn't there
    }

    // ---- keeping the list in step with the store --------------------------------------------

    private bool Matches(IItem item) =>
        string.IsNullOrWhiteSpace(_filter) ||
        item.DisplayName.Contains(_filter, StringComparison.OrdinalIgnoreCase);

    private void OnItemAdded(IItem item)
    {
        // One Add, not a rebuild: Clear() and a loop announce a Reset, and a Reset throws away every row.
        // Arrivals obey the filter too. New items always arrive at the end of the store, so Add is the right spot.
        if (Matches(item))
            _shown.Add(item);
    }

    /// <summary>
    /// Makes the list show exactly the matching items, in store order, touching only what changed.
    /// Walks the store; for each item either it is already in the right place, or it is inserted or removed.
    /// No Clear(), so no Reset: the window keeps its scroll position.
    /// </summary>
    private void Refill()
    {
        var position = 0;

        foreach (var item in _library)
        {
            var alreadyThere = position < _shown.Count && ReferenceEquals(_shown[position], item);

            if (Matches(item))
            {
                if (!alreadyThere)
                    _shown.Insert(position, item);
                position++;
            }
            else if (alreadyThere)
            {
                _shown.RemoveAt(position);
            }
        }

        while (_shown.Count > position)
            _shown.RemoveAt(_shown.Count - 1);
    }

    private void Announce(string property) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
}