namespace Runtime.State
{
  using System;
  using System.Runtime.InteropServices;

  [StructLayout(LayoutKind.Sequential , Pack = 1)]
  public struct ByteBuffer4 : IEquatable<ByteBuffer4>
  {
    private const int Capacity = 4;
    private const byte DefaultValue = 0;
    private const int Index0 = 0;
    private const int Index1 = 1;
    private const int Index2 = 2;
    private const int Index3 = 3;

    private byte _b0 , _b1 , _b2 , _b3;

    public byte this[int index]
    {
      readonly get => index switch
      {
        Index0 => _b0 ,
        Index1 => _b1 ,
        Index2 => _b2 ,
        Index3 => _b3 ,
        _ => throw new IndexOutOfRangeException(nameof(index))
      };
      set
      {
        switch(index)
        {
          case Index0 : _b0 = value; break;
          case Index1 : _b1 = value; break;
          case Index2 : _b2 = value; break;
          case Index3 : _b3 = value; break;
          default : throw new IndexOutOfRangeException(nameof(index));
        }
      }
    }

    public void Clear()
    {
      _b0 = DefaultValue;
      _b1 = DefaultValue;
      _b2 = DefaultValue;
      _b3 = DefaultValue;
    }

    public readonly bool Equals(ByteBuffer4 other) => _b0 == other._b0 && _b1 == other._b1 && _b2 == other._b2 && _b3 == other._b3;

    public readonly override bool Equals(object obj) => obj is ByteBuffer4 other && Equals(other);

    public readonly override int GetHashCode() => HashCode.Combine(_b0 , _b1 , _b2 , _b3);

    public static bool operator ==(ByteBuffer4 left , ByteBuffer4 right) => left.Equals(right);

    public static bool operator !=(ByteBuffer4 left , ByteBuffer4 right) => !left.Equals(right);
  }
}