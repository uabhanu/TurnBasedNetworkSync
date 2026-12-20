namespace Tests
{
  using Architecture.Contracts;
  using NUnit.Framework;

  [TestFixture]
  public sealed class NetworkStateDeltaTests
  {
    private const byte BaseStateKey = 2;
    private const byte BaseTargetId = 1;
    private const uint BaseTick = 10u;
    private const int BaseValue = 100;
    private const byte ConstructorStateKey = 7;
    private const byte ConstructorTargetId = 3;
    private const uint ConstructorTick = 42u;
    private const int ConstructorValue = 1050;
    private const byte DifferentStateKey = 3;
    private const byte DifferentTargetId = 2;
    private const uint DifferentTick = 11u;
    private const int DifferentValue = 999;

    [Test]
    public void Constructor_InitializesFieldsCorrectly()
    {
      NetworkStateDelta delta = new(tick : ConstructorTick , targetId : ConstructorTargetId , stateKey : ConstructorStateKey , value : ConstructorValue);

      Assert.That(delta.Tick , Is.EqualTo(ConstructorTick));
      Assert.That(delta.TargetId , Is.EqualTo(ConstructorTargetId));
      Assert.That(delta.StateKey , Is.EqualTo(ConstructorStateKey));
      Assert.That(delta.Value , Is.EqualTo(ConstructorValue));
    }

    [Test]
    public void Equality_IdenticalDeltas_AreEqual()
    {
      NetworkStateDelta deltaA = new(BaseTick , BaseTargetId , BaseStateKey , BaseValue);
      NetworkStateDelta deltaB = new(BaseTick , BaseTargetId , BaseStateKey , BaseValue);

      Assert.That(deltaA , Is.EqualTo(deltaB));
      Assert.That(deltaA == deltaB , Is.True);
      Assert.That(deltaA.GetHashCode() , Is.EqualTo(deltaB.GetHashCode()));
    }

    [Test]
    public void Inequality_DifferentProperties_AreNotEqual()
    {
      NetworkStateDelta baseDelta = new(BaseTick , BaseTargetId , BaseStateKey , BaseValue);
      NetworkStateDelta diffTick = new(DifferentTick , BaseTargetId , BaseStateKey , BaseValue);
      NetworkStateDelta diffTarget = new(BaseTick , DifferentTargetId , BaseStateKey , BaseValue);
      NetworkStateDelta diffKey = new(BaseTick , BaseTargetId , DifferentStateKey , BaseValue);
      NetworkStateDelta diffVal = new(BaseTick , BaseTargetId , BaseStateKey , DifferentValue);

      Assert.That(baseDelta == diffTick , Is.False);
      Assert.That(baseDelta == diffTarget , Is.False);
      Assert.That(baseDelta == diffKey , Is.False);
      Assert.That(baseDelta == diffVal , Is.False);
    }
  }
}