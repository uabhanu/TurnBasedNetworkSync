namespace Runtime.State
{
  using System;
  using System.Runtime.InteropServices;

  [StructLayout(LayoutKind.Sequential , Pack = 1)]
  public struct UShortBuffer4 : IEquatable<UShortBuffer4>
  {
    private const int IndexOne = 1;
    private const int IndexThree = 3;
    private const int IndexTwo = 2;
    private const int IndexZero = 0;
    private const ushort ZeroValue = 0;

    private ushort _0;
    private ushort _1;
    private ushort _2;
    private ushort _3;
    
    public const int Length = 4;

    public ushort this[int index]
    {
      readonly get
      {
        return index switch
        {
          IndexZero => _0 ,
          IndexOne => _1 ,
          IndexTwo => _2 ,
          IndexThree => _3 ,
          _ => throw new IndexOutOfRangeException()
        };
      }
      set
      {
        switch(index)
        {
          case IndexZero : _0 = value; break;
          case IndexOne : _1 = value; break;
          case IndexTwo : _2 = value; break;
          case IndexThree : _3 = value; break;
          default : throw new IndexOutOfRangeException();
        }
      }
    }

    public void Clear()
    {
      _0 = ZeroValue;
      _1 = ZeroValue;
      _2 = ZeroValue;
      _3 = ZeroValue;
    }

    public readonly bool Equals(UShortBuffer4 other) { return _0 == other._0 && _1 == other._1 && _2 == other._2 && _3 == other._3; }

    public readonly override bool Equals(object obj) => obj is UShortBuffer4 other && Equals(other);

    public readonly override int GetHashCode() => HashCode.Combine(_0 , _1 , _2 , _3);

    public static bool operator ==(UShortBuffer4 left , UShortBuffer4 right) => left.Equals(right);

    public static bool operator !=(UShortBuffer4 left , UShortBuffer4 right) => !left.Equals(right);
  }
}