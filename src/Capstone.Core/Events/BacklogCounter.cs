using Capstone.Core.Model;
using SharpQuest.Contracts;
using Capstone.Core.Collections;
using Capstone.Core.Storage;
using SharpQuest.Contracts;
 
namespace Capstone.Core.Events;

/// <summary>
/// Subscriber one: keeps a running tally of games added to the backlog.
/// The library knows nothing about it. It only hands over "a game was added".
/// </summary>
public sealed class BacklogCounter
{
    public int Games { get; private set; }
    
    public decimal MoneyTiedUp { get; private set; }

    public RecentlyUsed<Game> RecentlyAdded { get; } = new(3);
    public BacklogCounter(GameLibrary library)
    {
        ArgumentNullException.ThrowIfNull(library);
 
        library.ItemAdded += CountBacklog;      // subscriber one
        library.ItemAdded += RememberRecent;    // subscriber two
    }
    private void CountBacklog(IItem item)
    {
        if (item is Game { Status: Status.Backlog } game)
        {
            Games++;
            MoneyTiedUp += game.PricePaid;
        }
    }
 
    private void RememberRecent(IItem item)
    {
        if (item is Game game)
            RecentlyAdded.Push(game);
    }
}