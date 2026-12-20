namespace Runtime.State
{
  using System;
  using System.Runtime.InteropServices;

  [StructLayout(LayoutKind.Sequential , Pack = 1)]
  public struct ByteBuffer96 : IEquatable<ByteBuffer96>
  {
    private const int BitsPerByteShift = 3;
    private const int Bucket0 = 0;
    private const int Bucket1 = 1;
    private const int Bucket2 = 2;
    private const int Bucket3 = 3;
    private const int Bucket4 = 4;
    private const int Bucket5 = 5;
    private const int Bucket6 = 6;
    private const int Bucket7 = 7;
    private const int Bucket8 = 8;
    private const int Bucket9 = 9;
    private const int Bucket10 = 10;
    private const int Bucket11 = 11;
    private const ulong ByteMask = 0xFFUL;
    private const int ByteOffsetMask = 7;
    private const int Capacity = 96;
    private const ulong DefaultBucketValue = 0UL;

    private ulong _b0 , _b1 , _b2 , _b3 , _b4 , _b5 , _b6 , _b7 , _b8 , _b9 , _b10 , _b11;

    public byte this[int index]
    {
      get
      {
        if((uint)index >= Capacity) { throw new IndexOutOfRangeException(nameof(index)); }

        int bucket = index >> BitsPerByteShift;
        int shift = (index & ByteOffsetMask) << BitsPerByteShift;
        return (byte)((GetBucket(bucket) >> shift) & ByteMask);
      }
      set
      {
        if((uint)index >= Capacity) { throw new IndexOutOfRangeException(nameof(index)); }

        int bucket = index >> BitsPerByteShift;
        int shift = (index & ByteOffsetMask) << BitsPerByteShift;
        ulong mask = ~(ByteMask << shift);
        ulong updated = (GetBucket(bucket) & mask) | ((ulong)value << shift);
        SetBucket(bucket , updated);
      }
    }

    public readonly bool Equals(ByteBuffer96 other) { return _b0 == other._b0 && _b1 == other._b1 && _b2 == other._b2 && _b3 == other._b3 && _b4 == other._b4 && _b5 == other._b5 && _b6 == other._b6 && _b7 == other._b7 && _b8 == other._b8 && _b9 == other._b9 && _b10 == other._b10 && _b11 == other._b11; }

    public readonly override bool Equals(object obj) => obj is ByteBuffer96 other && Equals(other);

    public readonly override int GetHashCode()
    {
      HashCode hash = new();
      hash.Add(_b0);
      hash.Add(_b1);
      hash.Add(_b2);
      hash.Add(_b3);
      hash.Add(_b4);
      hash.Add(_b5);
      hash.Add(_b6);
      hash.Add(_b7);
      hash.Add(_b8);
      hash.Add(_b9);
      hash.Add(_b10);
      hash.Add(_b11);
      return hash.ToHashCode();
    }

    public static bool operator ==(ByteBuffer96 left , ByteBuffer96 right) => left.Equals(right);

    public static bool operator !=(ByteBuffer96 left , ByteBuffer96 right) => !left.Equals(right);

    private readonly ulong GetBucket(int bucket)
    {
      return bucket switch
      {
        Bucket0 => _b0 ,
        Bucket1 => _b1 ,
        Bucket2 => _b2 ,
        Bucket3 => _b3 ,
        Bucket4 => _b4 ,
        Bucket5 => _b5 ,
        Bucket6 => _b6 ,
        Bucket7 => _b7 ,
        Bucket8 => _b8 ,
        Bucket9 => _b9 ,
        Bucket10 => _b10 ,
        Bucket11 => _b11 ,
        _ => DefaultBucketValue
      };
    }

    private void SetBucket(int bucket , ulong value)
    {
      switch(bucket)
      {
        case Bucket0 : _b0 = value; break;
        case Bucket1 : _b1 = value; break;
        case Bucket2 : _b2 = value; break;
        case Bucket3 : _b3 = value; break;
        case Bucket4 : _b4 = value; break;
        case Bucket5 : _b5 = value; break;
        case Bucket6 : _b6 = value; break;
        case Bucket7 : _b7 = value; break;
        case Bucket8 : _b8 = value; break;
        case Bucket9 : _b9 = value; break;
        case Bucket10 : _b10 = value; break;
        case Bucket11 : _b11 = value; break;
      }
    }
  }
}