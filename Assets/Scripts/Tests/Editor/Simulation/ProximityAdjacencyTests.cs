namespace Tests.Editor.Simulation
{
  using NUnit.Framework;
  using Runtime.Commands;
  using Runtime.State;

  [TestFixture]
  public sealed class ProximityAdjacencyTests
  {
    private const byte AdjacentCellIndex = 1;
    private const string BuffedNeighbourMessage = "Friendly neighbour should buff from 7 to 8";
    private const int Col4 = 4;
    private const int Col5 = 5;
    private const int Col6 = 6;
    private const string DiagonalCaptureMessage = "Diagonal North-West neighbour (2) should be captured";
    private const byte DiagonalCaptureTileValue = 16;
    private const string EqualTieNotCapturedMessage = "Enemy tile of equal value must not be captured";
    private const byte EqualTieTileValue = 15;
    private const byte ExpectedBuffedValue = 8;
    private const ushort ExpectedP1ScoreAfterDiagonalLoss = 0;
    private const ushort ExpectedP1ScoreAfterMultiCapture = 43;
    private const ushort ExpectedP2ScoreAfterDiagonalCapture = 26;
    private const ushort ExpectedP2ScoreAfterMultiLoss = 2;
    private const ushort ExpectedScoreAfterBuff = 10;
    private const uint ExpectedTickAfterFirstMove = 1u;
    private const uint ExpectedTickAfterSecondMove = 2u;
    private const uint ExpectedTickAfterThirdMove = 3u;
    private const uint FirstCommandId = 1u;
    private const byte FriendlyBuffTileValue = 2;
    private const byte InitialCentreTileValue = 7;
    private const uint InitialTick = 0u;
    private const byte MultiCaptureTileValue = 19;
    private const string OrthogonalCaptureMessage = "Orthogonal North neighbour (8) should be captured";
    private const string Player1ScoreAfterBuffMessage = "Player 1 score should be 8 + 2 = 10";
    private const string Player1ScoreAfterMultiCaptureMessage = "Player 1 score should be 19 + 16 + 8 = 43";
    private const string Player2ScoreAfterDiagonalCaptureMessage = "Player 2 score should be 16 + 8 + 2 = 26";
    private const string Player2ScoreAfterMultiLossMessage = "Player 2 score should retain only the 2 tile";
    private const int Row3 = 3;
    private const int Row4 = 4;
    private const uint SecondCommandId = 2u;
    private const string SouthWestCaptureMessage = "South-West diagonal neighbour (16) should be captured by 19";
    private const uint ThirdCommandId = 3u;
    private const int TopLeftCellIndex = 0;
    private const string UntouchedCellMessage = "Cell two columns away (2) must remain untouched";
    private const string WestCaptureMessage = "West neighbour (8) should be captured by 19";

    [Test]
    public void PlaceTileCommand_ResolvesOrthogonalAndDiagonalNeighbours_MatchingVideoSequence()
    {
      ProximityGameState state = new() { SimulationTick = InitialTick , ActivePlayerId = ProximityGameState.Player1Id };

      int cellR3C5 = Row3 * ProximityGameState.Columns + Col5;
      int cellR3C4 = Row3 * ProximityGameState.Columns + Col4;
      int cellR4C5 = Row4 * ProximityGameState.Columns + Col5;
      int cellR3C6 = Row3 * ProximityGameState.Columns + Col6;
      
      state.Owners[cellR3C5] = ProximityGameState.Player1Id;
      state.Values[cellR3C5] = InitialCentreTileValue;
      
      PlaceTileCommand buffCmd = new() { CommandId = FirstCommandId , TargetTick = InitialTick , PlayerId = ProximityGameState.Player1Id , CellIndex = (byte)cellR3C4 , TileValue = FriendlyBuffTileValue };
      buffCmd.Execute(ref state);

      Assert.AreEqual(ExpectedBuffedValue , state.Values[cellR3C5] , BuffedNeighbourMessage);
      Assert.AreEqual(ExpectedScoreAfterBuff , state.ScoreP1 , Player1ScoreAfterBuffMessage);
      Assert.AreEqual(ExpectedTickAfterFirstMove , state.SimulationTick);
      
      PlaceTileCommand diagonalCaptureCmd = new() { CommandId = SecondCommandId , TargetTick = ExpectedTickAfterFirstMove , PlayerId = ProximityGameState.Player2Id , CellIndex = (byte)cellR4C5 , TileValue = DiagonalCaptureTileValue };
      diagonalCaptureCmd.Execute(ref state);

      Assert.AreEqual(ProximityGameState.Player2Id , state.Owners[cellR3C5] , OrthogonalCaptureMessage);
      Assert.AreEqual(ProximityGameState.Player2Id , state.Owners[cellR3C4] , DiagonalCaptureMessage);
      Assert.AreEqual(ExpectedP1ScoreAfterDiagonalLoss , state.ScoreP1);
      Assert.AreEqual(ExpectedP2ScoreAfterDiagonalCapture , state.ScoreP2 , Player2ScoreAfterDiagonalCaptureMessage);
      Assert.AreEqual(ExpectedTickAfterSecondMove , state.SimulationTick);
      
      PlaceTileCommand multiCaptureCmd = new() { CommandId = ThirdCommandId , TargetTick = ExpectedTickAfterSecondMove , PlayerId = ProximityGameState.Player1Id , CellIndex = (byte)cellR3C6 , TileValue = MultiCaptureTileValue };
      multiCaptureCmd.Execute(ref state);

      Assert.AreEqual(ProximityGameState.Player1Id , state.Owners[cellR3C5] , WestCaptureMessage);
      Assert.AreEqual(ProximityGameState.Player1Id , state.Owners[cellR4C5] , SouthWestCaptureMessage);
      Assert.AreEqual(ProximityGameState.Player2Id , state.Owners[cellR3C4] , UntouchedCellMessage);
      Assert.AreEqual(ExpectedP1ScoreAfterMultiCapture , state.ScoreP1 , Player1ScoreAfterMultiCaptureMessage);
      Assert.AreEqual(ExpectedP2ScoreAfterMultiLoss , state.ScoreP2 , Player2ScoreAfterMultiLossMessage);
      Assert.AreEqual(ExpectedTickAfterThirdMove , state.SimulationTick);
    }

    [Test]
    public void PlaceTileCommand_DoesNotCapture_WhenEnemyTileIsEqualOrHigher()
    {
      ProximityGameState state = new() { SimulationTick = InitialTick , ActivePlayerId = ProximityGameState.Player2Id };

      state.Owners[TopLeftCellIndex] = ProximityGameState.Player1Id;
      state.Values[TopLeftCellIndex] = EqualTieTileValue;

      PlaceTileCommand cmd = new() { CommandId = FirstCommandId , TargetTick = InitialTick , PlayerId = ProximityGameState.Player2Id , CellIndex = AdjacentCellIndex , TileValue = EqualTieTileValue };
      cmd.Execute(ref state);

      Assert.AreEqual(ProximityGameState.Player1Id , state.Owners[TopLeftCellIndex] , EqualTieNotCapturedMessage);
    }
  }
}