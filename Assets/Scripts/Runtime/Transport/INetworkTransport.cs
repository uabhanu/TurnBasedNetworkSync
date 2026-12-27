namespace Runtime.Transport
{
  using System;

  public interface INetworkTransport
  {
    bool IsConnected{get;}
    byte LocalPeerId{get;}
    int MaxPacketSize{get;}

    bool TrySend(byte targetPeerId , ReadOnlySpan<byte> payload , TransportDeliveryMode deliveryMode);
    bool TryBroadcast(ReadOnlySpan<byte> payload , TransportDeliveryMode deliveryMode);
    bool TryReceive(Span<byte> destinationBuffer , out byte senderPeerId , out int bytesReceived);
    void Poll();
  }
}