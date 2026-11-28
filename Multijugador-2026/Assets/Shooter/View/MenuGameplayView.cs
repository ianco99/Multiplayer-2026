using System;
using System.Globalization;
using System.IO;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using Shooter.Architecture.Client;
using Shooter.Architecture.Client.Events;
using Shooter.View.Console;
using Shooter.View.Data;
using Shooter.View.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shooter.View
{
    public sealed class MenuGameplayView : MonoBehaviour
    {
        private const string AUTO_PLAY_FLAG = "--auto-play";
        private const string MATCHMAKER_PORT_FLAG = "--matchmaker-port";

        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private ClientSession ClientSession => ServiceProvider.Instance.GetService<ClientSession>();

        private MenuGameplay menuGameplay;
        private UnityConsoleView consoleView;
        private MenuView menuView;

        private static string BlueprintsFolder => Path.Combine(Application.streamingAssetsPath, TableNamesView.BLUEPRINTS_FOLDER_NAME);

        private void Awake()
        {
            menuGameplay = new MenuGameplay(BlueprintsFolder);
            consoleView = new UnityConsoleView();
        }

        private void Start()
        {
            menuGameplay.Init();
            menuGameplay.LateInit();

            UIFactoryView uiFactory = new UIFactoryView();
            uiFactory.EnsureEventSystem();
            menuView = new MenuView(uiFactory, transform, menuGameplay);

            EventBus.SubscribeOnlyMainThread<ArenaRequestedEvent>(OnArenaRequested);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            ApplyLaunchArguments();
        }

        private void ApplyLaunchArguments()
        {
            string[] arguments = Environment.GetCommandLineArgs();

            for (int i = 0; i + 1 < arguments.Length; i++)
            {
                if (arguments[i] == MATCHMAKER_PORT_FLAG && int.TryParse(arguments[i + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int matchmakerPort))
                    ClientSession.SetMatchmakerPort(matchmakerPort);
            }

            for (int i = 0; i + 1 < arguments.Length; i++)
            {
                if (arguments[i] == AUTO_PLAY_FLAG && !ClientSession.HasPendingMatch)
                    menuGameplay.FindMatch(arguments[i + 1], ClientSession.MatchmakerAddress, ClientSession.GameTransport);
            }
        }

        private void Update()
        {
            menuGameplay.Tick(Time.deltaTime);
            menuView.Tick();
        }

        private void OnArenaRequested(in ArenaRequestedEvent arenaRequestedEvent)
        {
            SceneManager.LoadScene(arenaRequestedEvent.sceneName);
        }

        private void OnDisable()
        {
            if (ServiceProvider.Instance.ContainsService<EventBus>())
                EventBus.UnsubscribeOnlyMainThread<ArenaRequestedEvent>(OnArenaRequested);

            if (menuView != null)
                menuView.Dispose();

            consoleView.Dispose();
            menuGameplay.Dispose();
        }
    }
}
