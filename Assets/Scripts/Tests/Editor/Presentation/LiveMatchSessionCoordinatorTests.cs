namespace Tests.Editor.Presentation
{
  using Lobby;
  using NUnit.Framework;
  using Runtime.Lobby;
  using Runtime.Presentation;
  using Runtime.State;
  using System;
  using UnityEngine;
  using Object = UnityEngine.Object;

  [TestFixture]
  public sealed class LiveMatchSessionCoordinatorTests
  {
    private const float AiDelaySeconds = 0.05f;
    private const uint CodeSeed = 61616u;
    private const byte EightHoles = 8;
    private const float FullAiStepSeconds = 0.06f;
    private const byte InvalidCell = byte.MaxValue;
    private const uint MatchSeed = 40404u;
    private const int MaxRecoverySteps = 20;
    private const uint RematchSeed = 50505u;
    private const int StartIndex = 0;
    private const byte ThreePlayers = 3;
    private const float TickDeltaSeconds = 0.02f;
    private const long ZeroAllocatedBytes = 0L;
    private const float ZeroDelaySeconds = 0.0f;

    private GameObject _hostObserverObject;
    private GameObject _guestObserverObject;

    [TearDown]
    public void TearDown()
    {
      if(_hostObserverObject != null)
      {
        Object.DestroyImmediate(_hostObserverObject);
        _hostObserverObject = null;
      }

      if(_guestObserverObject != null)
      {
        Object.DestroyImmediate(_guestObserverObject);
        _guestObserverObject = null;
      }
    }

    [Test]
    public void SinglePlayerHandoff_DrivesHumanAndPacedAiTurnsWithTurnLockAndZeroHotPathAllocations()
    {
      WarmUpSinglePlayerCoordinator();

      LobbySetupController lobby = new();
      lobby.SetMode(MatchPlayMode.SinglePlayer);
      lobby.SetPlayerCount(ThreePlayers);
      lobby.SetEnableHoles(true);
      lobby.SetHoleBounds(EightHoles , EightHoles);

      using LiveMatchSessionCoordinator coordinator = new(AiDelaySeconds);
      coordinator.BindLobbyController(lobby);

      var stateBroadcastCount = 0;
      coordinator.OnStateChanged += _ => stateBroadcastCount++;

      Assert.That(lobby.TryStartMatch(MatchSeed) , Is.True);
      Assert.That(coordinator.Phase , Is.EqualTo(LiveSessionPhase.SinglePlayer));
      Assert.That(coordinator.CanLocalPlayerAct , Is.True);
      Assert.That(stateBroadcastCount , Is.EqualTo(1));

      byte firstEmptyCell = FindFirstEmptyCell(coordinator.CurrentState);
      byte secondEmptyCell = FindNextEmptyCell(coordinator.CurrentState , firstEmptyCell);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      // Human P1 places move -> immediately locks local input while AI P2 and AI P3 take paced turns
      bool humanMoveAccepted = coordinator.TrySubmitLocalMove(firstEmptyCell);
      bool blockedDuringAiTurn = coordinator.TrySubmitLocalMove(secondEmptyCell);

      // Step AI Seat 2 and AI Seat 3
      coordinator.Tick(FullAiStepSeconds);
      coordinator.Tick(FullAiStepSeconds);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(humanMoveAccepted , Is.True);
      Assert.That(blockedDuringAiTurn , Is.False);
      Assert.That(coordinator.CurrentState.SimulationTick , Is.EqualTo(3u));
      Assert.That(coordinator.CurrentState.ActivePlayerId , Is.EqualTo(ProximityGameState.Player1Id));
      Assert.That(coordinator.CanLocalPlayerAct , Is.True);

      // Rematch resets to tick 0 cleanly
      Assert.That(coordinator.TryRematchSinglePlayer(RematchSeed) , Is.True);
      Assert.That(coordinator.CurrentState.SimulationTick , Is.EqualTo(0u));
      Assert.That(coordinator.CanLocalPlayerAct , Is.True);
    }

    [Test]
    public void OnlineHandoff_TransitionsLobbyIntoTransportPeerSessionAndLifecycleObserver_WithMixedAiConvergence()
    {
      InMemoryRoomRelayHub hub = new();
      using FakeRoomWebSocketClient wsHost = hub.CreateClient();
      using FakeRoomWebSocketClient wsGuest = hub.CreateClient();

      RoomLobbyClient hostLobbyClient = new(wsHost);
      RoomLobbyClient guestLobbyClient = new(wsGuest);

      LobbySetupController hostLobby = new(hostLobbyClient);
      LobbySetupController guestLobby = new(guestLobbyClient);

      _hostObserverObject = new GameObject("HostLifecycleObserver");
      _guestObserverObject = new GameObject("GuestLifecycleObserver");
      var hostObserver = _hostObserverObject.AddComponent<SessionLifecycleObserver>();
      var guestObserver = _guestObserverObject.AddComponent<SessionLifecycleObserver>();

      using LiveMatchSessionCoordinator hostCoordinator = new(ZeroDelaySeconds);
      using LiveMatchSessionCoordinator guestCoordinator = new(ZeroDelaySeconds);
      hostCoordinator.BindLobbyController(hostLobby , hostObserver);
      guestCoordinator.BindLobbyController(guestLobby , guestObserver);

      hostLobby.SetMode(MatchPlayMode.OnlineMultiplayer);
      hostLobby.SetPlayerCount(ThreePlayers);
      hostLobby.SetFillEmptySeatsWithAi(true);
      hostLobby.SetEnableHoles(true);
      hostLobby.SetHoleBounds(EightHoles , EightHoles);

      Assert.That(hostLobby.TryCreateRoom(CodeSeed , out _) , Is.True);
      hostLobby.Poll();
      hostLobby.Poll();

      Assert.That(guestLobby.TryApplyLaunchInviteUrl(hostLobby.InviteUrl , true) , Is.True);
      PollBothLobbies(hostLobby , guestLobby);

      Assert.That(hostLobby.TrySetReady(true) , Is.True);
      Assert.That(guestLobby.TrySetReady(true) , Is.True);
      PollBothLobbies(hostLobby , guestLobby);

      Assert.That(hostLobby.TryStartMatch(MatchSeed) , Is.True);
      PollBothLobbies(hostLobby , guestLobby);

      // Both coordinators transitioned cleanly into live Online sessions
      Assert.That(hostCoordinator.Phase , Is.EqualTo(LiveSessionPhase.Online));
      Assert.That(guestCoordinator.Phase , Is.EqualTo(LiveSessionPhase.Online));
      Assert.That(hostCoordinator.Transport , Is.Not.Null);
      Assert.That(guestCoordinator.Transport , Is.Not.Null);
      Assert.That(hostCoordinator.ReconnectController , Is.Not.Null);
      Assert.That(guestCoordinator.ReconnectController , Is.Not.Null);
      Assert.That(hostCoordinator.LifecycleState , Is.EqualTo(SessionLifecycleState.Active));
      Assert.That(guestCoordinator.LifecycleState , Is.EqualTo(SessionLifecycleState.Active));
      Assert.That(hostCoordinator.IsLocalHost , Is.True);
      Assert.That(guestCoordinator.IsLocalHost , Is.False);

      // Pump initial host handshake into guest peer session
      hostCoordinator.Tick(TickDeltaSeconds);
      guestCoordinator.Tick(TickDeltaSeconds);

      Assert.That(guestCoordinator.CurrentStateHash , Is.EqualTo(hostCoordinator.CurrentStateHash));
      Assert.That(hostCoordinator.CanLocalPlayerAct , Is.True);
      Assert.That(guestCoordinator.CanLocalPlayerAct , Is.False);

      // Round 1: Human P1 -> Human P2 -> Host-dispatched AI P3
      byte p1Cell = FindFirstEmptyCell(hostCoordinator.CurrentState);
      Assert.That(guestCoordinator.TrySubmitLocalMove(p1Cell) , Is.False);
      Assert.That(hostCoordinator.TrySubmitLocalMove(p1Cell) , Is.True);
      TickBoth(hostCoordinator , guestCoordinator);

      Assert.That(guestCoordinator.CanLocalPlayerAct , Is.True);
      Assert.That(hostCoordinator.CanLocalPlayerAct , Is.False);

      byte p2Cell = FindFirstEmptyCell(guestCoordinator.CurrentState);
      Assert.That(guestCoordinator.TrySubmitLocalMove(p2Cell) , Is.True);
      TickBoth(hostCoordinator , guestCoordinator);

      // Host dispatches AI Seat 3 automatically on Tick() and replicates to Guest
      TickBoth(hostCoordinator , guestCoordinator);

      Assert.That(hostCoordinator.CurrentState.SimulationTick , Is.EqualTo(3u));
      Assert.That(guestCoordinator.CurrentState.SimulationTick , Is.EqualTo(3u));
      Assert.That(guestCoordinator.CurrentStateHash , Is.EqualTo(hostCoordinator.CurrentStateHash));

      // Mid-match disconnect on Guest locks Guest input and recovers via MatchReconnectController
      wsGuest.Close();
      guestCoordinator.Tick(TickDeltaSeconds);
      Assert.That(guestCoordinator.CanLocalPlayerAct , Is.False);

      byte p1NextCell = FindFirstEmptyCell(hostCoordinator.CurrentState);
      Assert.That(hostCoordinator.TrySubmitLocalMove(p1NextCell) , Is.True);

      for(int step = StartIndex ; step < MaxRecoverySteps ; step++)
      {
        hostCoordinator.Tick(TickDeltaSeconds);
        guestCoordinator.Tick(TickDeltaSeconds);
        if(guestCoordinator.LifecycleState == SessionLifecycleState.Active && guestCoordinator.CurrentStateHash == hostCoordinator.CurrentStateHash) break;
      }

      Assert.That(guestCoordinator.LifecycleState , Is.EqualTo(SessionLifecycleState.Active));
      Assert.That(guestCoordinator.CurrentState.SimulationTick , Is.EqualTo(4u));
      Assert.That(guestCoordinator.CurrentStateHash , Is.EqualTo(hostCoordinator.CurrentStateHash));
      Assert.That(guestCoordinator.CanLocalPlayerAct , Is.True);

      // Ending session cleanly resets to Lobby phase
      hostCoordinator.EndSession(false);
      guestCoordinator.EndSession(false);
      Assert.That(hostCoordinator.Phase , Is.EqualTo(LiveSessionPhase.Lobby));
      Assert.That(guestCoordinator.Phase , Is.EqualTo(LiveSessionPhase.Lobby));
      Assert.That(hostCoordinator.LifecycleState , Is.EqualTo(SessionLifecycleState.Inactive));
      Assert.That(guestCoordinator.LifecycleState , Is.EqualTo(SessionLifecycleState.Inactive));
    }

    private static void WarmUpSinglePlayerCoordinator()
    {
      var config = MatchSetupConfig.CreateDefault();
      config.PlayerCount = ThreePlayers;
      config.EnableHoles = true;
      config.MinHoleCount = EightHoles;
      config.MaxHoleCount = EightHoles;

      using LiveMatchSessionCoordinator warmUp = new(AiDelaySeconds);
      warmUp.StartSinglePlayerMatch(config , MatchSeed);
      byte cell = FindFirstEmptyCell(warmUp.CurrentState);
      warmUp.TrySubmitLocalMove(cell);
      warmUp.Tick(FullAiStepSeconds);
    }

    private static void PollBothLobbies(LobbySetupController host , LobbySetupController guest)
    {
      host.Poll();
      guest.Poll();
      host.Poll();
      guest.Poll();
    }

    private static void TickBoth(LiveMatchSessionCoordinator host , LiveMatchSessionCoordinator guest)
    {
      host.Tick(TickDeltaSeconds);
      guest.Tick(TickDeltaSeconds);
      host.Tick(TickDeltaSeconds);
      guest.Tick(TickDeltaSeconds);
    }

    private static byte FindFirstEmptyCell(in ProximityGameState state)
    {
      for(int cell = StartIndex ; cell < ProximityGameState.TotalCells ; cell++)
        if(state.Owners[cell] == ProximityGameState.EmptyOwner)
          return (byte)cell;

      return InvalidCell;
    }

    private static byte FindNextEmptyCell(in ProximityGameState state , byte skipCell)
    {
      for(int cell = StartIndex ; cell < ProximityGameState.TotalCells ; cell++)
      {
        var candidate = (byte)cell;
        if(candidate != skipCell && state.Owners[cell] == ProximityGameState.EmptyOwner) return candidate;
      }

      return InvalidCell;
    }
  }
}