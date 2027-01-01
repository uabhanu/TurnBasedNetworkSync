namespace Tests.Editor.Presentation
{
  using NUnit.Framework;
  using Runtime.Lobby;
  using Runtime.Presentation;
  using Runtime.Simulation;
  using Runtime.State;
  using System;
  using UnityEngine;

  [TestFixture]
  public sealed class LobbyUxAndDisplayNamesTests
  {
    private const byte EmptyReadyMask = 0x00;
    private const int ExpectedJoinAndNameFrameCount = 2;
    private const int FirstFrameIndex = 0;
    private const byte FourPlayers = 4;
    private const ushort Player1WinningScore = 42;
    private const ushort Player2LosingScore = 18;
    private const int Seat1Index = 0;
    private const int Seat2Index = 1;
    private const int Seat3Index = 2;
    private const int Seat4Index = 3;
    private const int SecondFrameIndex = 1;
    private const int StartIndex = 0;
    private const uint TestSeed = 4096u;
    private const int TruncationDelta = 1;
    private const byte TwoOccupiedSeatsMask = 0x03;
    private const byte TwoPlayers = 2;

    private GameObject _hostObject;

    [TearDown]
    public void TearDown()
    {
      if(_hostObject != null)
      {
        UnityEngine.Object.DestroyImmediate(_hostObject);
        _hostObject = null;
      }
    }

    [Test]
    public void DisplayNameSanitiser_TrimsCollapsesWhitespaceStripsControlCharsAndClampsLength()
    {
      Assert.That(PlayerDisplayNameUtility.Sanitise("   ") , Is.EqualTo(string.Empty));
      Assert.That(PlayerDisplayNameUtility.Sanitise("  Bhanu\t\n  Dev  ") , Is.EqualTo("Bhanu Dev"));
      Assert.That(PlayerDisplayNameUtility.Sanitise("12345678901234567890") , Is.EqualTo("1234567890123456"));
      Assert.That(PlayerDisplayNameUtility.FormatFallbackSeatName(ProximityGameState.Player1Id) , Is.EqualTo("PLAYER 1"));
      Assert.That(PlayerDisplayNameUtility.FormatFallbackSeatName(ProximityGameState.Player4Id) , Is.EqualTo("PLAYER 4"));
    }

    [Test]
    public void LobbyPacketCodec_RoundTripsSetDisplayNameAndSeatProfiles_AndRejectsTruncatedFrames()
    {
      byte[] buffer = new byte[LobbyPacketCodec.MaxControlFrameSize];

      bool encodedName = LobbyPacketCodec.TryEncodeSetDisplayName("  Bhanu  " , buffer , out int nameBytes);
      Assert.That(encodedName , Is.True);
      Assert.That(LobbyPacketCodec.TryDecodeSetDisplayName(buffer.AsSpan(StartIndex , nameBytes) , out string decodedName) , Is.True);
      Assert.That(decodedName , Is.EqualTo("Bhanu"));

      Assert.That(LobbyPacketCodec.TryDecodeSetDisplayName(buffer.AsSpan(StartIndex , nameBytes - TruncationDelta) , out _) , Is.False);

      string[] sourceNames = { "Bhanu" , string.Empty , "Parul" , "Aarav" };
      bool encodedProfiles = LobbyPacketCodec.TryEncodeSeatProfiles(sourceNames , buffer , out int profileBytes);
      Assert.That(encodedProfiles , Is.True);

      string[] decodedNames = new string[FourPlayers];
      Assert.That(LobbyPacketCodec.TryDecodeSeatProfiles(buffer.AsSpan(StartIndex , profileBytes) , decodedNames) , Is.True);
      Assert.That(decodedNames[Seat1Index] , Is.EqualTo("Bhanu"));
      Assert.That(decodedNames[Seat2Index] , Is.EqualTo(string.Empty));
      Assert.That(decodedNames[Seat3Index] , Is.EqualTo("Parul"));
      Assert.That(decodedNames[Seat4Index] , Is.EqualTo("Aarav"));

      Assert.That(LobbyPacketCodec.TryDecodeSeatProfiles(buffer.AsSpan(StartIndex , profileBytes - TruncationDelta) , decodedNames) , Is.False);
    }

    [Test]
    public void RoomLobbyClient_SendsDisplayNameOnJoinAndUpdatesSyncedSeatProfiles()
    {
      using StubWebSocketClient socket = new();
      RoomLobbyClient client = new(socket);

      Span<char> generatedRoomCode = stackalloc char[RoomCodeUtility.RoomCodeLength];
      Assert.That(RoomCodeUtility.TryGenerateCode(TestSeed , generatedRoomCode) , Is.True);
      Assert.That(client.TryConnectAndJoin(LobbySetupController.DefaultRelayBaseUrl , generatedRoomCode , TwoPlayers , "Bhanu") , Is.True);
      socket.MarkConnected();
      client.Poll();

      Assert.That(socket.SentFrames.Count , Is.EqualTo(ExpectedJoinAndNameFrameCount));
      Assert.That(LobbyPacketCodec.TryPeekMessageType(socket.SentFrames[FirstFrameIndex] , out LobbyMessageType firstType) , Is.True);
      Assert.That(firstType , Is.EqualTo(LobbyMessageType.JoinRoom));
      Assert.That(LobbyPacketCodec.TryDecodeSetDisplayName(socket.SentFrames[SecondFrameIndex] , out string sentName) , Is.True);
      Assert.That(sentName , Is.EqualTo("Bhanu"));

      byte[] rosterFrame = new byte[LobbyPacketCodec.SeatRosterFrameSize];
      RoomSeatRoster roster = new() { AssignedPeerId = ProximityGameState.Player1Id , HostPeerId = ProximityGameState.Player1Id , MaxPlayerCount = TwoPlayers , OccupiedSeatMask = TwoOccupiedSeatsMask , ReadySeatMask = EmptyReadyMask , Phase = LobbyRoomPhase.WaitingForPlayers };
      Assert.That(LobbyPacketCodec.TryEncodeSeatRoster(in roster , rosterFrame , out int rosterBytes) , Is.True);
      socket.EnqueueIncoming(rosterFrame.AsSpan(StartIndex , rosterBytes));

      byte[] profilesFrame = new byte[LobbyPacketCodec.MaxControlFrameSize];
      string[] incomingNames = { "Bhanu" , "Parul" , string.Empty , string.Empty };
      Assert.That(LobbyPacketCodec.TryEncodeSeatProfiles(incomingNames , profilesFrame , out int profileBytes) , Is.True);
      socket.EnqueueIncoming(profilesFrame.AsSpan(StartIndex , profileBytes));

      uint versionBefore = client.ProfileVersion;
      client.Poll();

      Assert.That(client.ProfileVersion , Is.GreaterThan(versionBefore));
      Assert.That(client.GetSeatDisplayName(ProximityGameState.Player1Id) , Is.EqualTo("Bhanu"));
      Assert.That(client.GetSeatDisplayName(ProximityGameState.Player2Id) , Is.EqualTo("Parul"));
    }

    [Test]
    public void LobbyView_DisplaysCustomNameAndFallbacks_KeepsCopyInviteVisible_AndGatesJoinButton()
    {
      _hostObject = new("LobbyUxTest");
      ProximityLobbyView lobbyView = _hostObject.AddComponent<ProximityLobbyView>();
      lobbyView.InitialiseLobby(new());
      lobbyView.InvokeSelectOnlineMultiplayer();

      Assert.That(lobbyView.IsCopyInviteButtonVisible , Is.True);
      Assert.That(lobbyView.IsCopyInviteButtonEnabled , Is.False);
      Assert.That(lobbyView.IsJoinButtonEnabled , Is.False);

      Assert.That(lobbyView.GetDisplayedSeatTitle(ProximityGameState.Player1Id) , Is.EqualTo("PLAYER 1"));
      Assert.That(lobbyView.GetDisplayedSeatRole(ProximityGameState.Player1Id) , Is.EqualTo("HUMAN"));

      lobbyView.InvokeSetDisplayName("  Bhanu  ");
      Assert.That(lobbyView.DisplayedDisplayNameText , Is.EqualTo("Bhanu"));
      Assert.That(lobbyView.GetDisplayedSeatTitle(ProximityGameState.Player1Id) , Is.EqualTo("Bhanu"));
      Assert.That(lobbyView.GetDisplayedSeatRole(ProximityGameState.Player1Id) , Is.EqualTo("HUMAN"));

      lobbyView.InvokeSetDisplayName(string.Empty);
      Assert.That(lobbyView.GetDisplayedSeatTitle(ProximityGameState.Player1Id) , Is.EqualTo("PLAYER 1"));
    }

    [Test]
    public void HudView_RendersSyncedPlayerNamesOnScoreboardTurnAndResults_WithCleanFallbacks()
    {
      _hostObject = new("HudDisplayNamesTest");
      ProximityHudView hudView = _hostObject.AddComponent<ProximityHudView>();
      hudView.InitialiseHud(new());

      ProximityRollbackReconciler reconciler = new();
      reconciler.Initialise(TestSeed , TwoPlayers);
      ProximityGameState state = reconciler.CurrentState;

      string[] customNames = { "Bhanu" , string.Empty , string.Empty , string.Empty };
      hudView.SetSeatContext(ProximityGameState.Player1Id , SeatMaskUtility.EmptyMask , customNames);
      hudView.RenderGameState(in state);

      Assert.That(hudView.GetDisplayedTitleText(ProximityGameState.Player1Id) , Is.EqualTo("Bhanu (YOU)"));
      Assert.That(hudView.GetDisplayedTitleText(ProximityGameState.Player2Id) , Is.EqualTo("PLAYER 2"));
      Assert.That(hudView.DisplayedTurnText , Is.EqualTo("BHANU TURN"));

      state.Scores[Seat1Index] = Player1WinningScore;
      state.Scores[Seat2Index] = Player2LosingScore;
      state.MatchPhase = MatchPhase.Completed;
      hudView.RenderGameState(in state);

      Assert.That(hudView.IsMatchResultsVisible , Is.True);
      Assert.That(hudView.DisplayedResultsHeadlineText , Is.EqualTo("BHANU WINS!"));

      hudView.SetSeatContext(ProximityGameState.Player1Id , SeatMaskUtility.CreateSeatBit(ProximityGameState.Player2Id) , seatDisplayNames : null);
      Assert.That(hudView.GetDisplayedTitleText(ProximityGameState.Player1Id) , Is.EqualTo("P1 (YOU)"));
      Assert.That(hudView.GetDisplayedTitleText(ProximityGameState.Player2Id) , Is.EqualTo("P2 (AI)"));
    }
  }
}