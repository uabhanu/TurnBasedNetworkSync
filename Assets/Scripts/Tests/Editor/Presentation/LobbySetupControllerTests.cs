namespace Tests.Editor.Presentation
{
  using Lobby;
  using NUnit.Framework;
  using Runtime.Lobby;
  using Runtime.Presentation;
  using Runtime.State;
  using Runtime.Transport;
  using System;

  [TestFixture]
  public sealed class LobbySetupControllerTests
  {
    private const uint CodeSeed = 424242u;
    private const byte EightHoles = 8;
    private const byte ExpectedFairBudgetThreePlayersEightHoles = 87;
    private const byte FourPlayers = 4;
    private const string InviteUrlWithExtras = "https://proximity.pages.dev/?utm=share&ROOM=k7m-9p2#lobby";
    private const uint MatchSeed = 91919u;
    private const string NormalisedInviteCode = "K7M9P2";
    private const byte OutOfRangeHoles = 40;
    private const byte OutOfRangePlayers = 9;
    private const byte SixteenHoles = 16;
    private const byte ThreePlayers = 3;
    private const byte TwelveHoles = 12;
    private const byte TwoPlayers = 2;

    [Test]
    public void SinglePlayerSetup_ConfiguresPlayersRulesHoleBoundsAndFiresStartEvent()
    {
      LobbySetupController controller = new();
      MatchSetupConfig receivedConfig = default;
      var receivedSeed = 0u;
      var startCallCount = 0;
      controller.OnSinglePlayerStartRequested += (cfg , seed) =>
      {
        receivedConfig = cfg;
        receivedSeed = seed;
        startCallCount++;
      };

      controller.SetPlayerCount(OutOfRangePlayers);
      Assert.That(controller.Config.PlayerCount , Is.EqualTo(FourPlayers));

      controller.SetPlayerCount(ThreePlayers);
      controller.SetRandomTurns(true);
      controller.SetEnableHoles(true);
      controller.SetHoleBounds(SixteenHoles , TwelveHoles);
      Assert.That(controller.Config.MinHoleCount , Is.EqualTo(SixteenHoles));
      Assert.That(controller.Config.MaxHoleCount , Is.EqualTo(SixteenHoles));

      controller.SetHoleBounds(EightHoles , OutOfRangeHoles);
      Assert.That(controller.Config.MaxHoleCount , Is.EqualTo(MatchSetupConfig.MaxSelectableHoles));
      controller.SetHoleBounds(EightHoles , SixteenHoles);

      Assert.That(controller.GetSeatOccupancy(ProximityGameState.Player1Id) , Is.EqualTo(LobbySeatOccupancy.HumanReady));
      Assert.That(controller.GetSeatOccupancy(ProximityGameState.Player2Id) , Is.EqualTo(LobbySeatOccupancy.Ai));
      Assert.That(controller.GetSeatOccupancy(ProximityGameState.Player3Id) , Is.EqualTo(LobbySeatOccupancy.Ai));
      Assert.That(controller.PreviewAiSeatMask , Is.EqualTo(SeatMaskUtility.BuildSinglePlayerAiMask(ThreePlayers)));

      Assert.That(controller.TryStartMatch(MatchSeed) , Is.True);
      Assert.That(startCallCount , Is.EqualTo(1));
      Assert.That(receivedSeed , Is.EqualTo(MatchSeed));
      Assert.That(receivedConfig.Mode , Is.EqualTo(MatchPlayMode.SinglePlayer));
      Assert.That(receivedConfig.PlayerCount , Is.EqualTo(ThreePlayers));
      Assert.That(receivedConfig.RandomTurns , Is.True);
      Assert.That(receivedConfig.EnableHoles , Is.True);
      Assert.That(receivedConfig.MinHoleCount , Is.EqualTo(EightHoles));
      Assert.That(receivedConfig.MaxHoleCount , Is.EqualTo(SixteenHoles));
    }

    [Test]
    public void OnlineLobby_CreateRoomAndJoinViaInviteLink_SyncsSeatsReadyStateAiFillAndHostStart()
    {
      InMemoryRoomRelayHub hub = new();
      using FakeRoomWebSocketClient wsHost = hub.CreateClient();
      using FakeRoomWebSocketClient wsGuest = hub.CreateClient();

      LobbySetupController hostController = new(new RoomLobbyClient(wsHost));
      LobbySetupController guestController = new(new RoomLobbyClient(wsGuest));

      MatchHandshakePacket hostHandshake = default;
      MatchHandshakePacket guestHandshake = default;
      var hostHandoffCount = 0;
      var guestHandoffCount = 0;

      hostController.OnOnlineMatchReadyForHandoff += (hs , _ , _) =>
      {
        hostHandshake = hs;
        hostHandoffCount++;
      };

      guestController.OnOnlineMatchReadyForHandoff += (hs , _ , _) =>
      {
        guestHandshake = hs;
        guestHandoffCount++;
      };

      hostController.SetMode(MatchPlayMode.OnlineMultiplayer);
      hostController.SetPlayerCount(ThreePlayers);
      hostController.SetFillEmptySeatsWithAi(true);
      hostController.SetRandomTurns(true);
      hostController.SetEnableHoles(true);
      hostController.SetHoleBounds(EightHoles , EightHoles);

      Assert.That(hostController.TryCreateRoom(CodeSeed , out string roomCode) , Is.True);
      Assert.That(RoomCodeUtility.IsValid(roomCode.AsSpan()) , Is.True);
      Assert.That(hostController.InviteUrl , Does.Contain($"?room={roomCode}"));

      hostController.Poll();
      hostController.Poll();
      Assert.That(hostController.HasJoinedOnlineRoom , Is.True);
      Assert.That(hostController.IsOnlineHost , Is.True);

      // Guest joins directly using the generated ?room= invite link
      Assert.That(guestController.TryApplyLaunchInviteUrl(hostController.InviteUrl , true) , Is.True);
      PollBoth(hostController , guestController);

      Assert.That(guestController.HasJoinedOnlineRoom , Is.True);
      Assert.That(guestController.IsOnlineHost , Is.False);
      Assert.That(guestController.LocalSeatId , Is.EqualTo(ProximityGameState.Player2Id));

      // Seat indicators: P1 Human, P2 Human, P3 AI
      Assert.That(hostController.GetSeatOccupancy(ProximityGameState.Player1Id) , Is.EqualTo(LobbySeatOccupancy.Human));
      Assert.That(hostController.GetSeatOccupancy(ProximityGameState.Player2Id) , Is.EqualTo(LobbySeatOccupancy.Human));
      Assert.That(hostController.GetSeatOccupancy(ProximityGameState.Player3Id) , Is.EqualTo(LobbySeatOccupancy.Ai));

      // Host cannot start until all seated humans are ready
      Assert.That(hostController.CanHostStartMatch , Is.False);
      Assert.That(hostController.TryStartMatch(MatchSeed) , Is.False);

      Assert.That(hostController.TrySetReady(true) , Is.True);
      Assert.That(guestController.TrySetReady(true) , Is.True);
      PollBoth(hostController , guestController);

      Assert.That(hostController.GetSeatOccupancy(ProximityGameState.Player1Id) , Is.EqualTo(LobbySeatOccupancy.HumanReady));
      Assert.That(hostController.GetSeatOccupancy(ProximityGameState.Player2Id) , Is.EqualTo(LobbySeatOccupancy.HumanReady));
      Assert.That(hostController.CanHostStartMatch , Is.True);

      // Guest cannot start match
      Assert.That(guestController.TryStartMatch(MatchSeed) , Is.False);

      // Host starts match -> both receive personalised handshakes with AiSeatMask for Seat 3 and rules
      Assert.That(hostController.TryStartMatch(MatchSeed) , Is.True);
      PollBoth(hostController , guestController);

      byte expectedAiMask = SeatMaskUtility.CreateSeatBit(ProximityGameState.Player3Id);
      MatchRulesConfig expectedRules = MatchRulesConfig.Create(true , true , EightHoles , EightHoles).Sanitised();

      Assert.That(hostHandoffCount , Is.EqualTo(1));
      Assert.That(guestHandoffCount , Is.EqualTo(1));
      Assert.That(hostHandshake.MatchSeed , Is.EqualTo(MatchSeed));
      Assert.That(hostHandshake.PlayerCount , Is.EqualTo(ThreePlayers));
      Assert.That(hostHandshake.AssignedPlayerId , Is.EqualTo(ProximityGameState.Player1Id));
      Assert.That(guestHandshake.AssignedPlayerId , Is.EqualTo(ProximityGameState.Player2Id));
      Assert.That(hostHandshake.AiSeatMask , Is.EqualTo(expectedAiMask));
      Assert.That(guestHandshake.AiSeatMask , Is.EqualTo(expectedAiMask));
      Assert.That(hostHandshake.TileBudget , Is.EqualTo(ExpectedFairBudgetThreePlayersEightHoles));
      Assert.That(MatchRulesConfig.FromHandshake(hostHandshake.RuleFlags , hostHandshake.MinHoleCount , hostHandshake.MaxHoleCount) , Is.EqualTo(expectedRules));
    }

    [Test]
    public void OnlineLobby_InviteLinkParsingAndNoAiFillGuard_BehaveDeterministically()
    {
      InMemoryRoomRelayHub hub = new();
      using FakeRoomWebSocketClient wsHost = hub.CreateClient();

      LobbySetupController controller = new(new RoomLobbyClient(wsHost));
      Assert.That(controller.TryApplyLaunchInviteUrl(InviteUrlWithExtras , false) , Is.True);
      Assert.That(controller.Config.Mode , Is.EqualTo(MatchPlayMode.OnlineMultiplayer));
      Assert.That(controller.PendingJoinCode , Is.EqualTo(NormalisedInviteCode));

      controller.SetPlayerCount(TwoPlayers);
      controller.SetFillEmptySeatsWithAi(false);

      Assert.That(controller.TryJoinRoom(NormalisedInviteCode) , Is.True);
      controller.Poll();
      controller.Poll();

      Assert.That(controller.GetSeatOccupancy(ProximityGameState.Player1Id) , Is.EqualTo(LobbySeatOccupancy.Human));
      Assert.That(controller.GetSeatOccupancy(ProximityGameState.Player2Id) , Is.EqualTo(LobbySeatOccupancy.Empty));

      // Solo host marked ready still blocked when AI seat-fill is disabled
      Assert.That(controller.TrySetReady(true) , Is.True);
      controller.Poll();
      Assert.That(controller.CanHostStartMatch , Is.False);

      // Toggling AI seat-fill ON immediately fills Seat 2 with AI and unlocks Host Start
      controller.SetFillEmptySeatsWithAi(true);
      Assert.That(controller.GetSeatOccupancy(ProximityGameState.Player2Id) , Is.EqualTo(LobbySeatOccupancy.Ai));
      Assert.That(controller.CanHostStartMatch , Is.True);

      // Invalid room code sets InvalidRoomCode error cleanly
      controller.LeaveRoom();
      Assert.That(controller.TryJoinRoom("BAD0O1") , Is.False);
      Assert.That(controller.LastError , Is.EqualTo(LobbyErrorCode.InvalidRoomCode));
    }

    private static void PollBoth(LobbySetupController a , LobbySetupController b)
    {
      a.Poll();
      b.Poll();
      a.Poll();
      b.Poll();
    }
  }
}