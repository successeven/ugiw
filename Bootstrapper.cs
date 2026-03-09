using System.Windows;
using Ugiw.Domain.Bonuses;
using Ugiw.Domain.Matching;
using Ugiw.Game;
using Ugiw.Presentation;

namespace Ugiw;

public static class Bootstrapper
{
    public static void Run(Application app)
    {
        if (app is null) 
            throw new ArgumentNullException(nameof(app));

        var bonusFactory = new BonusFactory();
        IMatchFindStrategy matchFindStrategy = new DefaultMatchFindStrategy();
        var coordinator = new GameLoop(matchFindStrategy, bonusFactory);

        var window = new MainWindow();
        var presenter = new MainPresenter(window, coordinator);
        presenter.Initialize();

        app.MainWindow = window;
        window.Show();
    }
}

